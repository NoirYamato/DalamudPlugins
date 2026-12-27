using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace MitCue.UI.Kit;

/// <summary>How much a button stands out.</summary>
internal enum ButtonKind
{
    /// <summary>The main action: filled, at most one per view.</summary>
    Primary,

    /// <summary>Any other action: outlined.</summary>
    Secondary,

    /// <summary>A minor action, such as Back or Cancel: text only.</summary>
    Plain,

    /// <summary>Destroys something; only in the dialog that asks first.</summary>
    Danger,
}

/// <summary>Buttons, switches, sliders, menus and text fields.</summary>
internal sealed partial class Ui
{
    private readonly Action endSelect;

    // ---- Buttons ------------------------------------------------------------------------

    /// <summary>Width of a button in screen pixels.</summary>
    public float ButtonWidth(string label, Icon? icon = null) =>
        MathF.Ceiling(this.Measure(Visible(label), TextStyle.Label).X) + (2 * this.S(Space.X200)) + (icon != null ? this.S(Sizes.Icon) + this.S(Space.X100) : 0);

    /// <summary>A button with a label; true when pressed. A label longer than the region is cut, with the rest in a tooltip.</summary>
    /// <param name="label">What it does; text after "##" only tells two buttons apart.</param>
    /// <param name="kind">How much it stands out.</param>
    /// <param name="icon">Icon before the label.</param>
    /// <param name="compact">32 high instead of 44, for tables and toolbars.</param>
    /// <param name="wide">As wide as the region.</param>
    public bool Button(string label, ButtonKind kind = ButtonKind.Secondary, Icon? icon = null, bool compact = false, bool wide = false)
    {
        var size = new Vector2(this.ButtonWidth(label, icon), this.S(compact ? Sizes.ControlCompact : Sizes.Control));
        this.Place(size);
        size.X = wide ? this.Width : MathF.Min(size.X, this.Width);
        var pressed = this.Hit(label, size, out var id, out var hovered);
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var c = this.Colors;
        var off = this.disabled > 0;
        var hover = this.Fade(id, hovered);
        var (fill, ink) = kind switch
        {
            _ when off => (kind == ButtonKind.Plain ? Vector4.Zero : c.SurfaceSunken, c.InkSecondary),
            ButtonKind.Primary => (Mix(c.Accent, c.AccentHover, hover), c.OnAccent),
            ButtonKind.Danger => (c.Danger, c.OnDanger),
            ButtonKind.Plain => (c.AccentTint with { W = hover }, c.Accent),
            _ => (Mix(c.Surface, c.SurfaceSunken, hover), c.Ink),
        };

        var list = ImGui.GetWindowDrawList();
        var rounding = this.S(Radius.X100);
        list.AddRectFilled(min, max, U32(fill), rounding);
        if (kind == ButtonKind.Secondary && !off)
            this.Edge(min, max, c.BorderControl, rounding);

        var text = Visible(label);
        var iconRoom = icon != null ? this.S(Sizes.Icon) + this.S(Space.X100) : 0;
        var room = size.X - (2 * this.S(Space.X200)) - iconRoom;
        var width = MathF.Min(room, this.Measure(text, TextStyle.Label).X);
        var x = min.X + ((size.X - width - iconRoom) / 2f);
        if (icon != null)
            icon.Draw(list, new Vector2(MathF.Floor(x), this.Middle(min, max, Sizes.Icon)), this.S(Sizes.Icon), ink);
        var at = new Vector2(x + iconRoom, this.Middle(min, max, TypeSpec.Of(TextStyle.Label).Line));
        var drawn = this.TextAt(at, text, TextStyle.Label, ink, room + 1);
        if (kind == ButtonKind.Danger && !off && hovered)
        {
            var y = at.Y + this.S(18);
            list.AddRectFilled(new Vector2(at.X, y), new Vector2(at.X + drawn, y + this.Stroke()), U32(ink));
        }

        this.FocusRing(id, min, max, rounding);
        return pressed;
    }

