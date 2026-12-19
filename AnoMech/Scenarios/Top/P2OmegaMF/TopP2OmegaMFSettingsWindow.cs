using System;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Top.P2PartySynergy;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P2OmegaMF;

public sealed class TopP2OmegaMFSettingsWindow
{
    private static readonly string[] PartLabels = ["Firewall", "Party Synergy", "Limitless Synergy"];

    public TopP2OmegaMFStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        TopP2OmegaMFParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##p2omegamf"))
        {
            DrawStartFrom();
            SettingsGrid.Section("Party Synergy");
            DrawChoice("Glitch:", "glitch", () => Overrides.Glitch, v => Overrides.Glitch = v);
            DrawChoice("Omega-M form:", "mform", () => Overrides.OmegaMForm, v => Overrides.OmegaMForm = v);
            DrawChoice("Omega-F form:", "fform", () => Overrides.OmegaFForm, v => Overrides.OmegaFForm = v);
            if (solo) DrawPartySynergyPlayerRows();
            SettingsGrid.Section("Limitless Synergy", LimitlessSynergyTooltip);
            if (solo) DrawLimitlessSynergyPlayerRows();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.Symbol.Clear();
            Overrides.Stack.Clear();
            Overrides.BladedanceTether.Clear();
        }
        if (SettingsGrid.Begin("##p2omegamfplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##p2omfseat", editingSeat);
            SettingsGrid.Section("Party Synergy");
            DrawPartySynergyPlayerRows();
            SettingsGrid.Section("Limitless Synergy", LimitlessSynergyTooltip);
            DrawLimitlessSynergyPlayerRows();
            SettingsGrid.ForcedRecapRow("Symbols set:", Overrides.Symbol);
            SettingsGrid.ForcedRecapRow("Stacks set:", Overrides.Stack);
            SettingsGrid.ForcedRecapRow("Bladedance tethers set:", Overrides.BladedanceTether);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private const string LimitlessSynergyTooltip =
        "Optimized Bladedance tethers two players who are not tanks; the tanks take both tethers off them.";

    private void ResetFight()
    {
        Overrides.Glitch = null;
        Overrides.OmegaMForm = null;
        Overrides.OmegaFForm = null;
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.Symbol.Mine = null;
        Overrides.Stack.Mine = null;
        Overrides.BladedanceTether.Mine = null;
    }

    private void DrawStartFrom()
        => Overrides.StartFrom = StartFromSetting.Row("##p2omfstart", Overrides.StartFrom, TopP2OmegaMFParts.All, PartLabels,
            "Firewall plays the whole phase, from both Omegas' arrival through Party Synergy, Limitless Synergy and Cosmo Memory. Party Synergy starts with both Omegas up on their tanks, and Limitless Synergy with Omega-M in Omega-F's form in the middle on the main tank and Omega-F in Omega-M's form beside it on the off tank; both carry the Packet Filters, a light party each.");

    private static void DrawChoice<T>(string label, string id, Func<T?> current, Action<T?> set) where T : struct, Enum
    {
        var v = current();
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto##{id}", v == null)) set(null);
        foreach (var option in Enum.GetValues<T>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{option}##{id}", v is { } picked && picked.Equals(option))) set(option);
        }
    }

    private void DrawPartySynergyPlayerRows()
    {
        var symbol = Overrides.Symbol.Effective(editingSeat);
        SettingsGrid.PlayerRow("symbol:");
        if (ImGui.RadioButton("Auto##p2omfsymbol", symbol == null)) Overrides.Symbol.Set(editingSeat, null);
        foreach (var option in Enum.GetValues<PlaystationSymbol>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{option}##p2omfsymbol", symbol == option)) Overrides.Symbol.Set(editingSeat, option);
        }
        DrawYesNo("stack:", "p2omfstack", Overrides.Stack);
    }

    private void DrawLimitlessSynergyPlayerRows()
    {
        if (!PerRole.SeatsActive && SettingsGrid.YourSeat() is { } seat && seat.IsTank()) return;
        if (PerRole.SeatsActive && editingSeat.IsTank()) return;
        DrawYesNo("Bladedance tether:", "p2omfblade", Overrides.BladedanceTether);
    }

    private void DrawYesNo(string label, string id, PerRoleSetting<bool> setting)
    {
        var v = setting.Effective(editingSeat);
        SettingsGrid.PlayerRow(label);
        if (ImGui.RadioButton($"Auto##{id}", v == null)) setting.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"Yes##{id}", v == true)) setting.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton($"No##{id}", v == false)) setting.Set(editingSeat, false);
    }
}
