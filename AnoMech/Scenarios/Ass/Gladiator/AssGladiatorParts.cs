using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Ass.Gladiator;

public enum AssGladiatorPart
{
    Pull,
    CurseOfTheFallen,
    HatefulVisage,
    AccursedVisage,
    CurseOfTheMonument,
    LastSpecters,
}

public static class AssGladiatorParts
{
    public static IReadOnlyList<AssGladiatorPart> All { get; } = Enum.GetValues<AssGladiatorPart>();

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AssGladiatorPart part) => part switch
    {
        AssGladiatorPart.Pull => 0f,
        AssGladiatorPart.CurseOfTheFallen => 88.5f,
        AssGladiatorPart.HatefulVisage => 131.0f,
        AssGladiatorPart.AccursedVisage => 167.5f,
        AssGladiatorPart.CurseOfTheMonument => 206.5f,
        AssGladiatorPart.LastSpecters => 253.5f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
