using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Amt.Darya;

public enum AmtDaryaPart
{
    Pull,
    AlluringOrder,
    CeaselessCurrent,
    SunkenTreasure,
    AquaSpear,
    EchoedReprise,
    SeaShackles,
}

public static class AmtDaryaParts
{
    public static IReadOnlyList<AmtDaryaPart> All { get; } = Enum.GetValues<AmtDaryaPart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AmtDaryaPart part) => part switch
    {
        AmtDaryaPart.Pull => 0f,
        AmtDaryaPart.AlluringOrder => 62.0f,
        AmtDaryaPart.CeaselessCurrent => 96.6f,
        AmtDaryaPart.SunkenTreasure => 126.0f,
        AmtDaryaPart.AquaSpear => 180.0f,
        AmtDaryaPart.EchoedReprise => 235.6f,
        AmtDaryaPart.SeaShackles => 275.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
