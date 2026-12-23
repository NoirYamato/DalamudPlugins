using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P1Omega;

// A player's number in Program Loop or Pantokrator: two players carry each.
public enum TopP1Number { One, Two, Three, Four }

// Which way Pantokrator's flames turn after the first pair.
public enum TopP1Rotation { Clockwise, CounterClockwise }

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a roll to the run.
public sealed class TopP1OmegaStateOverrides
{
    // Where the run starts; null plays the whole phase from the pull.
    public TopP1OmegaPart? StartFrom { get; set; }

    public PerRoleSetting<TopP1Number> ProgramLoopNumber { get; set; } = new();
    public PerRoleSetting<TopP1Number> PantokratorNumber { get; set; } = new();
    public TopP1Rotation? FlameThrowerRotation { get; set; }

    // Each Program Loop round's two tower bearings, degrees clockwise from north.
    internal IReadOnlyList<(float A, float B)>? TowerPairs { get; set; }

    // Every seat in the order Program Loop's tethers go to them, the first two as they appear.
    internal IReadOnlyList<PartyRole>? TethersGoTo { get; set; }

    // Each seat's number, 1 to 4, in PerRole.All's order.
    internal IReadOnlyList<int>? ProgramLoopPin { get; set; }
    internal IReadOnlyList<int>? PantokratorPin { get; set; }

    // The first flame pair's bearing, a multiple of 30 below 180.
    internal float? FlameThrowerStart { get; set; }

    // The three Wave Cannon Kyrios marks first.
    internal IReadOnlyList<PartyRole>? WaveCannonFirst { get; set; }

    // Two players carry each number, so no more than two seats may ask for one.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var (setting, what) in new[] { (ProgramLoopNumber, "Program Loop"), (PantokratorNumber, "Pantokrator") })
            foreach (var number in Enumerable.Range(0, 4).Select(n => (TopP1Number)n))
                conflicts.AtMost(2, PerRole.All.Where(seat => setting[seat] == number).ToList(), $"{what} number {(int)number + 1}");
        return conflicts;
    }
}
