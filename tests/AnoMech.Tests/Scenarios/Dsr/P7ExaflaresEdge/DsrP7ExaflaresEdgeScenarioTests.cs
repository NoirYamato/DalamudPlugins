using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;

namespace AnoMech.Tests;

// The drill has left the menu for the whole phase, which plays its pieces; the catalog's sunny day no longer covers it.
// Its bar starts at 2, and he faces north: the rear exaflare is at (0,8), the front ones at (-+6.9,-4).
//
//  8.6 the first blasts    9.13 the sword    10.8, 12.67, 14.54, 16.41, 18.29 the waves
public class DsrP7ExaflaresEdgeScenarioTests
{
    private const float BarAt = DsrP7ExaflaresEdgeScenario.BarAt;
    private const int Lpdu = 0, SingleMove = 1;

    private static DsrP7ExaflaresEdgeState Layout(int pin) => new(new Rng(1), new DsrP7ExaflaresEdgeStateOverrides { LayoutPin = pin });

    private static IEnumerable<DsrP7ExaflaresEdgeState> Layouts => Enumerable.Range(0, DsrP7ExaflaresEdgeState.LayoutCount).Select(Layout);

    // 0..7 clockwise from his facing, of the exaflare on `corner`.
    private static int Heading(DsrP7ExaflaresEdgeState state, DsrP7Corner corner)
        => (int)MathF.Round((MathF.PI - state.Exaflares[(int)corner].Start.Rotation) / (MathF.PI / 4f) + 8f) % 8;

    private static (int L, int R, int B) Headings(DsrP7ExaflaresEdgeState state)
        => (Heading(state, DsrP7Corner.FrontLeft), Heading(state, DsrP7Corner.FrontRight), Heading(state, DsrP7Corner.Rear));

    // ---- what it can deal

    // Which headings send a line over another's start: from, over, the headings.
    private static readonly (DsrP7Corner From, DsrP7Corner Over, int[] For)[] Covers =
    [
        (DsrP7Corner.FrontLeft, DsrP7Corner.FrontRight, [0, 2, 4]), (DsrP7Corner.FrontLeft, DsrP7Corner.Rear, [1, 3, 5]),
        (DsrP7Corner.FrontRight, DsrP7Corner.FrontLeft, [0, 4, 6]), (DsrP7Corner.FrontRight, DsrP7Corner.Rear, [3, 5, 7]),
        (DsrP7Corner.Rear, DsrP7Corner.FrontLeft, [1, 5, 7]), (DsrP7Corner.Rear, DsrP7Corner.FrontRight, [1, 3, 7]),
    ];

    [Test]
    public void ItDealsEveryLayoutWithOneSafeStartButThoseAllSquareToHim()
    {
        var legal = new HashSet<(int, int, int)>();
        for (var l = 0; l < 8; l++)
        for (var r = 0; r < 8; r++)
        for (var b = 0; b < 8; b++)
        {
            var heading = new Dictionary<DsrP7Corner, int> { [DsrP7Corner.FrontLeft] = l, [DsrP7Corner.FrontRight] = r, [DsrP7Corner.Rear] = b };
            var safe = DsrP7Corners.All.Count(corner => !Covers.Any(line => line.Over == corner && line.For.Contains(heading[line.From])));
            if (safe == 1 && (l % 2 != 0 || r % 2 != 0 || b % 2 != 0)) legal.Add((l, r, b));
        }

        Assert.Multiple(() =>
        {
            Assert.That(legal, Has.Count.EqualTo(212));
            Assert.That(Layouts.Select(Headings), Is.EquivalentTo(legal));
            Assert.That(Layouts.GroupBy(state => state.SafeCorner).ToDictionary(g => g.Key, g => g.Count()), Is.EquivalentTo(new Dictionary<DsrP7Corner, int>
                { [DsrP7Corner.Rear] = 80, [DsrP7Corner.FrontLeft] = 66, [DsrP7Corner.FrontRight] = 66 }));
        });
    }

    // How often each line repeats, left then forward then right, by heading; the furthest blasts are just inside 32.3.
    [TestCase(DsrP7Corner.FrontLeft, "335 345 355 454 553 543 533 434")]
    [TestCase(DsrP7Corner.FrontRight, "533 434 335 345 355 454 553 543")]
    [TestCase(DsrP7Corner.Rear, "454 553 543 533 434 335 345 355")]
    public void EachLineRollsToTheEdge(DsrP7Corner corner, string byHeading)
    {
        var expected = byHeading.Split(' ');
        foreach (var state in Layouts)
        {
            var lines = state.Exaflares[(int)corner].Lines;
            var repeats = $"{lines[1].Steps.Count}{lines[0].Steps.Count}{lines[2].Steps.Count}";
            Assert.That(repeats.Select(c => Math.Min(c - '0', 5)), Is.EqualTo(expected[Heading(state, corner)].Select(c => c - '0')), $"heading {Heading(state, corner)}");
        }
    }

