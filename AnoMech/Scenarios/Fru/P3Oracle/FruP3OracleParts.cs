using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Fru.P3Oracle;

// Where Start from can begin the Oracle's phase, in its order: Ultimate Relativity, where every run starts unless told
// otherwise, and Apocalypse.
// Numbered as remembered settings hold them: 0 was the pull, which a run no longer plays.
public enum FruP3OraclePart
{
    UltimateRelativity = 1,
    Apocalypse = 2,
}

public static class FruP3OracleParts
{
    public static IReadOnlyList<FruP3OraclePart> All { get; } = Enum.GetValues<FruP3OraclePart>();

    // Where `part` starts on the phase's clock, which runs from just before Junction: Ultimate Relativity a moment
    // before its cast, with time for the fight so far, and Apocalypse once Black Halo has gone off.
    public static float FightClock(FruP3OraclePart part) => part switch
    {
        FruP3OraclePart.UltimateRelativity => 22.5f,
        FruP3OraclePart.Apocalypse => 101.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
