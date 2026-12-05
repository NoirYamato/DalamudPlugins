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
// the spread's Individual Reprobations at 46.7, and six for the Divine Retributions of two fallen beacons' followers.
// Fate Calibration alpha holds eight as the first order shows at every projection, 16.31 into the part, whether the cross
// omens show or not; with them on three more stand, one on each firing clone from its cross's show until its lock runs
// out after it fires, beside the assaults' three Severities at 43.36 and the Solidarity still held from 42.82.
// Fate Calibration beta holds eight for the spread's Individual Reprobations at 64.41.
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
            foreach (var at in new[] { 23.2f, 23.45f, 46.6f, 46.9f, 58.5f })
                if (p.Crossed(at)) peaks.Add(busiest);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.That(peaks, Is.EqualTo(new[] { 0, 1, 1, 8, 8 }));
        Assert.That(peaks.Max(), Is.LessThan(TeaReplayData.DutyInitData.HelperPool.Count));
    }

    // Both beacons leave the arena at 22.5: their six followers' Retributions go out together as they fall.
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

    [TestCase(TeaP4SafeClone.NorthNorthWest, true, 7)]
    [TestCase(TeaP4SafeClone.NorthNorthEast, true, 7)]
    [TestCase(TeaP4SafeClone.NorthNorthWest, false, 4)]
    public void TheAlphaPartHoldsEightAsTheFirstOrderShows(TeaP4SafeClone safeClone, bool crossOmens, int atTheSeverities)
    {
        var stage = new Stage { First = Alpha, Last = Alpha, SafeClone = safeClone, CrossOmens = crossOmens };
        var busiest = 0;
        var whileTheCrossesShow = new List<int>();
        var atTheFirstOrder = -1;
        var atThePlaints = -1;
        var omensFreed = new Dictionary<SimEnemy, float>();
        var omens = new Dictionary<SimEnemy, (Vector2 At, float Facing)>();
        var run = stage.Run(MainTank, probe: p =>
        {
            var busy = Stage.HelpersBusy(p);
            busiest = Math.Max(busiest, busy);
            foreach (var helper in OmensOnTheirBars(p)) omens.TryAdd(helper, (Stage.Flat(helper.Position), helper.Rotation));
            foreach (var helper in omens.Keys.Where(helper => !helper.AnimationLock)) omensFreed.TryAdd(helper, p.Time);
            if (p.Time is > 26.5f and < 43.9f) whileTheCrossesShow.Add(omens.Keys.Count(helper => !omensFreed.ContainsKey(helper)));
            if (p.Crossed(16.35f)) atTheFirstOrder = busy;
            if (p.Crossed(43.4f)) atThePlaints = busy;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        var firing = TeaP4Clones.FiringOrder(stage.SafeCloneBearing)
            .Select(bearing => new Placement(TeaConstants.Geometry.OnCompass(bearing, P4Geometry.CloneRadius), 0f).Face(Vector3.Zero))
            .Select(clone => (Stage.Flat(clone.Position), clone.Rotation)).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(busiest, Is.EqualTo(8), "at most");
            Assert.That(atTheFirstOrder, Is.EqualTo(8), "as the first order shows");
            Assert.That(atThePlaints, Is.EqualTo(atTheSeverities), "as the Severities go out");
            Assert.That(whileTheCrossesShow.Distinct(), Is.EqualTo(new[] { crossOmens ? 3 : 0 }), "the omens' helpers while every cross shows");
            Assert.That(omens.Keys.Select(helper => omensFreed.GetValueOrDefault(helper)), Is.EqualTo(crossOmens ? CrossesFire.Select(fire => fire + OmensLock) : []).Within(0.05f),
                "each omen's helper free once its lock runs out after its cross");
            Assert.That(omens.Values, Is.EqualTo(crossOmens ? firing : [])
                    .Using<(Vector2 At, float Facing)>((a, b) => Vector2.Distance(a.At, b.At) < 0.05f && MathF.Abs(a.Facing - b.Facing) < 0.01f),
                "each omen on its firing clone, facing as it does, west to east");
        });
        Assert.That(busiest, Is.LessThan(TeaReplayData.DutyInitData.HelperPool.Count));
    }

    // Fate Calibration beta holds eight as the spread's Individual Reprobations go out at 64.41 and three as the Plaints go
    // off at 57.30 (a Surety a pair and the Solidarity); the stack holds no more than the Plaints.
    [TestCase(TeaP4OpticalSightKind.Spread, 8)]
    [TestCase(TeaP4OpticalSightKind.Stack, 3)]
    public void TheBetaPartHoldsEightAsTheSpreadGoesOut(TeaP4OpticalSightKind sight, int theMost)
    {
        var stage = new Stage { First = Beta, Last = Beta, BetaOpticalSight = sight };
        var busiest = 0;
        var atThePlaints = -1;
        var atReprobation = -1;
        var run = stage.Run(MainTank, probe: p =>
        {
            var busy = Stage.HelpersBusy(p);
            busiest = Math.Max(busiest, busy);
            if (p.Crossed(57.35f)) atThePlaints = busy;
            if (p.Crossed(64.45f)) atReprobation = busy;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contain("dropped"), run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(busiest, Is.EqualTo(theMost), "at most");
            Assert.That(atThePlaints, Is.EqualTo(3), "as the Plaints go off");
            if (sight == TeaP4OpticalSightKind.Spread) Assert.That(atReprobation, Is.EqualTo(8), "as the spread goes out");
        });
        Assert.That(busiest, Is.LessThan(TeaReplayData.DutyInitData.HelperPool.Count));
    }


    private static readonly float[] CrossesFire = [43.36f, 43.90f, 44.43f];

    // The engine's default lock after its release, which comes with its cross; the pool hands the helper out again 0.1 s
    // before it runs out.
    private const float OmensLock = 0.6f;

    private static IEnumerable<SimEnemy> OmensOnTheirBars(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>()
        .Where(enemy => enemy.IsActive && enemy.BNpcBaseId == TeaReplayData.DutyInitData.HelperPool.BNpcBaseId && enemy.Casting.IsCasting
                        && enemy.Casting.ActionId == P4ActionId.CrossOmen);
}
