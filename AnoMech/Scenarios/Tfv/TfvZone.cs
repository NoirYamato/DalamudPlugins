using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;

namespace AnoMech.Scenarios.Tfv;

public static class TfvZone
{
    // UNVERIFIED: that its edge kills.
    public static readonly BossRoom Instance = new()
    {
        Name = "The Final Verse (Quantum)",
        Kind = ZoneKind.Quantum,
        TerritoryId = 1311,
        Origin = new Vector3(-600f, 0f, -300f),
        Arena = new RectangleArena(20f, 15f),
        Helpers = 47,
        MapEffectSlots = 35,
        SpawnDistance = 10f,
        WaymarkPresets =
        [
            new WaymarkLayout("FAE uptime",
            [
                new(WaymarkSlot.A,     new Vector3( 16.00f, 0f,  -6.25f)),
                new(WaymarkSlot.B,     new Vector3( 10.00f, 0f,  13.50f)),
                new(WaymarkSlot.C,     new Vector3(-17.00f, 0f,   6.75f)),
                new(WaymarkSlot.D,     new Vector3(-10.00f, 0f, -13.50f)),
                new(WaymarkSlot.One,   new Vector3(  5.75f, 0f, -13.50f)),
                new(WaymarkSlot.Two,   new Vector3(  5.75f, 0f,  13.75f)),
                new(WaymarkSlot.Three, new Vector3( -5.50f, 0f,  13.75f)),
                new(WaymarkSlot.Four,  new Vector3( -5.50f, 0f, -13.50f)),
            ]),
            new WaymarkLayout("FAE safety",
            [
                new(WaymarkSlot.A,     new Vector3( 18.00f, 0f, -13.00f)),
                new(WaymarkSlot.B,     new Vector3(  8.00f, 0f,  -6.50f)),
                new(WaymarkSlot.C,     new Vector3(-10.00f, 0f,   0.00f)),
                new(WaymarkSlot.D,     new Vector3(-18.00f, 0f,  13.00f)),
                new(WaymarkSlot.One,   new Vector3(  5.75f, 0f, -13.50f)),
                new(WaymarkSlot.Two,   new Vector3(  5.75f, 0f,  13.75f)),
                new(WaymarkSlot.Three, new Vector3( -5.50f, 0f,  13.75f)),
                new(WaymarkSlot.Four,  new Vector3( -5.50f, 0f, -13.50f)),
            ]),
        ],
    };

    // UNVERIFIED: its weather, and that it has no track of its own.
    public static readonly IPhase Whole = new Phase(Instance, "", 171, 0);
}