    /// <summary>A square button with only an icon; <paramref name="name"/> says what it does under the mouse.</summary>
    public bool IconButton(string id, Icon icon, string name, bool compact = false)
    {
        var side = this.S(compact ? Sizes.ControlCompact : Sizes.Control);
        this.Place(new Vector2(side));
        var pressed = this.Hit(id, new Vector2(side), out var item, out var hovered);
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var hover = this.Fade(item, hovered);
        var list = ImGui.GetWindowDrawList();
        list.AddRectFilled(min, max, U32(this.Colors.SurfaceSunken with { W = hover }), this.S(Radius.X100));
        var size = this.S(compact ? Sizes.Icon : Sizes.IconLarge);
        icon.Draw(list, min + new Vector2(MathF.Floor((side - size) / 2f)), size, Mix(this.Colors.InkSecondary, this.Colors.Ink, hover));
        this.FocusRing(item, min, max, this.S(Radius.X100));
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            this.Tooltip(name);
        return pressed;
    }

    /// <summary>A link in a line of text.</summary>
    public bool Link(string label, TextStyle style = TextStyle.Body)
    {
        var size = this.Measure(Visible(label), style);
        this.Place(size);
        var pressed = this.Hit(label, size, out var id, out var hovered);
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var ink = hovered ? this.Colors.AccentHover : this.Colors.Accent;
        this.TextAt(min, Visible(label), style, ink);
        var y = min.Y + MathF.Floor(size.Y * 0.84f);
        ImGui.GetWindowDrawList().AddRectFilled(new Vector2(min.X, y), new Vector2(max.X, y + this.Stroke()), U32(ink));
        this.FocusRing(id, min, max, this.S(Radius.X050));
        return pressed;
    }

    // ---- Choices ------------------------------------------------------------------------

    /// <summary>
    /// A setting that applies at once: the label at the start, the switch at the end, and the whole row is the target.
    /// </summary>
    /// <returns>True when the player changed it.</returns>
    public bool Switch(string label, ref bool value, string? hint = null)
    {
        var control = new Vector2(this.S(48), this.S(28));
        var pressed = this.ChoiceRow(label, hint, 0, control.X + this.S(Space.X150), out var id, out var min, out var max, out _);
        if (pressed)
            value = !value;

        var c = this.Colors;
        var list = ImGui.GetWindowDrawList();
        var on = this.Fade(id, value);
        var from = new Vector2(max.X - control.X, this.Middle(min, max, 28));
        var to = from + control;
        var off = this.disabled > 0;
        list.AddRectFilled(from, to, U32(off ? c.SurfaceSunken : Mix(c.Surface, c.Accent, on)), control.Y / 2f);
        if (on < 1 || off)
            this.Edge(from, to, off ? c.Separator : c.BorderControl with { W = 1 - on }, control.Y / 2f);
        var knob = this.S(20) / 2f;
        var inset = this.S(Space.X050) + knob;
        var x = from.X + inset + ((control.X - (2 * inset)) * on);
        list.AddCircleFilled(new Vector2(x, (from.Y + to.Y) / 2f), knob, U32(off ? c.InkSecondary : Mix(c.BorderControl, c.OnAccent, on)));
        this.FocusRing(id, min, max, this.S(Radius.X100), 0);
        return pressed;
    }

    /// <summary>One of any number of choices in a form that is submitted: the box first, then its label.</summary>
    /// <returns>True when the player changed it.</returns>
    public bool Checkbox(string label, ref bool value, string? hint = null)
    {
        var box = this.S(Sizes.IconLarge);
        var pressed = this.ChoiceRow(label, hint, box + this.S(Space.X150), 0, out var id, out var min, out var max, out var line);
        if (pressed)
            value = !value;

        // The box is as high as a line of the label, so it stands beside the first one.
        this.Box(new Vector2(min.X, line), box, value);
        this.FocusRing(id, min, max, this.S(Radius.X100), 0);
        return pressed;
    }

