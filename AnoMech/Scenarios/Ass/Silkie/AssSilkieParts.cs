using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Ass.Silkie;

public enum AssSilkiePart
{
    Pull,
    FirstPuffs,
    FirstTethers,
    Ewers,
    LastTethers,
}

public static class AssSilkieParts
{
    public static IReadOnlyList<AssSilkiePart> All { get; } = Enum.GetValues<AssSilkiePart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AssSilkiePart part) => part switch
    {
        AssSilkiePart.Pull => 0f,
        AssSilkiePart.FirstPuffs => 31.0f,
        AssSilkiePart.FirstTethers => 100.0f,
        AssSilkiePart.Ewers => 159.3f,
        AssSilkiePart.LastTethers => 243.5f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
