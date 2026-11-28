using System;
using System.Collections.Generic;
using System.Linq;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

// The fight's parts, in order. Kept setups hold these as numbers; the gaps leave room for a part before or between.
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
    // What Start from offers, in the fight's order: a part is offered once its strat clears it.
    public static readonly IReadOnlyList<TeaP2BjccPart> Built = [TeaP2BjccPart.Chakrams, TeaP2BjccPart.MissileCommand, TeaP2BjccPart.Verdict, TeaP2BjccPart.SuperJump];

    // Where a run starts unless it is asked to start later.
    public static TeaP2BjccPart DefaultFirst => Built[0];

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

    public static TeaP2BjccParts From(TeaP2BjccStateOverrides overrides) => From(overrides, Built);

    // What the settings ask for: from Start from, when that part is built, else from the first built, on through every
    // part built after it until one is not. A headless run's pin is taken as it is, built or not.
    internal static TeaP2BjccParts From(TeaP2BjccStateOverrides overrides, IReadOnlyList<TeaP2BjccPart> built)
    {
        if (overrides.Parts is { } pinned)
            return new TeaP2BjccParts(pinned.First, pinned.Last < pinned.First ? pinned.First : pinned.Last);
        var first = overrides.StartFrom is { } asked && built.Contains(asked) ? asked : built[0];
        var last = first;
        foreach (var part in Enum.GetValues<TeaP2BjccPart>().Where(part => part > first))
        {
            if (!built.Contains(part)) break;
            last = part;
        }
        return new TeaP2BjccParts(first, last);
    }
}
