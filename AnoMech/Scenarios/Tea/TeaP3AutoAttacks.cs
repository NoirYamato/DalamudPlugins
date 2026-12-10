using System;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

// His auto-attacks at his target, which only show: no health is played. He swings every few seconds while he can be
// targeted, faces his target and reaches it, none sooner than a little after an action of his own lands; after his warp in
// from the stasis none comes before his first action, and after a later warp in the first comes soon after it.
public sealed class TeaP3AutoAttacks(TeaP3AlexanderPrime fight)
{
    private float notBefore = float.PositiveInfinity;
    private bool wasTargetable;
    private bool waitsForHisFirstAction;

    // His next warp in is the one after the stasis.
    public void WaitForHisFirstAction() => waitsForHisFirstAction = true;

    public void HisActionLanded()
    {
        var after = fight.World.Events.Elapsed + P3Duration.AutoAttackAfterAnAction;
        notBefore = waitsForHisFirstAction || float.IsPositiveInfinity(notBefore) ? after : MathF.Max(notBefore, after);
        waitsForHisFirstAction = false;
    }

    public void Tick()
    {
        var now = fight.World.Events.Elapsed;
        if (fight.Alexander.Enemy is not { } alexander || !alexander.IsAlive() || !alexander.Targetable)
        {
            wasTargetable = false;
            return;
        }
        if (!wasTargetable) notBefore = waitsForHisFirstAction ? float.PositiveInfinity : now + P3Duration.FirstAutoAttackAfterAWarpIn;
        wasTargetable = true;
        if (alexander.IsCasting)
        {
            notBefore = waitsForHisFirstAction ? float.PositiveInfinity : MathF.Max(notBefore, now + P3Duration.AutoAttackAfterAnAction);
            return;
        }
        if (now < notBefore || fight.Alexander.KeepsItsFacing || fight.Alexander.Target is not { } target || !target.IsAlive()) return;
        if (TeaParty.Apart(alexander.Position, target.Position) > alexander.HitboxRadius + P3Rules.AutoAttackReachPastHisHitbox) return;
        alexander.Cast(TeaP3Actions.AutoAttack, target);
        notBefore = now + P3Duration.AutoAttackEvery;
    }
}
