using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

// The fight's parts, in order.
public enum TeaP4PerfectAlexanderPart
{
    FinalWord = 10,
    Alpha = 20,
    Beta = 30,
    Judgment = 40,
    Prison = 50,
}

// The parts a run plays, First to Last, each on its own clock: Start says when on the run's clock it begins.
public sealed record TeaP4PerfectAlexanderParts(TeaP4PerfectAlexanderPart First, TeaP4PerfectAlexanderPart Last)
{
    // What a run plays: the fight from its start to the end of his enrage.
    internal static TeaP4PerfectAlexanderParts Whole => new(TeaP4PerfectAlexanderPart.FinalWord, TeaP4PerfectAlexanderPart.Prison);

    public bool Plays(TeaP4PerfectAlexanderPart part) => part >= First && part <= Last;

    public float Start(TeaP4PerfectAlexanderPart part) => FightClock(part) - FightClock(First);

    // Where `part` starts on the fight's clock, which runs from Perfect Alexander turning targetable.
    public static float FightClock(TeaP4PerfectAlexanderPart part) => part switch
    {
        TeaP4PerfectAlexanderPart.FinalWord => -2.0f,
        TeaP4PerfectAlexanderPart.Alpha => 56.84f,
        TeaP4PerfectAlexanderPart.Beta => 131.8f,
        TeaP4PerfectAlexanderPart.Judgment => 206.8f,
        TeaP4PerfectAlexanderPart.Prison => 303.59f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no timeline for this part"),
    };

    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<TeaP4PerfectAlexanderPart> All { get; } = Enum.GetValues<TeaP4PerfectAlexanderPart>();

    // From Start from to the end, unless a headless run pins both ends; a pinned last before its first is the first.
    public static TeaP4PerfectAlexanderParts From(TeaP4PerfectAlexanderStateOverrides overrides)
    {
        if (overrides.Parts is { } pinned)
            return new TeaP4PerfectAlexanderParts(pinned.First, pinned.Last < pinned.First ? pinned.First : pinned.Last);
        return new TeaP4PerfectAlexanderParts(StartFromSetting.Of(overrides.StartFrom, All), Whole.Last);
    }
}
