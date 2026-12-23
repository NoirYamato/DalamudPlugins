using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr;

public sealed class DsrZone : IZone
{
    public static readonly DsrZone Instance = new();
    internal const string PastTheEdge = "Went past the arena's edge.";

    // The weather picks the arena: every phase's floor is in the one layout, each in an OB set shown
    // only under its own weathers. 66 shows P3's square r1fz_e00 floor.
    public static readonly Phase P1 = new(Instance, "P1", DsrConstants.WeatherId.TheVault, DsrConstants.BgmId.DragonsongPrelude,
        init: world => world.EnforceArenaBoundary(new SquareArena(DsrConstants.Geometry.ArenaHalfWidth), PastTheEdge),
        defaultWaymarks: VaultWaymarks);
    public static readonly Phase P2 = new(Instance, "P2", DsrConstants.WeatherId.ThordansSphere, DsrConstants.BgmId.KnightsOfTheRound,
        init: world => world.EnforceArenaBoundary(new CircleArena(DsrConstants.Geometry.ArenaRadius), PastTheEdge));
    public static readonly Phase P3 = new(Instance, "P3", 66, DsrConstants.BgmId.Freefall,
        init: world => world.EnforceArenaBoundary(new SquareArena(DsrConstants.Geometry.ArenaHalfWidth), PastTheEdge));
    public static readonly Phase P4 = new(Instance, "P4", DsrConstants.WeatherId.TheEyes, DsrConstants.BgmId.TheEyes,
        init: world => world.EnforceArenaBoundary(new SquareArena(DsrConstants.Geometry.ArenaHalfWidth), PastTheEdge));
    public static readonly Phase Intermission = new(Instance, "Intermission", DsrConstants.WeatherId.TheVault, DsrConstants.BgmId.Rewind,
        init: world => world.EnforceArenaBoundary(new SquareArena(DsrConstants.Geometry.ArenaHalfWidth), PastTheEdge),
        defaultWaymarks: VaultWaymarks);
    public static readonly Phase P5 = new(Instance, "P5", 46, DsrConstants.BgmId.AlternativeEnd, init: world =>
    {
        world.EnforceArenaBoundary(new CircleArena(DsrConstants.Geometry.ArenaRadius), PastTheEdge);
        SpawnMeteorCircleMarks(world);
    }, arenaMapEffectOverrides: new Dictionary<byte, ushort> { [5] = 0x20 });
    public static readonly Phase P6 = new(Instance, "P6", 3, DsrConstants.BgmId.RevengeTwofold,
        init: world => world.EnforceArenaBoundary(new SquareArena(DsrConstants.Geometry.ArenaHalfWidth), PastTheEdge));
    public static readonly Phase P7 = new(Instance, "P7", 47, DsrConstants.BgmId.Dragonsong,
        init: world => world.EnforceArenaBoundary(new CircleArena(DsrConstants.Geometry.ArenaRadius), PastTheEdge));

    public string Name => "Dragonsong's Reprise";
    public uint TerritoryId => 968;
    public Vector3 Origin => new(100f, 0f, 100f);

    // LPDU re-places its markers after P1, whose own set the rewind's return to the Vault opens on too.
    private const int VaultWaymarks = 1;
    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
        [DsrLpdu.Waymarks, DsrLpdu.WaymarksP1, new WaymarkLayout("NAUR", DsrConstants.NaurWaymarks)];

    public DutyInitData DutyInitData => DsrReplayData.DutyInitData;

    // P5 lays the eight spots its Meteor Circles will drop on, 14y out, as it starts.
    private static void SpawnMeteorCircleMarks(SimWorld world)
    {
        uint[] layouts = [0x88AD57, 0x88AD4F, 0x88AD51, 0x88AD52, 0x88AD53, 0x88AD54, 0x88AD55, 0x88AD56];
        uint[] arg2Indices = [0x4F, 0x48, 0x49, 0x4A, 0x4B, 0x4C, 0x4D, 0x4E];
        foreach (var point in Direction.All)
            world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = DsrConstants.EObjId.MeteorCircleMark,
                Placement = point.Apply(new Placement(new Vector3(0f, 0f, -14f), 0f)),
                LayoutId = layouts[point.Index()],
                EventId = DsrConstants.DirectorEventId,
                TargetableStatus = 5,
                TimelineState = 4,
                Arg2 = arg2Indices[point.Index()] << 16 | 3,
            });
    }
}
