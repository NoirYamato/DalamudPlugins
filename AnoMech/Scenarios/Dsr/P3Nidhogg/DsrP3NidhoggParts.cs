using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.P3Nidhogg;

// Where Start from can begin Nidhogg's phase (a NoirMech addition): his arrival, which plays Dive from Grace and all
// after it, or just before Drachenlance, which plays it and the four counted towers with the Soul Tethers.
public enum DsrP3NidhoggPart
{
    DiveFromGrace,
    Drachenlance,
}

public static class DsrP3NidhoggParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<DsrP3NidhoggPart> All { get; } = Enum.GetValues<DsrP3NidhoggPart>();

    // Drachenlance's cast, and how long before it its part starts: after the last Geirskogul lines have gone off.
    public const float DrachenlanceAt = 70.07f;
    public const float BeforeDrachenlance = 2f;

    // Where `part` starts on the phase's clock, which runs from Nidhogg's arrival.
    public static float FightClock(DsrP3NidhoggPart part) => part switch
    {
        DsrP3NidhoggPart.DiveFromGrace => 0f,
        DsrP3NidhoggPart.Drachenlance => DrachenlanceAt - BeforeDrachenlance,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
