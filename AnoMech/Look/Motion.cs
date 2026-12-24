using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Look;

// Values that ease to where they should be, one for each ImGui id. One not drawn in the last frame starts at its target,
// so nothing slides in from a stale spot when a window or a page comes back.
internal static class Motion
{
    private const int Forgotten = 4096;

    private static readonly Dictionary<uint, (float Value, int Frame)> Values = [];

    public static float Ease(uint id, float target, float speed = 16f)
    {
        var frame = ImGui.GetFrameCount();
        if (!Values.TryGetValue(id, out var last) || frame - last.Frame > 1 || Plugin.PluginInterface.UiBuilder.ShouldUseReducedMotion)
        {
            if (Values.Count > Forgotten) Values.Clear();
            Values[id] = (target, frame);
            return target;
        }
        var step = 1f - MathF.Exp(-speed * MathF.Min(ImGui.GetIO().DeltaTime, 0.1f));
        var value = last.Value + (target - last.Value) * step;
        if (MathF.Abs(target - value) < 0.001f * MathF.Max(1f, MathF.Abs(target))) value = target;
        Values[id] = (value, frame);
        return value;
    }

    public static float Ease(uint id, bool on, float speed = 16f) => Ease(id, on ? 1f : 0f, speed);
}
