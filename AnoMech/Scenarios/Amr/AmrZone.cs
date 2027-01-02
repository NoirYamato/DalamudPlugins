using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;

namespace AnoMech.Scenarios.Amr;

public static class AmrZone
{
    private const string Name = "Another Mount Rokkon";
    private const uint SavageTerritory = 1156;
    private const int MapEffectSlots = 62;
    private const byte Gloom = 17;
    private const ushort Bgm = 974;

    public static readonly BossRoom ShishiosRoom = new()
    {
        Name = Name,
        Room = "Shishio",
        TerritoryId = SavageTerritory,
        Origin = new Vector3(0f, 0f, -100f),
        Arena = new SquareArena(20f),
        Map = 851,
        Portal = 9903884,
        Helpers = 32,
        MapEffectSlots = MapEffectSlots,
        // Party finder marks nothing here.
        WaymarkPresets = [new WaymarkLayout("None", [])],
    };

    public static readonly IPhase Shishio = new Phase(ShishiosRoom, "", Gloom, Bgm);

    public static readonly BossRoom GoraisRoom = new()
    {
        Name = Name,
        Room = "Gorai",
        TerritoryId = SavageTerritory,
        Origin = new Vector3(300f, 7f, -120f),
        Arena = new SquareArena(20f),
        EdgeKills = false,
        Map = 852,
        Portal = 9903943,
        Helpers = 32,
        MapEffectSlots = MapEffectSlots,
        WaymarkPresets =
        [
            new WaymarkLayout("Party finder",
            [
                new(WaymarkSlot.A,     new Vector3( -0.4f, 0f, -23.0f)),
                new(WaymarkSlot.B,     new Vector3( 18.9f, 0f,  -0.1f)),
                new(WaymarkSlot.C,     new Vector3(  0.2f, 0f,  19.4f)),
                new(WaymarkSlot.D,     new Vector3(-23.0f, 0f,  -4.4f)),
                new(WaymarkSlot.One,   new Vector3( 22.3f, 0f, -21.6f)),
                new(WaymarkSlot.Two,   new Vector3( 19.2f, 0f,  19.3f)),
                new(WaymarkSlot.Three, new Vector3(-22.0f, 0f, -21.3f)),
                new(WaymarkSlot.Four,  new Vector3(-18.3f, 0f,  19.1f)),
            ]),
        ],
    };

    public static readonly IPhase Gorai = new Phase(GoraisRoom, "", Gloom, Bgm);

    public static readonly BossRoom MokosRoom = new()
    {
        Name = Name,
        Room = "Moko",
        TerritoryId = SavageTerritory,
        Origin = new Vector3(-200f, -195f, 0f),
        Arena = new SquareArena(20f),
        Map = 853,
        Helpers = 32,
        MapEffectSlots = MapEffectSlots,
        WaymarkPresets =
        [
            new WaymarkLayout("Party finder",
            [
                new(WaymarkSlot.A,     new Vector3(  0.2f, 0f, -18.5f)),
                new(WaymarkSlot.B,     new Vector3( 18.8f, 0f,  -0.2f)),
                new(WaymarkSlot.C,     new Vector3(  0.1f, 0f,  18.5f)),
                new(WaymarkSlot.D,     new Vector3(-18.9f, 0f,  -0.1f)),
                new(WaymarkSlot.One,   new Vector3( -0.1f, 0f, -11.8f)),
                new(WaymarkSlot.Two,   new Vector3( 12.5f, 0f,   0.0f)),
                new(WaymarkSlot.Three, new Vector3(  0.0f, 0f,  11.8f)),
                new(WaymarkSlot.Four,  new Vector3(-12.6f, 0f,   0.0f)),
            ]),
        ],
    };

    public static readonly IPhase Moko = new Phase(MokosRoom, "", Gloom, Bgm);
}
