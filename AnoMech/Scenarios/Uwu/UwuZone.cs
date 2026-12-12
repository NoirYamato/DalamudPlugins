using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu;

// The primals get a "P<n>" menu prefix.
public sealed class UwuZone : IZone
{
    public static readonly UwuZone Instance = new();
    // Each primal uses its trial arena's weather; Ultimania is Ultima's. UNVERIFIED: the primals' weathers.
    private const byte GalesWeather = 28;
    private const byte HeatWavesWeather = 26;
    private const byte EruptionsWeather = 29;
    public const ushort GarudasTrack = 544;
    // Ifrit's starts after his Hellfire.
    public const ushort IfritsTrack = 545;
    public static readonly Phase Garuda = new(Instance, "P1", GalesWeather, GarudasTrack, init: SpawnTitanArenas);
    public static readonly Phase Ifrit = new(Instance, "P2", HeatWavesWeather, GarudasTrack, init: SpawnTitanArenas);
    public static readonly Phase Titan = new(Instance, "P3", EruptionsWeather, 546, init: SpawnTitanArenas);
    public static readonly Phase Ultima = new(Instance, "", 95, 547, init: SpawnUltimaArenas);
    // Titan's track plays on until Lahabrea leaves.
    public static readonly Phase UltimaWeapon = new(Instance, "P4", 95, 546, init: SpawnUltimaArenas);

    // Titan's yellow ring; it shows up and shrinks on his jumps.
    public SimEventObject? TitanArena { get; private set; }
    public List<SimEventObject?> ArenasSwitchedAfterTitan { get; } = [];

    public string Name => "The Weapon's Refrain";
    public uint TerritoryId => 777;
    public Vector3 Origin => new(100f, 0f, 100f);

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
        [
            new WaymarkLayout("LPDU v2.0", UwuConstants.LpduWaymarks),
            new WaymarkLayout("Standard", UwuConstants.StandardWaymarks),
            new WaymarkLayout("Naur", UwuConstants.NaurWaymarks),
        ];

    public DutyInitData DutyInitData => UwuReplayData.DutyInitData;

    public void Run(SimWorld world)
    {
        world.EnforceArenaBoundary(new CircleArena(UwuConstants.Geometry.ArenaRadius));
        world.StopNpcKnockbacksAt(UwuConstants.Geometry.NpcKnockbackStopRadius);
    }

    // Also the primals' before Titan's: the states the arena has from zone-in until his phase ends.
    private static void SpawnTitanArenas(SimWorld world)
    {
        Instance.TitanArena = SpawnArenaEObj(world, UwuConstants.ArenaLayout.Titan);
        SpawnArenaEObj(world, UwuConstants.ArenaLayout.Static);
        Instance.ArenasSwitchedAfterTitan.Clear();
        foreach (var layout in UwuConstants.ArenaLayout.SwitchedAfterTitan)
            Instance.ArenasSwitchedAfterTitan.Add(SpawnArenaEObj(world, layout));
    }

    // The same SharedGroups as Titan's, in the states his phase leaves them.
    private static void SpawnUltimaArenas(SimWorld world)
    {
        SpawnArenaEObj(world, UwuConstants.ArenaLayout.Titan);
        SpawnArenaEObj(world, UwuConstants.ArenaLayout.Static);
        foreach (var layout in UwuConstants.ArenaLayout.SwitchedAfterTitan) SpawnArenaEObj(world, layout, timelineState: 1);
    }

    private static SimEventObject? SpawnArenaEObj(SimWorld world, (uint Layout, uint Gimmick) layout, ushort timelineState = 4)
        => world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = UwuConstants.EObjId.Arena,
            Placement = new Placement(Vector3.Zero, 0f),
            TargetableStatus = 5,
            LayoutId = layout.Layout,
            GimmickId = layout.Gimmick,
            TimelineState = timelineState,
        });
}
