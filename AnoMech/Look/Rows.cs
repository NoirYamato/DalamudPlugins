using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static AnoMech.Look.Theme;

namespace AnoMech.Look;

// Cards of rows: a label on the left, its controls on the right. A row is drawn once the next one starts, when all it
// holds is known, so a click is handed to the call that made the control in the frame after.
internal static class Rows
{
    private enum Kind { Options, Toggles, Pick, Switch, Button, Note, State, Step, Custom }

    private sealed class Control
    {
        public required Kind Kind;
        public required uint Id;
        public bool Disabled;
        public string Text = "";
        public string? Tip;
        public readonly List<string> Labels = [];
        public readonly List<uint> Ids = [];
        public readonly List<bool> On = [];
        public readonly List<string?> Tips = [];
        public readonly List<bool> Off = [];
        public int Index = -1;
        public bool Settled;
        public Weight Weight;
        public FontAwesomeIcon? Icon;
        public float Width;
        public Vector4 Color;
        public Action<float>? Draw;
    }

    private static readonly List<Control> Controls = [];
    private static string? label;
    private static string? detail;
    private static string? labelTip;
    private static bool labelDisabled;
    private static bool first = true;
    private static (uint Id, int Value, int Frame) clicked;

    // A quiet button at the right end of the line the first card's title takes, for what it does to them all.
    public static bool Above(string text)
    {
        var from = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(from - new Vector2(0f, Px(5.5f)));
        var pressed = Ui.RightButton(text);
        ImGui.SetCursorScreenPos(from);
        above = (ImGui.GetFrameCount(), from.Y + Px(18.5f));
        return pressed;
    }

    private static (int Frame, float Bottom) above;

    // Below what Above drew, when nothing has taken its line.
    private static void ClearAbove(float slack)
    {
        if (above.Frame == ImGui.GetFrameCount() && above.Bottom - slack > ImGui.GetCursorScreenPos().Y)
            ImGui.SetCursorScreenPos(new Vector2(ImGui.GetCursorScreenPos().X, above.Bottom + Px(2f)));
        above = default;
    }

    public static void Begin(string id)
    {
        ImGui.PushID(id);
        // A card whose drawing threw never ended.
        Forget();
        first = true;
    }

    public static void End()
    {
        Flush(last: true);
        ImGui.PopID();
    }

    // The rows below are another kind of thing: a new card, under its own title.
    public static void Section(string title, string? tip = null)
    {
        var startsHere = first && label is null;
        Flush(last: true);
        if (!startsHere) Ui.Gap(14f);
        var from = ImGui.GetCursorScreenPos();
        Ui.Header(title);
        if (tip is not null)
        {
            Hint(from + new Vector2(Px(RowPadding) + Fonts.StrongCaption.Measure(title).X + Px(11f), Fonts.StrongCaption.Measure(title).Y / 2f), tip);
            ImGui.SetCursorScreenPos(from + new Vector2(0f, Fonts.StrongCaption.Measure(title).Y + ImGui.GetStyle().ItemSpacing.Y));
        }
        ClearAbove(Px(4f));
        first = true;
    }

    public static void Row(string text, string? below = null, string? tip = null)
    {
        Flush(last: false);
        label = text.TrimEnd(':', ' ');
        detail = below;
        labelTip = tip;
        labelDisabled = IsDisabled;
    }

    // ---- What a row holds -----------------------------------------------------------------------------------------

    // One of the row's choices, only one of which is on. True when it was clicked.
    public static bool Option(string text, bool on) => Choice(Kind.Options, text, on);

    // One of the row's choices, each on or off by itself.
    public static bool Toggle(string text, bool on) => Choice(Kind.Toggles, text, on);

    private static bool Choice(Kind kind, string text, bool on)
    {
        var id = ImGui.GetID(text);
        if (Controls.LastOrDefault() is not { } control || control.Kind != kind) Controls.Add(control = Make(kind, id));
        control.Disabled &= IsDisabled;
        control.Off.Add(IsDisabled);
        if (on && !control.Settled) control.Index = control.Labels.Count;
        control.Labels.Add(Ui.Words(text));
        control.Ids.Add(id);
        control.On.Add(on);
        control.Tips.Add(null);
        if (Clicked(id) is null) return false;
        // Shown as picked from this very frame, though the caller only learns of it now.
        (control.Index, control.Settled, control.On[^1]) = (control.Labels.Count - 1, true, kind == Kind.Options || !on);
        return true;
    }

    public static bool Pick(string id, ref int index, IReadOnlyList<string> labels, IReadOnlyList<string?>? tips = null)
    {
        var control = Make(Kind.Pick, ImGui.GetID(id));
        control.Labels.AddRange(labels);
        control.Tips.AddRange(tips ?? []);
        control.Index = index;
        Controls.Add(control);
        if (Clicked(control.Id) is not { } picked) return false;
        control.Index = index = picked;
        return true;
    }

