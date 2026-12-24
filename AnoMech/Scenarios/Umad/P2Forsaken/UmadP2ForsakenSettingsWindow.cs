using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P2Forsaken;

// ImGui panel rendered in the main window's "Scenario config" pane when this
// scenario is active. Owns the StateOverrides instance and writes user choices
// into it. See TopP5DeltaSettingsWindow for the canonical shape.
public sealed class UmadP2ForsakenSettingsWindow
{
    private static readonly (string Label, PartyRole Role)[] SupportRoles =
    [
        ("MT", PartyRole.MainTank), ("OT", PartyRole.OffTank),
        ("H1", PartyRole.RegenHealer), ("H2", PartyRole.ShieldHealer),
    ];

    private static readonly (string Label, PartyRole Role)[] DpsRoles =
    [
        ("M1", PartyRole.MeleeDpsA), ("M2", PartyRole.MeleeDpsB),
        ("R1", PartyRole.PhysRangedDps), ("R2", PartyRole.CasterDps),
    ];

    public UmadP2ForsakenStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset()) ResetAll();
        if (SettingsGrid.Begin("##umadp2forsaken"))
        {
            // The two Stack rows name a seat, but the fight picks one player out of a group --
            // there is no per-seat choice to make, the way a number or a tether is.
            SettingsGrid.FightOnlyNote();
#if DEBUG
            DrawFirstEndAttack();
            DrawNewNorth();
#endif
            DrawSupportLockon();
            DrawSupportStack();
            DrawDpsStack();
            SettingsGrid.End();
        }
    }

#if DEBUG
    private void DrawFirstEndAttack()
    {
        var v = Overrides.EndAttacks[0];
        SettingsGrid.Row("First End:");
        if (SettingsGrid.Option("Auto##firstend",   v == null))                 Overrides.EndAttacks[0] = null;
        if (SettingsGrid.Option("Future##firstend", v == EndAttack.FuturesEnd)) Overrides.EndAttacks[0] = EndAttack.FuturesEnd;
        if (SettingsGrid.Option("Past##firstend",   v == EndAttack.PastsEnd))   Overrides.EndAttacks[0] = EndAttack.PastsEnd;
    }

    private void DrawNewNorth()
    {
        var v = Overrides.NewNorth;
        SettingsGrid.Row("New North:");
        if (SettingsGrid.Option("Auto##newnorth", v == null)) Overrides.NewNorth = null;
        foreach (var d in Direction.All)
        {
            if (SettingsGrid.Option($"{d.Name()}##newnorth", v == d)) Overrides.NewNorth = d;
        }
    }
#endif

    private void DrawSupportLockon()
    {
        var v = Overrides.SupportLockon;
        SettingsGrid.Row("Supports:");
        if (SettingsGrid.Option("Auto##supportlockon",    v == null))                   Overrides.SupportLockon = null;
        if (SettingsGrid.Option("Chariot##supportlockon", v == LockonId.ForsakenChariot)) Overrides.SupportLockon = LockonId.ForsakenChariot;
        if (SettingsGrid.Option("Cone##supportlockon",    v == LockonId.ForsakenCone))    Overrides.SupportLockon = LockonId.ForsakenCone;
    }

    private void DrawSupportStack()
    {
        var v = Overrides.SupportStackRole;
        SettingsGrid.Row("Support Stack:");
        if (SettingsGrid.Option("Auto##supportstack", v == null)) Overrides.SupportStackRole = null;
        foreach (var (label, role) in SupportRoles)
        {
            if (SettingsGrid.Option($"{label}##supportstack", v == role)) Overrides.SupportStackRole = role;
        }
    }

    private void DrawDpsStack()
    {
        var v = Overrides.DpsStackRole;
        SettingsGrid.Row("Dps Stack:");
        if (SettingsGrid.Option("Auto##dpsstack", v == null)) Overrides.DpsStackRole = null;
        foreach (var (label, role) in DpsRoles)
        {
            if (SettingsGrid.Option($"{label}##dpsstack", v == role)) Overrides.DpsStackRole = role;
        }
    }

    private void ResetAll()
    {
#if DEBUG
        Overrides.EndAttacks[0] = null;
        Overrides.NewNorth = null;
#endif
        Overrides.SupportLockon = null;
        Overrides.SupportStackRole = null;
        Overrides.DpsStackRole = null;
    }
}
