using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Ucob.P4TwintaniaNael;

// Where Start from can begin Twintania and Nael's phase: Bahamut Prime's favour, or the second round, after the first
// round's Death Sentence and Ravensbeak have landed and just before the tanks swap.
public enum UcobP4TwintaniaNaelPart
{
    Favour,
    SecondRound,
}

public static class UcobP4TwintaniaNaelParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<UcobP4TwintaniaNaelPart> All { get; } = Enum.GetValues<UcobP4TwintaniaNaelPart>();

    // Where `part` starts on the phase's clock, which runs from 5 s before Bahamut Prime's favour lands.
    public static float FightClock(UcobP4TwintaniaNaelPart part) => part switch
    {
        UcobP4TwintaniaNaelPart.Favour => 0f,
        UcobP4TwintaniaNaelPart.SecondRound => UcobP4TwintaniaNaelScenario.A + 62.5f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