    public static bool Switch(string id, ref bool on)
    {
        var control = Make(Kind.Switch, ImGui.GetID(id));
        Controls.Add(control);
        var changed = Clicked(control.Id) is not null;
        if (changed) on = !on;
        control.Index = on ? 1 : 0;
        return changed;
    }

    public static bool Button(string text, Weight weight = Weight.Glass, FontAwesomeIcon? icon = null)
    {
        var control = Make(Kind.Button, ImGui.GetID(text));
        (control.Text, control.Weight, control.Icon) = (text, weight, icon);
        Controls.Add(control);
        return Clicked(control.Id) is not null;
    }

    // A value between a minus and a plus: -1 or 1 when either was clicked.
    public static int? Step(string id, string value)
    {
        var control = Make(Kind.Step, ImGui.GetID(id));
        control.Text = value;
        Controls.Add(control);
        return Clicked(control.Id);
    }

    // Quiet words in the row, or under the cards when no row is open.
    public static void Note(string text)
    {
        if (label is null)
        {
            Ui.Gap(4f);
            Ui.Paragraph(text, Secondary);
            Ui.Gap(4f);
            return;
        }
        var control = Make(Kind.Note, 0);
        control.Text = text;
        Controls.Add(control);
    }

    // Words with a dot of colour that says how what they name stands.
    public static void State(string text, Vector4 color)
    {
        var control = Make(Kind.State, 0);
        (control.Text, control.Color) = (text, color);
        Controls.Add(control);
    }

    // Anything else, `width` pixels wide, drawn from the top left of its place on the line.
    public static void Custom(float width, Action<float> draw)
    {
        var control = Make(Kind.Custom, 0);
        (control.Width, control.Draw) = (width, draw);
        Controls.Add(control);
    }

    // Tells more about the control just added.
    public static void Tip(string text)
    {
        if (Controls.LastOrDefault() is not { } control)
        {
            labelTip ??= text;
            return;
        }
        control.Tip ??= text;
        if (control.Kind is Kind.Options or Kind.Toggles) control.Tips[^1] = text;
    }

    // Tells more about the choice just added, and nothing about the rest of its row.
    public static void OptionTip(string text) => Controls[^1].Tips[^1] = text;

    private static Control Make(Kind kind, uint id) => new() { Kind = kind, Id = id, Disabled = IsDisabled };

    private static bool IsDisabled => (ImGui.GetCurrentContext().CurrentItemFlags & ImGuiItemFlags.Disabled) != 0;

    private static int? Clicked(uint id)
    {
        if (clicked.Id != id || id == 0 || ImGui.GetFrameCount() - clicked.Frame > 1) return null;
        var value = clicked.Value;
        clicked = default;
        return value;
    }

    // ---- Drawing --------------------------------------------------------------------------------------------------

    private static void Flush(bool last)
    {
        if (label is not null)
        {
            ClearAbove(0f);
            using (Enabled()) Draw(label, last);
            first = last;
        }
        Forget();
    }

    private static void Forget()
    {
        Controls.Clear();
        label = detail = labelTip = null;
    }

