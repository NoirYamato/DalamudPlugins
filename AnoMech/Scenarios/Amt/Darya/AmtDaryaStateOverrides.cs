using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amt.Darya;

public sealed class AmtDaryaStateOverrides
{
    public AmtDaryaPart? StartFrom { get; set; }

    public AmtDaryaWaveKind? FirstWave { get; set; }

    public PerRoleSetting<AmtDaryaArrow> FirstArrow { get; set; } = new();
    public PerRoleSetting<AmtDaryaMark> FirstMark { get; set; } = new();
    public AmtDaryaFreeCorners? FreeCorners { get; set; }

    public AmtDaryaCorner? WallsStartAt { get; set; }
    public AmtDaryaAxis? WallsCones { get; set; }

    public PerRoleSetting<AmtDaryaArrow> SecondArrow { get; set; } = new();
    public PerRoleSetting<AmtDaryaMark> SecondMark { get; set; } = new();
    public AmtDaryaWall? CrackedBubble { get; set; }

    public AmtDaryaLanes? SecondCallsLanes { get; set; }
    public AmtDaryaLanes? ThirdCallsLanes { get; set; }

    public PerRoleSetting<AmtDaryaShackle> Shackle { get; set; } = new();
    public PerRoleSetting<AmtDaryaMark> LastMark { get; set; } = new();
    public AmtDaryaWall? FirstBubbles { get; set; }

    // Headless runs pin these here. Internal, so settings sync, the summary and a kept setup skip them.
    internal AmtDaryaPart? Parts { get; set; }
    internal AmtDaryaDiagonal? FirstCones { get; set; }
    internal AmtDaryaWall? LooksTo { get; set; }
    internal AmtDaryaAxis? TreasuresCones { get; set; }
    internal AmtDaryaDiagonal? LastCones { get; set; }

    internal AmtDaryaPart Part => Parts ?? StartFromSetting.Of(StartFrom, AmtDaryaParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (SecondCallsLanes is { } lanes && lanes == ThirdCallsLanes)
            conflicts.Add("Echoed Reprise never starts with the lanes the Serenade before it started with.");
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var (marks, when) in new[] { (FirstMark, "the first march"), (SecondMark, "the second march") })
        {
            conflicts.AtMost(2, marks.Held(PartySeats.Light, AmtDaryaMark.Yes), $"a Tidalspout after {when}");
            conflicts.AtMost(2, marks.Held(PartySeats.Light, AmtDaryaMark.No), $"no Tidalspout after {when}");
        }
        conflicts.AtMost(2, LastMark.Held(PartySeats.Light, AmtDaryaMark.Yes), "the last Hydrobullet");
        conflicts.AtMost(2, LastMark.Held(PartySeats.Light, AmtDaryaMark.No), "no last Hydrobullet");
        var (near, far) = (Shackle.Held(PartySeats.Light, AmtDaryaShackle.NearShore), Shackle.Held(PartySeats.Light, AmtDaryaShackle.FarShore));
        if (near.Count + far.Count == 4 && near.Count % 2 == 1) conflicts.Add("Sea Shackles tie two and two together, so an even number wear each kind.");
        return conflicts;
    }
}
