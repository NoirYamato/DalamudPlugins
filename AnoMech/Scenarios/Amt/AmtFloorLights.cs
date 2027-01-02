using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amt;

// What lights up over one of these floors at its time: the edge in each of the three rooms and the Swordmaster's lava. Each is
// an event object that lies in the middle from the run's start and changes by its timeline.
internal static class AmtFloorLights
{
    // The states, and the bit whose timeline takes an object to each.
    // UNVERIFIED: that the edges get the lava's beat; their files name the same states.
    private const ushort IsLit = 1, IsOut = 4;
    private const uint LightsUp = 2, GoesOut = 8;

    // One that is lit by the run's start is spawned lit: a beat sent before the client has an object's shared group, about a
    // second after the spawn, is lost.
    public static void LightsTheFloor(this SimWorld world, PhaseClock clock, uint eObjId, float from, float until = float.PositiveInfinity)
    {
        SimEventObject? light = null;
        var startsAs = clock.StartsAt > from ? IsLit : IsOut;
        world.Events.Add(0f, () => light = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = eObjId,
            Placement = new Placement(Vector3.Zero, 0f),
            TimelineState = startsAs,
        }));
        clock.Add(from, () => light?.PlayBeat(IsLit, LightsUp));
        clock.Add(until, () => light?.PlayBeat(IsOut, GoesOut));
    }
}
