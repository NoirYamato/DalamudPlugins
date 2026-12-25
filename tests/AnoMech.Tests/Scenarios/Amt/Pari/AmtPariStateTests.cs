using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amt.Pari;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AmtPariStateTests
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
        var run = ScenarioRun.Execute(typeof(AmtPariScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => result = read(p.World.Party),
        });
        Assert.That(run.Passed, run.ToString);
        return result;
    }

    private static List<AmtPariState> Roll(int count, AmtPariStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
        => InARun(player, party =>
        {
            PerRole.ForceSeats = !solo;
            var rolled = Enumerable.Range(0, count).Select(seed => new AmtPariState(new Rng(seed), party, overrides ?? new AmtPariStateOverrides())).ToList();
            PerRole.ForceSeats = true;
            return rolled;
        });

    private static readonly float[] Rows = [-15f, -5f, 5f, 15f];
    private static readonly List<Vector2> Floor = [.. Rows.SelectMany(z => Rows.Select(x => new Vector2(x, z)))];

    private static bool InTheCrossOf(Vector2 bauble, Vector2 tile) => MathF.Abs(tile.X - bauble.X) < 5f || MathF.Abs(tile.Y - bauble.Y) < 5f;

    // The two fires and the clone leave two tiles the ice reaches, for those who burn, and one it doesn't; the way the clone rides
    // runs through some of them, and more than half of the tile stays clear there.
    [Test]
    public void EveryShuffleLeavesTwoTilesWithIceAndOneWithout([Range(0, 11)] int shuffled)
    {
        var shuffle = Roll(1, new AmtPariStateOverrides { Shuffle = shuffled }).Single().Shuffle;
        var burnt = shuffle.CloneArm == AmtArm.Right ? -1f : 1f;
        var clear = Floor.Where(tile => !shuffle.Fires.Any(fire => InTheCrossOf(fire, tile)) && (tile.X + tile.Y) * burnt <= 0f).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(clear.Count(tile => InTheCrossOf(shuffle.Middle[^1], tile)), Is.EqualTo(2));
            Assert.That(clear.Count(tile => !InTheCrossOf(shuffle.Middle[^1], tile)), Is.EqualTo(1));
            for (var flight = 0; flight < 3; flight++)
                Assert.That(new[] { shuffle.West[flight], shuffle.Middle[flight], shuffle.East[flight] }, Is.Unique.And.SubsetOf(Floor), $"flight {flight + 1}");
        });
    }

    // Four strips and four halves, and the corner it was asked for is the one none of them goes over.
    [Test]
    public void TheWheelLeavesOneCorner([Values] AmtArm arm, [Values] AmtCorner corner)
    {
        var clones = Roll(1, new AmtPariStateOverrides { WheelArm = arm, WheelCorner = corner }).Single().Wheel;
        var corners = Floor.Where(tile => MathF.Abs(tile.X) > 10f && MathF.Abs(tile.Y) > 10f).ToList();
        Assert.That(clones.Select(clone => clone.Stands), Is.EquivalentTo(new Vector2[] { new(-10f, -10f), new(10f, -10f), new(-10f, 10f), new(10f, 10f) }));

        var clear = corners.Where(tile => !clones.Any(clone => Cut(clone, tile))).ToList();
        Assert.That(clear, Has.Count.EqualTo(1));
        Assert.That((clear[0].X < 0f, clear[0].Y < 0f), Is.EqualTo((corner is AmtCorner.NorthWest or AmtCorner.SouthWest, corner is AmtCorner.NorthWest or AmtCorner.NorthEast)));

        static bool Cut(AmtClone clone, Vector2 at)
        {
            var ahead = (at.X - clone.Stands.X) * MathF.Sin(clone.Faces) + (at.Y - clone.Stands.Y) * MathF.Cos(clone.Faces);
            return clone.Cuts == AmtHalf.Front ? ahead > 0f : ahead < 0f;
        }
    }

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(800);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.Curses.Keys, Is.EquivalentTo(Seats));
                Assert.That(state.Curses.Values, Is.EquivalentTo(Enum.GetValues<AmtCurse>()));
                Assert.That(Seats.Count(state.Burns), Is.EqualTo(state.Burning == AmtBurning.BothSolitudes ? 2 : 3));
                Assert.That(state.StainsAt.SelectMany(wave => wave), Is.EquivalentTo(Floor), "a stain on every tile once");
                Assert.That(state.Pillars.Chunk(2), Has.All.Matches<PartyRole[]>(pair => pair[0] != pair[1]));
                Assert.That(state.Chains.SelectMany(pair => new[] { pair.One, pair.Other }), Is.EquivalentTo(Seats));
                Assert.That(state.Chains.Select(pair => pair.Letter), Is.Unique);
                Assert.That(state.Clones.Select(clone => clone.Wall), Is.EquivalentTo(Enum.GetValues<AmtWall>()));
                foreach (var towers in state.Towers) Assert.That(towers.Select(tower => (tower.X > 0f, tower.Y > 0f)).Distinct().Count(), Is.EqualTo(4), "one in each quarter");
                Assert.That(state.Towers[0].Zip(state.Towers[1]), Has.All.Matches<(Vector2 One, Vector2 Other)>(pair => MathF.Abs(pair.One.X) > 10f != MathF.Abs(pair.Other.X) > 10f));
                var inTheMiddle = Floor.Where(tile => tile.Length() < 10f && !state.Kindled.Fires.Any(fire => InTheCrossOf(fire, tile)));
                Assert.That(inTheMiddle, Is.EqualTo(new[] { state.Kindled.Clear }), "one middle tile clear of three crosses");
                Assert.That(state.Flames, Has.Count.EqualTo(2).And.Unique);
                Assert.That(state.Baubles.SelectMany(set => set), Is.EquivalentTo(new[] { -10f, -20f }.SelectMany(z => Rows.Select(x => new Vector2(x, z)))));
                Assert.That(state.Baubles, Has.All.Matches<IReadOnlyList<Vector2>>(set => set.Count(bauble => MathF.Abs(bauble.X) < 10f) == 1), "one cross on one side of the middle");
            }
            Assert.That(rolled.Select(s => (s.FireflightArm, s.FireflightSide, s.FireflightShare)).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => (s.WheelArm, s.WheelCorner, s.WheelShare)).Distinct().Count(), Is.EqualTo(16));
            Assert.That(rolled.Select(s => string.Join(" ", s.Baits)).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => s.Shuffle).Distinct().Count(), Is.EqualTo(12));
            Assert.That(rolled.Select(s => (s.Stains, s.Chained)).Distinct().Count(), Is.EqualTo(12));
            Assert.That(rolled.Select(s => s.Doubles).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => s.Kindled).Distinct().Count(), Is.EqualTo(4));
        });
    }

    // Either half first, and then the other for the rest: six orders at Four Long Nights and at Charmed Flight.
    [Test]
    public void TheHalfChangesOnceInASet()
    {
        var rolled = Roll(400);
        foreach (var sets in new[] { rolled.Select(s => s.Nights), rolled.Select(s => s.CharmedNights) })
        {
            var orders = sets.Select(set => string.Concat(set.Select(half => $"{half}"[0]))).Distinct().ToList();
            Assert.That(orders, Is.EquivalentTo(new[] { "FRRR", "FFRR", "FFFR", "RFFF", "RRFF", "RRRF" }));
        }
    }

    // The clones a quarter of the way round from each other have opposite arms.
    [Test]
    public void DoublingsHandsGoRoundTheWalls([Values] AmtDoubles doubles)
    {
        var clones = Roll(1, new AmtPariStateOverrides { Doubles = doubles }).Single().Clones;
        foreach (var clone in clones)
        {
            var next = clones.Single(other => (int)other.Wall == ((int)clone.Wall + 1) % 4);
            Assert.That(next.Arm, Is.Not.EqualTo(clone.Arm));
        }
        var across = Math.Abs(clones[0].Wall - clones[1].Wall) == 2;
        Assert.That(across, Is.EqualTo(doubles < AmtDoubles.NorthAndEast), "the first two across from each other, or beside each other");
        Assert.That(clones[0].Arm == clones[1].Arm, Is.EqualTo(across));
    }

    // Each player is as likely on any of them.
    [Test]
    public void EveryDealIsAsLikelyAnyones()
    {
        var rolled = Roll(4800);
        Even(rolled.Select(s => string.Join(" ", Seats.Select(role => s.Curses[role]))), 24);
        Even(rolled.Select(s => string.Join(" ", s.Flames)), 6);
        Even(rolled.Select(s => $"{s.Shuffle.West[^1]} {s.Shuffle.Middle[^1]} {s.Shuffle.CloneArm} {s.Shuffle.Middle[1]}"), 12);
        Even(rolled.Select(s => $"{s.Doubles}"), 8);
        Even(rolled.Select(s => $"{s.Chained}"), 3);
        Even(rolled.Select(s => $"{s.Pillars[0]}"), 4);

        void Even(IEnumerable<string> deals, int ways)
        {
            var counted = deals.CountBy(deal => deal).ToList();
            Assert.That(counted, Has.Count.EqualTo(ways));
            Assert.That(counted.Select(deal => deal.Value), Has.All.EqualTo(rolled.Count / ways).Within(30).Percent);
        }
    }

    // One pick leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        var overrides = new AmtPariStateOverrides
        {
            FireflightArm = AmtArm.Left, WheelCorner = AmtCorner.SouthEast, NightsFirst = AmtHalf.Rear, NightsBaits = AmtBaits.FarFarNearNear,
            Burning = AmtBurning.TheStackAndASolitude, CurseClone = AmtArm.Right, Stains = AmtStains.SouthThenWest, Doubles = AmtDoubles.EastAndWestLeft,
            CharmedChange = AmtChange.AfterTheThird,
        };

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That((picked.FireflightArm, picked.WheelCorner, picked.Burning, picked.Stains, picked.Doubles),
                Is.EqualTo((AmtArm.Left, AmtCorner.SouthEast, AmtBurning.TheStackAndASolitude, AmtStains.SouthThenWest, AmtDoubles.EastAndWestLeft)));
            Assert.That(picked.Shuffle.CloneArm, Is.EqualTo(AmtArm.Right));
            Assert.That((picked.Nights[0], picked.CharmedNights[2], picked.CharmedNights[3]), Is.EqualTo((AmtHalf.Rear, picked.CharmedNights[0], picked.CharmedNights[0] == AmtHalf.Front ? AmtHalf.Rear : AmtHalf.Front)));
            Assert.That((picked.FireflightSide, picked.FireflightShare, picked.FireflightStackOn), Is.EqualTo((free.FireflightSide, free.FireflightShare, free.FireflightStackOn)));
            Assert.That((picked.WheelArm, picked.WheelShare, picked.NightsArm), Is.EqualTo((free.WheelArm, free.WheelShare, free.NightsArm)));
            Assert.That(picked.WheelStacks, Is.EqualTo(free.WheelStacks));
            Assert.That(picked.FireWells, Is.EqualTo(free.FireWells));
            Assert.That(picked.Curses, Is.EqualTo(free.Curses));
            Assert.That(picked.Pillars, Is.EqualTo(free.Pillars));
            Assert.That(picked.Chains, Is.EqualTo(free.Chains));
            Assert.That(picked.Towers, Is.EqualTo(free.Towers));
            Assert.That((picked.Kindled, picked.CharmedArm, picked.CharmedNights[0]), Is.EqualTo((free.Kindled, free.CharmedArm, free.CharmedNights[0])));
            Assert.That(picked.Flames, Is.EqualTo(free.Flames));
            Assert.That(picked.Baubles, Is.EqualTo(free.Baubles));
        }
    }

    [Test]
    public void ASeatsPicksAreItsOwn()
    {
        var overrides = new AmtPariStateOverrides();
        (overrides.Curses[RegenHealer], overrides.Curses[PhysRangedDps]) = (AmtCurse.Stack, AmtCurse.FirstSolitude);
        (overrides.Flames[MeleeDpsA], overrides.Flames[MainTank]) = (AmtFlame.Marked, AmtFlame.Unmarked);
        foreach (var state in Roll(40, overrides))
        {
            Assert.That((state.Curses[RegenHealer], state.Curses[PhysRangedDps]), Is.EqualTo((AmtCurse.Stack, AmtCurse.FirstSolitude)));
            Assert.That(state.Flames, Does.Contain(MeleeDpsA).And.Not.Contain(MainTank));
        }
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat)
    {
        foreach (var curse in Enum.GetValues<AmtCurse>())
        foreach (var flame in Enum.GetValues<AmtFlame>())
        {
            var overrides = new AmtPariStateOverrides();
            (overrides.Curses.Mine, overrides.Flames.Mine) = (curse, flame);
            foreach (var state in Roll(3, overrides, seat, solo: true))
            {
                Assert.That(state.Curses[seat], Is.EqualTo(curse));
                Assert.That(state.Flames.Contains(seat), Is.EqualTo(flame == AmtFlame.Marked));
            }
        }
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("two stacks at Pari's Curse", o => o.Curses[MainTank] = o.Curses[RegenHealer] = AmtCurse.Stack),
        Case("two beside it", o => o.Curses[MainTank] = o.Curses[MeleeDpsA] = AmtCurse.Beside),
        Case("two first solitudes", o => o.Curses[PhysRangedDps] = o.Curses[MeleeDpsA] = AmtCurse.FirstSolitude),
        Case("three marked at Kindled Flame", o => o.Flames[MainTank] = o.Flames[RegenHealer] = o.Flames[MeleeDpsA] = AmtFlame.Marked),
        Case("three without a mark", o => o.Flames[MainTank] = o.Flames[RegenHealer] = o.Flames[PhysRangedDps] = AmtFlame.Unmarked),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReported(Action<AmtPariStateOverrides> pick)
    {
        var overrides = new AmtPariStateOverrides();
        pick(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AmtPariStateOverrides
        {
            StartFrom = AmtPariPart.Doubling, FireflightArm = AmtArm.Left, FireflightSide = AmtSide.East, FireflightShare = AmtShare.Stack,
            WheelArm = AmtArm.Right, WheelCorner = AmtCorner.SouthWest, WheelShare = AmtShare.Spread,
            NightsArm = AmtArm.Left, NightsFirst = AmtHalf.Rear, NightsChange = AmtChange.AfterTheThird, NightsBaits = AmtBaits.FarNearNearFar,
            Burning = AmtBurning.TheStackAndASolitude, CurseClone = AmtArm.Right, Stains = AmtStains.SouthThenEast, Chained = AmtChained.TankWithRanged,
            Doubles = AmtDoubles.WestAndNorth, CharmedArm = AmtArm.Left, CharmedFirst = AmtHalf.Rear, CharmedChange = AmtChange.AfterTheFirst,
        };
        overrides.Curses[MainTank] = AmtCurse.SecondSolitude;
        overrides.Flames[PhysRangedDps] = AmtFlame.Marked;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AmtPariStateOverrides>(json)!), Is.EqualTo(json));
    }

    private static TestCaseData Case(string name, Action<AmtPariStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
