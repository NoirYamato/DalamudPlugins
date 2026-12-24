using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr;

internal static class DsrSettings
{
    private static readonly PartyRole?[] Targets = [null, .. PerRole.All.Where(role => !role.IsTank()).Select(role => (PartyRole?)role)];
    private static readonly string[] TargetLabels = [.. Targets.Select(role => role is { } seat ? SettingsGrid.RoleLabel(seat) : "Auto")];

    // Whom a mechanic that never picks a tank goes to.
    public static PartyRole? Target(string label, string id, PartyRole? current, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = Math.Max(0, Array.IndexOf(Targets, current));
        SettingsGrid.ItemWidth(170);
        var changed = ImGui.Combo(id, ref index, TargetLabels, TargetLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? Targets[index] : current;
    }

    // One player's row of a mechanic that never picks a tank: a tank's seat is told so, and loses what was picked for it.
    public static void NeverOnATank<T>(string label, PerRoleSetting<T> setting, PartyRole editingSeat, Action pick) where T : struct
    {
        if (!DropsATanksPick(setting, editingSeat))
        {
            pick();
            return;
        }
        SettingsGrid.PlayerRow(label);
        ImGui.TextDisabled("Never on a tank");
    }

    internal static bool DropsATanksPick<T>(PerRoleSetting<T> setting, PartyRole editingSeat) where T : struct
    {
        if ((PerRole.SeatsActive ? editingSeat : SettingsGrid.YourSeat()) is not { } seat || !seat.IsTank()) return false;
        if (setting.Effective(editingSeat) is not null) setting.Set(editingSeat, null);
        return true;
    }
}
