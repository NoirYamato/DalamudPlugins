using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// Every helper cast comes from the zone's pool of invisible helpers, and a cast that finds none free is dropped: a run
// fails on the pool's HelperPoolExhausted. The Final Word part holds one for each order's row at the player, eight for
// the spread's Individual Reprobations at 45.6, and six for the Divine Retributions of two fallen beacons' followers.
public class TeaP4PerfectAlexanderHelperBudgetTests
{
    [Test]
    public void TheFinalWordPartHoldsEightAtOnce()
    {
        var peaks = new List<int>();
        var busiest = 0;
        var run = new Stage().Run(MainTank, probe: p =>
        {
            busiest = Math.Max(busiest, Stage.HelpersBusy(p));
            foreach (var at in new[] { 23.0f, 23.3f, 45.5f, 45.7f, 57f })
                if (p.Crossed(at)) peaks.Add(busiest);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.That(peaks, Is.EqualTo(new[] { 0, 1, 1, 8, 8 }));
        Assert.That(peaks.Max(), Is.LessThan(TeaReplayData.DutyInitData.HelperPool.Count));
    }

    // Both beacons leave the arena at 22.5: their six followers' Retributions go out together as the push would start.
    [Test]
    public void BothBeaconsFallingHoldsSixAtOnce()
    {
        var busiest = 0;
        var atTheRetributions = -1;
        var run = new Stage().Run(RegenHealer, stopAt: 27.5f, probe: p =>
        {
            if (p.Crossed(22.5f))
            {
                Scenario.Put(p, MainTank, 0f, -21f);
                Scenario.Put(p, MeleeDpsA, 0f, 21f);
            }
            busiest = Math.Max(busiest, Stage.HelpersBusy(p));
            if (p.Crossed(27.4f)) atTheRetributions = busiest;
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.That(run.Deaths, Has.Count.EqualTo(8), run.ToString);
        Assert.That(atTheRetributions, Is.EqualTo(6));
    }
}