    // ---- Fields -------------------------------------------------------------------------

    /// <summary>The label above a field, with the space under it.</summary>
    public void Label(string text)
    {
        this.Text(text, TextStyle.Label);
        this.Gap(Space.X100);
    }

    /// <summary>The same with an icon that explains the field at length under the mouse.</summary>
    public void Label(string text, string help)
    {
        var at = ImGui.GetCursorScreenPos();
        var width = this.TextAt(at, text, TextStyle.Label, this.Colors.Ink, this.Width);
        var size = this.S(Sizes.Icon);
        var icon = at + new Vector2(width + this.S(Space.X050), 0);
        ImGui.Dummy(new Vector2(width + this.S(Space.X050) + size, size));
        var hovered = ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(icon, icon + new Vector2(size));
        Icon.Info.Draw(ImGui.GetWindowDrawList(), icon, size, hovered ? this.Colors.Ink : this.Colors.InkSecondary);
        if (hovered)
            this.Tooltip(help);
        this.Gap(Space.X100);
    }

    /// <summary>What a field's value should look like or does, under the field.</summary>
    public void Hint(string text)
    {
        this.Gap(Space.X100);
        this.Text(text, TextStyle.Caption, this.Colors.InkSecondary);
    }

    /// <summary>What is wrong with a field's value and how to fix it, under the field.</summary>
    public void Error(string text)
    {
        this.Gap(Space.X100);
        this.Notice(Icon.Alert, text, this.Colors.Danger, TextStyle.Caption, this.Colors.Danger);
    }

    /// <summary>A line of text after a small icon, which carries the colour.</summary>
    public void Notice(Icon icon, string text, Vector4 iconColor, TextStyle style = TextStyle.Caption, Vector4? color = null)
    {
        var at = ImGui.GetCursorScreenPos();
        var size = this.S(Sizes.IconSmall);
        var line = TypeSpec.Of(style).Line;
        icon.Draw(ImGui.GetWindowDrawList(), at + new Vector2(0, MathF.Floor((this.S(line) - size) / 2f)), size, iconColor);
        ImGui.SetCursorScreenPos(at + new Vector2(size + this.S(Space.X050), 0));
        using (this.Region(this.Width))
            this.Text(text, style, color);
    }

    /// <summary>A number: label and value, then the track. Ctrl+click types a value.</summary>
    /// <returns>True when the player changed it.</returns>
    public bool Slider(string label, ref float value, float min, float max, string format, string? hint = null)
    {
        var (at, width) = this.SliderHead(label);
        var typing = this.PushSlider(label, at, width);
        var changed = ImGui.SliderFloat("##" + label, ref value, min, max, format, ImGuiSliderFlags.AlwaysClamp);
        var t = max > min ? Math.Clamp((value - min) / (max - min), 0, 1) : 0;
        this.EndSlider(at, width, string.Format(System.Globalization.CultureInfo.CurrentCulture, ToNet(format), value), t, 0, typing);
        if (hint != null)
            this.HintBelow(hint);
        return changed;
    }

    /// <inheritdoc cref="Slider(string, ref float, float, float, string, string?)"/>
    public bool Slider(string label, ref int value, int min, int max, string format, string? hint = null)
    {
        var (at, width) = this.SliderHead(label);
        var typing = this.PushSlider(label, at, width);
        var changed = ImGui.SliderInt("##" + label, ref value, min, max, format, ImGuiSliderFlags.AlwaysClamp);
        var t = max > min ? Math.Clamp((value - min) / (float)(max - min), 0, 1) : 0;
        this.EndSlider(at, width, string.Format(System.Globalization.CultureInfo.CurrentCulture, ToNet(format), value), t, max - min, typing);
        if (hint != null)
            this.HintBelow(hint);
        return changed;
    }

