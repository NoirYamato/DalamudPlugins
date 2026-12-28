using System;

namespace AnoMech.Core.Game.Ai;

// One weaponskill or spell and what is woven after it. The buttons are the ones of the highest level; JobRotations.Of gives
// the ones a lower level has in their place.
public sealed record RotationStep(uint Action, params uint[] Weaves)
{
    // Where it isn't the sheet's: a spell a proc or the other element quickens.
    public float? CastSeconds { get; init; }

    // Instant from this level on.
    public byte InstantFrom { get; init; } = byte.MaxValue;

    // What to press while the action isn't to be had, by level or for want of what grants it. Without one the step is left out.
    public uint Otherwise { get; init; }

    // The step is only there at a level that has this action.
    public uint OnlyWith { get; init; }
}

// What makes an action usable: one of `By` pressed no longer than Lasts seconds before, Uses times over.
public sealed record ActionGrant(uint[] By, float Lasts = 30f, int Uses = 1);

// What some actions are paid with, one each: the gauge gets one every so many seconds, from none, and holds that many.
public sealed record ActionPrice(float Every, int Holds);

// What a bot of one job plays (BotAttacks): the opener, then a burst whenever BurstOn, one of the actions woven into it, is ready
// again, each burst in its turn, and between them the strings of the loop, from the first one after every burst. A string is
// played to its end and stands on its own, so any may follow any. OnTheMove: instants for when the next step can't be had, each
// once until it can; then Fallback, over and over. AsReady: woven wherever there is room for them once they are off their recast,
// but not in the opener, which has all that belongs there, and not right before a burst. Hastener makes the next three spells
// instant, for a walk.
public sealed record JobRotation(float Gcd, float Reach, RotationStep[] Opener, uint BurstOn, RotationStep[][] Bursts, RotationStep[][] Loop)
{
    public uint[] OnTheMove { get; init; } = Array.Empty<uint>();
    public uint Fallback { get; init; }
    public uint[] AsReady { get; init; } = Array.Empty<uint>();
    public uint Hastener { get; init; }
}
