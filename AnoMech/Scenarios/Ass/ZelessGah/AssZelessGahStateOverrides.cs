using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ass.ZelessGah;

// How a portal turns: orange arrows clockwise, blue ones counterclockwise.
public enum AssArrows { Orange, Blue }

// Where the balls on the sideways portals of the first Infern Brand go: at least one of them to the middle row.
public enum AssSideBalls { BothToTheMiddle, SouthernToTheWall, NorthernToTheWall }

// Whom Firesteel Strike jumps on.
public enum AssStrike { First, Second, Neither }

public enum AssFontSide { North, West }

// A player's own portal at Banishment, by the row they start on.
public enum AssOwnPortal { OuterNorth, InnerNorth, InnerSouth, OuterSouth }

public enum AssRodPair { Inner, Outer }

public enum AssMiddleFont { AlongTheRow, AlongTheColumn }

// The fifth Infern Brand: he falls before the wires matter, or every wire is cut and he falls at his enrage.
public enum AssLastWires { FallsFirst, Played }

public sealed class AssZelessGahStateOverrides
{
    public AssZelessGahPart? StartFrom { get; set; }

    public AssLastWires? LastWires { get; set; }

    public AssArrows? SouthArrows { get; set; }
    public AssArrows? NorthArrows { get; set; }
    public AssSideBalls? SideBalls { get; set; }
    public PerRoleSetting<AssStrike> FirstStrikes { get; set; } = new();

    public AssFontSide? FirstFonts { get; set; }
    public PerRoleSetting<AssNumber> FirstNumbers { get; set; } = new();

    public AssRodPair? FirstRods { get; set; }
    public PerRoleSetting<AssOwnPortal> OwnPortals { get; set; } = new();

    public AssMiddleFont? MiddleFont { get; set; }
    public PerRoleSetting<AssStrike> LastStrikes { get; set; } = new();

    public PerRoleSetting<AssNumber> LastNumbers { get; set; } = new();

    // Headless runs pin the part here. Internal, so settings sync, the summary and a kept setup skip it.
    internal AssZelessGahPart? Parts { get; set; }

    internal AssZelessGahPart Part => Parts ?? StartFromSetting.Of(StartFrom, AssZelessGahParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var strikes in new[] { FirstStrikes, LastStrikes })
        {
            conflicts.AtMost(1, strikes.Held(PartySeats.Light, AssStrike.First), "the first Firesteel Strike");
            conflicts.AtMost(1, strikes.Held(PartySeats.Light, AssStrike.Second), "the second Firesteel Strike");
            conflicts.AtMost(2, strikes.Held(PartySeats.Light, AssStrike.Neither), "neither Firesteel Strike");
        }
        foreach (var number in Enum.GetValues<AssNumber>())
        {
            conflicts.AtMost(1, FirstNumbers.Held(PartySeats.Light, number), $"brand {(int)number + 1} of the first wires");
            conflicts.AtMost(1, LastNumbers.Held(PartySeats.Light, number), $"brand {(int)number + 1} of the last wires");
        }
        foreach (var portal in Enum.GetValues<AssOwnPortal>())
            conflicts.AtMost(1, OwnPortals.Held(PartySeats.Light, portal), "the same portal");
        return conflicts;
    }
}
