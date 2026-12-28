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
    // Each primal uses its trial arena's weather (Gales, Heat Waves, Eruptions); Ultimania is Ultima's. UNVERIFIED: the
    // primals' weathers.
    public const byte GarudasWeather = 28;
    public const byte IfritsWeather = 26;
    public const byte TitansWeather = 29;
    public const ushort GarudasTrack = 544;
    public const ushort IfritsTrack = 545;
    public const ushort TitansTrack = 546;
    // The ring of fire round the arena after Titan's fall, and the sky behind the gold `UwuUtils.UpdateArena` brings.
    public const byte RingOfFireWeather = 25;
    public const byte UltimasWeather = 95;
    // The director's value from zone-in until Ultima wakes, with the stone floor and its gold hidden. UNVERIFIED in game:
    // that it hides them again.
    private const byte UltimasFloorHidden = 0x40;
    public const ushort LahabreasTrack = 569;
    public const ushort UltimasTrack = 547;
    // Ifrit's and Titan's phases open in the arena and track the primal before left, which turn to their own as their
    // first raidwide ends (`TurnTo`).
    public static readonly Phase Garuda = new(Instance, "P1", GarudasWeather, GarudasTrack, init: SpawnTitanArenas);
    public static readonly Phase Ifrit = new(Instance, "P2", GarudasWeather, GarudasTrack, init: SpawnTitanArenas);
    public static readonly Phase Titan = new(Instance, "P3", IfritsWeather, IfritsTrack, init: SpawnTitanArenas);
    // Upstream's Titan Gaols (off the menu) opens mid-phase, in his own arena.
    public static readonly Phase TitanGaols = new(Instance, "P3", TitansWeather, TitansTrack, init: SpawnTitanArenas);
    public static readonly Phase Ultima = new(Instance, "", 95, 547, init: SpawnUltimaArenas);
    // Retail turns to these 3 s into the phase, just before Freefire.
    public static readonly Phase UltimaWeapon = new(Instance, "P4", RingOfFireWeather, LahabreasTrack, init: SpawnUltimaArenas);

    // The arena and the track turn together to a primal's own. The track's time is the logs'; ACT logs no weather, so
    // that the arena turns with it is from the fight as played (UNVERIFIED to the frame), with the default fade.
    public static void TurnTo(SimWorld world, byte weather, ushort track)
    {
        world.Map.SetWeather(weather);
        world.SwitchBgm(track);
    }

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
        TakeOffWhatUltimaLeft(world);
    }

    // The zone outlives a run, and retail's reset takes both off.
    private static void TakeOffWhatUltimaLeft(SimWorld world)
    {
        new UwuUtils(world).UpdateArena(UltimasFloorHidden);
        world.Map.DirectorUpdate(UwuConstants.UltimaAether.Category, UwuConstants.UltimaAether.Row, UwuConstants.UltimaAether.Gone);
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
