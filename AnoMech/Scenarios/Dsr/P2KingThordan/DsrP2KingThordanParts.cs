using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// Where Start from can begin P2, in its order: the pull, Strength of the Ward and its second half with the Skyward
// Leaps, Quaga and Heavenly Heel, Sanctity of the Ward and its second half with the Prey, and Ultimate End.
public enum DsrP2KingThordanPart
{
    Pull,
    StrengthOfTheWard,
    SkywardLeap,
    QuagaAndHeel,
    SanctityOfTheWard,
    PreyAndComets,
    UltimateEnd,
}

public static class DsrP2KingThordanParts
{
    public static IReadOnlyList<DsrP2KingThordanPart> All { get; } = Enum.GetValues<DsrP2KingThordanPart>();

    // Past the second Broad Swing, where the run ends: he falls about here, and his enrage isn't played.
    public const float Ends = 189.5f;

    // Where `part` starts on the phase's clock, which runs from the pull.
    public static float FightClock(DsrP2KingThordanPart part) => part switch
    {
        DsrP2KingThordanPart.Pull => 0f,
        DsrP2KingThordanPart.StrengthOfTheWard => 23.5f,
        DsrP2KingThordanPart.SkywardLeap => 47.5f,
        DsrP2KingThordanPart.QuagaAndHeel => 63.5f,
        DsrP2KingThordanPart.SanctityOfTheWard => 89.5f,
        DsrP2KingThordanPart.PreyAndComets => 119.0f,
        DsrP2KingThordanPart.UltimateEnd => 150.9f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
