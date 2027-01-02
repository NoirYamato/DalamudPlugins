using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Scenarios.Ass.ZelessGah;

namespace AnoMech.Scenarios.Ass;

public static class AssZone
{
    private const string Name = "Another Sil'dihn Subterrane";
    private const uint SavageTerritory = 1076;
    private const int MapEffectSlots = 5;

    public static readonly BossRoom SilkiesRoom = new()
    {
        Name = Name,
        Room = "Silkie",
        TerritoryId = SavageTerritory,
        Origin = new Vector3(-335f, 471f, -155f),
        Arena = new SquareArena(20f),
        EdgeKills = false,
        Map = 804,
        Portal = 9349249,
        Helpers = 15,
        MapEffectSlots = MapEffectSlots,
        // Party finder marks nothing here.
        WaymarkPresets = [new WaymarkLayout("None", [])],
    };

    public static readonly IPhase Silkie = new Phase(SilkiesRoom, "", 2, 936);

    public static readonly BossRoom GladiatorsRoom = new()
    {
        Name = Name,
        Room = "Gladiator",
        TerritoryId = SavageTerritory,
        Origin = new Vector3(-35f, 521f, -271f),
        Arena = new SquareArena(20f),
        Map = 805,
        Portal = 9392045,
        Helpers = 18,
        MapEffectSlots = MapEffectSlots,
        // Party finder marks nothing here.
        WaymarkPresets = [new WaymarkLayout("None", [])],
    };

    public static readonly IPhase Gladiator = new Phase(GladiatorsRoom, "", 2, 936);

    public static readonly BossRoom ZelessGahsRoom = new()
    {
        Name = Name,
        Room = "Zeless Gah",
        TerritoryId = SavageTerritory,
        Origin = new Vector3(289f, 533f, -105f),
        Arena = new RectangleArena(15f, 20f),
        EdgeKills = false,
        Map = 806,
        Helpers = 32,
        MapEffectSlots = MapEffectSlots,
        WaymarkPresets =
        [
            new WaymarkLayout("Portals",
            [
                new(WaymarkSlot.A,     new Vector3(-7.20f, 0f,  -7.08f)),
                new(WaymarkSlot.C,     new Vector3( 8.03f, 0f,   7.15f)),
                new(WaymarkSlot.One,   new Vector3(-0.60f, 0f, -18.94f)),
                new(WaymarkSlot.Three, new Vector3( 0.02f, 0f,  18.41f)),
            ]),
        ],
    };

    public static readonly IPhase ZelessGah = new Phase(ZelessGahsRoom, "", 2, 936, arenaMapEffectOverrides: new Dictionary<byte, ushort> { [AssZelessGahConstants.MapEffect.Edge] = 1 });
}
