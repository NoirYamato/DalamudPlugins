using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Top.P5RunDynamis;

// The phase's parts, in order.
public enum TopP5RunDynamisPart
{
    Delta = 0,
    Sigma = 1,
    Omega = 2,
}

// The parts a run plays, First to Last. Times are on the phase's clock, from Omega-M's arrival: a run starts at its first
// part's FightClock, and each part's own run (Delta, Sigma, Omega) plays from its PieceStarts on.
public sealed record TopP5RunDynamisParts(TopP5RunDynamisPart First, TopP5RunDynamisPart Last)
{
    // What a run plays: the whole phase, Delta to Omega.
    public static readonly TopP5RunDynamisParts Whole = new(TopP5RunDynamisPart.Delta, TopP5RunDynamisPart.Omega);

    public bool Plays(TopP5RunDynamisPart part) => part >= First && part <= Last;

    // Where a run that starts at `part` begins on the phase's clock: 2 s before Omega-M shows for Delta, 2 s before the
    // Solar Ray after the run of Run: ****mi* before it for the later ones.
    public static float FightClock(TopP5RunDynamisPart part) => part switch
    {
        TopP5RunDynamisPart.Delta => 13.38f,
        TopP5RunDynamisPart.Sigma => 99.48f,
        _ => 188.85f,
    };

    // Where each part's own run begins on the phase's clock, its Run: ****mi* cast 2 s or so later.
    public static float PieceStarts(TopP5RunDynamisPart part) => part switch
    {
        TopP5RunDynamisPart.Delta => 34.18f,
        TopP5RunDynamisPart.Sigma => 114.28f,
        _ => 206.32f,
    };

    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<TopP5RunDynamisPart> All { get; } = Enum.GetValues<TopP5RunDynamisPart>();

    // From Start from to the end, unless a headless run pins both ends; a pinned last before its first is the first.
    public static TopP5RunDynamisParts From(TopP5RunDynamisStateOverrides overrides)
    {
        if (overrides.Parts is { } pinned)
            return new TopP5RunDynamisParts(pinned.First, pinned.Last < pinned.First ? pinned.First : pinned.Last);
        return new TopP5RunDynamisParts(StartFromSetting.Of(overrides.StartFrom, All), Whole.Last);
    }
}
