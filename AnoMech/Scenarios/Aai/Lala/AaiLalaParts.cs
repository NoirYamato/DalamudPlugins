using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Aai.Lala;

public enum AaiLalaPart
{
    Pull,
    Analysis,
    PlanarTactics,
    SpatialTactics,
    SymmetricSurge,
    SecondAnalysis,
}

public static class AaiLalaParts
{
    public static IReadOnlyList<AaiLalaPart> All { get; } = Enum.GetValues<AaiLalaPart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AaiLalaPart part) => part switch
    {
        AaiLalaPart.Pull => 0f,
        AaiLalaPart.Analysis => 29.4f,
        AaiLalaPart.PlanarTactics => 79.0f,
        AaiLalaPart.SpatialTactics => 130.6f,
        AaiLalaPart.SymmetricSurge => 191.2f,
        AaiLalaPart.SecondAnalysis => 263.9f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
