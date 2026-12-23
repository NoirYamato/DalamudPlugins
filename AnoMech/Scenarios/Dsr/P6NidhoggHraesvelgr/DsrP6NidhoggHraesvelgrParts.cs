using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

// Where Start from can begin the dragons' phase, in its order.
public enum DsrP6NidhoggHraesvelgrPart
{
    Wyrmsbreath,
    AkhAfahAndHallowedWings,
    WrothFlames,
    SecondAkhAfah,
    SecondWyrmsbreath,
}

public static class DsrP6NidhoggHraesvelgrParts
{
    public static IReadOnlyList<DsrP6NidhoggHraesvelgrPart> All { get; } = Enum.GetValues<DsrP6NidhoggHraesvelgrPart>();

    // Where `part` starts on the phase's clock, which runs from both dragons turning targetable: the first with the
    // narrator's box, before they show, the others once the Mortal Vow before them has landed or been passed on.
    public static float FightClock(DsrP6NidhoggHraesvelgrPart part) => part switch
    {
        DsrP6NidhoggHraesvelgrPart.Wyrmsbreath => -3.5f,
        DsrP6NidhoggHraesvelgrPart.AkhAfahAndHallowedWings => 27.0f,
        DsrP6NidhoggHraesvelgrPart.WrothFlames => 60.9f,
        DsrP6NidhoggHraesvelgrPart.SecondAkhAfah => 96.2f,
        DsrP6NidhoggHraesvelgrPart.SecondWyrmsbreath => 129.8f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };

    // Where a run whose last part is `last` stops: the next part's start.
    public static float EndsAt(DsrP6NidhoggHraesvelgrPart last) => last == All[^1] ? float.PositiveInfinity : FightClock(last + 1);
}
