using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Uwu.P3Titan;

// Where Start from can begin Titan's phase, in its order: his landing, the first jump with Upheaval and the three gaols,
// the woken Landslide after the Tumults, the second jump with the healer's gaol, and the merry-go-round.
public enum UwuP3TitanPart
{
    Landing,
    FirstJump,
    WokenLandslide,
    SecondJump,
    MerryGoRound,
}

public static class UwuP3TitanParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<UwuP3TitanPart> All { get; } = Enum.GetValues<UwuP3TitanPart>();

    // Where `part` starts on the phase's clock, which runs from his landing: just before he turns for each jump, once
    // the sludge has faded and he is woken for the Landslide, and as the second jump's last Mountain Buster nears.
    public static float FightClock(UwuP3TitanPart part) => part switch
    {
        UwuP3TitanPart.Landing => 0f,
        UwuP3TitanPart.FirstJump => 29.8f,
        UwuP3TitanPart.WokenLandslide => 73.0f,
        UwuP3TitanPart.SecondJump => 84.2f,
        UwuP3TitanPart.MerryGoRound => 123.1f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
