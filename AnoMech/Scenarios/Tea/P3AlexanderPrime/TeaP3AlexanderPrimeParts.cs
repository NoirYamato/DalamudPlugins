using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

// The fight's parts, in order.
public enum TeaP3AlexanderPrimePart
{
    Stasis = 10,
    Inception = 20,
    Wormhole = 30,
    Judgment = 40,
}

// The parts a run plays, First to Last, each on its own clock: Start says when on the run's clock it begins.
public sealed record TeaP3AlexanderPrimeParts(TeaP3AlexanderPrimePart First, TeaP3AlexanderPrimePart Last)
{
    // What a run plays: the phase from Temporal Stasis to Divine Judgment's last blow.
    internal static TeaP3AlexanderPrimeParts Whole => new(TeaP3AlexanderPrimePart.Stasis, TeaP3AlexanderPrimePart.Judgment);

    public bool Plays(TeaP3AlexanderPrimePart part) => part >= First && part <= Last;

    public float Start(TeaP3AlexanderPrimePart part) => FightClock(part) - FightClock(First);

    // Where `part` starts on the fight's clock, which runs from Temporal Stasis's cast.
    public static float FightClock(TeaP3AlexanderPrimePart part) => part switch
    {
        TeaP3AlexanderPrimePart.Stasis => -2.0f,
        TeaP3AlexanderPrimePart.Inception => 40.03f,
        TeaP3AlexanderPrimePart.Wormhole => 132.45f,
        TeaP3AlexanderPrimePart.Judgment => 185.17f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no timeline for this part"),
    };

    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<TeaP3AlexanderPrimePart> All { get; } = Enum.GetValues<TeaP3AlexanderPrimePart>();

    // From Start from to the end, unless a headless run pins both ends; a pinned last before its first is the first.
    public static TeaP3AlexanderPrimeParts From(TeaP3AlexanderPrimeStateOverrides overrides)
    {
        if (overrides.Parts is { } pinned)
            return new TeaP3AlexanderPrimeParts(pinned.First, pinned.Last < pinned.First ? pinned.First : pinned.Last);
        return new TeaP3AlexanderPrimeParts(StartFromSetting.Of(overrides.StartFrom, All), Whole.Last);
    }
}
