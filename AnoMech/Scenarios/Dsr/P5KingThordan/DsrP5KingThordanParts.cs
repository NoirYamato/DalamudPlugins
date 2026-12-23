using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// Where Start from can begin DSR P5.
public enum DsrP5KingThordanPart
{
    Opening,
    Wrath,
    Quaga,
    Death,
    Doom,
    Meteors,
    SecondBusters,
}

public static class DsrP5KingThordanParts
{
    public static IReadOnlyList<DsrP5KingThordanPart> All { get; } = Enum.GetValues<DsrP5KingThordanPart>();

    // Where `part` starts on the phase's clock, which runs from Incarnation's cast bar.
    public static float FightClock(DsrP5KingThordanPart part) => part switch
    {
        DsrP5KingThordanPart.Opening => -2.5f,
        DsrP5KingThordanPart.Wrath => 19.5f,
        DsrP5KingThordanPart.Quaga => 54.9f,
        DsrP5KingThordanPart.Death => 80f,
        DsrP5KingThordanPart.Doom => 113f,
        DsrP5KingThordanPart.Meteors => 122.5f,
        DsrP5KingThordanPart.SecondBusters => 135.85f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
