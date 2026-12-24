using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ass.ZelessGah;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AssZelessGahStateTests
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
        var run = ScenarioRun.Execute(typeof(AssZelessGahScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => result = read(p.World.Party),
        });
        Assert.That(run.Passed, run.ToString);
        return result;
    }

    private static List<AssZelessGahState> Roll(int count, AssZelessGahStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
        => InARun(player, party =>
        {
            PerRole.ForceSeats = !solo;
            var rolled = Enumerable.Range(0, count).Select(seed => new AssZelessGahState(new Rng(seed), party, overrides ?? new AssZelessGahStateOverrides())).ToList();
            PerRole.ForceSeats = true;
            return rolled;
        });

    // Where a portal with orange arrows, clockwise from above, takes what stands on it.
    private static readonly TestCaseData[] QuarterTurns =
    [
        new TestCaseData(AssPortal.North, true, new Vector2(10f, 0f)).SetArgDisplayNames("north, orange: east"),
        new TestCaseData(AssPortal.North, false, new Vector2(-10f, 0f)).SetArgDisplayNames("north, blue: west"),
        new TestCaseData(AssPortal.East, true, new Vector2(0f, 10f)).SetArgDisplayNames("east, orange: south"),
        new TestCaseData(AssPortal.South, true, new Vector2(-10f, 0f)).SetArgDisplayNames("south, orange: west"),
        new TestCaseData(AssPortal.West, false, new Vector2(0f, 10f)).SetArgDisplayNames("west, blue: south"),
    ];

    [TestCaseSource(nameof(QuarterTurns))]
    public void APortalTurnsAQuarterByItsArrows(float faces, bool clockwise, Vector2 to)
        => Assert.That(new AssPortal(Vector2.Zero, faces, clockwise).CarriesTo, Is.EqualTo(to));

    [Test]
    public void TheBallsOfTheFirstBrandGoWhereTheFightPutsThem()
    {
        var rolled = Roll(600);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                var ends = state.BallPortals.Select(portal => portal.CarriesTo).ToList();
                foreach (var (upright, sideways, half) in new[] { (ends[0], ends[1], 1f), (ends[2], ends[3], -1f) })
                {
                    Assert.That(new Vector2(MathF.Abs(upright.X), upright.Y), Is.EqualTo(new Vector2(10f, half * 15f)));
                    Assert.That(MathF.Abs(sideways.X), Is.EqualTo(5f));
                    Assert.That(sideways.Y, Is.EqualTo(0f).Or.EqualTo(half * 20f));
                    if (sideways.Y != 0f) Assert.That(MathF.Sign(sideways.X), Is.EqualTo(-MathF.Sign(upright.X)), "by the wall it is across from the other");
                }
                Assert.That(ends[1].Y == 0f || ends[3].Y == 0f, "one of the two in the middle at least");
            }
            Assert.That(rolled.Select(s => string.Join(" ", s.BallPortals.Select(portal => portal.CarriesTo))).Distinct().Count(), Is.EqualTo(16));
        });
    }

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(600);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.FirstStrikes.Distinct().Count(), Is.EqualTo(2));
                Assert.That(state.LastStrikes.Distinct().Count(), Is.EqualTo(2));
                foreach (var numbers in new[] { state.FirstNumbers, state.LastNumbers })
                {
                    Assert.That(numbers.Keys, Is.EquivalentTo(Seats));
                    Assert.That(numbers.Values.Distinct().Count(), Is.EqualTo(4));
                }
                foreach (var wires in new[] { state.FirstWires, state.LastWires })
                    foreach (var colour in Enum.GetValues<AssWireColour>())
                    {
                        var its = wires.Where(wire => wire.Colour == colour).ToList();
                        Assert.That(its.Select(wire => wire.At), Is.EquivalentTo(wires == state.FirstWires ? new[] { -3f, -1f, 1f, 3f } : [-5f, -3f, 3f, 5f]));
                        Assert.That(its.Select(wire => wire.Number).Distinct().Count(), Is.EqualTo(4));
                    }
                // In each corner of the second brand the outer wire goes first, on both colours.
                foreach (var orange in state.FirstWires.Where(wire => wire.Colour == AssWireColour.Orange))
                    Assert.That(state.FirstWires.Single(wire => wire.Colour == AssWireColour.Blue && wire.Number == orange.Number).At, Is.EqualTo(-orange.At), "one corner a number");
                Assert.That(state.OwnPortals.Values.Distinct().Count(), Is.EqualTo(4));
                Assert.That(state.FontPortals.Take(2).Select(font => MathF.Abs(font.CarriesTo.X)), Has.All.EqualTo(15f), "along their walls");
                Assert.That(state.FontPortals.Take(2).Select(font => font.CarriesTo.Y).Distinct().Count(), Is.EqualTo(2), "one row each");
                Assert.That(state.LastRods.Select(rod => rod.Length()), Has.All.EqualTo(8f));
                Assert.That(state.LastRods.Distinct().Count(), Is.EqualTo(4));
                Assert.That((state.LastRods[0] + state.LastRods[1], state.LastRods[2] + state.LastRods[3]), Is.EqualTo((Vector2.Zero, Vector2.Zero)), "one across from the other");
            }
            Assert.That(rolled.Select(s => string.Concat(s.FirstWires.Where(wire => wire.Colour == AssWireColour.Orange).Select(wire => (int)wire.Number + 1))).Distinct(),
                Is.EquivalentTo(new[] { "1432", "2341", "3421", "1243" }));
            Assert.That(rolled.Select(s => (s.FirstFonts, s.SafeColumn, s.SafeRow)).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => string.Join(" ", s.LastRods)).Distinct().Count(), Is.EqualTo(8));
        });
    }

    // The two rods and the two wires by each end of an axis: 1 and 2 on the first one's side, 3 and 4 on the second's.
    [Test]
    public void TheFirstRodOfAnAxisStandsBehindTheFirstTwoWires()
    {
        foreach (var state in Roll(100))
            foreach (var rod in new[] { state.LastRods[0], state.LastRods[2] })
            {
                var colour = rod.X != 0f ? AssWireColour.Orange : AssWireColour.Blue;
                var its = state.LastWires.Where(wire => wire.Colour == colour).OrderBy(wire => wire.Number).Select(wire => wire.At * MathF.Sign(rod.X + rod.Y));
                Assert.That(its, Is.EqualTo(new[] { 3f, 5f, -3f, -5f }));
            }
    }

    // Each half has one portal that ends in the other row of its own half, and one that ends past the wall.
    [Test]
    public void OnlyTheInwardFloorPortalOfAHalfEndsOnTheFloor()
    {
        foreach (var state in Roll(200))
            foreach (var half in new[] { -1f, 1f })
            {
                var its = state.FloorPortals.Where(one => MathF.Sign(one.Portal.Pivot.Y) == half).ToList();
                Assert.That(its.Single(one => one.IsInward).Portal.CarriesTo.Y, Is.EqualTo(half * 5f));
                Assert.That(its.Single(one => !one.IsInward).Portal.CarriesTo.Y, Is.EqualTo(half * 25f));
            }
    }

    // Each player is as likely on any number, portal and strike.
    [Test]
    public void EveryDealIsAsLikelyAnyones()
    {
        var rolled = Roll(6000);
        Even(rolled.Select(s => string.Join(" ", s.FirstNumbers.OrderBy(one => one.Key).Select(one => one.Value))), 24);
        Even(rolled.Select(s => string.Join(" ", s.LastNumbers.OrderBy(one => one.Key).Select(one => one.Value))), 24);
        Even(rolled.Select(s => string.Join(" ", s.OwnPortals.OrderBy(one => one.Key).Select(one => one.Value))), 24);
        Even(rolled.Select(s => string.Join(" ", s.FirstStrikes)), 12);
        Even(rolled.Select(s => string.Join(" ", s.LastStrikes)), 12);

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
        var overrides = new AssZelessGahStateOverrides
        {
            SouthArrows = AssArrows.Blue, NorthArrows = AssArrows.Orange, SideBalls = AssSideBalls.SouthernToTheWall, FirstFonts = AssFontSide.West,
            FirstRods = AssRodPair.Outer, MiddleFont = AssMiddleFont.AlongTheColumn, LastWires = AssLastWires.Played,
        };
        overrides.FirstStrikes[RegenHealer] = AssStrike.Second;
        overrides.FirstNumbers[MeleeDpsA] = AssNumber.Third;
        overrides.OwnPortals[PhysRangedDps] = AssOwnPortal.InnerNorth;

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That(picked.BallPortals[0].CarriesTo.X, Is.EqualTo(-10f));
            Assert.That(picked.BallPortals[2].CarriesTo.X, Is.EqualTo(-10f));
            Assert.That(picked.BallPortals[1].CarriesTo, Is.EqualTo(new Vector2(5f, 20f)));
            Assert.That((picked.FirstFonts, picked.FirstRods, picked.PlaysTheLastWires), Is.EqualTo((AssFontSide.West, AssRodPair.Outer, true)));
            Assert.That((MathF.Abs(picked.FontPortals[2].CarriesTo.X), picked.FontPortals[2].CarriesTo.Y), Is.EqualTo((10f, 0f)), "it turns off its column");
            Assert.That((picked.FirstStrikes[1], picked.FirstNumbers[MeleeDpsA], picked.OwnPortals[PhysRangedDps]), Is.EqualTo((RegenHealer, AssNumber.Third, AssOwnPortal.InnerNorth)));
            Assert.That((picked.SafeColumn, picked.SafeRow), Is.EqualTo((free.SafeColumn, free.SafeRow)));
            Assert.That(picked.ShadowsTurnBy, Is.EqualTo(free.ShadowsTurnBy));
            Assert.That(picked.FloorPortals, Is.EqualTo(free.FloorPortals));
            Assert.That(picked.FontPortals.Take(2), Is.EqualTo(free.FontPortals.Take(2)));
            Assert.That(picked.LastStrikes, Is.EqualTo(free.LastStrikes));
            Assert.That(picked.LastNumbers, Is.EqualTo(free.LastNumbers));
            Assert.That(picked.LastRods, Is.EqualTo(free.LastRods));
        }
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat)
    {
        foreach (var number in Enum.GetValues<AssNumber>())
        foreach (var strike in Enum.GetValues<AssStrike>())
        {
            var overrides = new AssZelessGahStateOverrides();
            overrides.FirstNumbers.Mine = overrides.LastNumbers.Mine = number;
            overrides.OwnPortals.Mine = (AssOwnPortal)number;
            overrides.FirstStrikes.Mine = overrides.LastStrikes.Mine = strike;
            foreach (var state in Roll(3, overrides, seat, solo: true))
            {
                Assert.That((state.FirstNumbers[seat], state.LastNumbers[seat], state.OwnPortals[seat]), Is.EqualTo((number, number, (AssOwnPortal)number)));
                foreach (var strikes in new[] { state.FirstStrikes, state.LastStrikes })
                    Assert.That(strikes.ToList().IndexOf(seat), Is.EqualTo(strike == AssStrike.Neither ? -1 : (int)strike));
            }
        }
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("two on the first strike", o => o.FirstStrikes[MainTank] = o.FirstStrikes[RegenHealer] = AssStrike.First),
        Case("three on neither strike", o => o.LastStrikes[MainTank] = o.LastStrikes[RegenHealer] = o.LastStrikes[MeleeDpsA] = AssStrike.Neither),
        Case("two with one number", o => o.FirstNumbers[MainTank] = o.FirstNumbers[RegenHealer] = AssNumber.Second),
        Case("two with one last number", o => o.LastNumbers[MainTank] = o.LastNumbers[RegenHealer] = AssNumber.Fourth),
        Case("two on one portal", o => o.OwnPortals[MainTank] = o.OwnPortals[RegenHealer] = AssOwnPortal.OuterNorth),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReported(Action<AssZelessGahStateOverrides> pick)
    {
        var overrides = new AssZelessGahStateOverrides();
        pick(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AssZelessGahStateOverrides
        {
            StartFrom = AssZelessGahPart.ThirdBrand, LastWires = AssLastWires.Played, SouthArrows = AssArrows.Orange, SideBalls = AssSideBalls.NorthernToTheWall,
            FirstFonts = AssFontSide.West, FirstRods = AssRodPair.Inner, MiddleFont = AssMiddleFont.AlongTheRow,
        };
        overrides.FirstStrikes[RegenHealer] = AssStrike.Second;
        overrides.LastNumbers[MainTank] = AssNumber.Second;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AssZelessGahStateOverrides>(json)!), Is.EqualTo(json));
    }

    private static TestCaseData Case(string name, Action<AssZelessGahStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
