using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;

namespace AnoMech.Scenarios.Aai;

public static class AaiZone
{
    private const string Name = "Another Aloalo Island";
    private const uint SavageTerritory = 1180;
    private const int MapEffectSlots = 43;
    private const byte FairSkies = 2;
    private const ushort Bgm = 991;

    public static readonly BossRoom KetudukesRoom = new()
    {
        Name = Name,
        Room = "Ketuduke",
        TerritoryId = SavageTerritory,
        Origin = Vector3.Zero,
        Arena = new SquareArena(20f),
        Map = 875,
        Portal = 10092606,
        Helpers = 32,
        MapEffectSlots = MapEffectSlots,
        WaymarkPresets =
        [
            new WaymarkLayout("Party finder",
            [
                new(WaymarkSlot.A,     new Vector3(  0.0f, 0f, -10.7f)),
                new(WaymarkSlot.B,     new Vector3(  9.7f, 0f,  -0.5f)),
                new(WaymarkSlot.C,     new Vector3(  0.0f, 0f,   9.7f)),
                new(WaymarkSlot.D,     new Vector3( -9.9f, 0f,   0.1f)),
                new(WaymarkSlot.One,   new Vector3(  9.9f, 0f, -10.3f)),
                new(WaymarkSlot.Two,   new Vector3(  9.8f, 0f,  10.1f)),
                new(WaymarkSlot.Three, new Vector3(-10.0f, 0f,  10.1f)),
                new(WaymarkSlot.Four,  new Vector3(-10.0f, 0f, -10.2f)),
            ]),
        ],
    };

    public static readonly IPhase Ketuduke = new Phase(KetudukesRoom, "", FairSkies, Bgm);

    public static readonly BossRoom LalasRoom = new()
    {
        Name = Name,
        Room = "Lala",
        TerritoryId = SavageTerritory,
        Origin = new Vector3(200f, -300f, 0f),
        Arena = new SquareArena(20f),
        Map = 876,
        Portal = 10092635,
        Helpers = 33,
        MapEffectSlots = MapEffectSlots,
        WaymarkPresets =
        [
            new WaymarkLayout("Inner tiles",
            [
                new(WaymarkSlot.A, new Vector3( 0f, 0f, -8f)),
                new(WaymarkSlot.B, new Vector3( 8f, 0f,  0f)),
                new(WaymarkSlot.C, new Vector3( 0f, 0f,  8f)),
                new(WaymarkSlot.D, new Vector3(-8f, 0f,  0f)),
            ]),
        ],
    };

    public static readonly IPhase Lala = new Phase(LalasRoom, "", FairSkies, Bgm);

    public static readonly BossRoom StaticesRoom = new()
    {
        Name = Name,
        Room = "Statice",
        TerritoryId = SavageTerritory,
        Origin = new Vector3(-200f, -200f, 0f),
        Arena = new CircleArena(20f),
        Map = 877,
        Helpers = 32,
        MapEffectSlots = MapEffectSlots,
        WaymarkPresets =
        [
            new WaymarkLayout("Party finder",
            [
                new(WaymarkSlot.A,    new Vector3(  0.0f, 0f, -16.5f)),
                new(WaymarkSlot.B,    new Vector3( 13.7f, 0f, -12.1f)),
                new(WaymarkSlot.D,    new Vector3(-13.2f, 0f, -12.5f)),
                new(WaymarkSlot.Two,  new Vector3(-12.8f, 0f,  13.9f)),
                new(WaymarkSlot.Four, new Vector3( 12.5f, 0f,  13.5f)),
            ]),
        ],
    };

    public static readonly IPhase Statice = new Phase(StaticesRoom, "", FairSkies, Bgm);
}
