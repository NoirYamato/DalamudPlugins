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

    // `labels` name the values from `first` on.
    public static int? Choose(string label, string id, int? current, int first, string[] labels, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = current is { } picked ? Math.Clamp(picked - first + 1, 0, labels.Length) : 0;
        SettingsGrid.ItemWidth(120);
        string[] choices = ["Auto", .. labels];
        if (ImGui.Combo(id, ref index, choices, choices.Length)) current = index == 0 ? null : index - 1 + first;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return current;
    }

    // A yes-or-no roll by the names of its two sides.
    public static bool? Either(string label, string id, bool? current, string yes, string no, string tooltip)
        => Choose(label, id, current is { } picked ? picked ? 0 : 1 : null, 0, [yes, no], tooltip) is { } way ? way == 0 : null;
}
