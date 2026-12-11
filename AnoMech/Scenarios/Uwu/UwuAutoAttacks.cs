using System;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu;

// A primal's auto-attacks at its target, which only show: no health is played. It swings every 3.04 s while it can be
// targeted and reaches its target. Its own cast and the lock after it hold the next swing back, which then comes as soon
// as the lock ends; a scripted animation holds it as long as the scenario says.
// UNVERIFIED: the reach past the primal's hitbox.
public sealed class UwuAutoAttacks(SimWorld world, Func<SimEnemy?> primal, EnemyAction swing, float firstSwingAfter = UwuAutoAttacks.Every)
{
    public const float Every = 3.04f;
    public const float AfterTheLock = 0.2f;
    public const float ReachPastHitbox = 3.5f;

    private float notBefore = float.PositiveInfinity;
    private float heldUntil = float.NegativeInfinity;
    private bool wasTargetable;
    private bool wasLocked;
    private bool swungYet;

    public void HoldUntil(float time) => heldUntil = MathF.Max(heldUntil, time);

    public void Hold(float seconds) => HoldUntil(world.Events.Elapsed + seconds);

    public void Tick()
    {
        var now = world.Events.Elapsed;
        if (primal() is not { } enemy || !enemy.IsAlive() || !enemy.Targetable)
        {
            wasTargetable = false;
            return;
        }
        if (!wasTargetable) notBefore = now + (swungYet ? Every : firstSwingAfter);
        wasTargetable = true;
        if (enemy.AnimationLock)
        {
            wasLocked = true;
            return;
        }
        if (wasLocked) notBefore = MathF.Max(notBefore, now + AfterTheLock);
        wasLocked = false;
        if (now < notBefore || now < heldUntil || enemy.Target is not { } target || !target.IsAlive()) return;
        if (Apart(enemy.Position, target.Position) > enemy.HitboxRadius + ReachPastHitbox) return;
        enemy.Cast(swing, target);
        swungYet = true;
        notBefore = now + Every;
    }

    private static float Apart(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
}
