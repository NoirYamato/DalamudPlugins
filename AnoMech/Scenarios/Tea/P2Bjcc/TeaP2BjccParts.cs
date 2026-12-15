using System;
using System.Collections.Generic;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

// The fight's parts, in order.
public enum TeaP2BjccPart
{
    Chakrams = 10,
    MissileCommand = 20,
    Verdict = 30,
    SuperJump = 40,
}

// The parts a run plays, First to Last, each on its own clock: Start says when on the run's clock it begins.
public sealed record TeaP2BjccParts(TeaP2BjccPart First, TeaP2BjccPart Last)
{
    // What a run plays: the fight from J Kick to both bosses' fall.
    public static readonly TeaP2BjccParts Whole = new(TeaP2BjccPart.Chakrams, TeaP2BjccPart.SuperJump);

    public bool Plays(TeaP2BjccPart part) => part >= First && part <= Last;

    public float Start(TeaP2BjccPart part) => FightClock(part) - FightClock(First);

    // Where `part` starts on the fight's clock, which runs from J Kick.
    public static float FightClock(TeaP2BjccPart part) => part switch
    {
        TeaP2BjccPart.Chakrams => P2Duration.ChakramsPartStartsAt,
        TeaP2BjccPart.MissileCommand => P2Duration.MissileCommandPartStartsAt,
        TeaP2BjccPart.Verdict => P2Duration.VerdictPartStartsAt,
        TeaP2BjccPart.SuperJump => P2Duration.SuperJumpPartStartsAt,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no timeline for this part yet"),
    };

    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<TeaP2BjccPart> All { get; } = Enum.GetValues<TeaP2BjccPart>();

    // From Start from to the end, unless a headless run pins both ends; a pinned last before its first is the first.
    public static TeaP2BjccParts From(TeaP2BjccStateOverrides overrides)
    {
        if (overrides.Parts is { } pinned)
            return new TeaP2BjccParts(pinned.First, pinned.Last < pinned.First ? pinned.First : pinned.Last);
        return new TeaP2BjccParts(StartFromSetting.Of(overrides.StartFrom, All), Whole.Last);
    }
}
