using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob;

// Twintania's twisters: each drops under a player where it stands and, once armed, goes off under the first player to
// touch it; anyone still on theirs goes up with it as it arms. One nobody touches is gone 6.85 s after it drops.
// UNVERIFIED: the EObjs' Arg2.
public sealed class UcobTwisters
{
    public const float ArmedAfter = 0.75f;
    public const float LastsFor = 6.85f;
    private const float BotsKeepClear = 0.6f;
    private const uint Arg2Base = 0x40;

    private sealed class Twister(Vector3 at, float armedAt, float goneAt, SimEventObject? visual)
    {
        public Vector3 At { get; } = at;
        public float ArmedAt { get; } = armedAt;
        public float GoneAt { get; } = goneAt;
        public SimEventObject? Visual { get; } = visual;
        public IObstacle? Obstacle { get; set; }
        public bool Spent { get; set; }
    }

    private readonly List<Twister> twisters = [];
    private uint dropped;

    // Where each twister still on the floor stands.
    public IEnumerable<Vector3> Live => twisters.Where(twister => !twister.Spent).Select(twister => twister.At);

    public void Drop(SimWorld world, IEnumerable<SimCharacter> under)
    {
        var now = world.Events.Elapsed;
        foreach (var member in under.Where(member => member.IsAlive()))
        {
            var at = member.Position with { Y = 0f };
            var visual = world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = EObjId.Twister,
                Placement = new Placement(at, 0f),
                EventId = DirectorEventId,
                TargetableStatus = 5,
                Arg2 = (Arg2Base + dropped++ % 0x20) << 16 | 3,
            });
            twisters.Add(new Twister(at, now + ArmedAfter, now + LastsFor, visual));
        }
    }

    // Spent twisters go; an armed one goes off under the nearest player touching it. Bots steer round armed ones.
    public void Tick(SimWorld world, SimEnemy? caster)
    {
        if (twisters.Count == 0) return;
        var now = world.Events.Elapsed;
        foreach (var twister in twisters)
        {
            if (now >= twister.GoneAt)
            {
                Remove(world, twister);
                continue;
            }
            if (now < twister.ArmedAt) continue;
            twister.Obstacle ??= world.Obstacles.Add(new CircleObstacle(new Vector2(twister.At.X, twister.At.Z), Geometry.TwisterTouch + BotsKeepClear));
            var toucher = world.Party.ActiveMembers()
                .Where(member => member.IsAlive() && Distance(member.Position, twister.At) <= Geometry.TwisterTouch)
                .MinBy(member => Distance(member.Position, twister.At));
            if (toucher is null) continue;
            Remove(world, twister);
            caster?.CastFromHelper(Actions.TwisterSetOff, toucher, new Placement(twister.At, 0f));
        }
        twisters.RemoveAll(twister => twister.Spent);
    }

    private static void Remove(SimWorld world, Twister twister)
    {
        twister.Spent = true;
        twister.Visual?.Despawn();
        if (twister.Obstacle is { } obstacle) world.Obstacles.Remove(obstacle);
    }

    private static float Distance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
}
