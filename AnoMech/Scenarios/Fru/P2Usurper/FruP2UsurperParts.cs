using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Fru.P2Usurper;

// Where Start from can begin the Usurper's phase, in its order: the pull, Diamond Dust, Mirror, Mirror, Light Rampant
// and the crystals' intermission.
public enum FruP2UsurperPart
{
    Pull,
    DiamondDust,
    MirrorMirror,
    LightRampant,
    Intermission,
}

public static class FruP2UsurperParts
{
    public static IReadOnlyList<FruP2UsurperPart> All { get; } = Enum.GetValues<FruP2UsurperPart>();

    // Where `part` starts on the phase's clock, which runs from the Usurper's arrival. Each comes once the moves before
    // it are done: both Quadruple Slaps landed, Hallowed Ray gone off, the first Banish III gone off, the House of
    // Light's cones gone off.
    public static float FightClock(FruP2UsurperPart part) => part switch
    {
        FruP2UsurperPart.Pull => 0f,
        FruP2UsurperPart.DiamondDust => 23.5f,
        FruP2UsurperPart.MirrorMirror => 86.0f,
        FruP2UsurperPart.LightRampant => 125.0f,
        FruP2UsurperPart.Intermission => 173.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
