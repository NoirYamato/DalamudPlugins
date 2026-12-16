using System;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Scenarios.Tea;

// His auto-attacks at his target, which only show: no health is played. He swings on a beat while he can be targeted,
// faces his target and reaches it; a target out of reach (the march carries a tank 20 y off) holds the swing until the
// target is back. A bar of his own stops the beat where it stands: once its action lands the swing comes when what was
// left of the beat has run, and never sooner than a little after the landing. Ordained Capital Punishment holds his
// swings until Ordained Punishment lands, which starts the beat afresh, and his ability ahead of a Fate Projection or
// Temporal Interference ends them until he next turns targetable. How soon the first comes after he turns targetable
// is each turn's own (FirstSwingAfterTurningTargetable).
public sealed class TeaP4AutoAttacks(TeaP4PerfectAlexander fight)
{
    private float notBefore = float.PositiveInfinity;
    private float leftOfTheBeat = float.PositiveInfinity;
    private float? firstSwing;
    private bool wasTargetable, wasCasting, heldForPunishment;

    // The next time he turns targetable, his first swing comes this long after it; infinity holds it for his busters.
    public void FirstSwingAfterTurningTargetable(float after) => firstSwing = after;

    public void HoldUntilPunishment()
    {
        heldForPunishment = true;
        notBefore = leftOfTheBeat = float.PositiveInfinity;
    }

    // As Ordained Punishment's bar ends: the swing comes after its action lands.
    public void PunishmentLanded()
    {
        heldForPunishment = false;
        leftOfTheBeat = float.PositiveInfinity;
        notBefore = fight.World.Events.Elapsed + CastSpec.ActionEffectOffset + P4Duration.AutoAttackAfterPunishment;
    }

    public void Stop()
    {
        heldForPunishment = false;
        notBefore = leftOfTheBeat = float.PositiveInfinity;
    }

    public void Tick()
    {
        var now = fight.World.Events.Elapsed;
        if (fight.Alexander.Enemy is not { } alexander || !alexander.IsAlive() || !alexander.Targetable)
        {
            wasTargetable = wasCasting = false;
            return;
        }
        if (!wasTargetable)
        {
            heldForPunishment = false;
            leftOfTheBeat = float.PositiveInfinity;
            notBefore = now + (firstSwing ?? P4Duration.AutoAttackEvery);
            firstSwing = null;
        }
        wasTargetable = true;
        if (alexander.IsCasting)
        {
            if (!wasCasting) leftOfTheBeat = notBefore - now;
            wasCasting = true;
            return;
        }
        if (wasCasting)
        {
            wasCasting = false;
            if (!float.IsPositiveInfinity(leftOfTheBeat))
                notBefore = now + CastSpec.ActionEffectOffset + MathF.Max(P4Duration.AutoAttackAfterALanding, leftOfTheBeat);
        }
        if (heldForPunishment || now < notBefore || fight.Alexander.KeepsItsFacing || fight.Alexander.Target is not { } target || !target.IsAlive()) return;
        if (TeaParty.Apart(alexander.Position, target.Position) > P4Geometry.AlexandersHitbox + P4Rules.AutoAttackReachPastHisHitbox) return;
        alexander.Cast(TeaP4Actions.AutoAttack, target);
        notBefore = now + P4Duration.AutoAttackEvery;
    }
}
