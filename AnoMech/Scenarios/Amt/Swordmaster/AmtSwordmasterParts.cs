using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Amt.Swordmaster;

public enum AmtSwordmasterPart
{
    Pull,
    Echoes,
    Lava,
    ThirdQuartering,
    Plummets,
    LargeSwords,
}

public static class AmtSwordmasterParts
{
    public static IReadOnlyList<AmtSwordmasterPart> All { get; } = Enum.GetValues<AmtSwordmasterPart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AmtSwordmasterPart part) => part switch
    {
        AmtSwordmasterPart.Pull => 0f,
        AmtSwordmasterPart.Echoes => 56f,
        AmtSwordmasterPart.Lava => 113f,
        AmtSwordmasterPart.ThirdQuartering => 161.6f,
        AmtSwordmasterPart.Plummets => 217f,
        AmtSwordmasterPart.LargeSwords => 256f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
