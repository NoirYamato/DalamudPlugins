using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai.Lala;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AaiLalaStateTests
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
        var run = ScenarioRun.Execute(typeof(AaiLalaScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => result = read(p.World.Party),
        });
        Assert.That(run.Passed, run.ToString);
        return result;
    }

    private static List<AaiLalaState> Roll(int count, AaiLalaStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
        => InARun(player, party =>
        {
            PerRole.ForceSeats = !solo;
            var rolled = Enumerable.Range(0, count).Select(seed => new AaiLalaState(new Rng(seed), party, overrides ?? new AaiLalaStateOverrides())).ToList();
            PerRole.ForceSeats = true;
            return rolled;
        });

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(600);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.Blights, Has.Count.EqualTo(4));
                foreach (var analysis in new[] { state.FirstAnalysis, state.SecondAnalysis })
                {
                    Assert.That(analysis.Unseens.Values.Select(unseen => unseen.Side).Distinct().Count(), Is.EqualTo(4));
                    Assert.That(analysis.Array.Quarters, Is.InRange(0, 1));
                    Assert.That(analysis.LastOrbsBeat, Is.InRange(8, 9));
                    Assert.That(analysis.FirstOrb, Is.Not.EqualTo(analysis.LastOrb));
                }
                Assert.That(state.Mines.Values.Sum(count => (int)count + 1), Is.EqualTo(8));
                Assert.That(state.MinesLaid.Distinct().Count(), Is.EqualTo(8));
                Assert.That(state.MineMarkers.Distinct().Count(), Is.EqualTo(2));
                Assert.That(state.Hits.Values.Distinct().Count(), Is.EqualTo(4));
            }
            Assert.That(rolled.Select(s => (s.Blights[0].Opens, s.Blights[0].Sign)).Distinct().Count(), Is.EqualTo(16));
            Assert.That(rolled.Select(s => s.MineGap).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => s.SpatialArray.Quarters).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => (s.Plot.Quarters, s.GolemRows)).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => (s.FirstAnalysis.Array.Quarters, s.FirstAnalysis.FirstOrb, s.FirstAnalysis.LastOrb)).Distinct().Count(), Is.EqualTo(8));
        });
    }

    // Five quarters with the arrow are one on, three are one back.
    [TestCase(true, AaiLalaTurn.Clockwise, AaiLalaSide.Right)]
    [TestCase(true, AaiLalaTurn.CounterClockwise, AaiLalaSide.Left)]
    [TestCase(false, AaiLalaTurn.Clockwise, AaiLalaSide.Left)]
    [TestCase(false, AaiLalaTurn.CounterClockwise, AaiLalaSide.Right)]
    public void ASignTurnsTheFrontByItsCountAndItsArrow(bool isFive, AaiLalaTurn arrow, AaiLalaSide becomes)
    {
        var sign = new AaiLalaSign(isFive, arrow);
        var quarters = (isFive ? 5 : 3) * (arrow == AaiLalaTurn.Clockwise ? 1 : -1);
        Assert.Multiple(() =>
        {
            Assert.That(AaiLalaSide.Front.Turned(sign.Turn), Is.EqualTo(becomes));
            Assert.That((AaiLalaSide)((quarters % 4 + 4) % 4), Is.EqualTo(becomes));
            Assert.That(AaiLalaSign.That(sign.Turn, isFive), Is.EqualTo(sign));
        });
    }

    // Seen from above with north up, a player that faces north has its right in the east.
    [TestCase(AaiLalaSide.Front, 0f, -1f)]
    [TestCase(AaiLalaSide.Right, 1f, 0f)]
    [TestCase(AaiLalaSide.Back, 0f, 1f)]
    [TestCase(AaiLalaSide.Left, -1f, 0f)]
    public void ASidePointsWhereItDoesOnAPlayerThatFacesNorth(AaiLalaSide side, float x, float z)
    {
        var points = MathF.PI + side.FromTheFacing();
        Assert.That(Vector2.Distance(new(MathF.Sin(points), MathF.Cos(points)), new(x, z)), Is.LessThan(0.001f));
        var facing = AaiLalaSides.FacingThatTurns(side, Vector3.Zero, new(x * 9f, 0f, z * 9f));
        Assert.That(MathF.Cos(facing - MathF.PI), Is.EqualTo(1f).Within(0.001f));
    }

    // Ten tiles each, all of the floor's but the five in its middle line, with an arrow wherever a run starts or turns.
    [Test]
    public void AnArrayLeavesTheMiddleLine([Range(0, 3)] int quarters)
    {
        var array = new AaiLalaArray(quarters);
        var hit = Enumerable.Range(0, array.Beats).SelectMany(array.At).ToList();
        var left = AaiLalaTile.All.Except(hit).ToList();
        Assert.Multiple(() =>
        {
            Assert.That((hit.Count, hit.Distinct().Count(), array.Beats), Is.EqualTo((20, 20, 10)));
            Assert.That(left.All(tile => quarters % 2 == 0 ? tile.South == 0 : tile.East == 0), Is.True);
            foreach (var run in new[] { array.Run(0), array.Run(1) })
            {
                EachIsNextToTheOneBefore(run);
                TheArrowsShowTheWay(array, run);
            }
        });
    }

    // Two columns of four tiles are left between the runs and one along the golems' wall, and an arrow stands wherever a run starts or turns.
    [Test]
    public void ThePlotLeavesTwoColumns([Range(0, 3)] int quarters)
    {
        var plot = new AaiLalaPlot(quarters);
        var hit = Enumerable.Range(0, plot.Beats).SelectMany(plot.At).ToList();
        var left = AaiLalaTile.All.Except(hit).Select(tile => tile.Turned((4 - quarters) % 4)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That((hit.Count, hit.Distinct().Count(), plot.Beats), Is.EqualTo((12, 12, 7)));
            Assert.That(left, Is.EquivalentTo(AaiLalaTile.All.Where(tile => tile.East == -2 || tile.East >= 0 && tile.East < 2 && tile.South > -2)));
            foreach (var run in new[] { plot.Run(0), plot.Run(1) })
            {
                EachIsNextToTheOneBefore(run);
                TheArrowsShowTheWay(plot, run);
            }
        });
    }

    // A bright one where the run starts and a dim one where it turns, each the way of the next tile.
    private static void TheArrowsShowTheWay(AaiLalaRuns runs, IReadOnlyList<AaiLalaTile> run)
    {
        var ways = run.Zip(run.Skip(1), (tile, next) => (next.East - tile.East, next.South - tile.South)).ToList();
        var turns = Enumerable.Range(0, ways.Count).Where(beat => beat == 0 || ways[beat] != ways[beat - 1]).Select(beat => (run[beat], ways[beat], beat == 0));
        Assert.That(runs.Arrows.Where(arrow => run.Contains(arrow.Stands)).Select(arrow =>
            (arrow.Stands, ((int)MathF.Round(MathF.Sin(arrow.Points)), (int)MathF.Round(MathF.Cos(arrow.Points))), arrow.Bright)), Is.EquivalentTo(turns));
    }

    private static void EachIsNextToTheOneBefore(IReadOnlyList<AaiLalaTile> run)
    {
        for (var beat = 1; beat < run.Count; beat++)
            Assert.That(Math.Abs(run[beat].East - run[beat - 1].East) + Math.Abs(run[beat].South - run[beat - 1].South), Is.EqualTo(1), $"beat {beat}");
    }

    // Of the two columns between the runs, two of the four rows.
    [Test]
    public void TheGolemsLeaveTwoRowsOfTheFree()
    {
        foreach (var state in Roll(60))
        {
            var free = new[] { 0, 1 }.SelectMany(east => new[] { -1, 0, 1, 2 }.Select(south => new AaiLalaTile(east, south).Turned(state.Plot.Quarters))).ToList();
            var spared = free.Where(tile => state.Golems.All(golem =>
            {
                var way = new Vector2(MathF.Sin(golem.Rotation), MathF.Cos(golem.Rotation));
                var off = tile.Middle - golem.Position.Flat();
                return MathF.Abs(off.X * way.Y - off.Y * way.X) > 4f;
            })).ToList();
            Assert.That(spared, Has.Count.EqualTo(4), $"{state.Plot} {state.GolemRows}");
        }
    }

    // The orb is by the wall picked, and each cube's cross leaves the middle of the floor alone.
    [Test]
    public void TheOrbStandsByItsWall([Values] AaiLalaWall wall)
    {
        foreach (var state in Roll(6, new AaiLalaStateOverrides { OrbAt = wall }))
        {
            var orb = state.SpatialOrb;
            Assert.That(wall switch { AaiLalaWall.North => -orb.South, AaiLalaWall.East => orb.East, AaiLalaWall.South => orb.South, _ => -orb.East }, Is.EqualTo(2));
            Assert.That(state.Cubes.Select(cube => cube.Tile).Distinct().Count(), Is.EqualTo(6));
        }
    }

    [Test]
    public void EveryDealIsAsLikelyAnyones()
    {
        var rolled = Roll(6000);
        foreach (var analysis in new Func<AaiLalaState, AaiLalaAnalysis>[] { s => s.FirstAnalysis, s => s.SecondAnalysis })
        {
            Even(rolled.Select(s => string.Join(" ", analysis(s).Unseens.OrderBy(one => one.Key).Select(one => one.Value.Side))), 24);
            foreach (var seat in Seats) Even(rolled.Select(s => $"{analysis(s).Unseens[seat].Sign}"), 4);
        }
        Even(rolled.Select(s => string.Join(" ", s.Mines.OrderBy(one => one.Key).Select(one => one.Value))), 12);
        Even(rolled.Select(s => string.Join(" ", s.MineMarkers)), 6);
        Even(rolled.Select(s => string.Join(" ", s.Hits.OrderBy(one => one.Key).Select(one => one.Value))), 24);
        foreach (var seat in Seats) Even(rolled.Select(s => $"{s.MarchSigns[seat]}"), 4);
        foreach (var blight in Enumerable.Range(0, 4)) Even(rolled.Select(s => $"{s.Blights[blight]}"), 16);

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
        var overrides = new AaiLalaStateOverrides
        {
            MineGap = AaiLalaCorner.NorthEast, OrbAt = AaiLalaWall.South, BrightCorner = AaiLalaCorner.SouthWest, GolemRows = AaiLalaGolemRows.SecondAndFourth,
        };
        overrides.FirstUnseen[RegenHealer] = AaiLalaSide.Back;
        overrides.FirstTurn[RegenHealer] = AaiLalaTurn.CounterClockwise;
        overrides.Mines[MainTank] = AaiLalaMines.Three;
        overrides.MineMarkers[MeleeDpsA] = AaiLalaMarker.Yes;
        overrides.Hits[PhysRangedDps] = AaiLalaHits.One;

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That((picked.MineGap, picked.SpatialArray.Quarters, picked.Plot.Quarters, picked.GolemRows), Is.EqualTo((AaiLalaCorner.NorthEast, 2, 2, AaiLalaGolemRows.SecondAndFourth)));
            Assert.That((picked.FirstAnalysis.Unseens[RegenHealer].Side, picked.FirstAnalysis.Unseens[RegenHealer].Sign.Turn), Is.EqualTo((AaiLalaSide.Back, AaiLalaTurn.CounterClockwise)));
            Assert.That((picked.Mines[MainTank], picked.Hits[PhysRangedDps]), Is.EqualTo((AaiLalaMines.Three, AaiLalaHits.One)));
            Assert.That(picked.MineMarkers, Has.Member(MeleeDpsA));

            Assert.That(picked.Blights, Is.EqualTo(free.Blights));
            Assert.That(picked.FirstAnalysis.Array, Is.EqualTo(free.FirstAnalysis.Array));
            Assert.That(picked.FirstAnalysis.LastOrb, Is.EqualTo(free.FirstAnalysis.LastOrb));
            Assert.That(picked.MarchSigns, Is.EqualTo(free.MarchSigns));
            Assert.That(picked.SecondAnalysis.Unseens, Is.EqualTo(free.SecondAnalysis.Unseens));
            Assert.That(picked.SecondAnalysis.LastOrb, Is.EqualTo(free.SecondAnalysis.LastOrb));
        }
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat)
    {
        for (var pick = 0; pick < 4; pick++)
        {
            var (side, turn, mines, marker, hits) = ((AaiLalaSide)pick, (AaiLalaTurn)(pick % 2), (AaiLalaMines)(pick % 3), (AaiLalaMarker)(pick % 2), (AaiLalaHits)pick);
            var overrides = new AaiLalaStateOverrides();
            overrides.FirstUnseen.Mine = overrides.LastUnseen.Mine = side;
            overrides.FirstTurn.Mine = overrides.LastTurn.Mine = overrides.MarchTurn.Mine = turn;
            (overrides.Mines.Mine, overrides.MineMarkers.Mine, overrides.Hits.Mine) = (mines, marker, hits);
            foreach (var state in Roll(6, overrides, seat, solo: true))
            {
                foreach (var analysis in new[] { state.FirstAnalysis, state.SecondAnalysis })
                    Assert.That((analysis.Unseens[seat].Side, analysis.Unseens[seat].Sign.Turn), Is.EqualTo((side, turn)));
                Assert.That((state.Mines[seat], state.MarchSigns[seat].Turn, state.Hits[seat]), Is.EqualTo((mines, turn, hits)));
                Assert.That(state.MineMarkers.Contains(seat), Is.EqualTo(marker == AaiLalaMarker.Yes));
            }
        }
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("one side unseen on two at the first Analysis", o => o.FirstUnseen[MainTank] = o.FirstUnseen[RegenHealer] = AaiLalaSide.Back),
        Case("one side unseen on two at the second", o => o.LastUnseen[MainTank] = o.LastUnseen[MeleeDpsA] = AaiLalaSide.Left),
        Case("two with one mine", o => o.Mines[MainTank] = o.Mines[RegenHealer] = AaiLalaMines.One),
        Case("three with two mines", o => o.Mines[MainTank] = o.Mines[RegenHealer] = o.Mines[MeleeDpsA] = AaiLalaMines.Two),
        Case("three stack markers", o => o.MineMarkers[MainTank] = o.MineMarkers[RegenHealer] = o.MineMarkers[MeleeDpsA] = AaiLalaMarker.Yes),
        Case("three without one", o => o.MineMarkers[MainTank] = o.MineMarkers[RegenHealer] = o.MineMarkers[MeleeDpsA] = AaiLalaMarker.No),
        Case("two that take four hits", o => o.Hits[MainTank] = o.Hits[RegenHealer] = AaiLalaHits.Four),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReported(Action<AaiLalaStateOverrides> pick)
    {
        var overrides = new AaiLalaStateOverrides();
        pick(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AaiLalaStateOverrides
        {
            StartFrom = AaiLalaPart.SymmetricSurge, MineGap = AaiLalaCorner.NorthEast, OrbAt = AaiLalaWall.West, BrightCorner = AaiLalaCorner.SouthEast,
            GolemRows = AaiLalaGolemRows.SecondAndFourth,
        };
        overrides.FirstUnseen[RegenHealer] = AaiLalaSide.Left;
        overrides.LastTurn[MainTank] = AaiLalaTurn.CounterClockwise;
        overrides.Mines[PhysRangedDps] = AaiLalaMines.Three;
        overrides.Hits.Mine = AaiLalaHits.Two;
        overrides.MineMarkers.Mine = AaiLalaMarker.No;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AaiLalaStateOverrides>(json)!), Is.EqualTo(json));
    }

    private static TestCaseData Case(string name, Action<AaiLalaStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
