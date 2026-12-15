using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

// User-forced rolls and setup for TeaP2BjccState, bound by the scenario's settings UI; null leaves a roll random.
public sealed class TeaP2BjccStateOverrides
{
    // Where the run starts; null plays the whole fight from J Kick.
    public TeaP2BjccPart? StartFrom { get; set; }

    public TeaP2NisiStartsOn? NisiStartOn { get; set; }

    public TeaP2ChakramAxis? Chakrams { get; set; }

    // A seat's first Nisi: the Nisi land on its group, and it takes that colour.
    public PerRoleSetting<TeaP2NisiColour> Nisi { get; set; } = new();

    // Whether a healer's seat takes the first Compressed Water, a damage dealer's the first Compressed Lightning. A tank
    // takes the lightning only with no damage dealer alive, and asks nothing.
    public PerRoleSetting<bool> CompressedDebuff { get; set; } = new();

    // Missile Command's: the tank the ice marker goes on, and whether a damage dealer's seat takes an Enumeration marker.
    // A tank's or a healer's row asks nothing.
    public TeaP2BjccIceOn? IceOn { get; set; }
    public PerRoleSetting<bool> Enumeration { get; set; } = new();

    // Headless runs pin these, both ends of the parts among them. Internal, so settings sync, the summary and a kept setup
    // skip them.
    internal (TeaP2BjccPart First, TeaP2BjccPart Last)? Parts { get; set; }
    internal IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)>? FirstNisi { get; set; }
    internal PartyRole? FirstWater { get; set; }
    internal PartyRole? FirstLightning { get; set; }
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? ChakramAims { get; set; }
    internal IReadOnlyList<PartyRole>? FirstWaterMovesTo { get; set; }
    internal PartyRole? IceTank { get; set; }
    internal (PartyRole First, PartyRole Second)? EnumerationPair { get; set; }

    // A seat's Final Judgment: Verdict gives it that colour, which it trades with whoever of its group had it.
    public PerRoleSetting<TeaP2NisiColour> Verdict { get; set; } = new();

    // Headless runs pin these too.
    internal IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)>? VerdictColours { get; set; }
    internal IReadOnlyList<PartyRole>? SecondWaterMovesTo { get; set; }
    internal IReadOnlyList<PartyRole>? ThirdWaterMovesTo { get; set; }

    // The first Nisi land on one group, each colour on one of its seats; one healer takes the water and one damage
    // dealer the lightning; two damage dealers take the Enumeration markers. A local run knows no seat but the player's,
    // which isn't known until it starts: there Your Nisi already names the group.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive)
        {
            if (NisiStartOn is not null && Nisi.Mine is not null)
                conflicts.Add("Nisi start on and Your Nisi both pick whom the first Nisi land on, and Your Nisi already puts them on your own group: leave one of them on Auto.");
            return conflicts;
        }
        var asked = PerRole.All.Where(seat => Nisi[seat] is not null).ToList();
        var groups = asked.Select(seat => TeaP2BjccState.Supports.Contains(seat) ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers).Distinct().ToList();
        if (groups.Count > 1)
            conflicts.Add($"{SettingsConflicts.Seats(asked)} ask for a Nisi colour, but the first Nisi land on one group: the supports or the damage dealers.");
        else if (groups.Count == 1 && NisiStartOn is { } startsOn && startsOn != groups[0])
            conflicts.Add($"Nisi start on names the {Label(startsOn)}, but {SettingsConflicts.Seats(asked)} ask for a colour of their own.");
        foreach (var colour in Enum.GetValues<TeaP2NisiColour>())
            conflicts.AtMost(1, asked.Where(seat => Nisi[seat] == colour).ToList(), $"the {Label(colour)} Nisi");
        PartyRole[] healers = [RegenHealer, ShieldHealer];
        conflicts.AtMost(1, healers.Where(seat => CompressedDebuff[seat] == true).ToList(), "Compressed Water");
        conflicts.AtLeast(1, healers.Where(seat => CompressedDebuff[seat] == false).ToList(), healers.Length, "Compressed Water");
        conflicts.AtMost(1, TeaP2BjccState.DamageDealers.Where(seat => CompressedDebuff[seat] == true).ToList(), "Compressed Lightning");
        conflicts.AtLeast(1, TeaP2BjccState.DamageDealers.Where(seat => CompressedDebuff[seat] == false).ToList(), TeaP2BjccState.DamageDealers.Length,
            "Compressed Lightning");
        conflicts.AtMost(P2Rules.EnumerationMarkers, TeaP2BjccState.DamageDealers.Where(seat => Enumeration[seat] == true).ToList(), "an Enumeration marker");
        conflicts.AtLeast(P2Rules.EnumerationMarkers, TeaP2BjccState.DamageDealers.Where(seat => Enumeration[seat] == false).ToList(),
            TeaP2BjccState.DamageDealers.Length, "an Enumeration marker");
        ValidateTheVerdict(conflicts);
        return conflicts;
    }

    // Each colour's Final Judgment lands on one support and one damage dealer.
    private void ValidateTheVerdict(SettingsConflicts conflicts)
    {
        foreach (var colour in Enum.GetValues<TeaP2NisiColour>())
        {
            conflicts.AtMost(1, TeaP2BjccState.Supports.Where(seat => Verdict[seat] == colour).ToList(), $"a support's {Label(colour)} Final Judgment");
            conflicts.AtMost(1, TeaP2BjccState.DamageDealers.Where(seat => Verdict[seat] == colour).ToList(), $"a damage dealer's {Label(colour)} Final Judgment");
        }
    }

    internal static string Label(TeaP2NisiStartsOn group) => group == TeaP2NisiStartsOn.Supports ? "supports" : "damage dealers";

    internal static string Label(TeaP2NisiColour colour) => colour switch
    {
        TeaP2NisiColour.Alpha => "blue",
        TeaP2NisiColour.Beta => "orange",
        TeaP2NisiColour.Gamma => "purple",
        _ => "green",
    };
}
