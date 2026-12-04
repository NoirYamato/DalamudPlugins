using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// Every helper cast comes from the zone's pool of invisible helpers, and a cast that finds none free is dropped: a run
// fails on the pool's HelperPoolExhausted. The Final Word part holds one for each order's row at the player, eight for
// the spread's Individual Reprobations at 45.6, and six for the Divine Retributions of two fallen beacons' followers.
// Fate Calibration alpha holds five for the Plaints at 42.2 into the part, and with the cross omens on three more, one on
// each firing clone from its cross's show until half a second after it fires.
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

    [TestCase(TeaP4SafeClone.NorthNorthWest, true, 8)]
    [TestCase(TeaP4SafeClone.NorthNorthEast, true, 8)]
    [TestCase(TeaP4SafeClone.NorthNorthWest, false, 5)]
    public void TheAlphaPartHoldsItsPeakAsThePlaintsGoOut(TeaP4SafeClone safeClone, bool crossOmens, int peak)
    {
        var stage = new Stage { First = Alpha, Last = Alpha, SafeClone = safeClone, CrossOmens = crossOmens };
        var busiest = 0;
        var whileTheCrossesShow = new List<int>();
        var atThePlaints = -1;
        var omensFreed = new Dictionary<SimEnemy, float>();
        var omens = new Dictionary<SimEnemy, (Vector2 At, float Facing)>();
        var run = stage.Run(MainTank, probe: p =>
        {
            var busy = Stage.HelpersBusy(p);
            busiest = Math.Max(busiest, busy);
            foreach (var helper in OmensOnTheirBars(p)) omens.TryAdd(helper, (Stage.Flat(helper.Position), helper.Rotation));
            foreach (var helper in omens.Keys.Where(helper => !helper.AnimationLock)) omensFreed.TryAdd(helper, p.Time);
            if (p.Time is > 26.5f and < 43.7f) whileTheCrossesShow.Add(omens.Keys.Count(helper => !omensFreed.ContainsKey(helper)));
            if (p.Crossed(42.25f)) atThePlaints = busy;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        var firing = TeaP4Clones.FiringOrder(stage.SafeCloneBearing)
            .Select(bearing => new Placement(TeaConstants.Geometry.OnCompass(bearing, P4Geometry.CloneRadius), 0f).Face(Vector3.Zero))
            .Select(clone => (Stage.Flat(clone.Position), clone.Rotation)).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(busiest, Is.EqualTo(peak), "at most");
            Assert.That(atThePlaints, Is.EqualTo(peak), "as the Plaints go out");
            Assert.That(whileTheCrossesShow.Distinct(), Is.EqualTo(new[] { crossOmens ? 3 : 0 }), "the omens' helpers while every cross shows");
            Assert.That(omens.Keys.Select(helper => omensFreed.GetValueOrDefault(helper)), Is.EqualTo(crossOmens ? CrossesFire.Select(fire => fire + OmensLock) : []).Within(0.05f),
                "each omen's helper free once its lock runs out after its cross");
            Assert.That(omens.Values, Is.EqualTo(crossOmens ? firing : [])
                    .Using<(Vector2 At, float Facing)>((a, b) => Vector2.Distance(a.At, b.At) < 0.05f && MathF.Abs(a.Facing - b.Facing) < 0.01f),
                "each omen on its firing clone, facing as it does, west to east");
        });
        Assert.That(busiest, Is.LessThan(TeaReplayData.DutyInitData.HelperPool.Count));
    }

    private static readonly float[] CrossesFire = [43.2f, 43.7f, 44.3f];

    // The engine's default lock after its release, which comes with its cross; the pool hands the helper out again 0.1 s
    // before it runs out, 99.3, 99.8 and 100.4 on the fight's clock.
    private const float OmensLock = 0.6f;

    private static IEnumerable<SimEnemy> OmensOnTheirBars(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>()
        .Where(enemy => enemy.IsActive && enemy.BNpcBaseId == TeaReplayData.DutyInitData.HelperPool.BNpcBaseId && enemy.Casting.IsCasting
                        && enemy.Casting.ActionId == P4ActionId.CrossOmen);
}
