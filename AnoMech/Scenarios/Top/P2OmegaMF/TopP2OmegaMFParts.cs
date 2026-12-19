using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Top.P2OmegaMF;

// The phase's parts, in order.
public enum TopP2OmegaMFPart
{
    Firewall = 0,
    PartySynergy = 1,
    LimitlessSynergy = 2,
}

// The parts a run plays, First to Last. Times are on the phase's clock, from 4 s before Firewall's cast: a run starts at
// its first part's FightClock.
public sealed record TopP2OmegaMFParts(TopP2OmegaMFPart First, TopP2OmegaMFPart Last)
{
    // What a run plays: the whole phase, Firewall to Cosmo Memory.
    public static readonly TopP2OmegaMFParts Whole = new(TopP2OmegaMFPart.Firewall, TopP2OmegaMFPart.LimitlessSynergy);

    public bool Plays(TopP2OmegaMFPart part) => part >= First && part <= Last;

    // Where a run that starts at `part` begins on the phase's clock: the bosses' arrival for Firewall, 2 s before Party
    // Synergy's own run, 2 s before Synthetic Shield.
    public static float FightClock(TopP2OmegaMFPart part) => part switch
    {
        TopP2OmegaMFPart.Firewall => 0f,
        TopP2OmegaMFPart.PartySynergy => 24.65f,
        _ => 70.3f,
    };

    // Where a run whose last part is `last` stops: the next part's start.
    public static float EndsAt(TopP2OmegaMFPart last) => last switch
    {
        TopP2OmegaMFPart.Firewall => FightClock(TopP2OmegaMFPart.PartySynergy),
        TopP2OmegaMFPart.PartySynergy => FightClock(TopP2OmegaMFPart.LimitlessSynergy),
        _ => float.PositiveInfinity,
    };

    // Where upstream's Party Synergy plays from on the phase's clock, its bosses' own casts 1.88 s later.
    public const float PartySynergyStarts = 26.65f;

    // Where Party Synergy's bosses turn targetable again, its last beat.
    public const float PartySynergyEnds = PartySynergyStarts + 36.5f;

    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<TopP2OmegaMFPart> All { get; } = Enum.GetValues<TopP2OmegaMFPart>();

    // From Start from to the end, unless a headless run pins both ends; a pinned last before its first is the first.
    public static TopP2OmegaMFParts From(TopP2OmegaMFStateOverrides overrides)
    {
        if (overrides.Parts is { } pinned)
            return new TopP2OmegaMFParts(pinned.First, pinned.Last < pinned.First ? pinned.First : pinned.Last);
        return new TopP2OmegaMFParts(StartFromSetting.Of(overrides.StartFrom, All), Whole.Last);
    }
}
