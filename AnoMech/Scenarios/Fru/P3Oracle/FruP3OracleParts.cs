using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Fru.P3Oracle;

// Where Start from can begin the Oracle's phase, in its order: the pull, Ultimate Relativity and Apocalypse.
public enum FruP3OraclePart
{
    Pull,
    UltimateRelativity,
    Apocalypse,
}

public static class FruP3OracleParts
{
    public static IReadOnlyList<FruP3OraclePart> All { get; } = Enum.GetValues<FruP3OraclePart>();

    // Where `part` starts on the phase's clock, which runs from just before Junction. Each comes once the moves before
    // it are done: Hell's Judgment gone off, Black Halo gone off.
    public static float FightClock(FruP3OraclePart part) => part switch
    {
        FruP3OraclePart.Pull => 0f,
        FruP3OraclePart.UltimateRelativity => 24.0f,
        FruP3OraclePart.Apocalypse => 101.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
