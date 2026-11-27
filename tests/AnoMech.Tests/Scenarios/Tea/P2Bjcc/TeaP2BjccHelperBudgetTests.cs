using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// Every helper cast comes from the zone's pool of invisible helpers, and a cast that finds none free is dropped: a run
// fails on the pool's HelperPoolExhausted. The Super Jump part holds two at once, for Photon's hits on both tanks at
// 5.36; each ray hit holds one.
public class TeaP2BjccHelperBudgetTests
{
    [Test]
    public void TheHelperPoolIsNeverShort()
    {
        var peaks = new List<int>();
        var busiest = 0;
        var run = new Stage().Run(MainTank, probe: p =>
        {
            busiest = Math.Max(busiest, Stage.HelpersBusy(p));
            foreach (var at in new[] { 5.3f, 5.45f, 28.5f })
                if (p.Crossed(at)) peaks.Add(busiest);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.That(peaks, Is.EqualTo(new[] { 0, 2, 2 }));
        Assert.That(peaks.Max(), Is.LessThan(TeaReplayData.DutyInitData.HelperPool.Count));
    }
}