    private static void Draw(string words, bool last)
    {
        var from = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var line = Px(detail is null ? RowHeight : 56f);
        var labelWidth = Fonts.Body.Measure(words).X;
        var tip = labelTip ?? Controls.FirstOrDefault(control => control.Tip is not null)?.Tip;
        var hint = tip is null ? 0f : Px(20f);
        var room = width - Px(RowPadding) * 2f;
        var beside = room - labelWidth - hint - (words.Length > 0 ? Px(18f) : 0f);
        var widths = Controls.Select(control => Measure(control, beside)).ToArray();
        var gaps = Px(8f) * Math.Max(0, widths.Length - 1);
        var under = widths.Sum() + gaps > beside + 0.5f;
        if (under)
        {
            for (var i = 0; i < widths.Length; i++) widths[i] = MathF.Min(Measure(Controls[i], room - gaps), room - gaps);
        }
        // Words too long for what is left beside the label go under it, on as many lines as they take.
        var story = under && Controls is [{ Kind: Kind.Note }] ? Controls[0].Text : null;
        var height = story is not null ? line + Lines(story, room).Y + Px(4f) : under ? line + Px(ControlHeight + 6f) : line;
        var to = from + new Vector2(width, height);
        Paint.Box(from, to, Card, Px(CardRadius), Corners(first, last));
        if (!first) Paint.Line(new Vector2(from.X + Px(RowPadding), from.Y), new Vector2(to.X, from.Y), Hairline);

        var middle = from.Y + line / 2f;
        var dim = labelDisabled || (Controls.Count > 0 && Controls.All(control => control.Disabled));
        var ink = dim ? Text.Alpha(ImGui.GetStyle().DisabledAlpha) : Text;
        var left = from.X + Px(RowPadding);
        Paint.TextOnLine(Fonts.Body, left, detail is null ? middle : middle - Px(9f), words, ink, under ? room - hint : room - widths.Sum() - gaps - hint - Px(12f));
        if (detail is not null) Paint.TextOnLine(Fonts.Caption, left, middle + Px(10f), detail, Secondary, under ? room : room - widths.Sum() - gaps - Px(12f));
        if (tip is not null) Hint(new Vector2(left + MathF.Min(labelWidth, room) + Px(13f), detail is null ? middle : middle - Px(9f)), tip);

        if (story is not null) Paint.Wrapped(Fonts.Caption, new Vector2(left, from.Y + line - Px(7f)), story, Secondary, room);
        var x = under ? left : to.X - Px(RowPadding) - widths.Sum() - gaps;
        var center = under ? from.Y + line + Px(ControlHeight / 2f) - Px(4f) : middle;
        for (var i = 0; story is null && i < widths.Length; i++)
        {
            DrawControl(Controls[i], new Vector2(MathF.Round(x), center), widths[i]);
            x += widths[i] + Px(8f);
        }
        ImGui.SetCursorScreenPos(from);
        ImGui.Dummy(new Vector2(width, height));
        ImGui.SetCursorScreenPos(new Vector2(from.X, to.Y));
    }

    private static ImDrawFlags Corners(bool top, bool bottom) => (top, bottom) switch
    {
        (true, true) => ImDrawFlags.RoundCornersAll,
        (true, false) => ImDrawFlags.RoundCornersTop,
        (false, true) => ImDrawFlags.RoundCornersBottom,
        _ => ImDrawFlags.RoundCornersNone,
    };

    private static float Measure(Control control, float room) => control.Kind switch
    {
        Kind.Options => Ui.SegmentWidths(control.Labels, room) is { } segments ? segments.Sum() + Px(4f) : Ui.PickWidth(control.Labels, Math.Max(0, control.Index)),
        Kind.Toggles => control.Labels.Sum(ToggleWidth) + Px(4f) * (control.Labels.Count - 1),
        Kind.Pick when FewChoices(control, room) is { } choices => choices.Sum() + Px(4f),
        Kind.Pick => MathF.Min(Ui.PickWidth(control.Labels, control.Index), MathF.Max(room, Px(90f))),
        Kind.Switch => Ui.SwitchSize.X,
        Kind.Button => Ui.ButtonWidth(control.Text, control.Icon, control.Weight),
        Kind.Note => MathF.Ceiling(Fonts.Body.Measure(control.Text).X),
        Kind.Step => Px(118f),
        Kind.State => MathF.Ceiling(Fonts.Body.Measure(control.Text).X) + Px(16f),
        _ => control.Width,
    };

    private static Vector2 Lines(string text, float width)
    {
        using (Fonts.Caption.Push()) return ImGui.CalcTextSize(text, false, width);
    }

    // A menu of a few short choices is drawn as segments, a click less.
    private static float[]? FewChoices(Control control, float room)
        => control.Labels.Count is > 1 and <= 4 && control.Index >= 0 ? Ui.SegmentWidths(control.Labels, MathF.Min(room, Px(300f))) : null;

    private static float ToggleWidth(string words) => MathF.Max(Px(34f), MathF.Ceiling(Fonts.StrongCaption.Measure(words).X) + Px(18f));