    /// <summary>
    /// A field that opens a menu of <see cref="Option"/>s; draw them while the result is true, and dispose it. The field
    /// takes the region's width, or <paramref name="width"/> screen pixels.
    /// </summary>
    public Scope Select(string id, string current, bool compact = false, float width = 0, bool invalid = false)
    {
        var size = new Vector2(width > 0 ? MathF.Min(width, this.Width) : this.Width, this.S(compact ? Sizes.ControlCompact : Sizes.Control));
        this.Place(size);
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;
        var c = this.Colors;
        var off = this.disabled > 0;
        var rounding = this.S(Radius.X100);
        var list = ImGui.GetWindowDrawList();
        this.Field(min, max, invalid);

        var style = compact ? TextStyle.Subhead : TextStyle.Body;
        var start = this.S(compact ? Space.X100 : Space.X150);
        var icon = this.S(Sizes.Icon);
        var chevron = new Vector2(max.X - this.S(compact ? Space.X100 : Space.X150) - icon, this.Middle(min, max, Sizes.Icon));
        this.TextAt(new Vector2(min.X + start, this.Middle(min, max, TypeSpec.Of(style).Line)), current, style, off ? c.InkSecondary : c.Ink, chevron.X - this.S(Space.X050) - min.X - start);
        Icon.ChevronDown.Draw(list, chevron, icon, c.InkSecondary);

        // Only the opening and the menu are ImGui's; its field is drawn above. The menu's sides come from the frame
        // padding, its top and bottom from the window padding.
        ImGui.PushStyleColor(ImGuiCol.FrameBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, Vector4.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(this.S(Space.X050)));
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(this.S(Space.X050), (size.Y - ImGui.GetFontSize()) / 2f));
        ImGui.SetNextItemWidth(size.X);
        var most = MathF.Max(size.X, MathF.Min(this.S(Sizes.Dialog), ImGui.GetMainViewport().WorkSize.X * 0.9f));
        var optionHeight = this.S(compact ? Sizes.ControlCompact : Sizes.Control);
        ImGui.SetNextWindowSizeConstraints(new Vector2(size.X, 0), new Vector2(most, (8.5f * optionHeight) + (2 * this.S(Space.X050))));
        var open = ImGui.BeginCombo(id, string.Empty, ImGuiComboFlags.NoArrowButton);
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(2);
        if (!open)
        {
            if (ImGui.IsItemHovered())
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            this.FocusRing(ImGuiP.GetItemID(), min, max, rounding);
            return new Scope(null, false);
        }

