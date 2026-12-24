using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoMech.Look;

// The plugin's one look, whatever Dalamud style the player runs: dark glass, white type, colour only for state.
internal static class Theme
{
    public static readonly Vector4 Text = Gray(1f, 0.93f);
    public static readonly Vector4 Secondary = Gray(1f, 0.60f);
    public static readonly Vector4 Tertiary = Gray(1f, 0.36f);
    public static readonly Vector4 OnWhite = Gray(0.06f);
    public static readonly Vector4 White = Gray(0.97f);
    public static readonly Vector4 Glass = new(0.085f, 0.085f, 0.095f, 0.62f);
    public static readonly Vector4 Solid = new(0.105f, 0.105f, 0.115f, 0.98f);
    public static readonly Vector4 Card = Gray(1f, 0.055f);
    public static readonly Vector4 Fill = Gray(1f, 0.11f);
    public static readonly Vector4 FillHovered = Gray(1f, 0.17f);
    public static readonly Vector4 FillPressed = Gray(1f, 0.08f);
    public static readonly Vector4 Hairline = Gray(1f, 0.075f);
    public static readonly Vector4 Green = new(0.19f, 0.82f, 0.35f, 1f);
    public static readonly Vector4 Red = new(1f, 0.27f, 0.23f, 1f);
    public static readonly Vector4 Orange = new(1f, 0.62f, 0.04f, 1f);
    public static readonly Vector4 Blue = new(0.25f, 0.61f, 1f, 1f);

    public const float CardRadius = 13f;
    public const float ControlHeight = 28f;
    public const float RowHeight = 42f;
    public const float RowPadding = 14f;
    public const float Gap = 8f;

    private static Vector4 Gray(float level, float alpha = 1f) => new(level, level, level, alpha);

    public static Vector4 Alpha(this Vector4 color, float alpha) => color with { W = color.W * alpha };

    public static float Px(float size) => MathF.Round(size * ImGuiHelpers.GlobalScale);

    public static Vector2 Px(float x, float y) => new(Px(x), Px(y));

    // Before Begin, for the window's own frame.
    public static StyleScope Window(float radius, Vector2 padding, Vector4 background) => new StyleScope()
        .Var(ImGuiStyleVar.WindowRounding, Px(radius))
        .Var(ImGuiStyleVar.WindowPadding, padding)
        .Var(ImGuiStyleVar.WindowBorderSize, 0f)
        .Var(ImGuiStyleVar.WindowMinSize, new Vector2(1f))
        .Color(ImGuiCol.WindowBg, background)
        .Color(ImGuiCol.ResizeGrip, Vector4.Zero)
        .Color(ImGuiCol.ResizeGripHovered, Vector4.Zero)
        .Color(ImGuiCol.ResizeGripActive, Vector4.Zero)
        .Color(ImGuiCol.SeparatorHovered, Gray(1f, 0.25f))
        .Color(ImGuiCol.SeparatorActive, Gray(1f, 0.4f));

    // Inside the window, for its content and for the tooltips and popups it opens.
    public static StyleScope Content() => new StyleScope()
        .Var(ImGuiStyleVar.WindowRounding, Px(10f))
        .Var(ImGuiStyleVar.WindowPadding, Px(12f, 9f))
        .Var(ImGuiStyleVar.ChildRounding, 0f)
        .Var(ImGuiStyleVar.ChildBorderSize, 0f)
        .Var(ImGuiStyleVar.PopupRounding, Px(12f))
        .Var(ImGuiStyleVar.PopupBorderSize, 1f)
        .Var(ImGuiStyleVar.FramePadding, Px(11f, 5f))
        .Var(ImGuiStyleVar.FrameRounding, Px(8f))
        .Var(ImGuiStyleVar.FrameBorderSize, 0f)
        .Var(ImGuiStyleVar.ItemSpacing, Px(Gap, 6f))
        .Var(ImGuiStyleVar.ItemInnerSpacing, Px(6f, 4f))
        .Var(ImGuiStyleVar.IndentSpacing, Px(14f))
        .Var(ImGuiStyleVar.ScrollbarSize, Px(10f))
        .Var(ImGuiStyleVar.ScrollbarRounding, Px(5f))
        .Var(ImGuiStyleVar.GrabMinSize, Px(24f))
        .Var(ImGuiStyleVar.GrabRounding, Px(6f))
        .Var(ImGuiStyleVar.DisabledAlpha, 0.4f)
        .Color(ImGuiCol.Text, Text)
        .Color(ImGuiCol.TextDisabled, Secondary)
        .Color(ImGuiCol.ChildBg, Vector4.Zero)
        .Color(ImGuiCol.PopupBg, Solid)
        .Color(ImGuiCol.Border, Gray(1f, 0.12f))
        .Color(ImGuiCol.BorderShadow, Vector4.Zero)
        .Color(ImGuiCol.FrameBg, Fill)
        .Color(ImGuiCol.FrameBgHovered, FillHovered)
        .Color(ImGuiCol.FrameBgActive, FillHovered)
        .Color(ImGuiCol.ScrollbarBg, Vector4.Zero)
        .Color(ImGuiCol.ScrollbarGrab, Gray(1f, 0.16f))
        .Color(ImGuiCol.ScrollbarGrabHovered, Gray(1f, 0.28f))
        .Color(ImGuiCol.ScrollbarGrabActive, Gray(1f, 0.36f))
        .Color(ImGuiCol.CheckMark, White)
        .Color(ImGuiCol.SliderGrab, White)
        .Color(ImGuiCol.SliderGrabActive, White)
        .Color(ImGuiCol.Button, Fill)
        .Color(ImGuiCol.ButtonHovered, FillHovered)
        .Color(ImGuiCol.ButtonActive, FillPressed)
        .Color(ImGuiCol.Header, Fill)
        .Color(ImGuiCol.HeaderHovered, FillHovered)
        .Color(ImGuiCol.HeaderActive, FillPressed)
        .Color(ImGuiCol.Separator, Hairline)
        .Color(ImGuiCol.TextSelectedBg, Blue.Alpha(0.45f))
        .Color(ImGuiCol.NavHighlight, Gray(1f, 0.5f));
}

// Style pushed until it is disposed.
internal sealed class StyleScope : IDisposable
{
    private int vars;
    private int colors;

    public StyleScope Var(ImGuiStyleVar var, float value)
    {
        ImGui.PushStyleVar(var, value);
        vars++;
        return this;
    }

    public StyleScope Var(ImGuiStyleVar var, Vector2 value)
    {
        ImGui.PushStyleVar(var, value);
        vars++;
        return this;
    }

    public StyleScope Color(ImGuiCol color, Vector4 value)
    {
        ImGui.PushStyleColor(color, value);
        colors++;
        return this;
    }

    public void Dispose()
    {
        ImGui.PopStyleVar(vars);
        ImGui.PopStyleColor(colors);
        vars = colors = 0;
    }
}
