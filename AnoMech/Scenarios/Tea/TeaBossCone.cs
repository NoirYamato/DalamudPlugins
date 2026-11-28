using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea;

// A boss's cone fired at a player: from the boss's own spot, turned to that player as it goes out. Whom it goes at and
// when are the phase's, and what the cone does is its action's own: P2 fires Brute Justice's Flarethrower after its bar
// at the closest as the bar ends. Each shot is a self-cast, so the engine lays it from the boss's spot along the facing
// it is given, and its ActionEffect sets the boss's animation lock to the cone's own Cast.AnimationLock, whatever it had
// left: the hold after each shot is the cone's to give. A boss with no target, or one that can't be targeted, fires the
// same.
public sealed class TeaBossCone(SimWorld world, TeaBoss boss)
{
    // The living member nearest the boss's centre; ties in seat order. None while nobody lives.
    public SimCharacter? Closest() => ClosestN(1).FirstOrDefault();

    // The `count` living members nearest the boss's centre, nearest first, ties in seat order; fewer when fewer live.
    public IReadOnlyList<SimCharacter> ClosestN(int count)
    {
        var centre = boss.Position();
        return world.Party.ActiveMembers().OrderBy(member => TeaParty.Apart(member.Position, centre)).Take(Math.Max(0, count)).ToList();
    }

    // Turns the boss to `at` and casts `cone` on itself along that facing: the shot as it goes out, or null with the boss
    // dead or gone. The caller times it, and turns the boss ahead of it for its model.
    public TeaBossConeShot? Fire(EnemyAction cone, Vector3 at)
    {
        if (boss.Enemy is not { IsActive: true } enemy || !enemy.IsAlive()) return null;
        if (TeaParty.Apart(enemy.Position, at) >= 0.01f) enemy.SetPosition(enemy.Placement().Face(at));
        var from = enemy.Placement();
        var reach = Natives.Data.Action(cone.ActionId) is { } row
            ? row.EffectRange + (row.CastType.AddsCasterHitbox() ? enemy.HitboxRadius : 0f)
            : 0f;
        enemy.Cast(cone);
        return new TeaBossConeShot(from, cone.Area.Size ?? MathF.PI / 6f, reach);
    }
}

// One cone as it went out: from where and along which facing, how wide either side and how far, as the engine reads it.
public sealed record TeaBossConeShot(Placement From, float HalfAngle, float Reach)
{
    // A player's centre in it, as the engine reads one: within the reach and the half-angle, or on its apex.
    public bool Covers(Vector3 point)
    {
        var (dx, dz) = (point.X - From.Position.X, point.Z - From.Position.Z);
        var apart = MathF.Sqrt(dx * dx + dz * dz);
        if (apart > Reach) return false;
        if (apart < 0.01f) return true;
        return (dx * MathF.Sin(From.Rotation) + dz * MathF.Cos(From.Rotation)) / apart >= MathF.Cos(HalfAngle);
    }

    // An actor whose hitbox of `radius` round `centre` it takes, as the engine reads an NPC in an area: hit anywhere on
    // its hitbox, so within the half-angle and asin(radius / its distance) more.
    public bool Reaches(Vector3 centre, float radius)
    {
        var (dx, dz) = (centre.X - From.Position.X, centre.Z - From.Position.Z);
        var apart = MathF.Sqrt(dx * dx + dz * dz);
        var ahead = dx * MathF.Sin(From.Rotation) + dz * MathF.Cos(From.Rotation);
        var aside = dx * MathF.Cos(From.Rotation) - dz * MathF.Sin(From.Rotation);
        var offItsFacing = MathF.Atan2(MathF.Abs(aside), ahead);
        var toItsEdge = offItsFacing - HalfAngle >= MathF.PI / 2f ? apart : apart * MathF.Sin(offItsFacing - HalfAngle);
        return MathF.Max(apart - Reach, toItsEdge) <= radius;
    }
}
