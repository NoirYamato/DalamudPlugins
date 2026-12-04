using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

// User-forced rolls and setup for TeaP4PerfectAlexanderState, bound by the scenario's settings UI; null leaves a roll
// random.
public sealed class TeaP4PerfectAlexanderStateOverrides
{
    // Headless runs pin these, a later start or an earlier end among them, which no setting offers: a player's run plays
    // the whole fight. Internal, so settings sync, the summary and a kept setup skip them.
    internal (TeaP4PerfectAlexanderPart First, TeaP4PerfectAlexanderPart Last)? Parts { get; set; }
    internal bool PlayerPressesItsOwnActions { get; set; }

    // The Final Word part's: each seat's status, which order comes first, which Optical Sight comes first, and whether a
    // seat takes a stack marker.
    public PerRoleSetting<TeaP4FinalWordKind> FinalWord { get; set; } = new();
    public TeaP4Order? FirstOrder { get; set; }
    public TeaP4OpticalSightKind? FirstOpticalSight { get; set; }
    public PerRoleSetting<bool> StackMarker { get; set; } = new();

    // Tests pin these: the whole dealing, and the two the stack's markers go on.
    internal IReadOnlyList<TeaP4MarchRole>? FinalWordDeal { get; set; }
    internal (PartyRole First, PartyRole Second)? StackMarked { get; set; }

    // A local run knows no seat but the player's, whose own row can't conflict.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        conflicts.AtMost(1, Asking(TeaP4FinalWordKind.LightBeacon), "the light beacon");
        conflicts.AtMost(3, Asking(TeaP4FinalWordKind.Light), "a light follower's Final Word");
        conflicts.AtMost(1, Asking(TeaP4FinalWordKind.DarkBeacon), "the dark beacon");
        conflicts.AtMost(3, Asking(TeaP4FinalWordKind.Dark), "a dark follower's Final Word");
        conflicts.AtMost(TeaP4Constants.P4Rules.StackMarkers, PerRole.All.Where(seat => StackMarker[seat] == true).ToList(), "a stack marker");
        conflicts.AtLeast(TeaP4Constants.P4Rules.StackMarkers, PerRole.All.Where(seat => StackMarker[seat] == false).ToList(), PerRole.All.Length,
            "a stack marker");
        return conflicts;
    }

    private List<PartyRole> Asking(TeaP4FinalWordKind kind) => PerRole.All.Where(seat => FinalWord[seat] == kind).ToList();
}
