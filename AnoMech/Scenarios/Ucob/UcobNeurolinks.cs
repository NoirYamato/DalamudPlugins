using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Scenarios.Ucob;

// The neurolinks Twintania leaves where she stands at each of her phase's thresholds. They stay for the rest of the
// fight, and whoever stands in one holds the Neurolink status. UNVERIFIED: the EObjs' Arg2.
public sealed class UcobNeurolinks
{
    private const uint Arg2Base = 0x60;

    private readonly List<Vector3> spots = [];

    public IReadOnlyList<Vector3> Spots => spots;

    public void Spawn(SimWorld world, Vector3 at)
    {
        var spot = at with { Y = 0f };
        world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.Neurolink,
            Placement = new Placement(spot, 0f),
            EventId = DirectorEventId,
            TargetableStatus = 5,
            Arg2 = (Arg2Base + (uint)spots.Count) << 16 | 3,
        });
        spots.Add(spot);
    }

    public bool Inside(Vector3 position)
        => spots.Any(spot => Vector2.Distance(Flat(spot), Flat(position)) <= Geometry.NeurolinkRadius);

    // The status on whoever stands in one, and off whoever left.
    public void Tick(SimWorld world)
    {
        if (spots.Count == 0) return;
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList())
        {
            var inside = Inside(member.Position);
            var holds = member.HasStatus(StatusId.Neurolink);
            if (inside && !holds) member.AddStatus(StatusId.Neurolink);
            else if (!inside && holds) member.RemoveStatus(StatusId.Neurolink);
        }
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
