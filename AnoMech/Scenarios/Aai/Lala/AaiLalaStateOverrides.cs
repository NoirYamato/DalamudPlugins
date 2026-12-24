using System;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Lala;

public enum AaiLalaCorner { NorthWest, NorthEast, SouthEast, SouthWest }

public enum AaiLalaWall { North, East, South, West }

// How many mines a player sets off.
public enum AaiLalaMines { One, Two, Three }

// How many hits a player takes from the orb and the cubes.
public enum AaiLalaHits { One, Two, Three, Four }

public enum AaiLalaMarker { Yes, No }

// Which rows of the free tiles the golems stand at, counted from the bright corner.
public enum AaiLalaGolemRows { FirstAndThird, SecondAndFourth }

public sealed class AaiLalaStateOverrides
{
    public AaiLalaPart? StartFrom { get; set; }

    public PerRoleSetting<AaiLalaSide> FirstUnseen { get; set; } = new();
    public PerRoleSetting<AaiLalaTurn> FirstTurn { get; set; } = new();

    public AaiLalaCorner? MineGap { get; set; }
    public PerRoleSetting<AaiLalaMines> Mines { get; set; } = new();
    public PerRoleSetting<AaiLalaMarker> MineMarkers { get; set; } = new();
    public PerRoleSetting<AaiLalaTurn> MarchTurn { get; set; } = new();

    public AaiLalaWall? OrbAt { get; set; }
    public PerRoleSetting<AaiLalaHits> Hits { get; set; } = new();

    public AaiLalaCorner? BrightCorner { get; set; }
    public AaiLalaGolemRows? GolemRows { get; set; }

    public PerRoleSetting<AaiLalaSide> LastUnseen { get; set; } = new();
    public PerRoleSetting<AaiLalaTurn> LastTurn { get; set; } = new();

    // Headless runs pin these here. Internal, so settings sync, the summary and a kept setup skip them.
    internal AaiLalaPart? Parts { get; set; }
    internal AaiLalaSide? BlightsLeave { get; set; }
    internal int? ArraysTurned { get; set; }
    internal int? FirstOrbOnRun { get; set; }
    internal bool? LastOrbIsEarly { get; set; }

    internal AaiLalaPart Part => Parts ?? StartFromSetting.Of(StartFrom, AaiLalaParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var side in Enum.GetValues<AaiLalaSide>())
        {
            conflicts.AtMost(1, FirstUnseen.Held(PartySeats.Light, side), $"{side} Unseen at the first Analysis");
            conflicts.AtMost(1, LastUnseen.Held(PartySeats.Light, side), $"{side} Unseen at the second Analysis");
        }
        foreach (var mines in Enum.GetValues<AaiLalaMines>())
            conflicts.AtMost(AaiLalaState.MineCards.Count(card => card == mines), Mines.Held(PartySeats.Light, mines), $"{(int)mines + 1} at Planar Tactics");
        conflicts.AtMost(2, MineMarkers.Held(PartySeats.Light, AaiLalaMarker.Yes), "a stack marker at Planar Tactics");
        conflicts.AtMost(2, MineMarkers.Held(PartySeats.Light, AaiLalaMarker.No), "no stack marker at Planar Tactics");
        foreach (var hits in Enum.GetValues<AaiLalaHits>())
            conflicts.AtMost(1, Hits.Held(PartySeats.Light, hits), $"{(int)hits + 1} at Spatial Tactics");
        return conflicts;
    }
}
