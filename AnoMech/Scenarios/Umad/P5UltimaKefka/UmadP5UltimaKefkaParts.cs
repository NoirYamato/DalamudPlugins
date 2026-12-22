using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Umad.P5UltimaKefka;

// Where Start from can begin Dancing Mad P5.
public enum UmadP5UltimaKefkaPart
{
    Pull,
    FirstOrchestra,
    Celestriad,
    Exaflares,
    SecondOrchestra,
    Forsaken,
}

public static class UmadP5UltimaKefkaParts
{
    public static IReadOnlyList<UmadP5UltimaKefkaPart> All { get; } = Enum.GetValues<UmadP5UltimaKefkaPart>();

    // Where `part` starts on the phase's clock, which runs from Kefka's appearing: a little before its first cast and
    // clear of the hits before it.
    public static float FightClock(UmadP5UltimaKefkaPart part) => part switch
    {
        UmadP5UltimaKefkaPart.Pull => 0f,
        UmadP5UltimaKefkaPart.FirstOrchestra => 30f,
        UmadP5UltimaKefkaPart.Celestriad => 53.5f,
        UmadP5UltimaKefkaPart.Exaflares => 98.6f,
        UmadP5UltimaKefkaPart.SecondOrchestra => 122.5f,
        UmadP5UltimaKefkaPart.Forsaken => 148.7f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
