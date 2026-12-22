using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;

namespace AnoMech.Scenarios.Umad.P1Kefka;

public enum UmadP1Roles { Supports, Dps }

public enum UmadP1Fire { Stack, Spread }

public enum UmadP1Half { West, East }

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a roll to the run.
public sealed class UmadP1KefkaStateOverrides
{
    // Where the run starts; null plays the whole phase from the pull.
    public UmadP1KefkaPart? StartFrom { get; set; }

    public UmadP1Roles? PulseWave { get; set; }
    public UmadOrb? FirstIceOrb { get; set; }
    public UmadP1Fire? FirstFire { get; set; }
    public UmadOrb? FirstFireOrb { get; set; }
    public UmadOrb? SecondIceOrb { get; set; }
    public UmadOrb? SecondThunderOrb { get; set; }

    public UmadOrb? ThirdIceOrb { get; set; }
    public UmadP1Roles? FirstMeteors { get; set; }
    public UmadP1Half? FirstCleave { get; set; }
    public UmadP1Roles? SecondMeteors { get; set; }
    public UmadP1Half? SecondCleave { get; set; }

    // Tele-trouncing's rows, as its own scenario had them.
    public UmadP1Roles? DifferentArrows { get; set; }
    public UmadP1Roles? Confused { get; set; }
    public bool? GazeInverted { get; set; }
    public UmadP1Fire? LastFire { get; set; }
    public UmadOrb? LastFireOrb { get; set; }
    public UmadOrb? LastThunderOrb { get; set; }

    // Which quarters go off, each time: true for the north-west and south-east ones.
    internal IReadOnlyList<bool>? IceQuarters { get; set; }
    internal (bool Flipped, int RealOffset)? SecondThunder { get; set; }
    internal (PartyRole Support, PartyRole Dps)? FirstFireStacks { get; set; }

    // Who Wave Cannon's four lines are on.
    internal IReadOnlyList<PartyRole>? WaveCannon { get; set; }

    // Who Double-Trouble Trap marks first, and for its first two stacks the seats in the order they pass it on.
    internal (PartyRole Support, PartyRole Dps)? Trap { get; set; }
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? TrapPasses { get; set; }

    internal UmadP1TeleTrouncingStateOverrides TeleTrouncingPin { get; set; } = new();

    // `trap` is who carries Double-Trouble Trap as Tele-trouncing starts.
    internal UmadP1TeleTrouncingStateOverrides TeleTrouncing((PartyRole? Support, PartyRole? Dps) trap) => new()
    {
        DpsGetsDifferent = Dps(DifferentArrows) ?? TeleTrouncingPin.DpsGetsDifferent,
        DpsGetsConfused = Dps(Confused) ?? TeleTrouncingPin.DpsGetsConfused,
        MatchingDirections = TeleTrouncingPin.MatchingDirections,
        DifferentCycleRoles = TeleTrouncingPin.DifferentCycleRoles,
        DifferentPolarity = TeleTrouncingPin.DifferentPolarity,
        ConfettiStackSupport = trap.Support,
        ConfettiStackDps = trap.Dps,
        GazeInverted = GazeInverted ?? TeleTrouncingPin.GazeInverted,
        FireIsStack = LastFire is { } fire ? fire == UmadP1Fire.Stack : TeleTrouncingPin.FireIsStack,
        FireIsLie = Fake(LastFireOrb) ?? TeleTrouncingPin.FireIsLie,
        FireStackSupport = TeleTrouncingPin.FireStackSupport,
        FireStackDps = TeleTrouncingPin.FireStackDps,
        ThunderIsLie = Fake(LastThunderOrb) ?? TeleTrouncingPin.ThunderIsLie,
        ThunderOrientationFlipped = TeleTrouncingPin.ThunderOrientationFlipped,
        ThunderRealOffset = TeleTrouncingPin.ThunderRealOffset,
    };

    private static bool? Dps(UmadP1Roles? roles) => roles is { } picked ? picked == UmadP1Roles.Dps : null;

    private static bool? Fake(UmadOrb? orb) => orb is { } picked ? picked == UmadOrb.Fake : null;
}
