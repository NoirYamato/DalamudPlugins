using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// Where Start from can begin Bahamut Prime's phase, in its order: Seventh Umbral Era, then each trio.
public enum UcobP3BahamutPrimePart
{
    SeventhUmbralEra,
    Quickmarch,
    Blackfire,
    Fellruin,
    Heavensfall,
    Tenstrike,
    GrandOctet,
}

public static class UcobP3BahamutPrimeParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<UcobP3BahamutPrimePart> All { get; } = Enum.GetValues<UcobP3BahamutPrimePart>();

    // A trio's part starts this long before its bar, his last Flatten or Flare Breath already landed.
    public const float BeforeTheTrio = 2f;

    // Where `part` starts on the phase's clock, which runs from 5 s before Seventh Umbral Era.
    public static float FightClock(UcobP3BahamutPrimePart part) => part switch
    {
        UcobP3BahamutPrimePart.SeventhUmbralEra => 0f,
        UcobP3BahamutPrimePart.Quickmarch => UcobP3BahamutPrimeScenario.Q - BeforeTheTrio,
        UcobP3BahamutPrimePart.Blackfire => UcobP3BahamutPrimeScenario.B - BeforeTheTrio,
        UcobP3BahamutPrimePart.Fellruin => UcobP3BahamutPrimeScenario.F - BeforeTheTrio,
        UcobP3BahamutPrimePart.Heavensfall => UcobP3BahamutPrimeScenario.H - BeforeTheTrio,
        UcobP3BahamutPrimePart.Tenstrike => UcobP3BahamutPrimeScenario.TS - BeforeTheTrio,
        UcobP3BahamutPrimePart.GrandOctet => UcobP3BahamutPrimeScenario.GO - BeforeTheTrio,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
