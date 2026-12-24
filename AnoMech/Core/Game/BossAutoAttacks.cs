using System;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game;

// A boss's auto-attacks at its target, which only show: no health is played. It swings every `every` seconds while it
// can be targeted and reaches its target. Its swing timer stands still from a cast's start until that cast goes off, so a cast
// pushes the next swing back by its own length; a swing that falls due waits out the animation lock of the action
// before it. A scripted animation holds the swing as long as the scenario says, or while a stance it names lasts, and
// the swing comes as the hold ends.
// UNVERIFIED: the reach past the primal's hitbox.
public sealed class BossAutoAttacks(SimWorld world, Func<SimEnemy?> boss, EnemyAction swing, float firstSwingAfter = BossAutoAttacks.Every, float every = BossAutoAttacks.Every)
{
    public const float Every = 3.04f;
    public const float ReachPastHitbox = 3.5f;

    private float left;
    private float lastTick;
    private float heldUntil = float.NegativeInfinity;
    private Func<bool>? heldWhile;
    private bool wasTargetable;
    private bool swungYet;
    private bool held;

    public void HoldUntil(float time) => heldUntil = MathF.Max(heldUntil, time);

    public void Hold(float seconds) => HoldUntil(world.Events.Elapsed + seconds);

    public void HoldWhile(Func<bool> stance) => heldWhile = stance;

    // For a boss that comes back with its next swing due rather than a whole beat away: call it as it turns targetable.
    public void SwingAsSoonAsHeCan()
    {
        wasTargetable = true;
        left = 0f;
    }

    public void Tick()
    {
        var now = world.Events.Elapsed;
        var passed = now - lastTick;
        lastTick = now;
        if (boss() is not { } enemy || !enemy.IsAlive() || !enemy.Targetable)
        {
            wasTargetable = false;
            return;
        }
        if (!wasTargetable)
        {
            wasTargetable = true;
            left = swungYet ? every : firstSwingAfter;
            return;
        }
        if (now < heldUntil || heldWhile?.Invoke() == true)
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
        left = every;
    }

    private static float Apart(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
}
