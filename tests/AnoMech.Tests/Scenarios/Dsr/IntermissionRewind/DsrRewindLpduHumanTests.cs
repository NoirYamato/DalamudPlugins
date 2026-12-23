using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.IntermissionRewind;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat through the whole rewind (DsrRewindHuman has how it plays).
public class DsrRewindLpduHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 4);

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values(0f, 0.25f, 0.5f)] float late,
        [Values] DsrRewindSide groupOne)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<DsrRewindHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrRewindHumanPlay(seat, pace, late, k % 2, 90f * k + 45f), 101 * k + 17 + (int)seat, o => o.GroupOneBaits = groupOne);
        runs.AssertNoneLostBut();
    }

    // It steps in on either side of Charibert, and its partner on the other. Half a second late and a yalm toward the
    // partner's own side at once leaves the partner no time to cross.
    [Test]
    public void AHumanBaitingOnEitherSideLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] bool west)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrRewindHumanPlay(seat, DsrRewindHumanPace.Walking, late, late < 0.5f ? k % 2 : 0f, 90f * k, BaitsWest: west), 401 + k);
        runs.AssertNoneLostBut();
    }

    // Either tank picked to press it presses anywhere in the time it saves Haurchefant, with its own actions resolved or not.
    [Test]
    public void AHumanTankPressingItsLimitBreakLosesNobody([Values(MainTank, OffTank)] PartyRole seat, [Values(19.5f, 23.6f, 25f, 26.2f, 26.6f)] float at,
        [Values] bool userActions)
    {
        var runs = new TeaP1HumanRuns();
        Add(runs, new DsrRewindHumanPlay(seat, DsrRewindHumanPace.Walking, 0f, PressesAt: at), 61 + (int)at,
            o => o.LimitBreak = seat == MainTank ? DsrRewindTank.MainTank : DsrRewindTank.OffTank, userActions);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanJoiningAtALaterStartLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat,
        [Values(DsrRewindPart.Haurchefant, DsrRewindPart.Brightwings, DsrRewindPart.Spear)] DsrRewindPart part)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new DsrRewindHumanPlay(seat, DsrRewindHumanPace.Walking, late), 701 + (int)seat, o => o.Parts = part);
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, DsrRewindHumanPlay play, int seed, Action<DsrRewindStateOverrides>? pin = null, bool userActions = true)
    {
        var (run, human) = DsrRewindHuman.Play(play, seed, pin, userActions);
        runs.Add($"seed {seed}, {play}", run, human.Problems);
    }
}
