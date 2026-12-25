using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amt.Swordmaster;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AmtSwordmasterStateTests
{
    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    // Seats as a host's or a headless run's picks go.
    [SetUp]
    public void SeatTheParty()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = true;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    private static List<AmtSwordmasterState> Roll(int count, AmtSwordmasterStateOverrides? overrides = null)
    {
        List<AmtSwordmasterState> rolled = [];
        var run = ScenarioRun.Execute(typeof(AmtSwordmasterScenario), 0, 1, new ScenarioRunOptions
        {
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => rolled = Enumerable.Range(0, count).Select(seed => new AmtSwordmasterState(new Rng(seed), p.World.Party, overrides ?? new AmtSwordmasterStateOverrides())).ToList(),
        });
        Assert.That(run.Passed, run.ToString);
        return rolled;
    }

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(800);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.Heavens, Has.Count.EqualTo(3));
                Assert.That(state.Heavens, Has.All.Matches<AmtHeaven>(heaven => heaven.Marks.Values.Order().SequenceEqual(Enum.GetValues<AmtMark>()) && heaven.Marks.Count == 4));
                Assert.That(state.FirstHole.Values.CountBy(side => side).Select(one => one.Value), Is.EqualTo(new[] { 2, 2 }), "two sides, two players to each");
                Assert.That(state.FirstHole.Values.Distinct().Sum(side => side.IsEastOrWest() ? 1 : 0), Is.EqualTo(0).Or.EqualTo(2), "across from each other");
                Assert.That(state.SecondHoles.Values, Is.EquivalentTo(new[] { AmtAxis.EastAndWest, AmtAxis.EastAndWest, AmtAxis.NorthAndSouth, AmtAxis.NorthAndSouth }));
                Assert.That(state.SecondLines.Select(line => line.On), Is.EquivalentTo(Seats));
                Assert.That(state.SecondLines.Select(line => (line.From, line.Lane)), Is.EquivalentTo(new[] { (AmtSide.West, -5f), (AmtSide.East, 5f), (AmtSide.South, -5f), (AmtSide.North, 5f) }));
                Assert.That(state.ThirdHoles.Values, Is.EquivalentTo(Enum.GetValues<AmtCorner>()));
                Assert.That(Seats, Has.All.Matches<PartyRole>(role => state.ThirdHoles[role].Sides().Contains(state.KeptHole[role])));
                Assert.That(state.LastHole.Values, Is.EquivalentTo(AmtSideExtensions.All));
                Assert.That(state.SmallWaves, Is.EquivalentTo(AmtWave.All));
                Assert.That(state.LargeWaves, Is.EquivalentTo(AmtWave.All));
                Assert.That(state.Rocks[0], Is.EqualTo(-state.Rocks[1]));
                Assert.That(state.Bonds.SelectMany(bond => new[] { bond.One, bond.Other }), Is.EquivalentTo(Seats));
                Assert.That((state.MawsAt.Count, state.MawsAt.Except(Seats).Count()), Is.EqualTo((2, 0)));
            }
        });
    }

    // One on a player with either side open, each in from a wall the open sides don't face, along rows or columns across from
    // each other.
    [Test]
    public void TheFirstLinesComeAcrossTheOpenSides()
    {
        var rolled = Roll(400);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.FirstLines.Select(line => state.FirstHole[line.On]).Distinct().Count(), Is.EqualTo(2));
                Assert.That(state.FirstLines.Select(line => line.From.IsEastOrWest()), Has.All.EqualTo(!state.FirstHole[MainTank].IsEastOrWest()));
                Assert.That(state.FirstLines[1].From, Is.EqualTo(state.FirstLines[0].From.Across()));
                Assert.That((MathF.Abs(state.FirstLines[0].Lane), state.FirstLines[1].Lane), Is.EqualTo((10f, -state.FirstLines[0].Lane)));
            }
        });
    }

    [Test]
    public void EveryDealIsAsLikelyAsTheNext()
    {
        var rolled = Roll(4800);
        Even(rolled.Select(s => $"{s.Heavens[1].IsNear} {s.Heavens[1].IsShared}"), 4);
        Even(rolled.Select(s => Dealt(s.Heavens[2].Marks)), 24);
        Even(rolled.Select(s => Dealt(s.FirstHole)), 12);
        Even(rolled.Select(s => string.Join(" ", s.FirstLines.Select(line => line.On).Order())), 6);
        Even(rolled.Select(s => $"{s.FirstLines[0].From} {s.FirstLines[0].Lane}"), 8);
        Even(rolled.Select(s => $"{s.FirstEcho} {s.LastWounds}"), 8);
        Even(rolled.Select(s => Dealt(s.SecondHoles)), 6);
        Even(rolled.Select(s => string.Join(" ", s.SecondLines.OrderBy(line => line.On).Select(line => line.From))), 24);
        Even(rolled.Select(s => $"{s.SecondCones} {s.ThirdCones} {s.LastCones}"), 8);
        Even(rolled.Select(s => Dealt(s.ThirdHoles)), 24);
        Even(rolled.Select(s => $"{s.KeptHole[MeleeDpsA]}"), 4);
        Even(rolled.Select(s => $"{s.PlummetAt} {s.Rocks[0]}"), 8);
        Even(rolled.Select(s => $"{s.Bonds[0].Other}"), 3);
        Even(rolled.Select(s => Dealt(s.LastHole)), 24);
        Even(rolled.Select(s => string.Join(" ", s.SmallWaves)), 24);
        Even(rolled.Select(s => string.Join(" ", s.LargeWaves)), 24);
        Even(rolled.Select(s => string.Join(" ", s.MawsAt)), 16);

        static string Dealt<T>(IReadOnlyDictionary<PartyRole, T> held) => string.Join(" ", held.OrderBy(one => one.Key).Select(one => one.Value));

        void Even(IEnumerable<string> deals, int ways)
        {
            var counted = deals.CountBy(deal => deal).ToList();
            Assert.That(counted, Has.Count.EqualTo(ways));
            Assert.That(counted.Select(deal => deal.Value), Has.All.EqualTo(rolled.Count / ways).Within(30).Percent);
        }
    }

    [Test]
    public void EveryPickIsKept([ValueSource(nameof(Seats))] PartyRole seat)
    {
        foreach (var side in AmtSideExtensions.All)
        foreach (var task in Enum.GetValues<AmtFirstTask>())
        {
            var overrides = new AmtSwordmasterStateOverrides();
            overrides.FirstHole[seat] = overrides.SecondLine[seat] = overrides.KeptHole[seat] = overrides.LastHole[seat] = side;
            overrides.FirstTask[seat] = task;
            overrides.ThirdMarks[seat] = (AmtMark)side;
            overrides.SecondMawAt = seat;
            foreach (var state in Roll(12, overrides))
                Assert.Multiple(() =>
                {
                    Assert.That((state.FirstHole[seat], state.KeptHole[seat], state.LastHole[seat]), Is.EqualTo((side, side, side)));
                    Assert.That(state.FirstLineOn(seat) is not null, Is.EqualTo(task == AmtFirstTask.Line));
                    Assert.That(state.SecondLines.Single(line => line.On == seat).From, Is.EqualTo(side));
                    Assert.That(state.Heavens[2].Marks[seat], Is.EqualTo((AmtMark)side));
                    Assert.That(state.MawsAt[1], Is.EqualTo(seat));
                });
        }
    }

    // One pick leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        var overrides = new AmtSwordmasterStateOverrides
        {
            FirstHeavenIsNear = true, SecondHeavenIsShared = false, FirstEcho = AmtEcho.Eight, LastWounds = AmtSide.North, SecondCones = AmtAxis.EastAndWest,
            ThirdCones = AmtAxis.NorthAndSouth, PlummetAt = AmtCorner.SouthWest, RocksRunNorthWestToSouthEast = true, Bonds = AmtBonds.TankWithRanged,
            FirstMawAt = MeleeDpsA,
        };
        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
            Assert.Multiple(() =>
            {
                Assert.That((picked.Heavens[0].IsNear, picked.Heavens[1].IsShared, picked.FirstEcho, picked.LastWounds), Is.EqualTo((true, false, AmtEcho.Eight, AmtSide.North)));
                Assert.That((picked.SecondCones, picked.ThirdCones, picked.PlummetAt), Is.EqualTo((AmtAxis.EastAndWest, AmtAxis.NorthAndSouth, AmtCorner.SouthWest)));
                Assert.That(picked.Rocks[0], Is.EqualTo(new Vector2(-1f, -1f)));
                Assert.That(picked.Bonds[0], Is.EqualTo((MainTank, PhysRangedDps)));
                Assert.That(picked.Heavens.Select(heaven => heaven.Marks), Is.EqualTo(free.Heavens.Select(heaven => heaven.Marks)));
                Assert.That(picked.Heavens.Select(heaven => heaven.IsNear).Skip(1), Is.EqualTo(free.Heavens.Select(heaven => heaven.IsNear).Skip(1)));
                Assert.That(picked.FirstHole, Is.EqualTo(free.FirstHole));
                Assert.That(picked.FirstLines, Is.EqualTo(free.FirstLines));
                Assert.That(picked.SecondHoles, Is.EqualTo(free.SecondHoles));
                Assert.That(picked.SecondLines, Is.EqualTo(free.SecondLines));
                Assert.That(picked.ThirdHoles, Is.EqualTo(free.ThirdHoles));
                Assert.That(picked.KeptHole, Is.EqualTo(free.KeptHole));
                Assert.That(picked.LastHole, Is.EqualTo(free.LastHole));
                Assert.That(picked.SmallWaves, Is.EqualTo(free.SmallWaves));
                Assert.That(picked.LargeWaves, Is.EqualTo(free.LargeWaves));
                Assert.That(picked.MawsAt, Is.EqualTo(new[] { MeleeDpsA, free.MawsAt[1] }));
            });
    }

    // One bit for each side over the row with none, in the order he shuts them.
    [Test]
    public void EachSetOfShutSidesHasItsStatus()
    {
        Assert.That(AmtSideExtensions.All.Select(side => (int)AmtSides.Only(side).StatusId), Is.EqualTo(new[] { 4773, 4774, 4776, 4780 }));
        Assert.That((int)AmtSides.All.StatusId, Is.EqualTo(4787));
        Assert.That((int)AmtSides.AllBut(AmtSide.West, AmtSide.North).StatusId, Is.EqualTo(4777));
        Assert.That(AmtSides.All.Without(AmtSides.AllBut(AmtSide.South)), Is.EqualTo(AmtSides.Only(AmtSide.South)));
    }

    // The lava leaves a cubby at each wall, each to the left of whoever looks at it from the middle.
    [TestCase(AmtSide.North, -5f, -19f)]
    [TestCase(AmtSide.East, 19f, -5f)]
    [TestCase(AmtSide.South, 5f, 19f)]
    [TestCase(AmtSide.West, -19f, 5f)]
    public void TheLavaLeavesACubbyAtEachWall(AmtSide side, float x, float z)
    {
        Assert.That(side.InTheCubby(19f), Is.EqualTo(new Vector2(x, z)));
        Assert.That(AmtFloors.InTheLava.IsOutside(new(x, 0f, z)), Is.False);
        Assert.That(AmtFloors.InTheLava.IsOutside(new(side.IsEastOrWest() ? x : -x, 0f, side.IsEastOrWest() ? -z : z)), Is.True, "but not beside it");
        Assert.That(AmtFloors.InTheLava.Bends(0.5f), Has.Count.EqualTo(4));
    }

    // Its lane and then straight to the player, whom it comes at from the lane.
    [Test]
    public void ALineBendsLevelWithItsPlayer()
    {
        var line = new AmtBentLine(AmtSide.West, -5f, MainTank);
        Assert.That(line.AtTheWall, Is.EqualTo(new Vector2(-20f, -5f)));
        Assert.That(line.JointBeside(new(7f, 9f)), Is.EqualTo(new Vector2(7f, -5f)));
        Assert.That(AmtSideExtensions.ComesFrom(new Vector2(0f, 14f)), Is.EqualTo(AmtSide.North));
    }

    // Two from across each other over either half of the room, each half's from one side.
    [Test]
    public void AWaveCoversEveryQuarterTwice()
    {
        foreach (var wave in AmtWave.All)
        {
            Assert.That(wave.Swords(5f).Select(sword => sword.From), Is.EquivalentTo(AmtSideExtensions.All));
            foreach (var (from, at) in wave.Swords(5f))
                Assert.That(from.IsEastOrWest() ? wave.AlongTheRow(at.Y) : wave.AlongTheColumn(at.X), Is.EqualTo(from));
        }
        Assert.That(AmtWave.DownTheCubbies.Swords(5f).Select(sword => sword.AtTheWall), Is.EquivalentTo(AmtSideExtensions.All.Select(side => side.InTheCubby(20f))));
    }

    [Test]
    public void SettingsNoRollDealsAreNamed()
    {
        var overrides = new AmtSwordmasterStateOverrides();
        Assert.That(overrides.Validate().Problems, Is.Empty);

        overrides.FirstHole[MainTank] = AmtSide.North;
        overrides.FirstHole[RegenHealer] = AmtSide.East;
        overrides.ThirdHoles[MainTank] = overrides.ThirdHoles[MeleeDpsA] = AmtCorner.NorthEast;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(2));
    }

    // The side the third Quartering leaves open is one of the two it had open: a seat's picks and, with no seats, a lone player's own.
    [TestCase(AmtSide.North, true)]
    [TestCase(AmtSide.West, true)]
    [TestCase(AmtSide.East, false)]
    [TestCase(AmtSide.South, false)]
    public void TheSideLeftOpenIsOneOfTheTwo(AmtSide kept, bool isOne)
    {
        var seats = new AmtSwordmasterStateOverrides();
        (seats.ThirdHoles[MeleeDpsA], seats.KeptHole[MeleeDpsA], seats.KeptHole[MainTank]) = (AmtCorner.NorthWest, kept, AmtSide.South);
        Assert.That(seats.Validate().Problems, Has.Count.EqualTo(isOne ? 0 : 1));

        PerRole.ForceSeats = false;
        var mine = new AmtSwordmasterStateOverrides();
        (mine.ThirdHoles.Mine, mine.KeptHole.Mine) = (AmtCorner.NorthWest, kept);
        Assert.That(mine.Validate().Problems, Has.Count.EqualTo(isOne ? 0 : 1));
    }
}
