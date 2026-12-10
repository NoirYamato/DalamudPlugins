using System;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Scenarios.Tea;

// His auto-attacks at his target, which only show: no health is played. He swings every few seconds while he can be
// targeted, faces his target and reaches it; a cast or ability of his own holds the next swing back until a little after
// it ends, and a target out of reach (the march carries a tank 20 y off) holds it until the target is back.
public sealed class TeaP4AutoAttacks(TeaP4PerfectAlexander fight)
{
    private float notBefore = float.PositiveInfinity;
    private bool wasTargetable;

    public void Tick()
    {
        var now = fight.World.Events.Elapsed;
        if (fight.Alexander.Enemy is not { } alexander || !alexander.IsAlive() || !alexander.Targetable)
        {
            wasTargetable = false;
            return;
        }
        if (!wasTargetable) notBefore = now + P4Duration.AutoAttackEvery;
        wasTargetable = true;
        if (alexander.IsCasting)
        {
            notBefore = MathF.Max(notBefore, now + P4Duration.AutoAttackAfterACast);
            return;
        }
        if (now < notBefore || fight.Alexander.KeepsItsFacing || fight.Alexander.Target is not { } target || !target.IsAlive()) return;
        if (TeaParty.Apart(alexander.Position, target.Position) > P4Geometry.AlexandersHitbox + P4Rules.AutoAttackReachPastHisHitbox) return;
        alexander.Cast(TeaP4Actions.AutoAttack, target);
        notBefore = now + P4Duration.AutoAttackEvery;
    }
}
