using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob;

// Twintania's Liquid Hell: each drop hits its target, and a burning puddle shows where it stood a second later. Anyone
// standing in a puddle takes Burns and dies of it if still in it a second later. UNVERIFIED: how long a puddle lasts,
// that Burns kills after a second, and the EObjs' Arg2.
public sealed class UcobLiquidHell
{
    public const float PuddleAfter = 1.0f;
    public const float PuddleLasts = 20f;
    private const float BurnsKillsAfter = 1.0f;
    private const float BurnsDuration = 15f;
    private const float BotsKeepClear = 0.6f;
    private const uint Arg2Base = 0x10;

    private sealed class Puddle(Vector3 at, float goneAt, SimEventObject? visual, IObstacle obstacle)
    {
        public Vector3 At { get; } = at;
        public float GoneAt { get; } = goneAt;
        public SimEventObject? Visual { get; } = visual;
        public IObstacle Obstacle { get; } = obstacle;
    }

    private readonly List<Puddle> puddles = [];
    private readonly Dictionary<SimCharacter, float> burningSince = [];
    private uint dropped;

    public IEnumerable<Vector3> Puddles => puddles.Select(puddle => puddle.At);

    public void Drop(SimWorld world, SimEnemy twintania, SimCharacter target)
    {
        twintania.Cast(Actions.LiquidHell, target);
        var at = target.Position with { Y = 0f };
        world.Events.Add(PuddleAfter, () => Show(world, at));
    }

    private void Show(SimWorld world, Vector3 at)
    {
        var visual = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.LiquidHell,
            Placement = new Placement(at, 0f),
            EventId = DirectorEventId,
            TargetableStatus = 5,
            Arg2 = (Arg2Base + dropped++ % 0x30) << 16 | 3,
        });
        var obstacle = world.Obstacles.Add(new CircleObstacle(new Vector2(at.X, at.Z), Geometry.LiquidHellPuddleRadius + BotsKeepClear));
        puddles.Add(new Puddle(at, world.Events.Elapsed + PuddleLasts, visual, obstacle));
    }

    public bool InAPuddle(Vector3 position)
        => puddles.Any(puddle => Vector2.Distance(new Vector2(puddle.At.X, puddle.At.Z), new Vector2(position.X, position.Z)) <= Geometry.LiquidHellPuddleRadius);

    public void Tick(SimWorld world)
    {
        if (puddles.Count == 0 && burningSince.Count == 0) return;
        var now = world.Events.Elapsed;
        foreach (var puddle in puddles.Where(puddle => now >= puddle.GoneAt).ToList())
        {
            puddle.Visual?.Despawn();
            world.Obstacles.Remove(puddle.Obstacle);
            puddles.Remove(puddle);
        }
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList())
        {
            if (!InAPuddle(member.Position))
            {
                burningSince.Remove(member);
                continue;
            }
            if (!burningSince.TryGetValue(member, out var since))
            {
                burningSince[member] = now;
                member.AddStatus(StatusId.Burns, BurnsDuration);
            }
            else if (now - since >= BurnsKillsAfter)
            {
                burningSince.Remove(member);
                member.DieOfStatus(StatusId.Burns, "stood in a Liquid Hell puddle");
            }
        }
    }
}
