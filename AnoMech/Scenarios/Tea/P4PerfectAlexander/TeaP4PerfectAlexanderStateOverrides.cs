using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

// User-forced rolls and setup for TeaP4PerfectAlexanderState; null leaves a roll random.
public sealed class TeaP4PerfectAlexanderStateOverrides
{
    // Where the run starts; null plays the whole phase from the Final Word.
    public TeaP4PerfectAlexanderPart? StartFrom { get; set; }

    // Headless runs pin these, both ends of the parts among them. Internal, so settings sync, the summary and a kept setup
    // skip them.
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

    // Alpha's: each seat's role, the order the projections show first and the one the safe clone shows, and which clone
    // fires no cross.
    public PerRoleSetting<TeaP4AlphaRole> AlphaRole { get; set; } = new();
    public TeaP4Order? AlphaFirst { get; set; }
    public TeaP4Order? AlphaSecond { get; set; }
    public TeaP4SafeClone? AlphaSafeClone { get; set; }

    // Tests pin these: alpha's whole dealing, in its slot order, and whether the clones' crosses are drawn ahead of their
    // fire, which a helper budget test turns off.
    internal IReadOnlyList<PartyRole>? AlphaOrderPin { get; set; }
    internal bool CrossOmens { get; set; }

    // Beta's: each seat's role, spread or stack, and the side Radiant Sacrament goes off on.
    public PerRoleSetting<TeaP4BetaRole> BetaRole { get; set; } = new();
    public TeaP4OpticalSightKind? BetaOpticalSight { get; set; }
    public TeaP4RadiantSide? BetaRadiantSacrament { get; set; }

    // Tests pin these: beta's whole dealing, in its slot order, and the bearings of the clone that stays north and of
    // the one that casts Radiant Sacrament, never the north one.
    internal IReadOnlyList<PartyRole>? BetaOrderPin { get; set; }
    internal float? BetaNorthClone { get; set; }
    internal float? BetaRadiantJumper { get; set; }

    // The Judgment part's internal pins: each Almighty Judgment's first wave, and Irresistible Grace's target order.
    internal IReadOnlyList<int>? FirstWaves { get; set; }
    internal IReadOnlyList<PartyRole>? GraceTargets { get; set; }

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
        conflicts.AtMost(3, Asking(TeaP4AlphaRole.Nothing), "nothing in alpha");
        conflicts.AtMost(3, Asking(TeaP4AlphaRole.AggravatedAssault), "an Aggravated Assault in alpha");
        conflicts.AtMost(1, Asking(TeaP4AlphaRole.Defamation), "alpha's defamation");
        conflicts.AtMost(1, Asking(TeaP4AlphaRole.SharedSentence), "alpha's Shared Sentence");
        foreach (var role in Enum.GetValues<TeaP4BetaRole>())
            conflicts.AtMost(1, PerRole.All.Where(seat => BetaRole[seat] == role).ToList(), BetaRoleName(role));
        return conflicts;
    }

    private static string BetaRoleName(TeaP4BetaRole role) => role switch
    {
        TeaP4BetaRole.LightBeacon => "beta's light beacon",
        TeaP4BetaRole.LightLong => "beta's light long",
        TeaP4BetaRole.LightShort => "beta's light short",
        TeaP4BetaRole.LightSharedSentence => "beta's light Shared Sentence",
        TeaP4BetaRole.DarkBeacon => "beta's dark beacon",
        TeaP4BetaRole.DarkLong => "beta's dark long",
        TeaP4BetaRole.DarkShort => "beta's dark short",
        _ => "beta's dark nothing",
    };

    private List<PartyRole> Asking(TeaP4FinalWordKind kind) => PerRole.All.Where(seat => FinalWord[seat] == kind).ToList();

    private List<PartyRole> Asking(TeaP4AlphaRole role) => PerRole.All.Where(seat => AlphaRole[seat] == role).ToList();
}