        this.compactMenu = compact;
        var rect = (Min: ImGui.GetWindowPos(), Max: ImGui.GetWindowPos() + ImGui.GetWindowSize());
        this.ShadowAround(rect.Min, rect.Max, rounding);
        this.rights.Push(rect.Max.X - this.S(Space.X050) - (ImGui.GetScrollMaxY() > 0 ? ImGui.GetStyle().ScrollbarSize : 0));
        return new Scope(this.endSelect);
    }

    /// <summary>A choice in an open <see cref="Select"/>; true when picked, which also closes the menu.</summary>
    public bool Option(string label, bool selected)
    {
        var text = Visible(label);
        var c = this.Colors;
        var pad = this.S(this.compactMenu ? Space.X100 : Space.X150);
        var icon = this.S(Sizes.Icon);
        var style = selected ? TextStyle.Label : TextStyle.Subhead;

        // As wide as the menu; its text widens the menu up to the menu's limit.
        var wanted = this.Measure(text, style).X + (2 * pad) + icon + this.S(Space.X100);
        var size = new Vector2(this.Width, this.S(this.compactMenu ? Sizes.ControlCompact : Sizes.Control));
        var at = ImGui.GetCursorScreenPos();
        if (wanted > size.X)
        {
            ImGui.Dummy(new Vector2(wanted, 0));
            ImGui.SetCursorScreenPos(at);
        }

        var pressed = this.Hit(label, size, out var id, out var hovered);
        if (selected && ImGui.IsWindowAppearing())
            ImGui.SetScrollHereY();
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var list = ImGui.GetWindowDrawList();
        var focused = ImGui.GetCurrentContext().NavId == id && !ImGui.GetCurrentContext().NavDisableHighlight;
        if (selected || hovered || focused)
            list.AddRectFilled(min, max, U32(selected ? c.AccentTint : c.SurfaceSunken), this.S(Radius.X050));
        this.TextAt(new Vector2(min.X + pad, this.Middle(min, max, 20)), text, style, c.Ink, size.X - (2 * pad) - icon - this.S(Space.X100));
        if (selected)
            Icon.Check.Draw(list, new Vector2(max.X - pad - icon, this.Middle(min, max, Sizes.Icon)), icon, c.Accent);
        this.FocusRing(id, min, max, this.S(Radius.X050), -2);
        if (pressed)
            ImGui.CloseCurrentPopup();
        return pressed;
    }

    /// <summary>The name of the <see cref="Option"/>s that follow in an open <see cref="Select"/>.</summary>
    public void OptionGroup(string name)
    {
        var at = ImGui.GetCursorScreenPos();
        var pad = this.S(this.compactMenu ? Space.X100 : Space.X150);
        var size = new Vector2(this.Width, this.S(Sizes.ControlCompact));
        this.TextAt(at + new Vector2(pad, this.S(Space.X100)), name, TextStyle.Caption, this.Colors.InkSecondary, size.X - (2 * pad));
        ImGui.Dummy(size);
    }

    /// <summary>One of several choices in an open <see cref="Select"/>, which stays open. True when the player changed it.</summary>
    public bool OptionCheck(string label, ref bool on)
    {
        var pad = this.S(this.compactMenu ? Space.X100 : Space.X150);
        var pressed = this.Hit(label, new Vector2(this.Width, this.S(this.compactMenu ? Sizes.ControlCompact : Sizes.Control)), out var id, out var hovered);
        if (pressed)
            on = !on;
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        if (hovered)
            ImGui.GetWindowDrawList().AddRectFilled(min, max, U32(this.Colors.SurfaceSunken), this.S(Radius.X050));
        var box = this.S(Sizes.Icon);
        this.Box(new Vector2(min.X + pad, this.Middle(min, max, Sizes.Icon)), box, on);
        var x = min.X + pad + box + this.S(Space.X100);
        this.TextAt(new Vector2(x, this.Middle(min, max, 20)), Visible(label), TextStyle.Subhead, this.Colors.Ink, max.X - pad - x);
        this.FocusRing(id, min, max, this.S(Radius.X050), -2);
        return pressed;
    }

    /// <summary>A one-line text field; true when the player edited it.</summary>
    /// <param name="id">ImGui id ("##name").</param>
    /// <param name="value">The text.</param>
    /// <param name="maxLength">Longest text.</param>
    /// <param name="example">Shown while it is empty; never instead of a label.</param>
    /// <param name="compact">32 high with smaller text, for tables and toolbars.</param>
    /// <param name="invalid">Marks the field; say what is wrong with <see cref="Error"/>.</param>
    /// <param name="width">Screen pixels; the region's width when 0.</param>
    /// <param name="flags">Extra ImGui flags.</param>
    public bool Input(string id, ref string value, int maxLength, string? example = null, bool compact = false, bool invalid = false, float width = 0, ImGuiInputTextFlags flags = ImGuiInputTextFlags.None)
    {
        var size = new Vector2(width > 0 ? MathF.Min(width, this.Width) : this.Width, this.S(compact ? Sizes.ControlCompact : Sizes.Control));
        this.Place(size);
        this.PushInput(size.Y, compact, invalid, out var font);
        ImGui.SetNextItemWidth(size.X);
        var edited = example == null
            ? ImGui.InputText(id, ref value, maxLength, flags)
            : ImGui.InputTextWithHint(id, example, ref value, maxLength, flags);
        this.PopInput(font, invalid);
        return edited;
    }

    /// <summary>
    /// A number that changes while it is dragged sideways; Ctrl+click types a value. True when the player changed it.
    /// </summary>
    public bool Number(string id, ref float value, float speed, float min, float max, string format, bool compact = false, float width = 0)
    {
        var size = new Vector2(width > 0 ? MathF.Min(width, this.Width) : this.Width, this.S(compact ? Sizes.ControlCompact : Sizes.Control));
        this.Place(size);
        this.PushInput(size.Y, compact, false, out var font);
        ImGui.SetNextItemWidth(size.X);
        var edited = ImGui.DragFloat(id, ref value, speed, min, max, format, ImGuiSliderFlags.AlwaysClamp);
        this.PopInput(font, false);
        if (this.disabled == 0 && (ImGui.IsItemHovered() || ImGui.IsItemActive()) && !ImGuiP.TempInputIsActive(ImGuiP.GetItemID()))
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeEw);
        return edited;
    }

    /// <summary>
    /// Styles a text box drawn by <paramref name="draw"/> (which gets its size) as the spec's field with several lines.
    /// </summary>
    public bool TextArea(float height, Func<Vector2, bool> draw, bool invalid = false)
    {
        this.PushInput(this.S(Sizes.Control), false, invalid, out var font, TextStyle.Subhead);
        var edited = draw(new Vector2(this.Width, MathF.Max(this.S(2 * Sizes.Control), height)));
        this.PopInput(font, invalid);
        return edited;
    }

    /// <summary>"%.1f s" as a .NET format.</summary>
    internal static string ToNet(string format)
    {
        var at = format.IndexOf('%');
        var end = at < 0 ? -1 : format.IndexOfAny(['f', 'd'], at);
        if (end < 0)
            return format;
        var dot = format.IndexOf('.', at, end - at);
        var digits = dot < 0 ? "0" : format[(dot + 1)..end];
        return string.Concat(format.AsSpan(0, at), "{0:F" + digits + "}", format.AsSpan(end + 1)).Replace("%%", "%", StringComparison.Ordinal);
    }

    // ---- Shared parts -------------------------------------------------------------------

    private bool compactMenu;

    /// <summary>The Y that centres something <paramref name="height"/> spec pixels high.</summary>
    private float Middle(Vector2 min, Vector2 max, float height) => MathF.Floor((min.Y + max.Y - this.S(height)) / 2f);

    /// <summary>An invisible target; the caller draws the control.</summary>
    private bool Hit(string label, Vector2 size, out uint id, out bool hovered)
    {
        var pressed = ImGui.InvisibleButton(label, new Vector2(Math.Max(1, size.X), Math.Max(1, size.Y)));
        id = ImGuiP.GetItemID();
        hovered = this.disabled == 0 && ImGui.IsItemHovered();
        if (hovered)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        return pressed && this.disabled == 0;
    }

    /// <summary>A line just inside a rectangle's edge.</summary>
    private void Edge(Vector2 min, Vector2 max, Vector4 color, float rounding, float thickness = 1)
    {
        var line = this.Stroke(thickness);
        var half = new Vector2(line / 2f);
        ImGui.GetWindowDrawList().AddRect(min + half, max - half, U32(color), Math.Max(0, rounding - half.X), ImDrawFlags.None, line);
    }

    /// <summary>The background and edge of a field.</summary>
    private void Field(Vector2 min, Vector2 max, bool invalid)
    {
        var rounding = this.S(Radius.X100);
        ImGui.GetWindowDrawList().AddRectFilled(min, max, U32(this.disabled > 0 ? this.Colors.SurfaceSunken : this.Colors.Surface), rounding);
        this.Edge(min, max, invalid ? this.Colors.Danger : this.Colors.BorderControl, rounding, invalid ? 2 : 1);
    }

    private void Box(Vector2 at, float side, bool on)
    {
        var c = this.Colors;
        var list = ImGui.GetWindowDrawList();
        var to = at + new Vector2(side);
        var off = this.disabled > 0;
        list.AddRectFilled(at, to, U32(off ? c.SurfaceSunken : on ? c.Accent : c.Surface), this.S(Radius.X050));
        if (!on || off)
            this.Edge(at, to, off ? c.Separator : c.BorderControl, this.S(Radius.X050));
        if (on)
            Icon.Check.Draw(list, at + new Vector2(side / 24f * 2f), side * 20f / 24f, off ? c.InkSecondary : c.OnAccent);
    }

    /// <summary>The row of a switch or checkbox: its whole area is the target, its text wraps.</summary>
    private bool ChoiceRow(string label, string? hint, float before, float after, out uint id, out Vector2 min, out Vector2 max, out float top)
    {
        var text = Visible(label);
        var width = this.Width;
        var room = Math.Max(1, width - before - after);
        var labelHeight = this.Measure(text, TextStyle.Body, room).Y;
        var hintHeight = hint == null ? 0 : this.S(Space.X050) + this.Measure(hint, TextStyle.Caption, room).Y;

        // 44 high; taller only for text that needs it, with the row's own 4 above and below (12 next to a hint, so two
        // rows with hints do not run together).
        var pad = this.S(hint == null ? Space.X050 : Space.X150);
        var height = MathF.Max(this.S(Sizes.Control), labelHeight + hintHeight + (2 * pad));
        var pressed = this.Hit(label, new Vector2(width, height), out id, out _);
        (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var at = new Vector2(min.X + before, MathF.Floor((min.Y + max.Y - labelHeight - hintHeight) / 2f));
        top = at.Y;
        this.Block(at, text, TextStyle.Body, this.disabled > 0 ? this.Colors.InkSecondary : this.Colors.Ink, room);
        if (hint != null)
            this.Block(at + new Vector2(0, labelHeight + this.S(Space.X050)), hint, TextStyle.Caption, this.Colors.InkSecondary, room);
        return pressed;
    }

    /// <summary>Text at a place, wrapped at <paramref name="wrap"/> screen pixels; takes no room.</summary>
    public void Block(Vector2 at, string text, TextStyle style, Vector4 color, float wrap)
    {
        using var font = this.Font(style);
        ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), ImGui.GetFontSize(), at, U32(color), text, Math.Max(0, Wrap(text, wrap)));
    }

    private (Vector2 At, float Width) SliderHead(string label)
    {
        var at = ImGui.GetCursorScreenPos();
        var width = this.Width;
        ImGui.Dummy(new Vector2(width, this.S(TypeSpec.Of(TextStyle.Label).Line)));
        this.sliderLabel = Visible(label);
        return (at, width);
    }

    private string sliderLabel = string.Empty;

    /// <summary>
    /// Hides ImGui's own slider, whose track and knob are drawn by <see cref="EndSlider"/>. While the player types a value
    /// (Ctrl+click) it is a normal field.
    /// </summary>
    private bool PushSlider(string label, Vector2 at, float width)
    {
        var typing = ImGuiP.TempInputIsActive(ImGui.GetID("##" + label));
        var c = this.Colors;
        var none = Vector4.Zero;
        ImGui.PushStyleColor(ImGuiCol.FrameBg, typing ? c.Surface : none);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, typing ? c.Surface : none);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, typing ? c.Surface : none);
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, none);
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, none);
        ImGui.PushStyleColor(ImGuiCol.Text, typing ? c.Ink : none);
        ImGui.PushStyleColor(ImGuiCol.Border, typing ? c.BorderControl : none);
        ImGui.PushStyleColor(ImGuiCol.NavHighlight, none);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, typing ? this.Stroke() : 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabMinSize, this.S(Knob));
        this.sliderFont = this.Font(TextStyle.Body);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(this.S(Space.X150), (this.S(Sizes.Control) - ImGui.GetFontSize()) / 2f));

        // ImGui keeps 2 pixels free at both ends of its track: outside the region, so that the drawn one lines up with it.
        ImGui.SetCursorScreenPos(new Vector2(at.X - SliderInset, ImGui.GetCursorScreenPos().Y));
        ImGui.SetNextItemWidth(width + (2 * SliderInset));
        return typing;
    }

    private const float Knob = 20;
    private const float SliderInset = 2;
    private IDisposable? sliderFont;

    private void EndSlider(Vector2 at, float width, string value, float t, int steps, bool typing)
    {
        ImGui.PopStyleVar();
        this.sliderFont?.Dispose();
        this.sliderFont = null;
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(8);

        var id = ImGuiP.GetItemID();
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var hovered = this.disabled == 0 && (ImGui.IsItemHovered() || ImGui.IsItemActive());
        if (ImGui.IsItemHovered() && !typing)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

        // The label's row, drawn now that the value is known.
        var c = this.Colors;
        var valueWidth = this.Measure(value, TextStyle.Subhead).X;
        this.TextAt(at, this.sliderLabel, TextStyle.Label, this.disabled > 0 ? c.InkSecondary : c.Ink, width - valueWidth - this.S(Space.X150));
        this.TextAt(new Vector2(at.X + width - valueWidth, at.Y), value, TextStyle.Subhead, c.InkSecondary);
        if (typing)
            return;

        // Where ImGui has its (invisible) knob, so that dragging follows the mouse.
        var list = ImGui.GetWindowDrawList();
        var travel = width;
        var grab = this.S(Knob);
        if (steps > 0)
            grab = Math.Min(Math.Max(travel / (steps + 1), grab), travel);
        var x = at.X + (grab / 2f) + ((travel - grab) * t);
        var y = MathF.Floor((min.Y + max.Y) / 2f);
        var half = this.S(Space.X100) / 2f;
        var rounding = this.S(Radius.X050);
        var ink = this.disabled > 0 ? c.InkSecondary : Mix(c.Accent, c.AccentHover, this.Fade(id, hovered));
        list.AddRectFilled(new Vector2(at.X, y - half), new Vector2(at.X + width, y + half), U32(c.SurfaceSunken), rounding);
        this.Edge(new Vector2(at.X, y - half), new Vector2(at.X + width, y + half), c.BorderControl, rounding);
        list.AddRectFilled(new Vector2(at.X, y - half), new Vector2(x, y + half), U32(ink), rounding);
        list.AddCircleFilled(new Vector2(x, y), this.S(Knob) / 2f, U32(ink));
        var knob = new Vector2(this.S(Knob) / 2f);
        this.FocusRing(id, new Vector2(x, y) - knob, new Vector2(x, y) + knob, knob.X);
    }

    /// <summary>A hint under a slider: its target already leaves the space.</summary>
    private void HintBelow(string text) => this.Text(text, TextStyle.Caption, this.Colors.InkSecondary);

    private void PushInput(float height, bool compact, bool invalid, out IDisposable font, TextStyle? style = null)
    {
        font = this.Font(style ?? (compact ? TextStyle.Subhead : TextStyle.Body));
        var c = this.Colors;
        var off = this.disabled > 0;
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(this.S(compact ? Space.X100 : Space.X150), (height - ImGui.GetFontSize()) / 2f));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, this.Stroke(invalid ? 2 : 1));
        ImGui.PushStyleColor(ImGuiCol.FrameBg, off ? c.SurfaceSunken : c.Surface);
        ImGui.PushStyleColor(ImGuiCol.Border, invalid ? c.Danger : c.BorderControl);
        ImGui.PushStyleColor(ImGuiCol.Text, off ? c.InkSecondary : c.Ink);
    }

    private void PopInput(IDisposable font, bool invalid)
    {
        ImGui.PopStyleColor(3);
        ImGui.PopStyleVar(2);
        font.Dispose();

        // The field being typed in shows it, also when the mouse chose it.
        if (ImGui.IsItemActive())
            this.Edge(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), invalid ? this.Colors.Danger : this.Colors.Accent, this.S(Radius.X100), 2);
    }

    private void EndSelect()
    {
        this.rights.Pop();
        ImGui.EndCombo();
    }
}
