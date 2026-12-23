using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

public enum DsrP1Wall { North, East, South, West }

public enum DsrP1Turn { Clockwise, CounterClockwise }

public enum DsrP1Dimension { Empty, Full }

public enum DsrP1Knight { Adelphel, Grinnaux }

public sealed class DsrP1TheVaultStateOverrides
{
    public DsrP1TheVaultPart? StartFrom { get; set; }

    // Never a tank.
    public PartyRole? TetherTarget { get; set; }
    public PartyRole? HeavensblazeTarget { get; set; }

    // True puts the seat in Hyperdimensional Slash's first set, false in its second.
    public PerRoleSetting<bool> FirstBeams { get; set; } = new();

    public DsrP1Wall? Wall { get; set; }
    public DsrP1Turn? Dashes { get; set; }

    public PerRoleSetting<PlaystationMarker> Marker { get; set; } = new();

    public DsrP1Dimension? LastDimension { get; set; }
    public DsrP1Knight? FirstToFall { get; set; }

    // Headless runs pin the part here. Internal, so settings sync, the summary and a kept setup skip it.
    internal DsrP1TheVaultPart? Parts { get; set; }

    internal DsrP1TheVaultPart Part => Parts ?? StartFromSetting.Of(StartFrom, DsrP1TheVaultParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (IsATank(TetherTarget)) conflicts.Add("Ser Adelphel's tether never starts on a tank.");
        if (IsATank(HeavensblazeTarget)) conflicts.Add("Heavensblaze never goes at a tank.");
        if (!PerRole.SeatsActive)
        {
            if (Marker.Mine is { } mine && SettingsGrid.YourSeat() is { } you && !DsrP1TheVaultState.CanHold(you, mine))
                conflicts.Forbidden([you], $"hold the {Label(mine)}");
            return conflicts;
        }

        conflicts.AtMost(4, PerRole.All.Where(role => FirstBeams[role] == true).ToList(), "Hyperdimensional Slash's first set");
        conflicts.AtMost(4, PerRole.All.Where(role => FirstBeams[role] == false).ToList(), "Hyperdimensional Slash's second set");

        var picks = PerRole.All.Where(role => Marker[role] is not null).Select(role => (Role: role, Marker: Marker[role]!.Value)).ToList();
        foreach (var kind in picks.Where(pick => !DsrP1TheVaultState.CanHold(pick.Role, pick.Marker)).GroupBy(pick => pick.Marker))
            conflicts.Forbidden(kind.Select(pick => pick.Role).ToList(), $"hold the {Label(kind.Key)}");
        if (!conflicts.Any && !DsrP1TheVaultState.CanDeal(picks))
            conflicts.Add($"{SettingsConflicts.Seats(picks.Select(pick => pick.Role))} can't hold those markers together: "
                + "circle goes to two DPS, triangle to a healer and a DPS, square to a tank and a DPS, cross to a tank and a healer.");
        return conflicts;
    }

    private static bool IsATank(PartyRole? role) => role is PartyRole.MainTank or PartyRole.OffTank;

    private static string Label(PlaystationMarker marker) => marker.ToString().ToLowerInvariant();
}
