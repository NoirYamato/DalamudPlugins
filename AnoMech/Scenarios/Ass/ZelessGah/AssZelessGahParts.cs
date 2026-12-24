using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Ass.ZelessGah;

public enum AssZelessGahPart
{
    Pull,
    FirstBrand,
    SecondBrand,
    ThirdBrand,
    FourthBrand,
    FifthBrand,
}

public static class AssZelessGahParts
{
    public static IReadOnlyList<AssZelessGahPart> All { get; } = Enum.GetValues<AssZelessGahPart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AssZelessGahPart part) => part switch
    {
        AssZelessGahPart.Pull => 0f,
        AssZelessGahPart.FirstBrand => 22.5f,
        AssZelessGahPart.SecondBrand => 75.4f,
        AssZelessGahPart.ThirdBrand => 136.0f,
        AssZelessGahPart.FourthBrand => 197.3f,
        AssZelessGahPart.FifthBrand => 250.2f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
