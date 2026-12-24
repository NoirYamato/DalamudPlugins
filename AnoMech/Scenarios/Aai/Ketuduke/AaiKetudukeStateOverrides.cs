using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Ketuduke;

public enum AaiPair { Supports, Dps }

public enum AaiHydro { Stacks, Spreads }

// Which quarters the first wind blows over.
public enum AaiWinds { FirstNorthEastAndSouthWest, FirstNorthWestAndSouthEast }

// Which way round the room the floor clear of the bubbles goes.
public enum AaiBlowers { Clockwise, CounterClockwise }

public enum AaiTides { OutThenIn, InThenOut }

public enum AaiRowWalls { NorthAndSouth, EastAndWest }

public enum AaiNet { Bubble, Bind }

public enum AaiCardinal { North, East, South, West }

public enum AaiSnakeCrystals { LeaveEastAndWest, LeaveTheCorners, LeaveNorthAndSouth }

public enum AaiSide { West, East }

public sealed class AaiKetudukeStateOverrides
{
    public AaiKetudukePart? StartFrom { get; set; }

    public AaiPair? FirstBubbled { get; set; }
    public AaiHydro? FirstHydro { get; set; }

    public AaiHydro? BlowingBubblesFirst { get; set; }
    public AaiBlowers? Blowers { get; set; }

    public AaiTides? FirstTides { get; set; }

    public PerRoleSetting<AaiNet> SnakeNets { get; set; } = new();
    public AaiSnakeCrystals? SnakeCrystals { get; set; }

    public AaiHydro? AngrySeasFirst { get; set; }

    public AaiSide? Orbs { get; set; }

    public AaiTides? LastTides { get; set; }

    // Headless runs pin these here. Internal, so settings sync, the summary and a kept setup skip them.
    internal AaiKetudukePart? Parts { get; set; }
    internal AaiWinds? FirstWinds { get; set; }
    internal int? FirstLayout { get; set; }
    internal AaiWinds? LastWinds { get; set; }
    internal int? LastLayout { get; set; }
    internal AaiRowWalls? FirstRowWalls { get; set; }
    internal bool? FirstRowsAreTheOthers { get; set; }
    internal IReadOnlyList<AaiCardinal>? BubbledSnakes { get; set; }
    internal bool? OrbsMirrored { get; set; }

    internal AaiKetudukePart Part => Parts ?? StartFromSetting.Of(StartFrom, AaiKetudukeParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var net in Enum.GetValues<AaiNet>())
            conflicts.AtMost(2, SnakeNets.Held(PartySeats.Light, net), net == AaiNet.Bubble ? "a bubble at the snakes" : "a bind at the snakes");
        return conflicts;
    }
}