    [Test]
    public void ASafeExaflarePickedIsTheOneDealt([Values] DsrP7Corner corner, [Values] bool flames)
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var state = new DsrP7ExaflaresEdgeState(new Rng(seed), new DsrP7ExaflaresEdgeStateOverrides { SafeCorner = corner, FlamesOfAscalon = flames });
            Assert.That((state.SafeCorner, state.FlamesOfAscalon), Is.EqualTo((corner, flames)));
        }
    }

    [Test]
    public void TheLayoutTurnsWithHim()
    {
        var state = Layout(100);
        var south = state.ExaflaresFacing(0f);
        for (var i = 0; i < 3; i++)
        {
            Assert.That(Vector3.Distance(south[i].Start.Position, -state.Exaflares[i].Start.Position), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(south[i].Lines[0].Steps[0], -state.Exaflares[i].Lines[0].Steps[0]), Is.LessThan(0.01f));
        }
    }

    // ---- both dodges live through all of them

    [Test]
    public void EveryLayoutClears([Values(Lpdu, SingleMove)] int strat, [Values] bool flames)
    {
        var lost = new List<string>();
        for (var pin = 0; pin < DsrP7ExaflaresEdgeState.LayoutCount; pin++)
        {
            var layout = pin;
            var run = ScenarioRun.Execute(typeof(DsrP7ExaflaresEdgeScenario), strat, pin, new ScenarioRunOptions
            {
                WriteArtifactsOnFailure = false,
                Overrides = o =>
                {
                    var overrides = (DsrP7ExaflaresEdgeStateOverrides)o;
                    (overrides.LayoutPin, overrides.FlamesOfAscalon) = (layout, flames);
                },
            });
            if (!run.Passed) lost.Add($"{Headings(Layout(pin))}: {run}");
        }
        Assert.That(lost, Is.Empty, () => string.Join(Environment.NewLine, lost.Take(5)));
    }

    // ---- what kills

    private static NegativeRun<DsrP7ExaflaresEdgeScenario> Edge(PartyRole player, bool flames, DsrP7Corner safe = DsrP7Corner.Rear)
        => Negative<DsrP7ExaflaresEdgeScenario>(player).Overrides<DsrP7ExaflaresEdgeStateOverrides>(o => (o.FlamesOfAscalon, o.SafeCorner) = (flames, safe));

    [Test]
    public void StandingOnAStartKills()
        => Edge(CasterDps, flames: true).TeleportAt(BarAt + 6f, to: new(0f, 9f)).ShouldKill(ActionId.ExaflaresEdgeHit, CasterDps).ShouldKillNoOneElse();

    [Test]
    public void TheRedSwordKillsInsideHisCircle()
        => Edge(MeleeDpsA, flames: true).TeleportAt(BarAt + 7f, to: new(6f, 3.5f)).ShouldKill(ActionId.FlamesOfAscalon, MeleeDpsA).ShouldKillNoOneElse();

    [Test]
    public void TheBlueSwordKillsOutsideIt()
        => Edge(MeleeDpsA, flames: false).TeleportAt(BarAt + 7f, to: new(7.2f, 6.7f)).ShouldKill(ActionId.IceOfAscalon, MeleeDpsA).ShouldKillNoOneElse();

    // Behind him, with the rear exaflare heading straight that way.
    [Test]
    public void AWaveKillsWhoeverStandsInItsWay()
    {
        var pin = Enumerable.Range(0, DsrP7ExaflaresEdgeState.LayoutCount).First(i => Heading(Layout(i), DsrP7Corner.Rear) == 4);
        Negative<DsrP7ExaflaresEdgeScenario>(RegenHealer)
            .Overrides<DsrP7ExaflaresEdgeStateOverrides>(o => (o.FlamesOfAscalon, o.LayoutPin) = (true, pin))
            .TeleportAt(BarAt + 7.5f, to: new(0f, 15f))
            .ShouldKill(ActionId.ExaflaresEdgeFollowUp, RegenHealer)
            .ShouldKillNoOneElse();
    }
}
