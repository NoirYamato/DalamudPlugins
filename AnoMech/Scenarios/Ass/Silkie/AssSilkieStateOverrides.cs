using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ass.Silkie;

// Silkie's tail and a puff alike: green goes off all round but close by, blue in a cross, yellow in four cones.
public enum AssSuds { Green, Blue, Yellow }

public enum AssSide { East, West }

// The second Fresh Puff: on the four sides or in the four corners, and which opposite two are blue.
public enum AssTetheredPuffs { SidesBlueNorthSouth, SidesBlueEastWest, CornersBlueNorthWest, CornersBlueNorthEast }

// The index into AssSilkieState's rows of the third Fresh Puff.
public enum AssPuffRows { First, Second, Third, Fourth }

// The columns of the third Fresh Puff, west to east.
public enum AssColumn { First, Second, Third, Fourth }

// The puffs of the last Fresh Puff, counted from Silkie.
public enum AssLastPuff { First, Second, Third, Fourth }

public sealed class AssSilkieStateOverrides
{
    public AssSilkiePart? StartFrom { get; set; }

    public AssSuds? NorthPuff { get; set; }
    public AssSuds? SouthWestPuff { get; set; }
    public AssSide? FirstSweep { get; set; }
    public PartyRole? FirstSoapOn { get; set; }

    public AssSuds? TethersTail { get; set; }
    public AssTetheredPuffs? TetheredPuffs { get; set; }
    public PerRoleSetting<AssSuds> TetheredTo { get; set; } = new();
    public AssSuds? SecondSoap { get; set; }
    public PartyRole? SecondSoapOn { get; set; }

    public AssPuffRows? Rows { get; set; }
    public AssColumn? DryColumn { get; set; }

    public AssSide? LastSweep { get; set; }
    public PerRoleSetting<AssLastPuff> LastPuff { get; set; } = new();

    // Headless runs pin the part here. Internal, so settings sync, the summary and a kept setup skip it.
    internal AssSilkiePart? Parts { get; set; }

    internal AssSilkiePart Part => Parts ?? StartFromSetting.Of(StartFrom, AssSilkieParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var colour in new[] { AssSuds.Blue, AssSuds.Yellow })
            conflicts.AtMost(2, TetheredTo.Held(PartySeats.Light, colour), colour == AssSuds.Blue ? "a blue puff" : "a yellow puff");
        foreach (var puff in Enum.GetValues<AssLastPuff>())
            conflicts.AtMost(1, LastPuff.Held(PartySeats.Light, puff), $"puff {(int)puff + 1}");
        return conflicts;
    }
}
