using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.P7DragonKing;

// Where Start from can begin the phase, one part for each of Thordan's eight Edges, in DsrP7Timeline.Edges' order. The
// first starts with his arrival.
public enum DsrP7DragonKingPart
{
    FirstExaflare,
    FirstAkhMorn,
    FirstGigaflare,
    SecondExaflare,
    SecondAkhMorn,
    SecondGigaflare,
    ThirdExaflare,
    ThirdAkhMorn,
}

public static class DsrP7DragonKingParts
{
    public static IReadOnlyList<DsrP7DragonKingPart> All { get; } = Enum.GetValues<DsrP7DragonKingPart>();

    // The phase's own clock. The later parts come between the last Trinity's hits before their Edge and its bar, about 1.5 s
    // ahead of it.
    public static float FightClock(DsrP7DragonKingPart part) => part switch
    {
        DsrP7DragonKingPart.FirstExaflare => -11f,
        DsrP7DragonKingPart.FirstAkhMorn => 23.7f,
        DsrP7DragonKingPart.FirstGigaflare => 48.2f,
        DsrP7DragonKingPart.SecondExaflare => 81.4f,
        DsrP7DragonKingPart.SecondAkhMorn => 102.6f,
        DsrP7DragonKingPart.SecondGigaflare => 128.2f,
        DsrP7DragonKingPart.ThirdExaflare => 161.4f,
        DsrP7DragonKingPart.ThirdAkhMorn => 182.6f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
