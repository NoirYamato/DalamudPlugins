using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios;

// One arena of a four-player duty: a dungeon's boss room, or a Quantum fight's only one.
// UNVERIFIED for every room, until a replay of one is read: every map effect slot resting at 4, no spawn wall, and the
// party's spawn.
public sealed class BossRoom : IZone
{
    private const uint HelperBase = 9020;
    private const ushort RestingSlot = 4;
    private const uint DirectorMap = 0x8000001F;

    public required string Name { get; init; }
    public string? Room { get; init; }
    public ZoneKind Kind { get; init; } = ZoneKind.Criterion;
    public PartySeats Seats => PartySeats.Light;

    public required uint TerritoryId { get; init; }

    // The middle of the floor.
    public required Vector3 Origin { get; init; }
    public required IArenaShape Arena { get; init; }

    // False for a floor whose edge does less than kill, which its fight then plays itself.
    public bool EdgeKills { get; init; } = true;

    // The Map sheet's row for the room; null for a duty without maps.
    public uint? Map { get; init; }

    public required int Helpers { get; init; }

    // The territory's, all its rooms together: ContentDirectorManagedSG's sub-rows.
    public required int MapEffectSlots { get; init; }

    // None in a dungeon's last room.
    public uint? Portal { get; init; }

    // From Origin, to the south.
    public float SpawnDistance { get; init; } = 13f;

    public required IReadOnlyList<WaymarkLayout> WaymarkPresets { get; init; }

    public DutyInitData DutyInitData => field ??= new DutyInitData(
        EntranceBarrier: null,
        PlayerSpawn: Origin + new Vector3(0f, 0f, SpawnDistance),
        HelperPool: new HelperPool(HelperBase, Helpers),
        MapEffectSnapshot: Enumerable.Repeat(RestingSlot, MapEffectSlots).ToArray(),
        Rsv: [],
        Rsf: []);

    public void Run(SimWorld world)
    {
        if (EdgeKills) world.EnforceArenaBoundary(Arena);
        if (Map is { } map) world.Map.DirectorUpdate(DirectorMap, map);
    }
}
