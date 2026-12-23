using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

// Where Start from can begin the Eyes, in the phase's order.
public enum DsrP4EyesPart
{
    TheEyes,
    Hatebound,
    MirageDive,
    SteepInRage,
}

public static class DsrP4EyesParts
{
    public static IReadOnlyList<DsrP4EyesPart> All { get; } = Enum.GetValues<DsrP4EyesPart>();

    // Where `part` starts on the phase's clock, whose 0 is both eyes moving out from Estinien.
    public static float FightClock(DsrP4EyesPart part) => part switch
    {
        DsrP4EyesPart.TheEyes => -12f,
        DsrP4EyesPart.Hatebound => 13.5f,
        DsrP4EyesPart.MirageDive => 40f,
        DsrP4EyesPart.SteepInRage => 63.5f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
