using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Uwu.P2Ifrit;

// Where Start from can begin Ifrit's phase, in its order: the opening dash, the Infernal Nails from just before he
// summons them, the second Hellfire as he comes down from his jump, and his woken dashes from just after he jumps again.
public enum UwuP2IfritPart
{
    Pull,
    InfernalNails,
    SecondHellfire,
    WokenDashes,
}

public static class UwuP2IfritParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<UwuP2IfritPart> All { get; } = Enum.GetValues<UwuP2IfritPart>();

    // Where `part` starts on the phase's clock, which runs from the pull: the third Incinerate cast, his jump after the
    // nails begun, and his second jump begun.
    public static float FightClock(UwuP2IfritPart part) => part switch
    {
        UwuP2IfritPart.Pull => 0f,
        UwuP2IfritPart.InfernalNails => 33.7f,
        UwuP2IfritPart.SecondHellfire => 72.3f,
        UwuP2IfritPart.WokenDashes => 119.1f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
