using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Top.P3OmegaReconfigured;

// The phase's parts, in order.
public enum TopP3OmegaReconfiguredPart
{
    Intermission = 0,
    HelloWorld = 1,
    Monitors = 2,
}

// The parts a run plays, First to Last, each on its own clock: Start says when on the run's clock it begins.
public sealed record TopP3OmegaReconfiguredParts(TopP3OmegaReconfiguredPart First, TopP3OmegaReconfiguredPart Last)
{
    // What a run plays: the intermission from the end of P2, Hello World and the Monitors, to the phase's end.
    public static readonly TopP3OmegaReconfiguredParts Whole = new(TopP3OmegaReconfiguredPart.Intermission, TopP3OmegaReconfiguredPart.Monitors);

    public bool Plays(TopP3OmegaReconfiguredPart part) => part >= First && part <= Last;

    public float Start(TopP3OmegaReconfiguredPart part) => FightClock(part) - FightClock(First);

    // Where `part` starts on the phase's clock, which runs from the end of P2: Hello World's cast 36.45 s in, and Monitors
    // as Hello World's own clock reaches its Critical Error.
    public static float FightClock(TopP3OmegaReconfiguredPart part) => part switch
    {
        TopP3OmegaReconfiguredPart.Intermission => 0f,
        TopP3OmegaReconfiguredPart.HelloWorld => HelloWorldStarts,
        _ => HelloWorldStarts + MonitorsIntoHelloWorld,
    };

    private const float HelloWorldStarts = 36.45f;
    private const float MonitorsIntoHelloWorld = 105.45f;

    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<TopP3OmegaReconfiguredPart> All { get; } = Enum.GetValues<TopP3OmegaReconfiguredPart>();

    // From Start from to the end, unless a headless run pins both ends; a pinned last before its first is the first.
    public static TopP3OmegaReconfiguredParts From(TopP3OmegaReconfiguredStateOverrides overrides)
    {
        if (overrides.Parts is { } pinned)
            return new TopP3OmegaReconfiguredParts(pinned.First, pinned.Last < pinned.First ? pinned.First : pinned.Last);
        return new TopP3OmegaReconfiguredParts(StartFromSetting.Of(overrides.StartFrom, All), Whole.Last);
    }
}
