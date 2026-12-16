using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Fru.P5Pandora;

// Where Start from can begin Pandora's phase, in its order: the pull, the first cycle's Paradise Regained and
// Polarizing Strikes, Pandora's Box, and the second and third cycles.
public enum FruP5PandoraPart
{
    Pull,
    ParadiseRegained,
    PolarizingStrikes,
    PandorasBox,
    SecondCycle,
    ThirdCycle,
}

public static class FruP5PandoraParts
{
    public static IReadOnlyList<FruP5PandoraPart> All { get; } = Enum.GetValues<FruP5PandoraPart>();

    // Where `part` starts on the phase's clock, which runs from Pandora turning targetable. Each comes once the moves
    // before it are done: Akh Morn landed, the last tower gone off, the last echo, Pandora's Box landed.
    public static float FightClock(FruP5PandoraPart part) => part switch
    {
        FruP5PandoraPart.Pull => 0f,
        FruP5PandoraPart.ParadiseRegained => 39.5f,
        FruP5PandoraPart.PolarizingStrikes => 65.0f,
        FruP5PandoraPart.PandorasBox => 98.0f,
        FruP5PandoraPart.SecondCycle => 116.5f,
        FruP5PandoraPart.ThirdCycle => 207.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
