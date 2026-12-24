using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P2PartySynergy;

public sealed class TopP2PartySynergySettingsWindow
{
    public TopP2PartySynergyStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            ResetAll();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##partysynergy"))
        {
#if DEBUG
            DrawNewNorthA();
            DrawNewNorthB();
#endif
            DrawGlitch();
            DrawAttackM();
            DrawAttackF();
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) ResetPerPlayer();
        if (SettingsGrid.Begin("##partysynergyplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##partysynergyseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Symbols set:", Overrides.Symbol);
            SettingsGrid.ForcedRecapRow("Stacks set:", Overrides.Stack);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        DrawSymbol();
        DrawStack();
    }

    private void ResetAll()
    {
#if DEBUG
        Overrides.NewNorthA = null;
        Overrides.NewNorthB = null;
#endif
        Overrides.Glitch    = null;
        Overrides.AttackM   = null;
        Overrides.AttackF   = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.Symbol.Clear();
        Overrides.Stack.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.Symbol.Mine = null;
        Overrides.Stack.Mine = null;
    }

    private void DrawSymbol()
    {
        var s = Overrides.Symbol.Effective(editingSeat);
        SettingsGrid.PlayerRow("symbol:");
        if (SettingsGrid.Option("Auto##symbol", s == null)) Overrides.Symbol.Set(editingSeat, null);
        foreach (var symbol in Enum.GetValues<PlaystationSymbol>())
        {
            if (SettingsGrid.Option($"{symbol}##symbol", s == symbol)) Overrides.Symbol.Set(editingSeat, symbol);
        }
    }

    private void DrawStack()
    {
        var s = Overrides.Stack.Effective(editingSeat);
        SettingsGrid.PlayerRow("stack:");
        if (SettingsGrid.Option("Auto##stack", s == null))  Overrides.Stack.Set(editingSeat, null);
        if (SettingsGrid.Option("Yes##stack",  s == true))  Overrides.Stack.Set(editingSeat, true);
        if (SettingsGrid.Option("No##stack",   s == false)) Overrides.Stack.Set(editingSeat, false);
    }

#if DEBUG
    private void DrawNewNorthA()
    {
        SettingsGrid.Row("New north (A):");
        if (SettingsGrid.Option("Auto##northA", Overrides.NewNorthA == null)) Overrides.NewNorthA = null;
        foreach (var d in Direction.All)
        {
            if (SettingsGrid.Option($"{d.Name()}##northA", Overrides.NewNorthA == d)) Overrides.NewNorthA = d;
        }
    }

    private void DrawNewNorthB()
    {
        SettingsGrid.Row("New north (B):");
        if (SettingsGrid.Option("Auto##northB", Overrides.NewNorthB == null)) Overrides.NewNorthB = null;
        foreach (var d in Direction.All)
        {
            if (SettingsGrid.Option($"{d.Name()}##northB", Overrides.NewNorthB == d)) Overrides.NewNorthB = d;
        }
    }
#endif

    private void DrawGlitch()
    {
        var v = Overrides.Glitch;
        SettingsGrid.Row("Glitch:");
        if (SettingsGrid.Option("Auto##glitch", v == null))           Overrides.Glitch = null;
        if (SettingsGrid.Option("Mid##glitch",  v == GlitchType.Mid)) Overrides.Glitch = GlitchType.Mid;
        if (SettingsGrid.Option("Far##glitch",  v == GlitchType.Far)) Overrides.Glitch = GlitchType.Far;
    }

    private void DrawAttackM()
    {
        var v = Overrides.AttackM;
        SettingsGrid.Row("Omega-M form:");
        if (SettingsGrid.Option("Auto##atkM",   v == null))               Overrides.AttackM = null;
        if (SettingsGrid.Option("Sword##atkM",  v == OmegaAttack.Sword))  Overrides.AttackM = OmegaAttack.Sword;
        if (SettingsGrid.Option("Shield##atkM", v == OmegaAttack.Shield)) Overrides.AttackM = OmegaAttack.Shield;
    }

    private void DrawAttackF()
    {
        var v = Overrides.AttackF;
        SettingsGrid.Row("Omega-F form:");
        if (SettingsGrid.Option("Auto##atkF",  v == null))              Overrides.AttackF = null;
        if (SettingsGrid.Option("Staff##atkF", v == OmegaAttack.Staff)) Overrides.AttackF = OmegaAttack.Staff;
        if (SettingsGrid.Option("Legs##atkF",  v == OmegaAttack.Legs))  Overrides.AttackF = OmegaAttack.Legs;
    }
}
