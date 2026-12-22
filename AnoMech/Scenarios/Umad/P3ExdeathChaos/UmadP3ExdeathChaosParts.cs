using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Umad.P3ExdeathChaos;

// Where Start from can begin Dancing Mad P3.
public enum UmadP3ExdeathChaosPart
{
    Pull,
    Crystals,
    LimitCut,
    BlackHole,
    StompAMole,
}

public static class UmadP3ExdeathChaosParts
{
    public static IReadOnlyList<UmadP3ExdeathChaosPart> All { get; } = Enum.GetValues<UmadP3ExdeathChaosPart>();

    // Where `part` starts on the phase's clock, which runs from the bosses' appearing.
    public static float FightClock(UmadP3ExdeathChaosPart part) => part switch
    {
        UmadP3ExdeathChaosPart.Pull => 0f,
        UmadP3ExdeathChaosPart.Crystals => 15f,
        UmadP3ExdeathChaosPart.LimitCut => 70.9f,
        UmadP3ExdeathChaosPart.BlackHole => 113.8f,
        UmadP3ExdeathChaosPart.StompAMole => 264.7f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
