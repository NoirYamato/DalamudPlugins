using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.TopP2OmegaMFHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat through Limitless Synergy (TopP2OmegaMFHuman has how it plays), from
// that part's start.
public class TopP2OmegaMFLpduHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Tanks = [MainTank, OffTank];

    [Test]
    public void AHumanPlayingLimitlessSynergyLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
        => Sweep(seat, holds: null);

    // It holds one of the tethers from their first moment, and waits at C until a tank has taken it.
    [Test]
    public void AHumanTheTetherStartsOnLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
        => Sweep(seat, holds: seat);

    // The jump on either of the two closest and Pile Pitch on either, the human tank on either side of the shield clone.
    [Test]
    public void AHumanTankBaitingOnEitherSideLosesNobody([ValueSource(nameof(Tanks))] PartyRole seat, [Values] bool clockwise,
        [Values] bool jumpOnTheFarther, [Values] bool pitchOnTheFarther)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var seed = 101 * k + 23;
            var play = new TopP2HumanPlay(seat, TopP2HumanPace.Sprinting, late, k % 2, 90f * k + 45f, clockwise);
            var (run, human) = Play(play, seed, o =>
            {
                o.BeyondDefenseOnTheFarther = jumpOnTheFarther;
                o.PilePitchOnTheFarther = pitchOnTheFarther;
            });
            runs.Add($"seed {seed}, {seat} {(clockwise ? "clockwise" : "counter-clockwise")} {late}s late, {play.Aside} y aside", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }

    // A tank that takes its tether nearer its clone, or farther round from it, than the strat's tanks do.
    [Test]
    public void AHumanTankHoldingItsTetherElsewhereLosesNobody([ValueSource(nameof(Tanks))] PartyRole seat, [Values(20f, 40f)] float pastItsClone)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var k in Enumerable.Range(0, 2 * HumanSeeds))
        {
            var seed = 101 * k + 29;
            var play = new TopP2HumanPlay(seat, TopP2HumanPace.Sprinting, 0.25f, PastItsClone: pastItsClone);
            var (run, human) = Play(play, seed);
            runs.Add($"seed {seed}, {seat} {pastItsClone} degrees past its clone", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }

    // A tank dealt the other tank's tether that runs out with it, and the bot tank taking the one it left.
    [Test]
    public void AHumanTankKeepingTheOthersTetherLosesNobody([ValueSource(nameof(Tanks))] PartyRole seat, [Values(0f, 0.25f, 0.5f)] float late,
        [Values] TopP2HumanPace pace)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var k in Enumerable.Range(0, 2 * HumanSeeds))
        {
            var seed = 101 * k + 31;
            var play = new TopP2HumanPlay(seat, pace, late, k % 2, 90f * k + 45f, k % 4 < 2, KeepsEither: true);
            var (run, human) = Play(play, seed, o =>
            {
                var quarter = k % 4;
                var ofMIsNorthern = quarter is 0 or 3;
                var others = PerRole.All.Where(role => role != seat).ToList()[k % 7];
                o.BladedanceQuarter = quarter;
                o.BladedanceHolders = ofMIsNorthern == (seat == OffTank) ? [seat, others] : [others, seat];
            });
            runs.Add($"seed {seed}, {seat} {pace} {late}s late, {play.Aside} y aside", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }

    private static void Sweep(PartyRole seat, PartyRole? holds)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var pace in Enum.GetValues<TopP2HumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var seed = 101 * k + 17;
            var play = new TopP2HumanPlay(seat, pace, late, k % 2, 90f * k + 45f, k % 4 < 2);
            var (run, human) = Play(play, seed, o =>
            {
                if (holds is not { } holder) return;
                var other = PerRole.All[((int)holder + 1 + k) % 8];
                if (other == holder) other = PerRole.All[((int)holder + 1) % 8];
                o.BladedanceHolders = k % 2 == 0 ? [holder, other] : [other, holder];
            });
            runs.Add($"seed {seed}, {seat} {pace} {late}s late, {play.Aside} y aside", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }
}
