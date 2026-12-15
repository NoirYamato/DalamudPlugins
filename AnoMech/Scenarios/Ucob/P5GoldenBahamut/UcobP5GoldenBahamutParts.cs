using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Ucob.P5GoldenBahamut;

// Where Start from can begin Golden Bahamut's phase: its start, or just before the second, third or fourth Exaflare,
// each followed by a Morn Afah and an Akh Morn.
public enum UcobP5GoldenBahamutPart
{
    Start,
    SecondExaflare,
    ThirdExaflare,
    FourthExaflare,
}

public static class UcobP5GoldenBahamutParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<UcobP5GoldenBahamutPart> All { get; } = Enum.GetValues<UcobP5GoldenBahamutPart>();

    // An Exaflare's part starts this long before his cast.
    public const float BeforeTheExaflare = 2f;

    // Where `part` starts on the phase's clock, which runs from 40 s after Teraflare.
    public static float FightClock(UcobP5GoldenBahamutPart part) => part switch
    {
        UcobP5GoldenBahamutPart.Start => 0f,
        UcobP5GoldenBahamutPart.SecondExaflare => UcobP5GoldenBahamutState.ExaflareCasts[1] - BeforeTheExaflare,
        UcobP5GoldenBahamutPart.ThirdExaflare => UcobP5GoldenBahamutState.ExaflareCasts[2] - BeforeTheExaflare,
        UcobP5GoldenBahamutPart.FourthExaflare => UcobP5GoldenBahamutState.ExaflareCasts[3] - BeforeTheExaflare,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
