using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.P3Nidhogg;

// Where Start from can begin Nidhogg's phase (a NoirMech addition): his arrival, which plays the whole of it; just before
// Drachenlance, which plays it, the four counted towers with the Soul Tethers and the last stand; or that last stand alone.
public enum DsrP3NidhoggPart
{
    DiveFromGrace,
    Drachenlance,
    LastStand,
}

public static class DsrP3NidhoggParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<DsrP3NidhoggPart> All { get; } = Enum.GetValues<DsrP3NidhoggPart>();

    // What each later part opens on, and how long before it the part starts: Drachenlance after the last Geirskogul lines
    // have gone off, the swings after the Soul Tethers once the last clones have left.
    public const float DrachenlanceAt = 70.08f;
    public const float LastSwingsAt = 92.30f;
    public const float Before = 2f;

    // Where `part` starts on the phase's clock, which runs from Nidhogg's arrival.
    public static float FightClock(DsrP3NidhoggPart part) => part switch
    {
        DsrP3NidhoggPart.DiveFromGrace => 0f,
        DsrP3NidhoggPart.Drachenlance => DrachenlanceAt - Before,
        DsrP3NidhoggPart.LastStand => LastSwingsAt - Before,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
