using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;

namespace AnoMech.Scenarios.Aai;

public static class AaiZone
{
    private const string Name = "Another Aloalo Island";
    private const uint SavageTerritory = 1180;
    private const int MapEffectSlots = 43;

    public static readonly BossRoom Lala = new()
    {
        Name = Name,
        Room = "Lala",
        TerritoryId = SavageTerritory,
        Origin = new Vector3(200f, -300f, 0f),
        Arena = new SquareArena(20f),
        Map = 876,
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
}
