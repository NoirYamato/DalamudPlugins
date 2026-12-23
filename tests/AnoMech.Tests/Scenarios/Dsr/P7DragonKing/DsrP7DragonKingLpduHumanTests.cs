using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P7DragonKing;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.DsrP7DragonKingHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat (DsrP7DragonKingHuman has how it plays), through the whole phase and
// from each part.
public class DsrP7DragonKingLpduHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 4);

    private static readonly PartyRole[] Tanks = [MainTank, OffTank];

    [Test]
    public void AHumanPlayingThePhaseLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP7HumanPlay(seat, late, k % 2, 90f * k + 45f, Sprints: k % 4 < 2, WaitsWest: k % 3 == 1), 101 * k + 17);
        runs.AssertNoneLostBut();
    }

    // Every sword of a kind alike, every first blast and turn of a Gigaflare, every exaflare safe in turn.
    [Test]
    public void AHumanMeetingEveryRollLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] bool flames)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var first in DsrP7Corners.All)
        foreach (var clockwise in new[] { false, true })
            Add(runs, new DsrP7HumanPlay(seat, 0.4f, 1f, 60f * (int)first + 30f, WaitsWest: clockwise), 7 * (int)first + 3, o =>
            {
                o.ExaflareFlames = o.AkhMornFlames = o.GigaflareFlames = flames;
                (o.GigaflareFirst, o.GigaflareClockwise, o.SafeExaflare) = (first, clockwise, first);
            });
        runs.AssertNoneLostBut();
    }

    // The party goes where the tank who holds him turns him, and his second to the flank left to it.
    [Test]
    public void AHumanTankTurningHimTheOtherWayLosesNobody([ValueSource(nameof(Tanks))] PartyRole seat, [Values] bool secondOnHisLeft,
        [Values(0f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP7HumanPlay(seat, late, k % 2, 90f * k + 45f, HoldsHimTheOtherWay: true, SecondOnHisLeft: secondOnHisLeft), 101 * k + 23);
        runs.AssertNoneLostBut();
    }

    // An Exaflare leaves the party no time to change sides, so it steps out of that tank's reach.
    [Test]
    public void AHumanTankHoldingHimAmongThePartyAfterAnExaflareLosesNobody([ValueSource(nameof(Tanks))] PartyRole seat,
        [Values(0f, 135f, 180f, 225f)] float first, [Values(135f, 180f, 225f)] float second, [Values(0f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP7HumanPlay(seat, late, k % 2, 90f * k + 45f, WaitsWest: k % 4 > 1, AfterAnExaflare: (first, second)), 101 * k + 41);
        runs.AssertNoneLostBut();
    }

    // His Edge comes laid out from wherever he looks as its bar starts: the flank that tank stood on.
    [Test]
    public void AHumanTankTakingHimOverTooEarlyLosesNobody([ValueSource(nameof(Tanks))] PartyRole seat, [Values] bool secondOnHisLeft)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP7HumanPlay(seat, 0.25f, k % 2, 90f * k + 45f, SecondOnHisLeft: secondOnHisLeft, ProvokesEarly: true), 101 * k + 29);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanStartingFromAnyPartLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var part in DsrP7DragonKingParts.All.Skip(1))
            Add(runs, new DsrP7HumanPlay(seat, 0.3f, 1f, 45f * (int)part), 31 * (int)part + 5, o => o.StartFrom = part);
        runs.AssertNoneLostBut();
    }

    // Beside the human: far enough out for a red sword and back in for the healers once it has landed, or just inside his ring
    // and as far from a Gigaflare's first blast as that allows.
    [Test]
    public void BotsKeepToThePlacesASwordLeaves([Values] bool flames)
    {
        const float akhMorn = 25.23f, gigaflare = 49.70f;
        ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), LpduStrat, 3, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => ((DsrP7DragonKingStateOverrides)o).AkhMornFlames = ((DsrP7DragonKingStateOverrides)o).GigaflareFlames = flames,
            Probe = p =>
            {
                if (p.Crossed(akhMorn + 6.78f + 11f)) AssertOut(p, flames ? 8.4f : 6.3f, flames ? 9.8f : 7.6f);
                foreach (var hit in Enumerable.Range(0, 4))
                    if (p.Crossed(akhMorn + 8.88f + hit * 1.07f + 11f)) AssertOut(p, 6.3f, 7.6f);
                if (p.Crossed(gigaflare + 8.97f + 11f)) AssertOut(p, flames ? 9.6f : 6.8f, flames ? 10.8f : 7.7f);
            },
        });

        static void AssertOut(ScenarioProbe p, float from, float to)
        {
            foreach (var seat in PerRole.All)
                Assert.That(new Vector2(p.Member(seat)!.Position.X, p.Member(seat)!.Position.Z).Length(), Is.InRange(from, to), $"{seat} at {p.Time - 11f:F2}");
        }
    }

    private static void Add(TeaP1HumanRuns runs, DsrP7HumanPlay play, int seed, Action<DsrP7DragonKingStateOverrides>? pin = null)
    {
        var (run, human) = Play(play, seed, pin);
        runs.Add($"seed {seed}, {play}", run, human.Problems);
    }
}
