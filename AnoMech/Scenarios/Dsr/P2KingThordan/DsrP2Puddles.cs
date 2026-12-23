using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// The fire Heavens' Stake leaves on the floor and the ice Hiemal Storm does. Whoever stands in one takes its Burns or its
// Frostbite: no death, but it fails the run. One per run.
public sealed class DsrP2Puddles(SimWorld world, DsrMistakes mistakes)
{
    // UNVERIFIED: how soon each hurts. The ice leaves long enough to walk out of what has just come up under one's own feet.
    private const float FireHurtsAfter = 1.4f;
    private const float IceHurtsAfter = 2.3f;
    private const float Lasts = 60f;
    private const float FadesFor = 3.2f;
    // UNVERIFIED: how long into its fading.
    private const float StillHurtsFor = 0.35f;

    private sealed record Puddle(SimEventObject Object, Vector3 Position, float HurtsFrom, ushort StatusId)
    {
        public float HurtsUntil { get; set; } = float.MaxValue;
    }

    private readonly List<Puddle> puddles = [];

    public void Fire(Vector3 at) => Open(at, P2EObjId.FirePuddle, P2StatusId.Burns, FireHurtsAfter);

    public void Ice(Vector3 at) => Open(at, P2EObjId.IcePuddle, P2StatusId.Frostbite, IceHurtsAfter);

    private void Open(Vector3 at, uint eventObject, ushort statusId, float hurtsAfter)
    {
        if (world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = eventObject,
                Placement = new Placement(at, 0f),
                EventId = DirectorEventId,
                TargetableStatus = 5,
                Arg2 = (0x50u + (uint)puddles.Count) << 16 | 3,
            }) is { } opened)
            puddles.Add(new Puddle(opened, at, world.Events.Elapsed + hurtsAfter, statusId));
    }

    public void FireFades() => Fade(P2StatusId.Burns);

    public void IceFades() => Fade(P2StatusId.Frostbite);

    private void Fade(ushort statusId)
    {
        foreach (var puddle in puddles.Where(puddle => puddle.StatusId == statusId))
        {
            puddle.HurtsUntil = world.Events.Elapsed + StillHurtsFor;
            puddle.Object.DirectorEObjMod(7);
            world.Events.Add(FadesFor, puddle.Object.Despawn);
        }
    }

    public void Tick()
    {
        var hurting = puddles.Where(puddle => world.Events.Elapsed >= puddle.HurtsFrom && world.Events.Elapsed < puddle.HurtsUntil).ToList();
        if (hurting.Count == 0) return;
        foreach (var kind in hurting.GroupBy(puddle => puddle.StatusId))
        {
            var caught = world.Party.ActiveMembers()
                .Where(member => member.IsAlive() && !member.HasStatus(kind.Key) && kind.Any(puddle => Apart(member.Position, puddle.Position) <= P2Geometry.PuddleRadius))
                .ToList();
            if (caught.Count == 0) continue;
            foreach (var member in caught) member.AddStatus(kind.Key, Lasts);
            mistakes.Tell(caught, kind.Key == P2StatusId.Burns
                ? "in the fire Heavens' Stake left on the floor"
                : "in the ice Hiemal Storm left on the floor; take it on the cardinal and leave at once");
        }
    }

    private static float Apart(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));
}
