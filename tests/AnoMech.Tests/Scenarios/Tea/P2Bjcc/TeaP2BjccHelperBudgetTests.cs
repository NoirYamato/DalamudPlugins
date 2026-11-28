using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// Every helper cast comes from the zone's pool of invisible helpers, and a cast that finds none free is dropped: a run
// fails on the pool's HelperPoolExhausted. The Super Jump part holds two at once, for Photon's hits on both tanks at
// 5.36; each ray hit holds one. The Chakrams part holds eight, for the Hawk Blasters from 31.5 to 37.1, free again before
// Photon's eight hits at 38.76.
public class TeaP2BjccHelperBudgetTests
{
    [Test]
    public void TheChakramsPartHoldsEightAtOnce()
    {
        var peaks = new List<int>();
        var busiest = 0;
        var run = TeaP2BjccChakramsScenarioTests.TheStage.Run(MainTank, probe: p =>
        {
            busiest = Math.Max(busiest, Stage.HelpersBusy(p));
            foreach (var at in new[] { 31.4f, 31.6f, 38.7f, 38.9f, 55f })
                if (p.Crossed(at)) peaks.Add(busiest);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.That(peaks, Is.EqualTo(new[] { 0, 8, 8, 8, 8 }));
    }

    // Missile Command's holds four at once, the two missiles' and the two minefield circles' from 8.17 until the missiles'
    // helpers free at 9.76; the mines, the Enumerations and the Ice Missile fewer.
    [Test]
    public void TheMissileCommandPartHoldsFourAtOnce()
    {
        var peaks = new List<int>();
        var busiest = 0;
        var run = TeaP2BjccMissileCommandTests.TheStage.Run(MainTank, probe: p =>
        {
            busiest = Math.Max(busiest, Stage.HelpersBusy(p));
            foreach (var at in new[] { 6.1f, 6.3f, 8.1f, 8.3f, 23f })
                if (p.Crossed(at)) peaks.Add(busiest);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.That(peaks, Is.EqualTo(new[] { 0, 2, 2, 4, 4 }));
    }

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

    // Only the stacks cast from helpers in the Verdict part, two at each go-off, at 4.53 and 34.26.
    [Test]
    public void TheVerdictPartHoldsTwoAtOnce()
    {
        var peaks = new List<int>();
        var busiest = 0;
        var run = TeaP2BjccVerdictTests.TheStage.Run(MainTank, probe: p =>
        {
            busiest = Math.Max(busiest, Stage.HelpersBusy(p));
            foreach (var at in new[] { 4.4f, 4.7f, 34.4f, 59f })
                if (p.Crossed(at)) peaks.Add(busiest);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.That(peaks, Is.EqualTo(new[] { 0, 2, 2, 2 }));
    }
}
