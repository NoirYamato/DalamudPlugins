using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amt.Swordmaster;

public enum AmtFirstTask
{
    Line,
    Portent,
}

public sealed class AmtSwordmasterStateOverrides
{
    public AmtSwordmasterPart? StartFrom { get; set; }

    public bool? FirstHeavenIsNear { get; set; }
    public bool? FirstHeavenIsShared { get; set; }
    public PerRoleSetting<AmtMark> FirstMarks { get; set; } = new();
    public bool? SecondHeavenIsNear { get; set; }
    public bool? SecondHeavenIsShared { get; set; }
    public PerRoleSetting<AmtMark> SecondMarks { get; set; } = new();
    public bool? ThirdHeavenIsNear { get; set; }
    public bool? ThirdHeavenIsShared { get; set; }
    public PerRoleSetting<AmtMark> ThirdMarks { get; set; } = new();

    public PerRoleSetting<AmtSide> FirstHole { get; set; } = new();
    public PerRoleSetting<AmtFirstTask> FirstTask { get; set; } = new();
    public AmtEcho? FirstEcho { get; set; }
    public AmtSide? LastWounds { get; set; }
    public PartyRole? FirstMawAt { get; set; }
    public PartyRole? SecondMawAt { get; set; }

    public PerRoleSetting<AmtAxis> SecondHoles { get; set; } = new();
    public PerRoleSetting<AmtSide> SecondLine { get; set; } = new();
    public AmtAxis? SecondCones { get; set; }

    public PerRoleSetting<AmtCorner> ThirdHoles { get; set; } = new();
    public PerRoleSetting<AmtSide> KeptHole { get; set; } = new();
    public AmtAxis? ThirdCones { get; set; }

    public AmtCorner? PlummetAt { get; set; }
    public bool? RocksRunNorthWestToSouthEast { get; set; }
    public AmtBonds? Bonds { get; set; }

    public PerRoleSetting<AmtSide> LastHole { get; set; } = new();
    public AmtAxis? LastCones { get; set; }

    // Headless runs pin these here. Internal, so settings sync, the summary and a kept setup skip them.
    internal AmtSwordmasterPart? Parts { get; set; }
    internal IReadOnlyList<AmtWave>? SmallWaves { get; set; }
    internal IReadOnlyList<AmtWave>? LargeWaves { get; set; }

    internal AmtSwordmasterPart Part => Parts ?? StartFromSetting.Of(StartFrom, AmtSwordmasterParts.All);

    internal IReadOnlyList<(bool? IsNear, bool? IsShared, PerRoleSetting<AmtMark> Marks)> Heavens =>
    [
        (FirstHeavenIsNear, FirstHeavenIsShared, FirstMarks),
        (SecondHeavenIsNear, SecondHeavenIsShared, SecondMarks),
        (ThirdHeavenIsNear, ThirdHeavenIsShared, ThirdMarks),
    ];

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive)
        {
            TheKeptHoleIsOneOfTheTwo(ThirdHoles.Mine, KeptHole.Mine);
            return conflicts;
        }

        foreach (var role in PartySeats.Light.Roles) TheKeptHoleIsOneOfTheTwo(ThirdHoles[role], KeptHole[role]);
        foreach (var mark in Enum.GetValues<AmtMark>())
            foreach (var heaven in Heavens)
                conflicts.AtMost(1, heaven.Marks.Held(PartySeats.Light, mark), "the same mark of Near or Far from Heaven");
        foreach (var side in Enum.GetValues<AmtSide>())
        {
            conflicts.AtMost(2, FirstHole.Held(PartySeats.Light, side), "the same open side of the first Malefic Quartering");
            conflicts.AtMost(1, SecondLine.Held(PartySeats.Light, side), "the line from the same wall");
            conflicts.AtMost(1, LastHole.Held(PartySeats.Light, side), "the same open side of the last Malefic Quartering");
        }
        conflicts.AtMost(2, FirstTask.Held(PartySeats.Light, AmtFirstTask.Line), "a line of the first Malefic Quartering");
        conflicts.AtMost(2, FirstTask.Held(PartySeats.Light, AmtFirstTask.Portent), "a tether of the first Malefic Quartering");
        foreach (var axis in Enum.GetValues<AmtAxis>())
            conflicts.AtMost(2, SecondHoles.Held(PartySeats.Light, axis), "the same two open sides of the second Malefic Quartering");
        foreach (var corner in Enum.GetValues<AmtCorner>())
            conflicts.AtMost(1, ThirdHoles.Held(PartySeats.Light, corner), "the same two open sides of the third Malefic Quartering");
        if (AmtSideExtensions.EastAndWest.Any(side => FirstHole.Held(PartySeats.Light, side).Count > 0)
            && AmtSideExtensions.NorthAndSouth.Any(side => FirstHole.Held(PartySeats.Light, side).Count > 0))
            conflicts.Add("The first Malefic Quartering opens sides across from each other alone.");
        return conflicts;

        void TheKeptHoleIsOneOfTheTwo(AmtCorner? holes, AmtSide? kept)
        {
            if (holes is { } two && kept is { } one && !two.Sides().Contains(one))
                conflicts.Add("The side left open at the third Malefic Quartering is one of the two that were open before it.");
        }
    }
}
