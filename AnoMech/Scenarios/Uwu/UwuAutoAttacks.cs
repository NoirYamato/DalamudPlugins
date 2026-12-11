using System;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu;

// A primal's auto-attacks at its target, which only show: no health is played. It swings every 3.04 s while it can be
// targeted and reaches its target. Its swing timer stands still from a cast's start until that cast goes off, so a cast
// pushes the next swing back by its own length; a swing that falls due waits out the animation lock of the action
// before it. A scripted animation holds the swing as long as the scenario says, and the swing comes as the hold ends.
// UNVERIFIED: the reach past the primal's hitbox.
public sealed class UwuAutoAttacks(SimWorld world, Func<SimEnemy?> primal, EnemyAction swing, float firstSwingAfter = UwuAutoAttacks.Every)
{
    public const float Every = 3.04f;
    public const float ReachPastHitbox = 3.5f;

    private float left;
    private float lastTick;
    private float heldUntil = float.NegativeInfinity;
    private bool wasTargetable;
    private bool swungYet;
    private bool held;

    public void HoldUntil(float time) => heldUntil = MathF.Max(heldUntil, time);

    public void Hold(float seconds) => HoldUntil(world.Events.Elapsed + seconds);

    public void Tick()
    {
        var now = world.Events.Elapsed;
        var passed = now - lastTick;
        lastTick = now;
        if (primal() is not { } enemy || !enemy.IsAlive() || !enemy.Targetable)
        {
            wasTargetable = false;
            return;
        }
        if (!wasTargetable)
        {
            wasTargetable = true;
            left = swungYet ? Every : firstSwingAfter;
            return;
        }
        if (now < heldUntil)
        {
            held = true;
            return;
        }
        if (held) left = 0f;
        held = false;
        if (float.IsPositiveInfinity(enemy.BusyFor)) return;
        left -= passed;
        if (left > 0f || enemy.AnimationLock || enemy.Target is not { } target || !target.IsAlive()) return;
        if (Apart(enemy.Position, target.Position) > enemy.HitboxRadius + ReachPastHitbox) return;
        enemy.Cast(swing, target);
        swungYet = true;
        left = Every;
    }

    private static float Apart(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
}
