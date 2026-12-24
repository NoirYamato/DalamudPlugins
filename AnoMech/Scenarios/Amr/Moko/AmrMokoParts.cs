using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Amr.Moko;

public enum AmrMokoPart
{
    Pull,
    Scarlet,
    FirstTwins,
    Azure,
    Soldiers,
}

public static class AmrMokoParts
{
    public static IReadOnlyList<AmrMokoPart> All { get; } = Enum.GetValues<AmrMokoPart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AmrMokoPart part) => part switch
    {
        AmrMokoPart.Pull => 0f,
        AmrMokoPart.Scarlet => 76.3f,
        AmrMokoPart.FirstTwins => 134.4f,
        AmrMokoPart.Azure => 196.0f,
        AmrMokoPart.Soldiers => 260.8f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
