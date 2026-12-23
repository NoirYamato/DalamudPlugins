using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P1Omega;
using static AnoMech.Tests.TopP1OmegaHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat (TopP1OmegaHuman has how it plays), from the first frame, on spots
// read off LPDU's raidplan rather than the bots' own.
public class TopP1OmegaLpduHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 4);

    private static IEnumerable<TestCaseData> EverySeatAndNumber()
        => from seat in PerRole.All
           from number in Enum.GetValues<TopP1Number>()
           select new TestCaseData(seat, number).SetName($"{{m}}({seat}, #{(int)number + 1})");

    [TestCaseSource(nameof(EverySeatAndNumber))]
    public void AHumanPlayingProgramLoopLosesNobody(PartyRole seat, TopP1Number number)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f, 1f })
        foreach (var pace in Enum.GetValues<TopP1HumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var seed = 101 * k + 7;
            var play = new TopP1HumanPlay(seat, pace, late, k % 2, 90f * k + 45f);
            var (run, human) = Play(play, seed, o => o.ProgramLoopNumber[seat] = number, stopAt: 58f);
            runs.Add($"seed {seed}, {seat} #{(int)number + 1} {pace} {F(late)}s late, {F(play.Aside)} y aside", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }

    // At the wall the bots have the least room to pass behind it: nobody lives past 20 y.
    [TestCaseSource(nameof(EverySeatAndNumber))]
    public void AHumanHoldingItsTetherAtTheWallInProgramLoopLosesNobody(PartyRole seat, TopP1Number number)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (holdsOut, onlyForTheBlaster) in new[] { (18.8f, false), (19.3f, false), (19.7f, false), (19.7f, true) })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var seed = 101 * k + 19;
            var play = new TopP1HumanPlay(seat, TopP1HumanPace.Sprinting, 0.25f * (k % 3), HoldsOut: holdsOut, OutOnlyForTheBlaster: onlyForTheBlaster);
            var (run, human) = Play(play, seed, o => o.ProgramLoopNumber[seat] = number, stopAt: 58f);
            runs.Add($"seed {seed}, {seat} #{(int)number + 1} {F(play.Late)}s late, {F(holdsOut)} y out{(onlyForTheBlaster ? " for the Blaster alone" : "")}", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }

    [TestCaseSource(nameof(EverySeatAndNumber))]
    public void AHumanPlayingPantokratorAndTheWaveCannonsLosesNobody(PartyRole seat, TopP1Number number)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var pace in Enum.GetValues<TopP1HumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var seed = 101 * k + 11;
            var play = new TopP1HumanPlay(seat, pace, late, k % 2, 90f * k + 45f);
            var (run, human) = Play(play, seed, o =>
            {
                o.StartFrom = TopP1OmegaPart.Pantokrator;
                o.PantokratorNumber[seat] = number;
            });
            runs.Add($"seed {seed}, {seat} #{(int)number + 1} {pace} {F(late)}s late, {F(play.Aside)} y aside", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanPlayingTheWholePhaseLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var pace in Enum.GetValues<TopP1HumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var seed = 101 * k + 13;
            var play = new TopP1HumanPlay(seat, pace, late, k % 2, 90f * k + 45f);
            var (run, human) = Play(play, seed);
            runs.Add($"seed {seed}, {seat} {pace} {F(late)}s late, {F(play.Aside)} y aside", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }
}
