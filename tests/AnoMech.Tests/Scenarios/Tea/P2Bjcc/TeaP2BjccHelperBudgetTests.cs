using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// Every helper cast comes from one pool of invisible helpers, and a cast that finds none free is dropped with only a
// warning. The Super Jump part holds two at once, for Photon's hits on both tanks; each ray hit holds one.
public class TeaP2BjccHelperBudgetTests
{
    [Test]
    public void TheHelperPoolIsNeverShort()
    {
        var peaks = new List<int>();
        var run = new Stage().Run(MainTank, probe: p =>
        {
            foreach (var at in new[] { 5.25f, 5.35f, 28.5f })
                if (p.Crossed(at)) peaks.Add(Stage.Fight(p).BusyHelperPeak);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("helpers busy"), run.ToString);
        Assert.That(peaks, Is.EqualTo(new[] { 0, 2, 2 }));
        Assert.That(peaks.Max(), Is.LessThan(P2Rules.Helpers));
    }
}
