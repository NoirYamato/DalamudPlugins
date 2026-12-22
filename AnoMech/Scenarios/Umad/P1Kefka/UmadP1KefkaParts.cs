using System;
using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Umad.P1Kefka;

// Where Start from can begin Dancing Mad P1.
public enum UmadP1KefkaPart
{
    Pull,
    GravenImageOne,
    GravenImageTwo,
    TeleTrouncing,
}

public static class UmadP1KefkaParts
{
    public static IReadOnlyList<UmadP1KefkaPart> All { get; } = Enum.GetValues<UmadP1KefkaPart>();

    // Where `part` starts on the phase's clock, which runs from the pull.
    public static float FightClock(UmadP1KefkaPart part) => part switch
    {
        UmadP1KefkaPart.Pull => 0f,
        UmadP1KefkaPart.GravenImageOne => 25f,
        UmadP1KefkaPart.GravenImageTwo => 76f,
        UmadP1KefkaPart.TeleTrouncing => 145.9f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };

    // Whom Kefka is on as `part` starts: the off tank has taken him over by the first Graven Image, the main tank again
    // by Tele-trouncing.
    public static PartyRole StartsOn(UmadP1KefkaPart part)
        => part is UmadP1KefkaPart.GravenImageOne or UmadP1KefkaPart.GravenImageTwo ? PartyRole.OffTank : PartyRole.MainTank;
}
