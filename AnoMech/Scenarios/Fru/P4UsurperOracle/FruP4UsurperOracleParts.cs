using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

// Where Start from can begin the Usurper and Oracle's phase, in its order: the pull, Darklit Dragonsong and
// Crystallize Time.
public enum FruP4UsurperOraclePart
{
    Pull,
    DarklitDragonsong,
    CrystallizeTime,
}

public static class FruP4UsurperOracleParts
{
    public static IReadOnlyList<FruP4UsurperOraclePart> All { get; } = Enum.GetValues<FruP4UsurperOraclePart>();

    // Where `part` starts on the phase's clock, which runs from the Usurper turning targetable. Each comes once the moves
    // before it are done: Akh Rhai's last puddle gone off, Morn Afah landed.
    public static float FightClock(FruP4UsurperOraclePart part) => part switch
    {
        FruP4UsurperOraclePart.Pull => 0f,
        FruP4UsurperOraclePart.DarklitDragonsong => 27.6f,
        FruP4UsurperOraclePart.CrystallizeTime => 84.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
