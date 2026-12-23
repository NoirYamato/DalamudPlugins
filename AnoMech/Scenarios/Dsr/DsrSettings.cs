using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr;

internal static class DsrSettings
{
    private static readonly PartyRole?[] Targets = [null, .. PerRole.All.Where(role => !role.IsTank()).Select(role => (PartyRole?)role)];
    private static readonly string[] TargetLabels = [.. Targets.Select(role => role is { } seat ? SettingsGrid.RoleLabel(seat) : "Random")];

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
}
