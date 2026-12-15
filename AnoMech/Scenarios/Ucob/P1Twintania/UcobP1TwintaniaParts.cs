using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Ucob.P1Twintania;

// Where Start from can begin Twintania's phase, in its order: the pull, just before her first neurolink, and once the
// tanks have dragged her from the second one.
public enum UcobP1TwintaniaPart
{
    Pull,
    FirstNeurolink,
    SecondNeurolink,
}

public static class UcobP1TwintaniaParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<UcobP1TwintaniaPart> All { get; } = Enum.GetValues<UcobP1TwintaniaPart>();

    // Where `part` starts on the phase's clock, which runs from the pull: as the first Death Sentence lands, and as she
    // settles where the second neurolink's drag leaves her, the twisters gone.
    public static float FightClock(UcobP1TwintaniaPart part) => part switch
    {
        UcobP1TwintaniaPart.Pull => 0f,
        UcobP1TwintaniaPart.FirstNeurolink => 24.1f,
        UcobP1TwintaniaPart.SecondNeurolink => UcobP1TwintaniaScenario.Neurolink2 + 5.45f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
