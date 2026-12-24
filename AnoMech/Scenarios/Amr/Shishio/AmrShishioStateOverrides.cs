using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Shishio;

// How often he breathes in at Smokeater. The more clouds he has eaten, the bigger the rest are.
public enum AmrBreaths { One, Two, Three }

public enum AmrWail { SpreadFirst, StackFirst }

public enum AmrVortex { OutThenIn, InThenOut }

// The way of Noble Pursuit after the north and the south: the corner he turns to, then straight up that side or across to the
// far corner first.
public enum AmrPursuit { EastThenUp, EastThenAcross, WestThenUp, WestThenAcross }

public enum AmrThralls { CardinalsFirst, CornersFirst }

// What Vengeful Souls has for a player: a tower to stand in, or Stygian Aura round it.
public enum AmrSouls { Tower, Aura }

public sealed class AmrShishioStateOverrides
{
    public AmrShishioPart? StartFrom { get; set; }

    public AmrBreaths? FirstClouds { get; set; }
    public AmrPursuit? NoblePursuit { get; set; }
    public PartyRole? StackOn { get; set; }
    public AmrWail? FirstWail { get; set; }
    public AmrThralls? Thralls { get; set; }
    public AmrWail? SecondWail { get; set; }
    public AmrVortex? SecondVortex { get; set; }
    public PerRoleSetting<AmrSouls> Souls { get; set; } = new();
    public AmrBreaths? LastClouds { get; set; }
    public AmrBreaths? LastLines { get; set; }
    public AmrWail? LastWail { get; set; }
    public AmrVortex? LastVortex { get; set; }

    // Headless runs pin the part here. Internal, so settings sync, the summary and a kept setup skip it.
    internal AmrShishioPart? Parts { get; set; }

    internal AmrShishioPart Part => Parts ?? StartFromSetting.Of(StartFrom, AmrShishioParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (FirstClouds is { } first && first == LastClouds) conflicts.Add("The last clouds never take as many breaths as the first.");
        if (!PerRole.SeatsActive) return conflicts;
        conflicts.AtMost(2, Souls.Held(PartySeats.Light, AmrSouls.Tower), "a tower");
        conflicts.AtMost(2, Souls.Held(PartySeats.Light, AmrSouls.Aura), "Stygian Aura");
        return conflicts;
    }
}
