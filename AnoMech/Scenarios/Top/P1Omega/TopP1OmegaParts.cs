using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Top.P1Omega;

// Where Start from can begin TOP P1: Program Loop, Pantokrator, or Wave Cannon Kyrios after Pantokrator's last line.
public enum TopP1OmegaPart
{
    ProgramLoop,
    Pantokrator,
    WaveCannon,
}

public static class TopP1OmegaParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<TopP1OmegaPart> All { get; } = Enum.GetValues<TopP1OmegaPart>();

    // Where `part` starts on the phase's clock, which runs from the pull.
    public static float FightClock(TopP1OmegaPart part) => part switch
    {
        TopP1OmegaPart.ProgramLoop => 0f,
        TopP1OmegaPart.Pantokrator => 61.8f,
        TopP1OmegaPart.WaveCannon => 101.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
