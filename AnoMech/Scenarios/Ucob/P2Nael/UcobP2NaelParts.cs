using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Ucob.P2Nael;

// Where Start from can begin Nael's phase, in its order: Heavensfall, each of her first three quotes, and the divebombs.
public enum UcobP2NaelPart
{
    Heavensfall,
    FirstQuote,
    SecondQuote,
    ThirdQuote,
    Divebombs,
}

public static class UcobP2NaelParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<UcobP2NaelPart> All { get; } = Enum.GetValues<UcobP2NaelPart>();

    // Where `part` starts on the phase's clock, which runs from 6 s before Heavensfall lands. Each later part starts
    // where nothing is in flight: the dragons settled before the first Thunder; the first sequence's last Iceball
    // landed, the out Fire's tether already up; her third Bahamut's Claw done; Ravensbeak taken and provoked off.
    public static float FightClock(UcobP2NaelPart part) => part switch
    {
        UcobP2NaelPart.Heavensfall => 0f,
        UcobP2NaelPart.FirstQuote => UcobP2NaelScenario.N + 27.5f,
        UcobP2NaelPart.SecondQuote => UcobP2NaelScenario.N + 55.0f,
        UcobP2NaelPart.ThirdQuote => UcobP2NaelScenario.N + 90.0f,
        UcobP2NaelPart.Divebombs => UcobP2NaelScenario.N + 128.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
