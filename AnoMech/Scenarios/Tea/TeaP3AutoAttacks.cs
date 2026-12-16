using System;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

// His auto-attacks at his target, which only show: no health is played. He swings every few seconds while he can be
// targeted, faces his target and reaches it, none sooner than a little after an action of his own lands, and none through
// a set of Divine Spears. How soon the first comes after he turns targetable is each warp-in's own
// (FirstSwingAfterTurningTargetable): after the stasis's, none before his first action. A formation of his, and Summon
// Alexander, end them until he next turns targetable.
public sealed class TeaP3AutoAttacks(TeaP3AlexanderPrime fight)
{
    private float notBefore = float.PositiveInfinity;
    private float? firstSwing;
    private bool wasTargetable;
    private bool waitsForHisFirstAction;

    public void FirstSwingAfterTurningTargetable(float after) => firstSwing = after;

    // An action of his lands `landsIn` from now.
    public void HisActionLands(float landsIn = 0f)
    {
        var after = fight.World.Events.Elapsed + landsIn + P3Duration.AutoAttackAfterAnAction;
        notBefore = waitsForHisFirstAction ? after : MathF.Max(notBefore, after);
        waitsForHisFirstAction = false;
    }

    public void HoldUntil(float time) => notBefore = MathF.Max(notBefore, time);

    public void Stop()
    {
        waitsForHisFirstAction = false;
        notBefore = float.PositiveInfinity;
    }

    public void Tick()
    {
        var now = fight.World.Events.Elapsed;
        if (fight.Alexander.Enemy is not { } alexander || !alexander.IsAlive() || !alexander.Targetable)
        {
            wasTargetable = false;
            return;
        }
        if (!wasTargetable)
        {
            var first = firstSwing ?? P3Duration.AutoAttackEvery;
            firstSwing = null;
            waitsForHisFirstAction = float.IsPositiveInfinity(first);
            notBefore = now + first;
        }
        wasTargetable = true;
        if (alexander.IsCasting)
        {
            notBefore = MathF.Max(notBefore, now + CastSpec.ActionEffectOffset + P3Duration.AutoAttackAfterAnAction);
            return;
        }
        if (now < notBefore || fight.Alexander.KeepsItsFacing || fight.Alexander.Target is not { } target || !target.IsAlive()) return;
        if (TeaParty.Apart(alexander.Position, target.Position) > alexander.HitboxRadius + P3Rules.AutoAttackReachPastHisHitbox) return;
        alexander.Cast(TeaP3Actions.AutoAttack, target);
        notBefore = now + P3Duration.AutoAttackEvery;
    }
}