    private static void DrawControl(Control control, Vector2 leftMiddle, float width)
    {
        var top = leftMiddle.Y - MathF.Round((control.Kind == Kind.Switch ? Ui.SwitchSize.Y : Px(ControlHeight)) / 2f);
        ImGui.SetCursorScreenPos(new Vector2(leftMiddle.X, top));
        ImGui.PushID(control.Ids.Count > 0 ? (int)control.Ids[0] : control.Id != 0 ? (int)control.Id : Controls.IndexOf(control));
        if (control.Disabled) ImGui.BeginDisabled();
        switch (control.Kind)
        {
            case Kind.Options:
                DrawOptions(control, width);
                break;
            case Kind.Toggles:
                DrawToggles(control);
                break;
            case Kind.Pick when FewChoices(control, width + 0.5f) is { } choices:
                if (Ui.Segments("pick", control.Labels, control.Index, choices, out var over) is { } choice && choice != control.Index) Click(control.Id, choice);
                if ((over >= 0 ? control.Tips.ElementAtOrDefault(over) : null) is { } each) Ui.Tooltip(each);
                else if (control.Tip is { } overall) Ui.Tooltip(overall);
                break;
            case Kind.Pick:
                var index = control.Index;
                if (Ui.Pick("pick", ref index, control.Labels, width, control.Tips)) Click(control.Id, index);
                if (control.Tip is { } about) Ui.Tooltip(about);
                break;
            case Kind.Switch:
                var on = control.Index == 1;
                if (Ui.Switch("switch", ref on)) Click(control.Id, 1);
                if (control.Tip is { } does) Ui.Tooltip(does);
                break;
            case Kind.Button:
                if (Ui.Button(control.Text, control.Weight, control.Icon, width)) Click(control.Id, 1);
                if (control.Tip is { } says) Ui.Tooltip(says);
                break;
            case Kind.Note:
                Paint.TextOnLine(Fonts.Body, leftMiddle.X, leftMiddle.Y, control.Text, Secondary, width + 1f);
                break;
            case Kind.Step:
                if (Ui.Step("step", control.Text, width) is { } step) Click(control.Id, step);
                break;
            case Kind.State:
                Paint.Disc(leftMiddle + new Vector2(Px(4f), 0f), Px(4f), control.Color);
                Paint.TextOnLine(Fonts.Body, leftMiddle.X + Px(16f), leftMiddle.Y, control.Text, Text);
                break;
            case Kind.Custom:
                control.Draw!(width);
                break;
        }
        if (control.Disabled) ImGui.EndDisabled();
        ImGui.PopID();
    }

    // Choices that can't be made now, while others of the row can.
    private static IReadOnlyList<string?>? Refusals(Control control)
        => control.Disabled || !control.Off.Contains(true) ? null : control.Off.Select(off => off ? "" : null).ToList();

    private static void DrawOptions(Control control, float width)
    {
        var refusals = Refusals(control);
        if (Ui.SegmentWidths(control.Labels, width + 0.5f) is { } segments)
        {
            if (Ui.Segments("options", control.Labels, control.Index, segments, out var hovered, refusals: refusals) is { } picked && picked != control.Index)
                Click(control.Ids[picked], 1);
            if (hovered >= 0 && (control.Tips[hovered] ?? control.Tip) is { } tip) Ui.Tooltip(tip);
            return;
        }
        var index = control.Index;
        if (Ui.Pick("options", ref index, control.Labels, width, control.Tips, refusals)) Click(control.Ids[index], 1);
        if (control.Tip is { } about) Ui.Tooltip(about);
    }

    private static void DrawToggles(Control control)
    {
        var at = ImGui.GetCursorScreenPos();
        for (var i = 0; i < control.Labels.Count; i++)
        {
            var size = new Vector2(ToggleWidth(control.Labels[i]), Px(ControlHeight));
            ImGui.SetCursorScreenPos(at);
            if (ImGui.InvisibleButton(control.Labels[i], size)) Click(control.Ids[i], 1);
            var lit = Motion.Ease(Ui.LastId, control.On[i]);
            var fill = ImGui.IsItemHovered() ? FillHovered : Fill;
            Paint.Box(at, at + size, Vector4.Lerp(fill, White, lit), Px(8f));
            Paint.TextCentered(Fonts.StrongCaption, at + size / 2f, control.Labels[i], Vector4.Lerp(Secondary, OnWhite, lit));
            if ((control.Tips[i] ?? control.Tip) is { } tip) Ui.Tooltip(tip);
            at.X += size.X + Px(4f);
        }
    }

    private static void Hint(Vector2 center, string tip)
    {
        ImGui.SetCursorScreenPos(center - new Vector2(Px(9f)));
        ImGui.InvisibleButton($"hint##{center.Y}", new Vector2(Px(18f)));
        Paint.Glyph(Icon.Info, center, 11.5f, ImGui.IsItemHovered() ? Text : Tertiary);
        Ui.Tooltip(tip);
    }

    private static void Click(uint id, int value) => clicked = (id, value, ImGui.GetFrameCount());

    // A row is drawn from inside whatever the caller has disabled since, which says nothing about this one.
    private static unsafe IDisposable Enabled()
    {
        if (!IsDisabled) return Nothing.Instance;
        var context = ImGui.GetCurrentContext();
        var dimmed = ImGui.GetStyle().Alpha;
        ImGuiP.PushItemFlag(ImGuiItemFlags.Disabled, false);
        ImGui.GetStyle().Alpha = context.DisabledAlphaBackup;
        return new Undo(() =>
        {
            ImGui.GetStyle().Alpha = dimmed;
            ImGuiP.PopItemFlag();
        });
    }

    private sealed class Nothing : IDisposable
    {
        public static readonly Nothing Instance = new();
        public void Dispose() { }
    }

    private sealed class Undo(Action undo) : IDisposable
    {
        public void Dispose() => undo();
    }
}
