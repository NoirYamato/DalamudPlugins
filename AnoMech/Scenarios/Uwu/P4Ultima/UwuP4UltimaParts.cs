using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

// The phase's parts, in order, each starting 3 s before its first cast: the limit breaks from Freefire, Ultimate
// Predation, Ultimate Annihilation, Ultimate Suppression and Aetheric Boom with the roulette.
public enum UwuP4Part
{
    BeyondLimits,
    Predation,
    Annihilation,
    Suppression,
    AethericBoom,
}

// The parts a run plays, First to Last, each on its own clock: Start says when on the run's clock it begins.
public sealed record UwuP4Parts(UwuP4Part First, UwuP4Part Last)
{
    public static readonly UwuP4Parts Whole = new(UwuP4Part.BeyondLimits, UwuP4Part.AethericBoom);

    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<UwuP4Part> All { get; } = Enum.GetValues<UwuP4Part>();

    public bool Plays(UwuP4Part part) => part >= First && part <= Last;

    public float Start(UwuP4Part part) => FightClock(part) - FightClock(First);

    // Where `part` starts on the phase's clock, which runs from Lahabrea's Blight as the clear played it (Freefire
    // 16.3 s before it). Beyond Limits plays the pulls' medians, so its Blight falls 2.1 s ahead of the clock's zero.
    public static float FightClock(UwuP4Part part) => part switch
    {
        UwuP4Part.BeyondLimits => -19.3f,
        UwuP4Part.Predation => 89.05f,
        UwuP4Part.Annihilation => 167.474f,
        UwuP4Part.Suppression => 225.364f,
        UwuP4Part.AethericBoom => 284.409f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no timeline for this part"),
    };
}
