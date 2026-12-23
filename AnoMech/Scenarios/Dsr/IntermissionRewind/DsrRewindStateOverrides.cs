using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.IntermissionRewind;

// Which tank presses the limit break 3 on Haurchefant; no pick goes by LPDU's list of the tanks' jobs.
public enum DsrRewindTank { You, MainTank, OffTank }

// The side of Ser Charibert group one baits his Brightwings on.
public enum DsrRewindSide { East, West }

public sealed class DsrRewindStateOverrides
{
    public DsrRewindPart? StartFrom { get; set; }

    public DsrRewindTank? LimitBreak { get; set; }
    public DsrRewindSide? GroupOneBaits { get; set; }

    // Headless runs pin the part here. Internal, so settings sync, the summary and a kept setup skip it.
    internal DsrRewindPart? Parts { get; set; }

    // A headless run's player presses its own limit break; otherwise the run presses for a player seat a bot drives.
    internal bool PlayerPressesItsOwnLimitBreak { get; set; }

    internal DsrRewindPart Part => Parts ?? StartFromSetting.Of(StartFrom, DsrRewindParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (LimitBreak != DsrRewindTank.You) return conflicts;
        if (PerRole.SeatsActive) conflicts.Add("With other players in the party, name the tank who presses the limit break.");
        else if (SettingsGrid.YourSeat() is { } you && !you.IsTank())
            conflicts.Add($"Only a tank's limit break holds Haurchefant up, and you play {SettingsGrid.RoleLabel(you)}.");
        return conflicts;
    }
}
