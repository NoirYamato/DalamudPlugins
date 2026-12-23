using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

public sealed class DsrP1TheVaultSettingsWindow
{
    private static readonly string[] PartLabels =
        ["The pull", "Hyperdimensional Slash", "Knockback and Shining Blade", "Heavensflame", "The last raidwide", "Pure of Heart"];
    private static readonly PartyRole?[] Targets =
        [null, PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];
    private static readonly string[] TargetLabels =
        [.. Targets.Select(role => role is { } seat ? SettingsGrid.RoleLabel(seat) : "Random")];
    private static readonly string[] WallLabels = ["Random", "North", "East", "South", "West"];
    private static readonly string[] DashLabels = ["Random", "Clockwise", "Counter-clockwise"];
    private static readonly string[] DimensionLabels = ["Random", "Empty Dimension", "Full Dimension"];
    private static readonly string[] KnightLabels = ["Random", "Ser Adelphel", "Ser Grinnaux"];

    public DsrP1TheVaultStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        DsrP1TheVaultParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Random"))
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##dsrp1vault"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##dsrp1start", Overrides.StartFrom, DsrP1TheVaultParts.All, PartLabels,
                "The pull plays the whole phase. A later start puts the knights, the party, the Aetherial Tears and the Magic Vulnerability Up where they are by then; Pure of Heart starts as both knights have fallen.");
            SettingsGrid.Section("Rolls");
            Overrides.TetherTarget = Target("Shield Bash tether:", "##dsrp1tether", Overrides.TetherTarget,
                "Whom Ser Adelphel's tether starts on, never a tank. A tank takes it from them.");
            if (solo) DrawFirstBeams();
            Overrides.HeavensblazeTarget = Target("Heavensblaze:", "##dsrp1blaze", Overrides.HeavensblazeTarget,
                "Whom the stack goes at, never a tank.");
            Overrides.Wall = Combo("Adelphel returns:", "##dsrp1wall", Overrides.Wall, WallLabels,
                "The wall Ser Adelphel comes back at, where his dashes start and end.");
            Overrides.Dashes = Combo("His first dash:", "##dsrp1dash", Overrides.Dashes, DashLabels,
                "Which neighbouring wall he dashes to first; the party's safe corner is on that side, past it.");
            if (solo) DrawMarker();
            Overrides.LastDimension = Combo("Last Dimension:", "##dsrp1dimension", Overrides.LastDimension, DimensionLabels,
                "Empty Dimension is safe under Ser Grinnaux, Full Dimension away from him.");
            Overrides.FirstToFall = Combo("First to fall:", "##dsrp1fall", Overrides.FirstToFall, KnightLabels,
                "The knight who falls first; the other starts his Steel and falls before it ends.");
            SettingsGrid.End();
        }
        ImGui.TextDisabled("Pure of Heart hits as it does with Ser Charibert under 30% of his health.");
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Random"))
        {
            Overrides.FirstBeams.Clear();
            Overrides.Marker.Clear();
        }
        if (SettingsGrid.Begin("##dsrp1vaultplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp1seat", editingSeat);
            DrawFirstBeams();
            DrawMarker();
            SettingsGrid.ForcedRecapRow("Slash sets chosen:", Overrides.FirstBeams);
            SettingsGrid.ForcedRecapRow("Markers chosen:", Overrides.Marker);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ResetFight()
    {
        Overrides.TetherTarget = null;
        Overrides.HeavensblazeTarget = null;
        Overrides.Wall = null;
        Overrides.Dashes = null;
        Overrides.LastDimension = null;
        Overrides.FirstToFall = null;
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.FirstBeams.Mine = null;
        Overrides.Marker.Mine = null;
    }

    private void DrawFirstBeams()
    {
        var picked = Overrides.FirstBeams.Effective(editingSeat);
        SettingsGrid.PlayerRow("slash line:");
        if (ImGui.RadioButton("Random##dsrp1beam", picked == null)) Overrides.FirstBeams.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("First set##dsrp1beam", picked == true)) Overrides.FirstBeams.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton("Second set##dsrp1beam", picked == false)) Overrides.FirstBeams.Set(editingSeat, false);
    }

    // Only the markers the seat's role can be given.
    private void DrawMarker()
    {
        PartyRole? seat = PerRole.SeatsActive ? editingSeat : SettingsGrid.YourSeat();
        var picked = Overrides.Marker.Effective(editingSeat);
        SettingsGrid.PlayerRow("marker:");
        if (ImGui.RadioButton("Random##dsrp1marker", picked == null)) Overrides.Marker.Set(editingSeat, null);
        foreach (var marker in Offered(seat))
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{marker}##dsrp1marker", picked == marker)) Overrides.Marker.Set(editingSeat, marker);
        }
    }

    internal static IReadOnlyList<PlaystationMarker> Offered(PartyRole? seat)
        => Enum.GetValues<PlaystationMarker>().Where(marker => seat is not { } role || DsrP1TheVaultState.CanHold(role, marker)).ToList();

    private static PartyRole? Target(string label, string id, PartyRole? current, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = Math.Max(0, Array.IndexOf(Targets, current));
        SettingsGrid.ItemWidth(170);
        var changed = ImGui.Combo(id, ref index, TargetLabels, TargetLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? Targets[index] : current;
    }

    private static T? Combo<T>(string label, string id, T? current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = current is { } forced ? Convert.ToInt32(forced) + 1 : 0;
        SettingsGrid.ItemWidth(170);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (!changed) return current;
        return index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1);
    }
}
