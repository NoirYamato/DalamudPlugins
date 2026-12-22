using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Umad.P4KefkaSaysPhase;

// Where Start from can begin Dancing Mad P4.
public enum UmadP4KefkaSaysPhasePart
{
    Pull,
    FloodOfNaught,
}

public static class UmadP4KefkaSaysPhaseParts
{
    public static IReadOnlyList<UmadP4KefkaSaysPhasePart> All { get; } = Enum.GetValues<UmadP4KefkaSaysPhasePart>();

    // Where `part` starts on the phase's clock, which runs from Kefka's appearing.
    // The Flood's start leaves Kefka time to appear before he sits down.
    public static float FightClock(UmadP4KefkaSaysPhasePart part) => part switch
    {
        UmadP4KefkaSaysPhasePart.Pull => 0f,
        UmadP4KefkaSaysPhasePart.FloodOfNaught => 52.6f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
