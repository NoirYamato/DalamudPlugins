using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.P3Titan;

public enum UwuP3Cardinal { North, East, South, West }

public enum UwuP3Healer { H1, H2 }

public enum UwuP3Melee { M1, M2 }

public enum UwuP3Ranged { R1, R2 }

// User-forced rolls and the strat's seat picks for UwuP3TitanState; a null roll stays random.
public sealed class UwuP3TitanStateOverrides
{
    public UwuP3Cardinal? FirstJump { get; set; }
    public UwuP3Cardinal? SecondJump { get; set; }
    public PerRoleSetting<bool> Gaol { get; set; } = new();
    public UwuP3Healer? HealerGaol { get; set; }
    public UwuP3Ranged TakesIfritsLight { get; set; } = UwuP3Ranged.R2;
    public UwuP3Melee TakesTitansLight { get; set; } = UwuP3Melee.M1;
    public Automarkers Automarkers { get; set; } = Automarkers.On;

    // Where the run starts; null plays the whole phase from his landing.
    public UwuP3TitanPart? StartFrom { get; set; }

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal int? SafeSidePin { get; set; }
    internal int? IfritFellPin { get; set; }
    internal IReadOnlyList<PartyRole>? GaolTargetsPin { get; set; }
    internal IReadOnlyList<PartyRole>? LandslideBaitsPin { get; set; }
    internal int? FirstMerryGoRoundBombPin { get; set; }
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? WeightTargetsPin { get; set; }

    // A local run knows no seat but the player's, whose own row can't conflict. Three gaols take three of the seven
    // seats beside the main tank, who is never gaoled.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        var gaolable = PerRole.All.Where(seat => seat != PartyRole.MainTank).ToList();
        conflicts.AtMost(3, gaolable.Where(seat => Gaol[seat] == true).ToList(), "a gaol");
        conflicts.AtLeast(3, gaolable.Where(seat => Gaol[seat] == false).ToList(), gaolable.Count, "a gaol");
        conflicts.Forbidden(PerRole.All.Where(seat => seat == PartyRole.MainTank && Gaol[seat] == true).ToList(), "be gaoled");
        return conflicts;
    }
}
