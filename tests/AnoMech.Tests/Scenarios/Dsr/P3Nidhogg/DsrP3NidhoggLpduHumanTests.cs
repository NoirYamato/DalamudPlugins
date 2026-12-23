using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.DsrP3NidhoggHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat, from Nidhogg's arrival to his fall (DsrP3NidhoggHuman has how it
// plays): nobody dies and no mechanic fails.
public class DsrP3NidhoggLpduHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 4);

    [Test]
    public void AHumanPlayingItRightLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values(1, 2, 3)] int number)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var pace in Enum.GetValues<DsrP3HumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var seed = 101 * k + 1009 * number + 17;
            var play = new DsrP3HumanPlay(seat, pace, late, k % 2, 90f * k + 45f, k + (int)(4 * late), 5f * (k % 3 - 1));
            var (run, human) = Play(play, seed, o => o.Order[seat] = number);
            runs.Add($"seed {seed}, {seat} number {number} {pace} {late}s late, {play.Aside} y aside", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }
}
