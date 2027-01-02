using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;

namespace AnoMech.Scenarios.Amt;

// In all three rooms the ground beyond the floor can be walked on until the first raidwide has gone off, and kills from then on.
public static class AmtZone
{
    private const string Name = "Another Merchant's Tale";
    private const uint Territory = 1317;
    private const int MapEffectSlots = 25;
    private const byte FairSkies = 2;
    private const ushort Bgm = 20246;

    public static readonly BossRoom DaryasRoom = new()
    {
        Name = Name,
        Room = "Darya",
        TerritoryId = Territory,
        Origin = new Vector3(375f, -29.5f, 530f),
        Arena = new SquareArena(20f),
        EdgeKills = false,
        Map = 1164,
        Portal = 12278538,
        Helpers = 35,
        MapEffectSlots = MapEffectSlots,
        WaymarkPresets =
        [
            new WaymarkLayout("Party finder",
            [
                new(WaymarkSlot.A,     new Vector3(  0f, 0f, -16f)),
                new(WaymarkSlot.B,     new Vector3( 16f, 0f,   0f)),
                new(WaymarkSlot.C,     new Vector3(  0f, 0f,  16f)),
                new(WaymarkSlot.D,     new Vector3(-16f, 0f,   0f)),
                new(WaymarkSlot.One,   new Vector3(-16f, 0f, -16f)),
                new(WaymarkSlot.Two,   new Vector3( 16f, 0f, -16f)),
                new(WaymarkSlot.Three, new Vector3( 16f, 0f,  16f)),
                new(WaymarkSlot.Four,  new Vector3(-16f, 0f,  16f)),
            ]),
        ],
    };

    public static readonly IPhase Darya = new Phase(DaryasRoom, "", FairSkies, Bgm);

    public static readonly BossRoom SwordmastersRoom = new()
    {
        Name = Name,
        Room = "Lone Swordmaster",
        TerritoryId = Territory,
        Origin = new Vector3(170f, -16f, -815f),
        Arena = new SquareArena(20f),
        EdgeKills = false,
        Map = 1165,
        Portal = 12278559,
        Helpers = 32,
        MapEffectSlots = MapEffectSlots,
        WaymarkPresets =
        [
            new WaymarkLayout("Party finder",
            [
                new(WaymarkSlot.A,     new Vector3( 0f, 0f,  -7f)),
                new(WaymarkSlot.C,     new Vector3( 0f, 0f,   7f)),
                new(WaymarkSlot.D,     new Vector3( 0f, 0f,   0f)),
                new(WaymarkSlot.One,   new Vector3(-7f, 0f, -15f)),
                new(WaymarkSlot.Two,   new Vector3( 7f, 0f, -15f)),
                new(WaymarkSlot.Three, new Vector3( 7f, 0f,  17f)),
                new(WaymarkSlot.Four,  new Vector3(-7f, 0f,  17f)),
            ]),
        ],
    };

    public static readonly IPhase Swordmaster = new Phase(SwordmastersRoom, "", FairSkies, Bgm);

    public static readonly BossRoom ParisRoom = new()
    {
        Name = Name,
        Room = "Pari of Plenty",
        TerritoryId = Territory,
        Origin = new Vector3(-760f, -54f, -805f),
        Arena = new SquareArena(20f),
        EdgeKills = false,
        Map = 1163,
        Helpers = 32,
        MapEffectSlots = MapEffectSlots,
        WaymarkPresets =
        [
            new WaymarkLayout("Party finder, Braindead",
            [
                new(WaymarkSlot.A,     new Vector3(  0f, 0f, -15f)),
                new(WaymarkSlot.B,     new Vector3( 15f, 0f,   0f)),
                new(WaymarkSlot.C,     new Vector3(  0f, 0f,  15f)),
                new(WaymarkSlot.D,     new Vector3(-15f, 0f,   0f)),
                new(WaymarkSlot.One,   new Vector3( 15f, 0f, -15f)),
                new(WaymarkSlot.Two,   new Vector3( 15f, 0f,  15f)),
                new(WaymarkSlot.Three, new Vector3(-15f, 0f,  15f)),
                new(WaymarkSlot.Four,  new Vector3(-15f, 0f, -15f)),
            ]),
            new WaymarkLayout("Party finder, corner puddles",
            [
                new(WaymarkSlot.A,     new Vector3(  0f, 0f, -10f)),
                new(WaymarkSlot.B,     new Vector3( 10f, 0f,   0f)),
                new(WaymarkSlot.C,     new Vector3(  0f, 0f,  10f)),
                new(WaymarkSlot.D,     new Vector3(-10f, 0f,   0f)),
                new(WaymarkSlot.One,   new Vector3( -9f, 0f, -19f)),
                new(WaymarkSlot.Two,   new Vector3(  9f, 0f, -19f)),
                new(WaymarkSlot.Three, new Vector3(  9f, 0f,  19f)),
                new(WaymarkSlot.Four,  new Vector3( -9f, 0f,  19f)),
            ]),
        ],
    };

    public static readonly IPhase Pari = new Phase(ParisRoom, "", FairSkies, Bgm);
}
