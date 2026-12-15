using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios;

// The "Start from" row of every NoirMech scenario that plays a phase in parts, drawn first in its settings: the parts in
// the fight's order. The first is stored as no pick, so that a run with nothing picked plays the whole phase, and a kept
// setup or a host's settings holding a part this build doesn't know read as no pick too.
internal static class StartFromSetting
{
    // The part a run starts from: the pick when it is one of `parts`, else the first of them.
    public static TPart Of<TPart>(TPart? picked, IReadOnlyList<TPart> parts) where TPart : struct, Enum
        => picked is { } part && IsOneOf(part, parts) ? part : parts[0];

    public static TPart? Row<TPart>(string id, TPart? current, IReadOnlyList<TPart> parts, IReadOnlyList<string> labels, string tooltip)
        where TPart : struct, Enum
    {
        SettingsGrid.Row("Start from:");
        var index = IndexOf(Of(current, parts), parts);
        SettingsGrid.ItemWidth(160);
        var names = new string[parts.Count];
        for (var i = 0; i < names.Length; i++) names[i] = labels[i];
        if (ImGui.Combo(id, ref index, names, names.Length))
            current = index <= 0 ? null : parts[index];
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return current;
    }

    private static bool IsOneOf<TPart>(TPart part, IReadOnlyList<TPart> parts) where TPart : struct, Enum => IndexOf(part, parts) >= 0;

    private static int IndexOf<TPart>(TPart part, IReadOnlyList<TPart> parts) where TPart : struct, Enum
    {
        for (var i = 0; i < parts.Count; i++)
            if (EqualityComparer<TPart>.Default.Equals(parts[i], part)) return i;
        return -1;
    }
}
