using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// The line Strength of the Ward's three dives leave clear, by its ends.
public enum DsrP2Line { NorthSouth, NortheastSouthwest, EastWest, NorthwestSoutheast }

public enum DsrP2Cardinal { North, East, South, West }

public enum DsrP2Direction { North, Northeast, East, Southeast, South, Southwest, West, Northwest }

public enum DsrP2Corner { Northeast, Southeast, Southwest, Northwest }

public enum DsrP2Turn { Clockwise, CounterClockwise }

// Three and four of Holy Bladedance's hits, or six and six.
public enum DsrP2Bladedance { Short, Long }

// How far round from King Thordan the eye opens, clockwise; never beside him.
public enum DsrP2Eye { Quarter, ThreeEighths, Opposite, FiveEighths, ThreeQuarters }

public enum DsrP2Sword { None, First, Second }

public enum DsrP2PreyOn { Supports, Dps }

public enum DsrP2Towers { SixAndTwo, FiveAndThree }

public enum DsrP2QuadrantTowers { One, Two }

public enum DsrP2Swing { RightFirst, LeftFirst }

public sealed class DsrP2KingThordanStateOverrides
{
    public DsrP2KingThordanPart? StartFrom { get; set; }

    public DsrP2Line? SafeLine { get; set; }
    public DsrP2Cardinal? HeavyImpact { get; set; }
    public DsrP2Direction? LeapSide { get; set; }

    // True marks the seat for a Skyward Leap, false spares it. Never a tank.
    public PerRoleSetting<bool> Leap { get; set; } = new();

    // Whom each paladin's tether starts on: a non-tank no Skyward Leap marked.
    public PartyRole? AdelphelTether { get; set; }
    public PartyRole? JanlenouxTether { get; set; }
    public DsrP2Bladedance? Bladedance { get; set; }

    public DsrP2Direction? GazeSide { get; set; }
    public DsrP2Eye? Eye { get; set; }
    public DsrP2Corner? Zephirin { get; set; }
    public DsrP2Turn? Blades { get; set; }
    public PerRoleSetting<DsrP2Sword> Sword { get; set; } = new();

    public DsrP2PreyOn? PreyOn { get; set; }
    // True puts Prey on the seat, false keeps it off.
    public PerRoleSetting<bool> Prey { get; set; } = new();
    public DsrP2Towers? Towers { get; set; }
    // How many outer towers the seat's quadrant has, by LPDU's cardinals once Prey has swapped.
    public PerRoleSetting<DsrP2QuadrantTowers> Quadrant { get; set; } = new();

    public DsrP2Swing? FirstSwing { get; set; }
    public DsrP2Swing? SecondSwing { get; set; }

    // Headless runs pin the part here. Internal, so settings sync, the summary and a kept setup skip it.
    internal DsrP2KingThordanPart? Parts { get; set; }

    internal DsrP2KingThordanPart Part => Parts ?? StartFromSetting.Of(StartFrom, DsrP2KingThordanParts.All);

    private static readonly PartyRole[] NotTanks = PerRole.All.Where(role => !DsrP2KingThordanState.IsATank(role)).ToArray();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        CheckTheTethers(conflicts);
        if (!PerRole.SeatsActive)
        {
            CheckMine(conflicts);
            return conflicts;
        }

        conflicts.Forbidden(PerRole.All.Where(role => DsrP2KingThordanState.IsATank(role) && Leap[role] == true).ToList(), "be marked for a Skyward Leap");
        conflicts.AtMost(3, NotTanks.Where(role => Leap[role] == true).ToList(), "a Skyward Leap");
        conflicts.AtLeast(3, NotTanks.Where(role => Leap[role] == false).ToList(), NotTanks.Length, "a Skyward Leap");
        foreach (var tethered in new[] { AdelphelTether, JanlenouxTether })
            if (tethered is { } holder && Leap[holder] == true)
                conflicts.Add($"{SettingsGrid.RoleLabel(holder)} can't hold both a paladin's tether and a Skyward Leap.");
        if (AdelphelTether is not null || JanlenouxTether is not null)
        {
            var spared = new[] { AdelphelTether, JanlenouxTether }.Count(tethered => tethered is { } holder && Leap[holder] != false);
            if (NotTanks.Count(role => Leap[role] == false) + spared > 3)
                conflicts.Add("Three non-tanks have to be left for the Skyward Leaps beside the tethers' two and those who refuse one.");
        }

