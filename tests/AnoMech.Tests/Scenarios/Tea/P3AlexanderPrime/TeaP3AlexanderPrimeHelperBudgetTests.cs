using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;

namespace AnoMech.Tests;

// Every helper cast comes from the zone's pool of invisible helpers, and a cast that finds none free is dropped: a run
// fails on the pool's HelperPoolExhausted. Temporal Stasis holds four as its Plaints go off (a Surety a pair and the two
// Severities), Inception four as the marked crystals drop and four again as its Plaints are judged, Wormhole three and
// Judgment one.
public class TeaP3AlexanderPrimeHelperBudgetTests
{
    [Test]
    public void AWholeRunHoldsFourAtOnceAtMost()
    {
        var stage = new Stage { First = Stasis, Last = Inception };
        var busiest = 0;
        var peaks = new List<int>();
        var run = stage.Run(MainTank, probe: p =>
        {
            var busy = HelpersBusy(p);
            busiest = Math.Max(busiest, busy);
            foreach (var at in new[] { stage.C(Stasis, 13.15f), stage.C(Inception, 26.3f), stage.C(Inception, 57.2f) })
                if (p.Crossed(at)) peaks.Add(busy);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(busiest, Is.EqualTo(4), "at most");
            Assert.That(peaks, Is.EqualTo(new[] { 4, 4, 4 }), "the Stasis's Plaints, the crystals' drops and Inception's Plaints");
        });
        Assert.That(busiest, Is.LessThan(TeaReplayData.DutyInitData.HelperPool.Count));
    }

    // Wormhole, beside the strat's bots in a whole run from the Stasis: its Repentances cast from two helpers each, the
    // ray's hits and the Enumerations from Brute Justice's, three at once where a Repentance's pair meets a ray's hit;
    // nothing is dropped.
    [TestCase(1)]
    [TestCase(2)]
    public void WormholeHoldsThreeAtOnceAtMost(int seed)
    {
        var wormhole = new TeaP3AlexanderPrimeParts(Stasis, Wormhole).Start(Wormhole);
        var busiest = 0;
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Time >= wormhole) busiest = Math.Max(busiest, HelpersBusy(p));
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.That(busiest, Is.EqualTo(3), "at most");
    }

    // Judgment's J Waves, each from Brute Justice's helper on his spot 3.03 s after the one before, one at a time.
    [Test]
    public void JudgmentHoldsOneAtOnceAtMost()
    {
        var busiest = 0;
        var run = new Stage { First = Judgment, Last = Judgment }.Run(MainTank, probe: p => busiest = Math.Max(busiest, HelpersBusy(p)));

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.That(busiest, Is.EqualTo(1), "at most");
    }

    // The zone's pooled helpers still busy with a cast: its bar, its release or its lock.
    internal static int HelpersBusy(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>()
        .Count(enemy => enemy.IsActive && enemy.BNpcBaseId == TeaReplayData.DutyInitData.HelperPool.BNpcBaseId && enemy.AnimationLock);
}
