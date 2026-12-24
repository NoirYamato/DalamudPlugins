using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Amr.Shishio;

public enum AmrShishioPart
{
    Pull,
    FirstClouds,
    NoblePursuit,
    FirstThralls,
    FirstLines,
    SecondWail,
    Ghosts,
    LastClouds,
    LastLines,
}

public static class AmrShishioParts
{
    public static IReadOnlyList<AmrShishioPart> All { get; } = Enum.GetValues<AmrShishioPart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AmrShishioPart part) => part switch
    {
        AmrShishioPart.Pull => 0f,
        AmrShishioPart.FirstClouds => 14.0f,
        AmrShishioPart.NoblePursuit => 45.0f,
        AmrShishioPart.FirstThralls => 84.2f,
        AmrShishioPart.FirstLines => 118.7f,
        AmrShishioPart.SecondWail => 156.2f,
        AmrShishioPart.Ghosts => 184.0f,
        AmrShishioPart.LastClouds => 235.8f,
        AmrShishioPart.LastLines => 267.4f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
