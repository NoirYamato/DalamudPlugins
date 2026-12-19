using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Top.P2PartySynergy;

namespace AnoMech.Scenarios.Top.P2OmegaMF;

// Party Synergy's glitch and the Omegas' forms, as enums: upstream's GlitchType holds a predicate and OmegaAttack is its
// own record, so a row of either would not come back the same from a kept setup.
public enum TopP2Glitch { Mid, Far }
public enum TopP2OmegaMForm { Sword, Shield }
public enum TopP2OmegaFForm { Staff, Legs }

// The phase's rows, flat, so that settings sync, the summary and a kept setup read them as any scenario's.
public sealed class TopP2OmegaMFStateOverrides
{
    public TopP2OmegaMFPart? StartFrom { get; set; }

    public TopP2Glitch? Glitch { get; set; }
    public TopP2OmegaMForm? OmegaMForm { get; set; }
    public TopP2OmegaFForm? OmegaFForm { get; set; }
    public PerRoleSetting<PlaystationSymbol> Symbol { get; set; } = new();
    public PerRoleSetting<bool> Stack { get; set; } = new();

    // A tank never holds one at the start: the tanks fetch both.
    public PerRoleSetting<bool> BladedanceTether { get; set; } = new();

    // Headless runs pin both ends and the rolls. Internal, so settings sync, the summary and a kept setup skip them.
    internal TopP2OmegaMFParts? Parts { get; set; }

    internal Direction? NewNorthA { get; set; }
    internal Direction? NewNorthB { get; set; }
    internal Direction? AttackDirection { get; set; }

    // Limitless Synergy's clones: Omega-M's Bladedance clone on an intercardinal (0 NE, 1 SE, 2 SW, 3 NW), and the arrow,
    // shield and meteor clones on three different twelfths of the circle from north (0..11).
    internal int? BladedanceQuarter { get; set; }
    internal (int Arrow, int Shield, int Meteor)? CloneTwelfths { get; set; }
    internal IReadOnlyList<PartyRole>? BladedanceHolders { get; set; }
    internal bool? BeyondDefenseOnTheFarther { get; set; }
    internal IReadOnlyList<PartyRole>? MeteorTargets { get; set; }

    internal TopP2PartySynergyStateOverrides PartySynergy => new()
    {
        NewNorthA = NewNorthA,
        NewNorthB = NewNorthB,
        AttackDir = AttackDirection,
        Glitch = Glitch switch
        {
            TopP2Glitch.Mid => GlitchType.Mid,
            TopP2Glitch.Far => GlitchType.Far,
            _ => null,
        },
        AttackM = OmegaMForm switch
        {
            TopP2OmegaMForm.Sword => OmegaAttack.Sword,
            TopP2OmegaMForm.Shield => OmegaAttack.Shield,
            _ => null,
        },
        AttackF = OmegaFForm switch
        {
            TopP2OmegaFForm.Staff => OmegaAttack.Staff,
            TopP2OmegaFForm.Legs => OmegaAttack.Legs,
            _ => null,
        },
        Symbol = Symbol,
        Stack = Stack,
    };

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        foreach (var problem in PartySynergy.Validate().Problems)
            conflicts.Add(problem);
        if (!PerRole.SeatsActive) return conflicts;
        conflicts.Forbidden(PerRole.All.Where(r => r.IsTank() && BladedanceTether[r] == true).ToList(), "hold a Bladedance tether at the start");
        conflicts.AtMost(2, PerRole.All.Where(r => BladedanceTether[r] == true).ToList(), "a Bladedance tether");
        conflicts.AtLeast(2, PerRole.All.Where(r => !r.IsTank() && BladedanceTether[r] == false).ToList(), 6, "a Bladedance tether");
        return conflicts;
    }
}
