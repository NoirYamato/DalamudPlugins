using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Aai.Statice;

public enum AaiStaticePart
{
    Pull,
    FirstDartboard,
    Balloons,
    FirstPresents,
    LastDartboard,
    LastPresents,
}

public static class AaiStaticeParts
{
    public static IReadOnlyList<AaiStaticePart> All { get; } = Enum.GetValues<AaiStaticePart>();

    // Just past her last swing.
    public const float FightEnds = 336.6f;

    // Where `part` starts on the fight's clock, which runs from the pull.
    public static float FightClock(AaiStaticePart part) => part switch
    {
        AaiStaticePart.Pull => 0f,
        AaiStaticePart.FirstDartboard => 81.0f,
        AaiStaticePart.Balloons => 131.3f,
        AaiStaticePart.FirstPresents => 178.5f,
        AaiStaticePart.LastDartboard => 218.6f,
        AaiStaticePart.LastPresents => 259.8f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
