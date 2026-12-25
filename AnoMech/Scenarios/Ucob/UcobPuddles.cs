using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Scenarios.Ucob;

// Lingering puddles that burn whoever stands in one, from `BurnsAfter` after a puddle shows: the status lands as a player
// walks in, and kills `KillsAfter` later, anywhere if `NoWayOut`, else if the player is still in a puddle. Bots keep
// clear of each as an obstacle.
public sealed class UcobPuddles(UcobPuddles.Kind kind)
{
    public sealed record Kind(uint EObjId, float Radius, float Lasts, ushort StatusId, float StatusFor, float KillsAfter, uint Arg2Base, string Death,
        float BurnsAfter = 0f, bool NoWayOut = false);

    private const float BotsKeepClear = 0.6f;

    private sealed class Puddle(Vector3 at, float burnsFrom, float goneAt, SimEventObject? visual, IObstacle obstacle)
    {
        public Vector3 At { get; } = at;
        public float BurnsFrom { get; } = burnsFrom;
        public float GoneAt { get; } = goneAt;
        public SimEventObject? Visual { get; } = visual;
        public IObstacle Obstacle { get; } = obstacle;
    }

    private readonly List<Puddle> puddles = [];
    private readonly Dictionary<SimCharacter, float> burningSince = [];
    private uint shown;

    public IEnumerable<Vector3> Puddles => puddles.Select(puddle => puddle.At);

    public void Show(SimWorld world, Vector3 at)
    {
        var spot = at with { Y = 0f };
        var visual = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = kind.EObjId,
            Placement = new Placement(spot, 0f),
            EventId = DirectorEventId,
            TargetableStatus = 5,
            Arg2 = (kind.Arg2Base + shown++ % 0x30) << 16 | 3,
        });
        var obstacle = world.Obstacles.Add(new CircleObstacle(new Vector2(spot.X, spot.Z), kind.Radius + BotsKeepClear));
        var now = world.Events.Elapsed;
        puddles.Add(new Puddle(spot, now + kind.BurnsAfter, now + kind.Lasts, visual, obstacle));
    }

    public bool InAPuddle(Vector3 position) => puddles.Any(puddle => Covers(puddle, position));

    private bool Burning(Vector3 position, float now) => puddles.Any(puddle => now >= puddle.BurnsFrom && Covers(puddle, position));

    private bool Covers(Puddle puddle, Vector3 position)
        => Vector2.Distance(new Vector2(puddle.At.X, puddle.At.Z), new Vector2(position.X, position.Z)) <= kind.Radius;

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
            var burning = Burning(member.Position, now);
            if (!burningSince.TryGetValue(member, out var since))
            {
                if (!burning) continue;
                burningSince[member] = now;
                member.AddStatus(kind.StatusId, kind.StatusFor);
            }
            else if (!burning && !kind.NoWayOut)
            {
                burningSince.Remove(member);
            }
            else if (now - since >= kind.KillsAfter)
            {
                burningSince.Remove(member);
                member.DieOfStatus(kind.StatusId, kind.Death);
            }
        }
    }
}
