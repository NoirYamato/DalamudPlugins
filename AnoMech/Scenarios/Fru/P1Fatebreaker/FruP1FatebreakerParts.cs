using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Fru.P1Fatebreaker;

// Where Start from can begin Fatebreaker's phase, in its order: the pull, Utopian Sky, Fall of Faith and the towers.
public enum FruP1FatebreakerPart
{
    Pull,
    UtopianSky,
    FallOfFaith,
    Towers,
}

public static class FruP1FatebreakerParts
{
    public static IReadOnlyList<FruP1FatebreakerPart> All { get; } = Enum.GetValues<FruP1FatebreakerPart>();

    // Where `part` starts on the phase's clock, which runs from the pull. Each comes once the moves before it are done:
    // the first Powder Mark Trail landed, Burnished Glory gone off, the second gone off.
    public static float FightClock(FruP1FatebreakerPart part) => part switch
    {
        FruP1FatebreakerPart.Pull => 0f,
        FruP1FatebreakerPart.UtopianSky => 30.5f,
        FruP1FatebreakerPart.FallOfFaith => 88.0f,
        FruP1FatebreakerPart.Towers => 123.5f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
