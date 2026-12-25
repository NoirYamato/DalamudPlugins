using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amt.Darya;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AmtDaryaStateTests
{
    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    // Seats as a host's or a headless run's picks go, unless a test plays solo.
    [SetUp]
    public void SeatTheParty()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = true;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    private static T InARun<T>(PartyRole player, Func<SimParty, T> read)
    {
        T result = default!;
        var run = ScenarioRun.Execute(typeof(AmtDaryaScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => result = read(p.World.Party),
        });
        Assert.That(run.Passed, run.ToString);
        return result;
    }

    private static List<AmtDaryaState> Roll(int count, AmtDaryaStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
        => InARun(player, party =>
        {
            PerRole.ForceSeats = !solo;
            var rolled = Enumerable.Range(0, count).Select(seed => new AmtDaryaState(new Rng(seed), party, overrides ?? new AmtDaryaStateOverrides())).ToList();
            PerRole.ForceSeats = true;
            return rolled;
        });

    private static IEnumerable<IReadOnlyList<AmtDaryaWave>> Calls(AmtDaryaState state) => [state.FirstCall, state.SecondCall, state.ThirdCall];

    // Whether an animal's lane or cone goes over a spot, on a picture of the test's own.
    private static bool GoesOver(AmtDaryaAnimal animal, AmtDaryaStand stand, Vector2 spot)
    {
        var (across, forward) = stand.Wall switch
        {
            AmtDaryaWall.North => (spot.X, spot.Y + 20f),
            AmtDaryaWall.South => (spot.X, 20f - spot.Y),
            AmtDaryaWall.West => (spot.Y, spot.X + 20f),
            _ => (spot.Y, 20f - spot.X),
        };
        var aside = MathF.Abs(across - 8f * stand.Along);
        return animal switch
        {
            AmtDaryaAnimal.Bomb => aside * aside + forward * forward < 400f,
            AmtDaryaAnimal.Chicken => MathF.Atan2(aside, forward) < MathF.PI / 6f,
            _ => aside < 4f,
        };
    }

    private static readonly Vector2[] AQuarter = [.. Enumerable.Range(2, 18).SelectMany(x => Enumerable.Range(2, 18).Select(z => new Vector2(x, z)))];

    private static bool LeavesRoomInEachQuarter(AmtDaryaWave wave) => Enum.GetValues<AmtDaryaCorner>()
        .All(corner => AQuarter.Any(spot => !wave.Stands.Any(stand => GoesOver(wave.Animal, stand, spot * corner.Way()))));

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(600);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(Calls(state), Has.All.Count.EqualTo(4));
                Assert.That(Calls(state).SelectMany(call => call), Has.All.Matches<AmtDaryaWave>(LeavesRoomInEachQuarter));
                foreach (var order in new[] { state.FirstOrder, state.SecondOrder })
                {
                    Assert.That(order.Arrows.Keys, Is.EquivalentTo(Seats));
                    Assert.That(order.Marked.Distinct().Count(), Is.EqualTo(2));
                }
                Assert.That(state.Shackles.SelectMany(pair => pair.Both), Is.EquivalentTo(Seats));
                Assert.That(state.Puddles.Distinct().Count(), Is.EqualTo(7));
            }
        });
    }

    // Two waves of lanes and two of cones, never two of cones in a row with lanes either side of them, and one of each animal.
    [Test]
    public void TheFirstCallComesInOneOfThreeOrders()
    {
        var rolled = Roll(400);

        Assert.That(rolled.Select(state => string.Concat(state.FirstCall.Select(wave => wave.IsLanes ? "L" : "C"))).Distinct(), Is.EquivalentTo(new[] { "LCLC", "CLCL", "CLLC" }));
        Assert.That(rolled.Select(state => state.FirstCall.Select(wave => wave.Animal).Distinct().Count()), Has.All.EqualTo(4));
        Assert.That(rolled.SelectMany(state => state.FirstCall).Select(wave => wave.Animal), Has.None.EqualTo(AmtDaryaAnimal.Turtle));
    }

    // The horse and the crab have the outer two columns and the inner two between them and every row but the middle one, and so do the
    // bombs and the chickens the four walls.
    [Test]
    public void TheFirstCallsWavesShareTheRoom()
    {
        foreach (var state in Roll(100))
        {
            var lanes = state.FirstCall.Where(wave => wave.IsLanes).SelectMany(wave => wave.Stands).ToList();
            Assert.That(lanes.Where(stand => stand.Wall == AmtDaryaWall.North).Select(stand => stand.Along), Is.EquivalentTo(new[] { -2, -1, 1, 2 }));
            Assert.That(lanes.Where(stand => stand.Wall != AmtDaryaWall.North).Select(stand => stand.Along), Is.EquivalentTo(new[] { -2, -1, 1, 2 }));
            var cones = state.FirstCall.Where(wave => !wave.IsLanes).SelectMany(wave => wave.Stands).ToList();
            Assert.That(cones.Select(stand => stand.Wall), Is.EquivalentTo(Enum.GetValues<AmtDaryaWall>()));
            Assert.That(cones.Select(stand => stand.Along), Has.All.EqualTo(0));
        }
    }

    // Horse, crab and turtle in turn, on the outer, the inner and the middle lanes in turn, with the fourth wave the first again.
    // The two calls have the same animals and never start on the same lanes.
    [Test]
    public void TheLaterCallsGoRoundTheirLanes()
    {
        foreach (var state in Roll(300))
        {
            Assert.That(state.ThirdCall.Select(wave => wave.Animal), Is.EqualTo(state.SecondCall.Select(wave => wave.Animal)));
            Assert.That(state.ThirdCallsLanes, Is.Not.EqualTo(state.SecondCallsLanes));
            foreach (var call in new[] { state.SecondCall, state.ThirdCall })
            {
                Assert.That(call.Take(3).Select(wave => wave.Animal), Is.EquivalentTo(new[] { AmtDaryaAnimal.Horse, AmtDaryaAnimal.Crab, AmtDaryaAnimal.Turtle }));
                Assert.That(call[3].Animal, Is.EqualTo(call[0].Animal));
                Assert.That(call[3].Stands, Is.EqualTo(call[0].Stands));
                Assert.That(call.Take(3).SelectMany(wave => wave.Stands).Count(), Is.EqualTo(10));
            }
        }
    }

    // The nine and any four a party has the room for leave a way over the floor beside them: no two of its tiles are the same.
    [Test]
    public void AquaSpearHasTheDiagonals()
    {
        Assert.That(AmtDaryaState.SpearsTiles.Select(tile => tile.Middle), Is.EquivalentTo(new Vector2[]
        {
            new(-16f, -16f), new(-8f, -8f), new(0f, 0f), new(8f, 8f), new(16f, 16f), new(16f, -16f), new(8f, -8f), new(-8f, 8f), new(-16f, 16f),
        }));
        Assert.That(AmtDaryaState.ThePartysTiles.Intersect(AmtDaryaState.SpearsTiles), Is.Empty);
    }

    [Test]
    public void EveryDealIsAsLikelyAnyones()
    {
        var rolled = Roll(6000);
        foreach (var order in new Func<AmtDaryaState, AmtDaryaOrder>[] { s => s.FirstOrder, s => s.SecondOrder })
        {
            foreach (var seat in Seats) Even(rolled.Select(s => $"{order(s).Arrows[seat]}"), 4);
            Even(rolled.Select(s => string.Join(" ", order(s).Marked)), 6);
        }
        Even(rolled.Select(s => string.Join(" ", s.Shackles)), 48);
        Even(rolled.Select(s => $"{s.SecondCallsLanes} {s.ThirdCallsLanes}"), 6);
        Even(rolled.Select(s => $"{s.SecondCall[0].Animal}"), 3);
        Even(rolled.Select(s => $"{s.FreeCorners}"), 6);
        Even(rolled.Select(s => $"{s.LooksTo} {s.WallsStartAt}"), 16);
        Even(rolled.Select(s => $"{s.CrackedBubble} {s.FirstBubbles}"), 16);
        Even(rolled.Select(s => $"{s.WallsCones} {s.TreasuresCones} {s.FirstCones} {s.LastCones}"), 16);

        void Even(IEnumerable<string> deals, int ways)
        {
            var counted = deals.CountBy(deal => deal).ToList();
            Assert.That(counted, Has.Count.EqualTo(ways));
            Assert.That(counted.Select(deal => deal.Value), Has.All.EqualTo(rolled.Count / ways).Within(35).Percent);
        }
    }

    // One pick leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        var overrides = new AmtDaryaStateOverrides
        {
            FreeCorners = AmtDaryaFreeCorners.East, WallsStartAt = AmtDaryaCorner.SouthEast, CrackedBubble = AmtDaryaWall.West, FirstBubbles = AmtDaryaWall.East,
        };
        overrides.FirstArrow[RegenHealer] = AmtDaryaArrow.Left;
        overrides.FirstMark[MainTank] = AmtDaryaMark.Yes;
        overrides.SecondMark[MeleeDpsA] = AmtDaryaMark.No;
        overrides.Shackle[PhysRangedDps] = AmtDaryaShackle.FarShore;
        overrides.LastMark[PhysRangedDps] = AmtDaryaMark.Yes;

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That((picked.FreeCorners, picked.WallsStartAt, picked.CrackedBubble, picked.FirstBubbles),
                Is.EqualTo((AmtDaryaFreeCorners.East, AmtDaryaCorner.SouthEast, AmtDaryaWall.West, AmtDaryaWall.East)));
            Assert.That(picked.FirstOrder.Arrows[RegenHealer], Is.EqualTo(AmtDaryaArrow.Left));
            Assert.That(picked.FirstOrder.Marked, Has.Member(MainTank));
            Assert.That(picked.SecondOrder.Marked, Has.No.Member(MeleeDpsA));
            var pair = picked.Shackles.Single(one => one.Has(PhysRangedDps));
            Assert.That((pair.Marked, pair.Shackle), Is.EqualTo((PhysRangedDps, AmtDaryaShackle.FarShore)));

            foreach (var seat in Seats.Where(seat => seat != RegenHealer)) Assert.That(picked.FirstOrder.Arrows[seat], Is.EqualTo(free.FirstOrder.Arrows[seat]));
            Assert.That(picked.SecondOrder.Arrows, Is.EqualTo(free.SecondOrder.Arrows));
            Assert.That((picked.LooksTo, picked.FirstCones, picked.WallsCones, picked.TreasuresCones, picked.LastCones, picked.SecondCallsLanes, picked.ThirdCallsLanes),
                Is.EqualTo((free.LooksTo, free.FirstCones, free.WallsCones, free.TreasuresCones, free.LastCones, free.SecondCallsLanes, free.ThirdCallsLanes)));
            Assert.That(picked.SecondCall.Select(wave => wave.Animal), Is.EqualTo(free.SecondCall.Select(wave => wave.Animal)));
            Assert.That(picked.FirstCall.Select(wave => string.Join(" ", wave.Stands)), Is.EqualTo(free.FirstCall.Select(wave => string.Join(" ", wave.Stands))));
        }
    }

    [Test]
    public void EitherPickOfLanesKeepsTheTwoCallsApart([Values(null, AmtDaryaLanes.Outer, AmtDaryaLanes.Inner)] AmtDaryaLanes? second, [Values(null, AmtDaryaLanes.Middle, AmtDaryaLanes.Outer)] AmtDaryaLanes? third)
    {
        if (second == third && second is not null) return;
        foreach (var state in Roll(60, new AmtDaryaStateOverrides { SecondCallsLanes = second, ThirdCallsLanes = third }))
        {
            Assert.That(state.SecondCallsLanes, Is.EqualTo(second ?? state.SecondCallsLanes));
            Assert.That(state.ThirdCallsLanes, Is.EqualTo(third ?? state.ThirdCallsLanes).And.Not.EqualTo(state.SecondCallsLanes));
        }
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat)
    {
        for (var pick = 0; pick < 4; pick++)
        {
            var (arrow, mark, shackle, lastMark) = ((AmtDaryaArrow)pick, (AmtDaryaMark)(pick % 2), (AmtDaryaShackle)(pick / 2), (AmtDaryaMark)(pick % 2));
            var overrides = new AmtDaryaStateOverrides();
            overrides.FirstArrow.Mine = overrides.SecondArrow.Mine = arrow;
            overrides.FirstMark.Mine = overrides.SecondMark.Mine = mark;
            (overrides.Shackle.Mine, overrides.LastMark.Mine) = (shackle, lastMark);
            foreach (var state in Roll(6, overrides, seat, solo: true))
            {
                foreach (var order in new[] { state.FirstOrder, state.SecondOrder })
                    Assert.That((order.Arrows[seat], order.Marked.Contains(seat)), Is.EqualTo((arrow, mark == AmtDaryaMark.Yes)));
                var pair = state.Shackles.Single(one => one.Has(seat));
                Assert.That((pair.Shackle, pair.Marked == seat), Is.EqualTo((shackle, lastMark == AmtDaryaMark.Yes)));
            }
        }
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("the same lanes at both calls", o => o.SecondCallsLanes = o.ThirdCallsLanes = AmtDaryaLanes.Inner),
        Case("three Tidalspouts after the first march", o => o.FirstMark[MainTank] = o.FirstMark[RegenHealer] = o.FirstMark[MeleeDpsA] = AmtDaryaMark.Yes),
        Case("one after the second", o => o.SecondMark[MainTank] = o.SecondMark[RegenHealer] = o.SecondMark[MeleeDpsA] = AmtDaryaMark.No),
        Case("three Hydrobullets at the end", o => o.LastMark[MainTank] = o.LastMark[RegenHealer] = o.LastMark[MeleeDpsA] = AmtDaryaMark.Yes),
        Case("a shackle for one", o =>
        {
            o.Shackle[MainTank] = AmtDaryaShackle.NearShore;
            o.Shackle[RegenHealer] = o.Shackle[MeleeDpsA] = o.Shackle[PhysRangedDps] = AmtDaryaShackle.FarShore;
        }),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReported(Action<AmtDaryaStateOverrides> pick)
    {
        var overrides = new AmtDaryaStateOverrides();
        pick(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AmtDaryaStateOverrides
        {
            StartFrom = AmtDaryaPart.AquaSpear, FirstWave = AmtDaryaWaveKind.Cones, FreeCorners = AmtDaryaFreeCorners.NorthEastSouthWest, WallsStartAt = AmtDaryaCorner.SouthWest,
            WallsCones = AmtDaryaAxis.EastWest, CrackedBubble = AmtDaryaWall.East, SecondCallsLanes = AmtDaryaLanes.Middle, ThirdCallsLanes = AmtDaryaLanes.Inner,
            FirstBubbles = AmtDaryaWall.South,
        };
        overrides.FirstArrow[RegenHealer] = AmtDaryaArrow.Right;
        overrides.SecondArrow.Mine = AmtDaryaArrow.Back;
        overrides.FirstMark[MainTank] = AmtDaryaMark.No;
        overrides.SecondMark.Mine = AmtDaryaMark.Yes;
        overrides.Shackle[PhysRangedDps] = AmtDaryaShackle.FarShore;
        overrides.LastMark.Mine = AmtDaryaMark.No;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AmtDaryaStateOverrides>(json)!), Is.EqualTo(json));
    }

    private static TestCaseData Case(string name, Action<AmtDaryaStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
