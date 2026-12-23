using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.IntermissionRewind;

// Where Start from can begin the rewind, in its order: the knights' return with the Planar Prison, Haurchefant running in
// under the spear, the Brightwings with him held up, and the end of Pure of Heart with the spear left to break.
public enum DsrRewindPart
{
    PlanarPrison,
    Haurchefant,
    Brightwings,
    Spear,
}

public static class DsrRewindParts
{
    public static IReadOnlyList<DsrRewindPart> All { get; } = Enum.GetValues<DsrRewindPart>();

    // Where `part` starts on the phase's clock, which runs from the fall of P4's eyes; the cutscene back to the Vault ends
    // at 13.
    public static float FightClock(DsrRewindPart part) => part switch
    {
        DsrRewindPart.PlanarPrison => 13f,
        DsrRewindPart.Haurchefant => 23.5f,
        DsrRewindPart.Brightwings => 29f,
        DsrRewindPart.Spear => 53f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
