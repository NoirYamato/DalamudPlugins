using System;

namespace AnoMech.Core.Game.Ai;

// One weaponskill or spell and what is woven after it. The buttons are the ones of the highest level; JobRotations.Of gives
// the ones a lower level has in their place.
public sealed record RotationStep(uint Action, params uint[] Weaves)
{
    // Where it isn't the sheet's: a spell a proc or the other element quickens.
    public float? CastSeconds { get; init; }

    // What to press while the action isn't to be had, by level or for want of what grants it. Without one the step is left out.
    public uint Otherwise { get; init; }
}

// What makes an action usable: one of `By` pressed no longer than Lasts seconds before, Uses times over. AtPull: usable from the
// start as well, off a gauge that is full by then.
public sealed record ActionGrant(uint[] By, float Lasts = 30f, int Uses = 1, bool AtPull = false);

// What a bot of one job plays (BotAttacks): the opener, then a burst whenever BurstOn, one of the actions woven into it, is ready
// again, each burst in its turn, and between them the strings of the loop, from the first one after every burst. A string is
// played to its end and stands on its own, so any may follow any. OnTheMove: instants for when the next step can't be had, each
// once until it can; then Fallback, over and over. Hastener makes the next three spells instant, for a walk.
public sealed record JobRotation(float Gcd, float Reach, RotationStep[] Opener, uint BurstOn, RotationStep[][] Bursts, RotationStep[][] Loop)
{
    public uint[] OnTheMove { get; init; } = Array.Empty<uint>();
    public uint Fallback { get; init; }
    public uint Hastener { get; init; }
}
