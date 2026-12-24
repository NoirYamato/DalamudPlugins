using AnoMech.Core.EnemyActions;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P2KingThordan;

namespace AnoMech.Tests;

// No run shows a wrong one of these: the hit still goes off on time, and only its damage, or the caster's next step, comes
// early or late.
public class DsrActionsTests
{
    private static readonly TestCaseData[] Lags =
    [
        new TestCaseData(DsrActions.FinalChorus, 0.31f, false).SetName("{m}(Final Chorus)"),
        new TestCaseData(DsrActions.DarkdragonDiveFail, 0.76f, false).SetName("{m}(a tower short of players)"),
        new TestCaseData(DsrActions.Deathstorm, 1.01f, false).SetName("{m}(Deathstorm)"),
        new TestCaseData(DsrActions.AkhMorn, 1.05f, true).SetName("{m}(Akh Morn)"),
        new TestCaseData(DsrActions.AkhMornFollowUp, 1.03f, false).SetName("{m}(Akh Morn's later hits)"),
        new TestCaseData(DsrP2Actions.HolyImpact, 0.93f, false).SetName("{m}(Holy Impact)"),
    ];

    [TestCaseSource(nameof(Lags))]
    public void AHitsDamageComesAsLongAfterItGoesOffAsInTheFight(EnemyAction action, float lag, bool barred)
        => Assert.That(action.Timing.ImpactDelay - (barred ? CastSpec.ActionEffectOffset : 0f), Is.EqualTo(lag).Within(0.001f));

    private static readonly TestCaseData[] Locks =
    [
        new TestCaseData(DsrActions.AutoAttack, 1.1f).SetName("{m}(Nidhogg's swing)"),
        new TestCaseData(DsrP2Actions.SpiralThrust, 4.1f).SetName("{m}(Spiral Thrust)"),
        new TestCaseData(DsrP2Actions.SacredSever, 1.6f).SetName("{m}(Sacred Sever)"),
        new TestCaseData(DsrP2Actions.ShiningBladeRound, 1.6f).SetName("{m}(Shining Blade)"),
        new TestCaseData(DsrP2Actions.BroadSwing, 1.1f).SetName("{m}(Broad Swing)"),
    ];

    [TestCaseSource(nameof(Locks))]
    public void AnActionHoldsItsCasterAsLongAsInTheFight(EnemyAction action, float held)
        => Assert.That(action.Cast.AnimationLock, Is.EqualTo(held).Within(0.001f));
}
