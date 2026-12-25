using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// Propeller Wind on the stage (TeaP2BjccStage): the Gelid Gaol on D (-13.8, 0) from the start, Cruise Chaser stood on
// (-16, 0) from 34.4, 2.2 y west of its centre, and the party on the line-up east of it from 36.0. His bar starts at
// 46.69 and ends at 52.39, when each living player he can see dies. Where a test stands him elsewhere it does so at
// 46.75, once the bar holds him.
public class TeaP2BjccPropellerWindTests
{
    private static readonly Stage TheStage = TeaP2BjccVerdictTests.TheStage;

    // 5.2 y west of the gaol's centre, whose 2.88 y then hide 33.6 degrees either side of its bearing, east: the line-up
    // stands in that shadow, 9.5 y and more from him and 3 degrees or less off it.
    private static readonly Vector2 BeyondTheGaol = new(-19f, 0f);

    // The main tank, put at 47.0 4.1 y north-north-west of him, behind him and nowhere near the gaol's bearing, is hidden
    // too: every sight line from his centre starts inside the gaol.
    [Test]
    public void WhileHeStandsInsideTheGaolItHidesEveryone()
    {
        var run = TheStage.Run(MainTank, probe: p =>
        {
            if (p.Crossed(47f)) Scenario.Put(p, MainTank, Stage.CruiseChaserParked.X - 1f, Stage.CruiseChaserParked.Y - 4f);
        });

        Assert.That(run.Passed, run.ToString);
    }

    // H1 is put at 52.0 13 y from him 20 degrees off the gaol's bearing, 40 degrees off it, or 4 y from him on it, nearer
    // him than the gaol's centre.
    [TestCase(13f, 20f, false)]
    [TestCase(13f, 40f, true)]
    [TestCase(4f, 0f, true)]
    public void BeyondItsRadiusTheGaolHidesWhoeverStandsBehindItWithinItsShadow(float fromHim, float offItsBearing, bool seen)
    {
        var run = TheStage.Run(MainTank, probe: p =>
        {
            StandHimBeyondTheGaol(p);
            if (!p.Crossed(52f)) return;
            var spot = Stage.Off(BeyondTheGaol, fromHim, 90f + offItsBearing);
            Scenario.Put(p, RegenHealer, spot.X, spot.Y);
        });

        if (!seen)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, RegenHealer, P2ActionId.PropellerWind, 52.39f, TeaP2GelidGaol.SeenByCruiseChaser);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // The main tank, put at 52.0 4 y east of him, nearer him than the gaol's centre, is seen; under Holmgang from then it
    // lives.
    [TestCase(false)]
    [TestCase(true)]
    public void ATankUnderItsInvulnerabilityLivesWhatHeSees(bool invulnerable)
    {
        var run = TheStage.Run(MeleeDpsA, probe: p =>
        {
            StandHimBeyondTheGaol(p);
            if (!p.Crossed(52f)) return;
            Scenario.Put(p, MainTank, BeyondTheGaol.X + 4f, BeyondTheGaol.Y);
            if (invulnerable) p.Member(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
        });

        if (invulnerable)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MainTank, P2ActionId.PropellerWind, 52.39f, TeaP2GelidGaol.SeenByCruiseChaser);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // With no gaol standing he sees everyone, and everyone dies as the bar ends; the wind shows no damage on anyone.
    [Test]
    public void WithNoGaolHeSeesEveryone()
    {
        var watch = new Scenario.Watch();
        var run = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, NoGaolAtTheStart = true }.Run(MainTank, probe: watch.See);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
            Assert.That(run.Deaths.Select(death => (death.Time, death.ActionId, death.Cause.Contains(TeaP2GelidGaol.SeenByCruiseChaser))),
                Is.All.EqualTo((52.39f, (uint?)P2ActionId.PropellerWind, true))
                    .Using<(float, uint?, bool)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2 && a.Item3 == b.Item3));
            Assert.That(watch.DamageShown(P2ActionId.PropellerWind), Is.Empty);
        });
    }

    // Both stand while the wind blows, and go together before the clearing, 56.86; the gaol's body goes 1.3 s after its
    // fade starts.
    [Test]
    public void TheGaolAndTheThirdTornadoLeaveThreePointOneSecondsAfterTheWind()
    {
        var (gaolLeft, tornadoLeft) = (float.NaN, float.NaN);
        var gaolGone = false;
        var run = TheStage.Run(MainTank, probe: p =>
        {
            if (p.Time < 46.69f) return;
            var fight = Stage.Fight(p);
            if (float.IsNaN(gaolLeft) && !fight.Gaol.Stands) gaolLeft = p.Time;
            if (float.IsNaN(tornadoLeft) && fight.Tornadoes[^1].Gone) tornadoLeft = p.Time;
            if (p.Crossed(57.2f)) gaolGone = fight.Gaol.Enemy is { IsActive: false };
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(gaolLeft, Is.EqualTo(55.79f).Within(0.05f));
            Assert.That(tornadoLeft, Is.EqualTo(55.79f).Within(0.05f));
            Assert.That(gaolGone, Is.True);
        });
    }

    private static void StandHimBeyondTheGaol(ScenarioProbe p)
    {
        if (p.Crossed(46.75f))
            Stage.Fight(p).Stand(TeaP2Boss.CruiseChaser, new Placement(new Vector3(BeyondTheGaol.X, 0f, BeyondTheGaol.Y), MathF.PI / 2f));
    }
}