        conflicts.AtMost(1, PerRole.All.Where(role => Sword[role] == DsrP2Sword.First).ToList(), "the first sword");
        conflicts.AtMost(1, PerRole.All.Where(role => Sword[role] == DsrP2Sword.Second).ToList(), "the second sword");
        conflicts.AtLeast(2, PerRole.All.Where(role => Sword[role] == DsrP2Sword.None).ToList(), PerRole.All.Length, "a sword");

        CheckPrey(conflicts);
        CheckQuadrants(conflicts);
        return conflicts;
    }

    private void CheckTheTethers(SettingsConflicts conflicts)
    {
        if (IsATank(AdelphelTether) || IsATank(JanlenouxTether)) conflicts.Add("The paladins' tethers never start on a tank.");
        if (AdelphelTether is { } one && JanlenouxTether == one)
            conflicts.Add($"{SettingsGrid.RoleLabel(one)} can't start with both paladins' tethers.");
    }

    // One player's own picks against the fight's.
    private void CheckMine(SettingsConflicts conflicts)
    {
        if (SettingsGrid.YourSeat() is not { } you) return;
        if (Leap.Mine == true && DsrP2KingThordanState.IsATank(you)) conflicts.Forbidden([you], "be marked for a Skyward Leap");
        if (Leap.Mine == true && (AdelphelTether == you || JanlenouxTether == you))
            conflicts.Add("You can't hold both a paladin's tether and a Skyward Leap.");
        if (Prey.Mine == true && PreyOn is { } on && DsrP2KingThordanState.IsASupport(you) != (on == DsrP2PreyOn.Supports))
            conflicts.Add($"Prey on {Label(on)} can't be on you.");
    }

    private void CheckPrey(SettingsConflicts conflicts)
    {
        var wanted = PerRole.All.Where(role => Prey[role] == true).ToList();
        conflicts.AtMost(2, wanted, "Prey");
        if (wanted.Select(DsrP2KingThordanState.IsASupport).Distinct().Count() > 1)
            conflicts.Add($"{SettingsConflicts.Seats(wanted)} can't both have Prey: it goes to two supports or two DPS.");
        var groups = new[] { DsrP2PreyOn.Supports, DsrP2PreyOn.Dps }
            .Where(on => PreyOn is null || PreyOn == on)
            .Where(on => wanted.All(role => DsrP2KingThordanState.IsASupport(role) == (on == DsrP2PreyOn.Supports)))
            .ToList();
        if (groups.Count == 0 && !conflicts.Any)
            conflicts.Add($"{SettingsConflicts.Seats(wanted)} can't have Prey while it goes to {Label(PreyOn!.Value)}.");
        else if (groups.Count > 0 && groups.All(on => DsrP2KingThordanState.PreyGroup(on).Count(role => Prey[role] == false) > 2))
            conflicts.AtLeast(2, DsrP2KingThordanState.PreyGroup(groups[0]).Where(role => Prey[role] == false).ToList(), 4, "Prey");
    }

    // The seats of a quadrant move with the Prey, so they are checked against it only where it is fixed.
    private void CheckQuadrants(SettingsConflicts conflicts)
    {
        if (conflicts.Any) return;
        var picks = PerRole.All.Where(role => Quadrant[role] is not null).ToDictionary(role => role, role => Quadrant[role]!.Value);
        if (picks.Count == 0) return;
        var prey = PerRole.All.Where(role => Prey[role] is not null).Select(role => (role, Prey[role]!.Value)).ToList();
        if (!DsrP2KingThordanState.PreyPairs(PreyOn, prey).Any(pair => DsrP2KingThordanState.CanDealQuadrants(pair, picks, Towers)))
            conflicts.Add($"{SettingsConflicts.Seats(picks.Keys)} can't have those outer towers in their quadrants together: "
                + "two share each quadrant, and one or two of the four quadrants have two.");
    }

    internal static string Label(DsrP2PreyOn on) => on == DsrP2PreyOn.Supports ? "the supports" : "the DPS";

    private static bool IsATank(PartyRole? role) => role is { } seat && DsrP2KingThordanState.IsATank(seat);
}
