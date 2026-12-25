using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Tfv;

public enum TfvPart
{
    Pull,
    SearingChains,
    HellishEarth,
    CrimeAndPunishment,
    BoundsWithChains,
    FeveredFlame,
    SecondTowers,
}

public static class TfvParts
{
    public static IReadOnlyList<TfvPart> All { get; } = Enum.GetValues<TfvPart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(TfvPart part) => part switch
    {
        TfvPart.Pull => 0f,
        TfvPart.SearingChains => 67.6f,
        TfvPart.HellishEarth => 104.5f,
        TfvPart.CrimeAndPunishment => 224.5f,
        TfvPart.BoundsWithChains => 281.3f,
        TfvPart.FeveredFlame => 355.5f,
        TfvPart.SecondTowers => 395.5f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
