using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ucob;

public sealed class UcobZone : IZone
{
    public static readonly UcobZone Instance = new();
    // Each phase's arena is the level's sets for its weather, which fade in over about 2 s as it turns: Twintania's (2),
    // Nael's with the Dalamud overhead (21), Bahamut Prime's in space (30), Twintania and Nael's (31) and Golden
    // Bahamut's (32). ACT logs no weather, so when each turns is read off the music and the arena's objects around it
    // (UNVERIFIED to the second).
    public const byte TwintaniasWeather = 2;
    public const byte NaelsWeather = 21;
    public const byte BahamutPrimesWeather = 30;
    public const byte TwintaniaAndNaelsWeather = 31;
    public const byte GoldenBahamutsWeather = 32;

    // The duty's own music plays from the start (InstanceContent 30057's).
    public static readonly Phase P1 = new(Instance, "P1", TwintaniasWeather, 173);

    // Nael's: P1's arena and music until her director turns both (the scenario's `TurnTo`), and the wall kills.
    public static readonly Phase P2 = new(Instance, "P2", TwintaniasWeather, 173,
        init: world => world.EnforceArenaBoundary(new CircleArena(UcobConstants.Geometry.P2WallRadius), "knocked into the wall"));

    // Bahamut Prime's: his arena and music (238) from the transition, both turning about 4 s before Seventh Umbral Era
    // lands, under a second into the run, and the wall kills as in P2. UNVERIFIED: the wall's reach this phase.
    public static readonly Phase P3 = new(Instance, "P3", BahamutPrimesWeather, 238,
        init: world => world.EnforceArenaBoundary(new CircleArena(UcobConstants.Geometry.P2WallRadius), "knocked into the wall"));

    // Twintania and Nael together: their arena from about 10 s before the favour lands, with the Teraflare sky that
    // stands until Teraflare; P3's music (238) plays on (UNVERIFIED for P4), and the wall kills as in P2.
    public static readonly Phase P4 = new(Instance, "P4", TwintaniaAndNaelsWeather, 238,
        init: world =>
        {
            world.EnforceArenaBoundary(new CircleArena(UcobConstants.Geometry.P2WallRadius), "knocked into the wall");
            world.Events.Add(ArenaBeatAt, () => Instance.teraflareSky?.PlayBeat(4, 0x8));
        });

    // The arena and the music turn together.
    public static void TurnTo(SimWorld world, byte weather, ushort track)
    {
        world.Map.SetWeather(weather);
        world.SwitchBgm(track);
    }

    // The Dalamud's sword, which only Nael's arena shows, sinks in seven steps from Heavensfall's landing, each a pose and
    // its sinking animation, and stands in the last pose from then on. Bahamut Prime's Heavensfall plays the same steps
    // in his arena, where nothing shows them, so his phase sends none.
    private static readonly (float AfterHeavensfall, uint State, uint Mask)[] SwordSinks =
    [
        (-0.09f, 0x4, 0x8), (0.40f, 0x10, 0x20), (3.93f, 0x40, 0x80), (5.71f, 0x100, 0x200), (7.49f, 0x400, 0x800),
        (9.27f, 0x1000, 0x2000), (11.06f, 0x4000, 0x8000),
    ];

    // `heavensfallLands` is on the run's clock. The steps played before the run's start are one beat as it opens, the
    // last of them, which ends in its pose (UNVERIFIED that it shows the sword already sunk rather than sinking).
    public void SinkTheSword(SimWorld world, float heavensfallLands)
    {
        (float AfterHeavensfall, uint State, uint Mask)? sunk = null;
        foreach (var step in SwordSinks)
        {
            var at = heavensfallLands + step.AfterHeavensfall;
            if (at < ArenaBeatAt) sunk = step;
            else world.Events.Add(at, () => sword?.PlayBeat(step.State, step.Mask));
        }
        if (sunk is { } last) world.Events.Add(ArenaBeatAt, () => sword?.PlayBeat(last.State, last.Mask));
    }

    public static readonly Phase P5 = new(Instance, "P5", GoldenBahamutsWeather, 517,
        init: world =>
        {
            world.EnforceArenaBoundary(new CircleArena(UcobConstants.Geometry.P5ArenaRadius));
            world.Events.Add(ArenaBeatAt, () => Instance.p5Arena?.PlayBeat(4, 0x8));
        });

    // The arena's SharedGroups are bound to EObjs the server respawns on every wipe reset; unbound,
    // they keep the layout's pre-pull look (the barrier ring, no death wall). A beat only lands once
    // the SharedGroup has attached, about 1s after the spawn.
    private const uint ArenaEObjId = 2007457;
    private const float ArenaBeatAt = 1f;
    private SimEventObject? p5Arena;
    private SimEventObject? teraflareSky;
    private SimEventObject? sword;

    public string Name => "The Unending Coil of Bahamut";
    public uint TerritoryId => 733;
    public Vector3 Origin => new(0f, 0f, 0f);

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
    [
        new WaymarkLayout("Neurolinks + Dives", UcobConstants.NeurolinksAndDivesWaymarks),
        new WaymarkLayout("Aether Markers", UcobConstants.AetherWaymarks),
    ];

    public DutyInitData DutyInitData => UcobReplayData.DutyInitData;

    // The zone loads with its default (P1/P3) arena geometry rather than the Golden Bahamut
    // floor — dressing each phase correctly means switching whole native layout layers, which
    // needs engine support this codebase doesn't have yet. Known but not implemented here.
    //
    // TODO: Spotted issue with rendering, arena appears dependent on inn the sim starts in
    public void Run(SimWorld world)
    {
        var deathWall = SpawnArenaEObj(world, UcobConstants.ArenaLayoutId.DeathWall, 0x6BF5D1, 1);
        p5Arena = SpawnArenaEObj(world, UcobConstants.ArenaLayoutId.P5Arena, 0x6D0597, 1);
        teraflareSky = SpawnArenaEObj(world, UcobConstants.ArenaLayoutId.Piece1, 0x6D0616, 1);
        SpawnArenaEObj(world, UcobConstants.ArenaLayoutId.Piece2, 0x6B6DD9, 4);
        SpawnArenaEObj(world, UcobConstants.ArenaLayoutId.Piece3, 0x6B6DBB, 1);
        sword = SpawnArenaEObj(world, UcobConstants.ArenaLayoutId.Piece4, 0x6B6CB2, 1);
        world.Events.Add(ArenaBeatAt, () => deathWall?.PlayBeat(4, 0x8));
    }

    private static SimEventObject? SpawnArenaEObj(SimWorld world, uint layoutId, uint gimmickId, ushort timelineState)
        => world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = ArenaEObjId,
            Placement = new Placement(Vector3.Zero, 0f),
            TargetableStatus = 5,
            LayoutId = layoutId,
            GimmickId = gimmickId,
            TimelineState = timelineState,
        });
}
