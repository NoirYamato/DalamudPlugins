using System;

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
    // What a run plays: the fight from its start to the last part built. None is offered until the Final Word part has its
    // strat; until then only a headless run pinned to it plays.
    internal static TeaP4PerfectAlexanderParts? Whole => null;

    public bool Plays(TeaP4PerfectAlexanderPart part) => part >= First && part <= Last;

    public float Start(TeaP4PerfectAlexanderPart part) => FightClock(part) - FightClock(First);

    // Where `part` starts on the fight's clock, which runs from Perfect Alexander turning targetable.
    public static float FightClock(TeaP4PerfectAlexanderPart part) => part switch
    {
        TeaP4PerfectAlexanderPart.FinalWord => -2.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no timeline for this part yet"),
    };

    // The whole fight, unless a headless run pins both ends; a pinned last before its first is the first.
    public static TeaP4PerfectAlexanderParts From(TeaP4PerfectAlexanderStateOverrides overrides)
        => overrides.Parts is { } pinned
            ? new TeaP4PerfectAlexanderParts(pinned.First, pinned.Last < pinned.First ? pinned.First : pinned.Last)
            : Whole ?? throw new InvalidOperationException("no part built yet");
}
