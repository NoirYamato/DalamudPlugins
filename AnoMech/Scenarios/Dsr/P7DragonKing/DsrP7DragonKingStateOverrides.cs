using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

namespace AnoMech.Scenarios.Dsr.P7DragonKing;

// The way the tanks have him face from the first Akh Morn on; he faces north until then either way.
public enum DsrP7Facing
{
    AlwaysNorth,
    AlwaysSouth,
}

// User-forced rolls for DsrP7DragonKingState; a null roll stays random, and a forced one holds for every Edge of its kind.
public sealed class DsrP7DragonKingStateOverrides
{
    // Where the run starts; null plays the whole phase from his arrival.
    public DsrP7DragonKingPart? StartFrom { get; set; }

    // Red, Flames of Ascalon, or blue, Ice.
    public bool? ExaflareFlames { get; set; }
    public bool? AkhMornFlames { get; set; }
    public bool? GigaflareFlames { get; set; }

    // The exaflare neither of the others reaches.
    public DsrP7Corner? SafeExaflare { get; set; }

    public DsrP7Corner? GigaflareFirst { get; set; }
    public bool? GigaflareClockwise { get; set; }

    // Null is LPDU's: north, south from the first Akh Morn to the second, then north again.
    public DsrP7Facing? Facing { get; set; }

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal bool[]? FlamesPin { get; set; }
    internal int[]? ExaflareLayoutPins { get; set; }
}
