using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Umad;

internal static class UmadSettings
{
    // `labels` starts with Auto, then the enum's values in order.
    public static T? Pick<T>(string label, string id, T? current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = current is { } picked ? Convert.ToInt32(picked) + 1 : 0;
        SettingsGrid.ItemWidth(120);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1) : current;
    }
}
