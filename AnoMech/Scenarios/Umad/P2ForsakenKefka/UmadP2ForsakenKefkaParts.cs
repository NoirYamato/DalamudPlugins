using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Umad.P2ForsakenKefka;

// Where Start from can begin Dancing Mad P2.
public enum UmadP2ForsakenKefkaPart
{
    Pull,
    Forsaken,
    Trines,
}

public static class UmadP2ForsakenKefkaParts
{
    public static IReadOnlyList<UmadP2ForsakenKefkaPart> All { get; } = Enum.GetValues<UmadP2ForsakenKefkaPart>();

    // Where `part` starts on the phase's clock, which runs from Kefka's appearing.
    public static float FightClock(UmadP2ForsakenKefkaPart part) => part switch
    {
        UmadP2ForsakenKefkaPart.Pull => 0f,
        UmadP2ForsakenKefkaPart.Forsaken => 18f,
        UmadP2ForsakenKefkaPart.Trines => 135f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
