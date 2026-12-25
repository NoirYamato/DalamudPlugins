using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;
using static AnoMech.Look.Theme;

namespace AnoMech.Look;

internal enum Weight
{
    // The one thing to do next.
    Prominent,
    Glass,
    Destructive,
    // Only its words, like a link.
    Plain,
}

// The controls. Each is one ImGui item, so IsItemHovered and the rest ask about it, and each takes ImGui's label##id.
internal static class Ui
{
    private const float ButtonPadding = 14f;
    private const float IconSize = 13f;
    private const float SegmentPadding = 12f;
    private const float PickPadding = 11f;
    private const float PickArrows = 20f;
    private const float MenuRow = 30f;
    private const int MenuRowsShown = 13;
    private const float TooltipDelay = 0.25f;

    private static uint tipFor;
    private static int tipFrame;
    private static double tipSince;

    internal static string Words(string label) => label.IndexOf("##", StringComparison.Ordinal) is >= 0 and var at ? label[..at] : label;

    private static Vector4 Mix(Vector4 from, Vector4 to, float amount) => Vector4.Lerp(from, to, amount);

    // The last item's ImGui id.
    internal static uint LastId => ImGuiP.GetItemID();

    private static (float Hover, float Press) Feel()
    {
        var id = Ui.LastId;
        return (Motion.Ease(id, ImGui.IsItemHovered(), 22f), Motion.Ease(id ^ 0x5bd1e995, ImGui.IsItemActive(), 34f));
    }

    // ---- Buttons --------------------------------------------------------------------------------------------------

    public static float ButtonWidth(string label, FontAwesomeIcon? icon = null, Weight weight = Weight.Glass)
    {
        var words = Words(label);
        var width = words.Length > 0 ? Fonts.Strong.Measure(words).X : 0f;
        if (icon is not null) width += Px(IconSize) + (words.Length > 0 ? Px(7f) : 0f);
        return MathF.Ceiling(width + Px(weight == Weight.Plain ? 6f : ButtonPadding) * 2f);
    }

    public static bool Button(string label, Weight weight = Weight.Glass, FontAwesomeIcon? icon = null, float width = 0f, float height = ControlHeight)
    {
        var words = Words(label);
        var size = new Vector2(width > 0f ? width : ButtonWidth(label, icon, weight), Px(height));
        var clicked = ImGui.InvisibleButton(label, size);
        Vector2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
        var (hover, press) = Feel();
        var ink = weight switch
        {
            Weight.Prominent => OnWhite,
            Weight.Destructive => Red,
            Weight.Plain => Blue.Alpha(1f - 0.25f * press + 0.0f * hover),
            _ => Text,
        };
        var fill = weight switch
        {
            Weight.Prominent => Mix(Mix(White, new Vector4(1f), hover), new Vector4(0.78f, 0.78f, 0.78f, 1f), press),
            Weight.Plain => Fill.Alpha(0.6f * hover),
            _ => Mix(Mix(Fill, FillHovered, hover), FillPressed, press),
        };
        Paint.Box(min, max, fill, size.Y);
        if (weight is Weight.Glass or Weight.Destructive) Paint.Rim(min, max, size.Y / 2f, 0.45f);
        DrawWords(words, icon, (min + max) / 2f, ink);
        return clicked;
    }

    private static void DrawWords(string words, FontAwesomeIcon? icon, Vector2 center, Vector4 ink)
    {
        var text = words.Length > 0 ? Fonts.Strong.Measure(words).X : 0f;
        var gap = icon is not null && words.Length > 0 ? Px(7f) : 0f;
        var left = center.X - (text + gap + (icon is null ? 0f : Px(IconSize))) / 2f;
        if (icon is { } glyph)
        {
            Paint.Glyph(glyph, new Vector2(left + Px(IconSize) / 2f, center.Y), IconSize, ink);
            left += Px(IconSize) + gap;
        }
        if (words.Length > 0) Paint.TextOnLine(Fonts.Strong, left, center.Y, words, ink);
    }

