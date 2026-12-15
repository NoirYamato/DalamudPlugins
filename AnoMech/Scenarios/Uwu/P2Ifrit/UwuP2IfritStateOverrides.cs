using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.P2Ifrit;

public enum UwuP2Cardinal { North, East, South, West }

// Named by the close pair of nails, the cardinal one first.
public enum UwuP2Nails { NorthAndNorthEast, EastAndSouthEast, SouthAndSouthWest, WestAndNorthWest }

public enum UwuP2Healer { H1, H2 }

public enum UwuP2RangedSide { R1SouthEast, R1SouthWest }

// User-forced rolls and the strat's seat picks for UwuP2IfritState; a null roll stays random.
public sealed class UwuP2IfritStateOverrides
{
    public UwuP2Cardinal? OpeningDash { get; set; }
    public UwuP2Nails? Nails { get; set; }
    public UwuP2Healer? FirstSearingWind { get; set; }
    // 0 to 3: which of the four woken dashes is the blue one.
    public int? BlueDash { get; set; }
    public PerRoleSetting<bool> FlamingCrush { get; set; } = new();
    public UwuP2RangedSide EruptionSides { get; set; } = UwuP2RangedSide.R1SouthEast;

    // Where the run starts; null plays the whole phase from the opening dash.
    public UwuP2IfritPart? StartFrom { get; set; }

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal IReadOnlyList<PartyRole>? FlamingCrushTargetsPin { get; set; }
    internal UwuP2Healer? SecondSearingWindPin { get; set; }

    // A local run knows no seat but the player's, whose own row can't conflict. Two crushes mark two non-healers.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        var nonHealers = PerRole.All.Where(seat => !IsHealer(seat)).ToList();
        conflicts.AtMost(2, nonHealers.Where(seat => FlamingCrush[seat] == true).ToList(), "a Flaming Crush");
        conflicts.AtLeast(2, nonHealers.Where(seat => FlamingCrush[seat] == false).ToList(), nonHealers.Count, "a Flaming Crush");
        conflicts.Forbidden(PerRole.All.Where(seat => IsHealer(seat) && FlamingCrush[seat] == true).ToList(), "take a Flaming Crush");
        return conflicts;
    }

    internal static bool IsHealer(PartyRole seat) => seat is PartyRole.RegenHealer or PartyRole.ShieldHealer;
}
