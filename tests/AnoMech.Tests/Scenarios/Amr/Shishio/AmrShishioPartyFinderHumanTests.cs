using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Amr.Shishio;

namespace AnoMech.Tests;

// The party finder strats beside a human in the player's seat through the whole fight (AmrShishioHuman has how it plays).
// A run fails on a Damage Down as it does on a death. The ghosts follow where everyone walks for 14 s, which the bots can only
// guess of a human: about one run in thirty loses somebody to one, so a few may there, and to nothing else.
public class AmrShishioPartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    private static int LostToAGhost(int runs) => runs / 6;

    [Test]
    public void AHumanPlayingItsSeatLosesNobodyButToAGhost([ValueSource(nameof(Seats))] PartyRole seat, [Values(0, 1)] int strat, [Values(0f, 0.25f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmrShishioHumanPlay(seat, k % 2 == 0 ? AssHumanPace.Walking : AssHumanPace.Sprinting, late, strat, k % 3 == 0 ? 0f : 1f, 60f * k + 30f), 101 * k + 17 + (int)seat);
        runs.AssertNoneLostBut(LostToAGhost(runs.Runs));
    }

    // Its ghost and then either tower or corner, wherever the ghosts and the towers come.
    [Test]
    public void AHumanWithEitherSoulLosesFewAndOnlyToAGhost([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrSouls soul, [Values] bool farther)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var k in Enumerable.Range(0, 3 * HumanSeeds))
            Add(runs, new AmrShishioHumanPlay(seat, AssHumanPace.Walking, k % 3 * 0.25f, TakesTheFarther: farther), 211 * k + (int)seat, o =>
            {
                o.Parts = AmrShishioPart.Ghosts;
                o.Souls[seat] = soul;
            }, stopAt: 37f);
        runs.AssertNoneLostBut(LostToAGhost(runs.Runs));
    }

    // Both Wails with the Eye and the Vortex, each order of both.
    [Test]
    public void AHumanAtEveryOrderOfTheWailLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(0, 1)] int strat, [Values] AmrWail wail, [Values] AmrVortex vortex)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f })
        foreach (var stack in AmrShishioState.StackGoesOn)
            Add(runs, new AmrShishioHumanPlay(seat, AssHumanPace.Walking, late, strat, 1f, 90f * (int)stack), 307 + (int)seat, o =>
            {
                o.Parts = AmrShishioPart.SecondWail;
                (o.SecondWail, o.SecondVortex, o.StackOn) = (wail, vortex, stack);
            }, stopAt: 20f);
        runs.AssertNoneLostBut();
    }

    // Whatever he eats before the clouds and the lines.
    [Test]
    public void AHumanUnderAnyCloudsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrBreaths breaths)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var k in Enumerable.Range(0, 2 * HumanSeeds))
        {
            var play = new AmrShishioHumanPlay(seat, AssHumanPace.Walking, k % 3 * 0.25f);
            Add(runs, play, 401 * k + (int)seat, o => (o.Parts, o.FirstClouds) = (AmrShishioPart.FirstClouds, breaths), stopAt: 31f);
            if (breaths == AmrBreaths.One) Add(runs, play, 401 * k + (int)seat, o => o.Parts = AmrShishioPart.FirstLines, stopAt: 37f);
            else Add(runs, play, 401 * k + (int)seat, o => (o.Parts, o.LastLines) = (AmrShishioPart.LastLines, breaths), stopAt: 42f);
        }
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, AmrShishioHumanPlay play, int seed, Action<AmrShishioStateOverrides>? pin = null, float? stopAt = null)
    {
        var run = AmrShishioHuman.Play(play, seed, pin, stopAt);
        // A ghost that catches two together can kill one, whose tower then stands empty: all of it is lost to that ghost.
        var toAGhost = run.MechanicFailures.MinBy(failure => failure.Time) is { } first && first.Reason.Contains("each ghost goes off")
            && run.Deaths.All(death => death.Time > first.Time);
        runs.Add($"seed {seed}, {play}", run, [], mayLose: toAGhost);
    }
}
