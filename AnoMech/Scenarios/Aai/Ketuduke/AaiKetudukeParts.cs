using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Aai.Ketuduke;

public enum AaiKetudukePart
{
    Pull,
    BlowingBubbles,
    FirstTwintides,
    Snakes,
    AngrySeas,
    FlukeTyphoon,
    LastCrystals,
    LastTwintides,
}

public static class AaiKetudukeParts
{
    public static IReadOnlyList<AaiKetudukePart> All { get; } = Enum.GetValues<AaiKetudukePart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AaiKetudukePart part) => part switch
    {
        AaiKetudukePart.Pull => 0f,
        AaiKetudukePart.BlowingBubbles => 69.0f,
        AaiKetudukePart.FirstTwintides => 109.0f,
        AaiKetudukePart.Snakes => 139.0f,
        AaiKetudukePart.AngrySeas => 195.0f,
        AaiKetudukePart.FlukeTyphoon => 212.6f,
        AaiKetudukePart.LastCrystals => 244.5f,
        AaiKetudukePart.LastTwintides => 290.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
