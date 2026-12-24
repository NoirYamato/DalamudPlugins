using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Amr.Gorai;

public enum AmrGoraiPart
{
    Pull,
    Thundercall,
    FirstReincarnation,
    CloudToGround,
    FightingSpirits,
    LastReincarnation,
    LastSeal,
}

public static class AmrGoraiParts
{
    public static IReadOnlyList<AmrGoraiPart> All { get; } = Enum.GetValues<AmrGoraiPart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AmrGoraiPart part) => part switch
    {
        AmrGoraiPart.Pull => 0f,
        AmrGoraiPart.Thundercall => 63.0f,
        AmrGoraiPart.FirstReincarnation => 100.3f,
        AmrGoraiPart.CloudToGround => 162.8f,
        AmrGoraiPart.FightingSpirits => 193.3f,
        AmrGoraiPart.LastReincarnation => 238.5f,
        AmrGoraiPart.LastSeal => 282.7f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
