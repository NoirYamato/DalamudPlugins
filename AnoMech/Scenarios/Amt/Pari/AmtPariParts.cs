using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Amt.Pari;

public enum AmtPariPart
{
    Pull,
    Wheel,
    LongNights,
    Curse,
    SpurningFlames,
    Doubling,
    CharmedFlight,
}

public static class AmtPariParts
{
    public static IReadOnlyList<AmtPariPart> All { get; } = Enum.GetValues<AmtPariPart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AmtPariPart part) => part switch
    {
        AmtPariPart.Pull => 0f,
        AmtPariPart.Wheel => 47.3f,
        AmtPariPart.LongNights => 82.3f,
        AmtPariPart.Curse => 119.5f,
        AmtPariPart.SpurningFlames => 164.2f,
        AmtPariPart.Doubling => 229.3f,
        AmtPariPart.CharmedFlight => 255.6f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