    // A quiet button at the right end of its own line.
    public static bool RightButton(string label)
    {
        var width = ButtonWidth(label, null, Weight.Plain);
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - width - Px(RowPadding - 6f));
        return Button(label, Weight.Plain, null, width, 24f);
    }

    // A round button with only an icon.
    public static bool Round(string id, FontAwesomeIcon icon, float size = ControlHeight, bool on = false, float glyph = 13f)
    {
        var clicked = ImGui.InvisibleButton(id, new Vector2(Px(size)));
        var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2f;
        var (hover, press) = Feel();
        var lit = Motion.Ease(Ui.LastId ^ 0x1b873593, on);
        var fill = Mix(Mix(Mix(Fill, FillHovered, hover), FillPressed, press), White, lit);
        Paint.Disc(center, Px(size) / 2f, fill);
        Paint.Rim(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), Px(size) / 2f, 0.45f * (1f - lit));
        Paint.Glyph(icon, center, glyph, Mix(Text, OnWhite, lit));
        return clicked;
    }

    // ---- Switch ---------------------------------------------------------------------------------------------------

    public static Vector2 SwitchSize => Px(42f, 25f);

    public static bool Switch(string id, ref bool on)
    {
        var clicked = ImGui.InvisibleButton(id, SwitchSize);
        if (clicked) on = !on;
        Vector2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
        var (hover, press) = Feel();
        var slide = Motion.Ease(Ui.LastId ^ 0x1b873593, on, 20f);
        Paint.Box(min, max, Mix(Mix(Fill, FillHovered, hover) with { W = 0.20f }, Green, slide), max.Y - min.Y);
        var radius = (max.Y - min.Y) / 2f - Px(2f);
        var stretch = Px(3f) * press;
        var x = float.Lerp(min.X + Px(2f), max.X - Px(2f) - radius * 2f - stretch, slide);
        var top = min.Y + Px(2f);
        Paint.Box(new Vector2(x, top + 1f), new Vector2(x + radius * 2f + stretch, top + radius * 2f + 1f), new Vector4(0f, 0f, 0f, 0.25f), radius);
        Paint.Box(new Vector2(x, top), new Vector2(x + radius * 2f + stretch, top + radius * 2f), new Vector4(1f), radius);
        return clicked;
    }

    // ---- Segments -------------------------------------------------------------------------------------------------

    // The width of a row of segments: all as wide as the widest when that fits, else each as wide as its words; null when
    // neither does.
    public static float[]? SegmentWidths(IReadOnlyList<string> labels, float most)
    {
        var widths = labels.Select(label => MathF.Ceiling(Fonts.StrongCaption.Measure(Words(label)).X) + Px(SegmentPadding) * 2f).ToArray();
        var room = most - Px(4f);
        var widest = widths.Max();
        if (widest * widths.Length <= room && widest <= widths.Min() * 2.2f) return Enumerable.Repeat(widest, widths.Length).ToArray();
        return widths.Sum() <= room ? widths : null;
    }

    // The segment clicked, or null. `hovered` is the one the mouse is over.
    // One with a refusal is dimmed and can't be clicked. Each is an item of its own, for a controller to step through, and
    // the row is the last item after them.
    public static int? Segments(string id, IReadOnlyList<string> labels, int current, float[] widths, out int hovered, float height = ControlHeight,
        IReadOnlyList<string?>? refusals = null)
    {
        var inset = Px(2f);
        var size = new Vector2(widths.Sum() + inset * 2f, Px(height));
        var item = ImGui.GetID(id);
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;
        int? clicked = null;
        hovered = -1;
        var lights = -1;
        float edge = min.X + inset, left = edge;
        ImGui.BeginGroup();
        ImGui.PushID(id);
        for (var i = 0; i < widths.Length; i++)
        {
            float from = i == 0 ? min.X : edge, to = i == widths.Length - 1 ? max.X : edge + widths[i];
            ImGui.SetCursorScreenPos(new Vector2(from, min.Y));
            if (ImGui.InvisibleButton($"{i}", new Vector2(to - from, size.Y))) clicked = i;
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) hovered = i;
            if (ImGui.IsItemHovered()) lights = i;
            if (i == current) left = edge;
            edge += widths[i];
        }
        ImGui.PopID();
        ImGui.EndGroup();
        ImGuiP.SetLastItemData(item, ImGuiP.GetItemFlags(), ImGuiP.GetItemStatusFlags(), new ImRect(min, max));
        Paint.Box(min, max, Fill.Alpha(0.75f), Px(8f));
        Paint.Rim(min, max, Px(8f), 0.3f);
        if (current >= 0 && current < widths.Length)
        {
            var x = MathF.Round(Motion.Ease(item, left - min.X, 20f)) + min.X;
            var width = MathF.Round(Motion.Ease(item ^ 0x1b873593, widths[current], 20f));
            Vector2 from = new(x, min.Y + inset), to = new(x + width, max.Y - inset);
            Paint.Box(from + new Vector2(0f, 1f), to + new Vector2(0f, 1f), new Vector4(0f, 0f, 0f, 0.20f), Px(6.5f));
            Paint.Box(from, to, new Vector4(0.42f, 0.42f, 0.44f, 1f), Px(6.5f));
            Paint.Rim(from, to, Px(6.5f), 0.5f);
        }
        edge = min.X + inset;
        for (var i = 0; i < widths.Length; i++)
        {
            var picked = i == current;
            var lit = Motion.Ease(item + (uint)i + 1u, picked || i == lights);
            var center = new Vector2(edge + widths[i] / 2f, (min.Y + max.Y) / 2f);
            Paint.TextCentered(picked ? Fonts.StrongCaption : Fonts.Caption, center, Words(labels[i]),
                refusals?[i] is not null && !picked ? Tertiary : Mix(Secondary, Text, lit));
            if (i > 0 && !picked && i - 1 != current)
                Paint.Line(new Vector2(edge, min.Y + Px(8f)), new Vector2(edge, max.Y - Px(8f)), Hairline);
            edge += widths[i];
        }
        return clicked is { } one && refusals?[one] is null ? one : null;
    }

    // ---- Pick -----------------------------------------------------------------------------------------------------

    public static float PickWidth(IReadOnlyList<string> labels, int current)
    {
        var words = current >= 0 && current < labels.Count ? Words(labels[current]) : "";
        return MathF.Ceiling(Fonts.Body.Measure(words).X) + Px(PickPadding) * 2f + Px(PickArrows);
    }

    // The one picked of `labels`, which opens them all as a menu. True when another was picked.
    public static bool Pick(string id, ref int index, IReadOnlyList<string> labels, float width = 0f, IReadOnlyList<string?>? tips = null,
        IReadOnlyList<string?>? refusals = null)
    {
        var size = new Vector2(width > 0f ? width : PickWidth(labels, index), Px(ControlHeight));
        var clicked = ImGui.InvisibleButton(id, size);
        Vector2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
        var (hover, press) = Feel();
        var middle = (min.Y + max.Y) / 2f;
        Paint.Box(min, max, Mix(Mix(Fill, FillHovered, hover), FillPressed, press), Px(8f));
        Paint.Rim(min, max, Px(8f), 0.4f);
        var words = index >= 0 && index < labels.Count ? Words(labels[index]) : "";
        Paint.TextOnLine(Fonts.Body, min.X + Px(PickPadding), middle, words, Text, size.X - Px(PickPadding) * 2f - Px(PickArrows) + 1f);
        var arrows = max.X - Px(PickPadding) - Px(3f);
        Paint.Glyph(Icon.Up, new Vector2(arrows, middle - Px(4f)), 7.5f, Secondary);
        Paint.Glyph(Icon.Down, new Vector2(arrows, middle + Px(4f)), 7.5f, Secondary);

        var popup = $"{id}##menu";
        if (clicked) ImGui.OpenPopup(popup);
        var picked = Menu(popup, labels, index, new Vector2(max.X, max.Y + Px(4f)), size.X, tips, refusals);
        if (picked is not { } choice || choice == index) return false;
        index = choice;
        return true;
    }

    // An open popup's items, right-aligned under what opened it; the index clicked, or null.
    public static int? Menu(string popup, IReadOnlyList<string> labels, int current, Vector2 topRight, float least, IReadOnlyList<string?>? tips = null,
        IReadOnlyList<string?>? refusals = null)
    {
        if (!ImGui.IsPopupOpen(popup)) return null;
        var check = current >= 0 ? Px(22f) : 0f;
        var width = MathF.Max(least, labels.Max(label => Fonts.Body.Measure(Words(label)).X) + check + Px(26f));
        var scrolls = labels.Count > MenuRowsShown;
        var size = new Vector2(width + (scrolls ? Px(10f) : 0f), Px(MenuRow) * Math.Min(labels.Count, MenuRowsShown) + Px(10f));
        // Above what opened it when there is no room below, and whole on screen either way.
        var viewport = ImGui.GetWindowViewport();
        float highest = viewport.Pos.Y + Px(8f), lowest = viewport.Pos.Y + viewport.Size.Y - size.Y - Px(8f);
        var above = topRight.Y - Px(ControlHeight + 8f) - size.Y;
        var y = topRight.Y <= lowest ? topRight.Y : above >= highest ? above : MathF.Max(highest, lowest);
        ImGui.SetNextWindowPos(new Vector2(topRight.X - size.X, y), ImGuiCond.Appearing);
        ImGui.SetNextWindowSize(size);
        using var style = MenuStyle();
        if (!ImGui.BeginPopup(popup, ImGuiWindowFlags.NoMove | (scrolls ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar))) return null;
        Paint.Pane(Px(12f));
        int? picked = null;
        for (var i = 0; i < labels.Count; i++)
        {
            ImGui.PushID(i);
            var refused = refusals?[i] is not null;
            if (refused) ImGui.BeginDisabled();
            if (MenuItem(Words(labels[i]), i == current, check, width - Px(10f))) picked = i;
            if (refused) ImGui.EndDisabled();
            if (i == current && ImGui.IsWindowAppearing()) ImGui.SetScrollHereY();
            if (tips is not null && i < tips.Count && tips[i] is { } tip) Tooltip(tip);
            ImGui.PopID();
        }
        Paint.PaneRim(Px(12f));
        if (picked is not null) ImGui.CloseCurrentPopup();
        ImGui.EndPopup();
        return picked;
    }

    public static StyleScope MenuStyle() => new StyleScope()
        .Var(ImGuiStyleVar.WindowPadding, Px(5f, 5f))
        .Var(ImGuiStyleVar.ItemSpacing, Vector2.Zero)
        .Var(ImGuiStyleVar.PopupBorderSize, 0f)
        .Color(ImGuiCol.PopupBg, ImGuiHelpers.CheckIsWindowOnMainViewport() ? new Vector4(0.13f, 0.13f, 0.14f, 0.72f) : Solid);

    public static bool MenuItem(string words, bool current, float check, float width, Vector4? ink = null)
    {
        var clicked = ImGui.InvisibleButton("item", new Vector2(width, Px(MenuRow)));
        Vector2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
        var middle = (min.Y + max.Y) / 2f;
        if (ImGui.IsItemHovered()) Paint.Box(min, max, FillHovered, Px(7f));
        if (current) Paint.Glyph(Icon.Check, new Vector2(min.X + Px(15f), middle), 11f, Text);
        Paint.TextOnLine(Fonts.Body, min.X + check + Px(8f), middle, words, ink ?? Text);
        return clicked;
    }

    // ---- Words ----------------------------------------------------------------------------------------------------

    // For the last item, once the mouse has rested on it.
    public static void Tooltip(string text, bool hovered)
    {
        if (!hovered) return;
        var id = Ui.LastId;
        if (id == 0) id = (uint)text.GetHashCode();
        var frame = ImGui.GetFrameCount();
        var now = ImGui.GetTime();
        if (id != tipFor || frame - tipFrame > 1) tipSince = now;
        (tipFor, tipFrame) = (id, frame);
        if (now - tipSince < TooltipDelay) return;
        // What is said of a disabled control isn't dimmed with it.
        var context = ImGui.GetCurrentContext();
        using var whole = new StyleScope().Var(ImGuiStyleVar.Alpha, context.DisabledStackSize > 0 ? context.DisabledAlphaBackup : ImGui.GetStyle().Alpha);
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(Px(320f));
        using (Fonts.For(text, Fonts.Caption).Push()) ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    public static void Tooltip(string text) => Tooltip(text, ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled));

    // Wrapped to the content's width, in from its edges as a card's own text is.
    public static void Paragraph(string text, Vector4 color, IFontHandle? font = null, float inset = RowPadding)
    {
        using (((font ?? Fonts.Caption)).Push())
        {
            ImGui.PushStyleColor(ImGuiCol.Text, color);
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Px(inset));
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - Px(inset));
            ImGui.TextUnformatted(text);
            ImGui.PopTextWrapPos();
            ImGui.PopStyleColor();
        }
    }

    public static void Header(string text) => Paragraph(text, Secondary, Fonts.StrongCaption);

    // Something to know before going on, in its own tinted card.
    public static void Banner(string text, Vector4 color, FontAwesomeIcon icon = Icon.Warning)
    {
        var width = ImGui.GetContentRegionAvail().X;
        var from = ImGui.GetCursorScreenPos();
        var textWidth = width - Px(14f + 16f + 10f + 14f);
        Vector2 size;
        using (Fonts.Caption.Push()) size = ImGui.CalcTextSize(text, false, textWidth);
        var height = size.Y + Px(11f) * 2f;
        Paint.Box(from, from + new Vector2(width, height), color.Alpha(0.14f), Px(CardRadius));
        Paint.Outline(from, from + new Vector2(width, height), color.Alpha(0.22f), Px(CardRadius));
        Paint.Glyph(icon, from + new Vector2(Px(14f + 8f), Px(11f) + Px(8f)), 14f, color);
        ImGui.SetCursorScreenPos(from + new Vector2(Px(14f + 16f + 10f), Px(11f)));
        using (Fonts.Caption.Push())
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + textWidth);
            ImGui.TextUnformatted(text);
            ImGui.PopTextWrapPos();
        }
        ImGui.SetCursorScreenPos(from);
        ImGui.Dummy(new Vector2(width, height));
    }

    // A small capsule of state.
    public static float Pill(Vector2 at, string text, Vector4 dot, float height = 24f, FontAwesomeIcon? icon = null)
    {
        var words = Fonts.StrongCaption.Measure(text).X;
        var width = Px(10f + 8f + 7f + 11f) + words;
        var max = at + new Vector2(width, Px(height));
        var middle = (at.Y + max.Y) / 2f;
        Paint.Box(at, max, new Vector4(0f, 0f, 0f, 0.38f), Px(height) / 2f);
        Paint.Rim(at, max, Px(height) / 2f, 0.6f);
        if (icon is { } glyph) Paint.Glyph(glyph, new Vector2(at.X + Px(14f), middle), 11f, dot);
        else Paint.Disc(new Vector2(at.X + Px(14f), middle), Px(3.5f), dot);
        Paint.TextOnLine(Fonts.StrongCaption, at.X + Px(25f), middle, text, Text);
        return width;
    }

    // A tile that is lit while what it names is on.
    public static bool Tile(string label, FontAwesomeIcon icon, ref bool on, Vector2 size)
    {
        var clicked = ImGui.InvisibleButton(label, size);
        if (clicked) on = !on;
        Vector2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
        var (hover, press) = Feel();
        var lit = Motion.Ease(Ui.LastId ^ 0x1b873593, on);
        Paint.Box(min, max, Mix(Mix(Card, Fill, hover), FillPressed, press), Px(CardRadius));
        Paint.Rim(min, max, Px(CardRadius), 0.35f);
        var radius = Px(15f);
        var center = new Vector2(min.X + Px(10f) + radius, (min.Y + max.Y) / 2f);
        Paint.Disc(center, radius, Mix(Fill, Green, lit));
        Paint.Glyph(icon, center, 13f, Mix(Secondary, new Vector4(1f), lit));
        var x = center.X + radius + Px(9f);
        var room = max.X - x - Px(6f);
        Paint.TextOnLine(Fonts.StrongCaption, x, center.Y - Px(8f), Words(label), Text, room);
        Paint.TextOnLine(Fonts.Caption, x, center.Y + Px(8f), on ? "On" : "Off", Secondary, room);
        return clicked;
    }

    // A card of one line that opens what follows it. Returns whether that is open now.
    public static bool Disclosure(string title, string summary, bool open)
    {
        var size = new Vector2(ImGui.GetContentRegionAvail().X, Px(RowHeight));
        if (ImGui.InvisibleButton(title, size)) open = !open;
        Vector2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
        var (hover, press) = Feel();
        var turned = Motion.Ease(Ui.LastId ^ 0x1b873593, open);
        var middle = (min.Y + max.Y) / 2f;
        Paint.Box(min, max, Mix(Mix(Card, Fill, hover), FillPressed, press), Px(CardRadius));
        Paint.TextOnLine(Fonts.Strong, min.X + Px(RowPadding), middle, title, Text);
        var arrow = new Vector2(max.X - Px(RowPadding) - Px(4f), middle);
        Paint.Glyph(turned > 0.5f ? Icon.Down : Icon.Right, arrow, 11f, Secondary);
        Paint.TextOnLine(Fonts.Body, arrow.X - Px(14f) - Fonts.Body.Measure(summary).X, middle, summary, Secondary);
        return open;
    }

    // -1 or 1 when its minus or plus was clicked.
    public static int? Step(string id, string value, float width)
    {
        var min = ImGui.GetCursorScreenPos();
        var side = Px(32f);
        var max = min + new Vector2(width, Px(ControlHeight));
        ImGui.PushID(id);
        // Held, they go on.
        const ImGuiButtonFlags repeats = (ImGuiButtonFlags)ImGuiButtonFlagsPrivate.Repeat;
        var less = ImGui.InvisibleButton("less", new Vector2(side, Px(ControlHeight)), repeats);
        var (lessHover, _) = Feel();
        ImGui.SetCursorScreenPos(new Vector2(max.X - side, min.Y));
        var more = ImGui.InvisibleButton("more", new Vector2(side, Px(ControlHeight)), repeats);
        var (moreHover, _) = Feel();
        ImGui.PopID();
        Paint.Box(min, max, Fill, Px(8f));
        Paint.Rim(min, max, Px(8f), 0.4f);
        var middle = (min.Y + max.Y) / 2f;
        Paint.Glyph(Icon.Minus, new Vector2(min.X + side / 2f, middle), 11f, Mix(Secondary, Text, lessHover));
        Paint.Glyph(Icon.Plus, new Vector2(max.X - side / 2f, middle), 11f, Mix(Secondary, Text, moreHover));
        Paint.TextCentered(Fonts.Body, (min + max) / 2f, value, Text);
        return less ? -1 : more ? 1 : null;
    }

    // A thin thumb over the right edge of a scrolling child that hides ImGui's own bar, which would narrow its rows. Drawn
    // last in it.
    public static void ScrollThumb(float top = 0f, float bottom = 0f)
    {
        var most = ImGui.GetScrollMaxY();
        if (most <= 0f) return;
        var window = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        var track = size.Y - Px(top + bottom);
        var length = MathF.Max(track * size.Y / (size.Y + most), Px(28f));
        var y = window.Y + Px(top) + (track - length) * ImGui.GetScrollY() / most;
        var x = window.X + size.X - Px(10f);
        ImGui.SetCursorScreenPos(new Vector2(x, y));
        ImGui.InvisibleButton("scroll-thumb", new Vector2(Px(10f), length));
        var held = ImGui.IsItemActive();
        if (held) ImGui.SetScrollY(ImGui.GetScrollY() + ImGui.GetIO().MouseDelta.Y * most / MathF.Max(track - length, 1f));
        var grown = Motion.Ease(LastId, held || ImGui.IsItemHovered());
        var width = Px(3f) + Px(2f) * grown;
        Paint.Box(new Vector2(x + Px(7f) - width, y), new Vector2(x + Px(7f), y + length), new Vector4(1f, 1f, 1f, 0.20f + 0.25f * grown), width);
    }

    // One line of text to type in.
    public static bool Field(string id, string hint, ref string text, int length, float width, ImGuiInputTextFlags flags = ImGuiInputTextFlags.None)
    {
        using var tall = new StyleScope().Var(ImGuiStyleVar.FramePadding, new Vector2(Px(11f), (Px(ControlHeight) - ImGui.GetFontSize()) / 2f));
        ImGui.SetNextItemWidth(width);
        var changed = ImGui.InputTextWithHint(id, hint, ref text, length, flags);
        Paint.Rim(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), Px(8f), 0.35f);
        return changed;
    }

    public static void Gap(float height = Theme.Gap)
    {
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + Px(height));
    }
}
