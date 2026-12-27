using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace MitCue.UI.Kit;

/// <summary>What a status or banner is about; the colour of its tint and icon.</summary>
internal enum Tone
{
    /// <summary>Not started, waiting, over.</summary>
    Neutral,

    /// <summary>Something to know.</summary>
    Info,

    /// <summary>Went well.</summary>
    Success,

    /// <summary>Needs attention.</summary>
    Warning,

    /// <summary>Failed.</summary>
    Danger,
}

/// <summary>One place of the navigation.</summary>
internal readonly record struct NavItem(string Name, Icon Icon);

/// <summary>Cards, banners, statuses, tabs, steps, navigation and dialogs.</summary>
internal sealed partial class Ui
{
    private readonly Action endCard;
    private readonly Action endDialog;

    // ---- Cards --------------------------------------------------------------------------

    /// <summary>A group of related content on a surface; the space inside follows the window's class.</summary>
    /// <param name="windowClass">The window's class.</param>
    /// <param name="flush">Without space inside, for a table or list that runs to the edges.</param>
    public Scope Card(WindowClass windowClass, bool flush = false)
    {
        var pad = flush ? 0 : this.S(windowClass.Gutter());
        this.Backed(this.Width, pad, this.drawCard ??= this.DrawCard);
        return new Scope(this.endCard);
    }

    private Action<Vector2, Vector2>? drawCard;

    private void DrawCard(Vector2 min, Vector2 max) =>
        ImGui.GetWindowDrawList().AddRectFilled(min, max, U32(this.Colors.Surface), this.S(Radius.X200));

    private void EndCard()
    {
        // The edge goes on top: a flush card's table header and hairlines run up to it.
        this.EndBacked();
        this.Edge(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), this.Colors.Separator, this.S(Radius.X200));
    }

    // ---- Statuses and banners -----------------------------------------------------------

    /// <summary>Width of a <see cref="Status"/> in screen pixels.</summary>
    public float StatusWidth(string text, Icon? icon) =>
        MathF.Ceiling(this.Measure(text, TextStyle.Caption).X) + (2 * this.S(Space.X100)) + (icon != null ? this.S(Sizes.IconSmall) + this.S(Space.X050) : 0);

    /// <summary>The state of one thing: an icon and a word on a tint.</summary>
    public void Status(Tone tone, string text, Icon? icon = null)
    {
        var size = new Vector2(MathF.Min(this.StatusWidth(text, icon), this.Width), this.S(TypeSpec.Of(TextStyle.Caption).Line));
        this.Place(size);
        this.StatusAt(ImGui.GetCursorScreenPos(), tone, text, icon, size.X);
        ImGui.Dummy(size);
    }

    /// <summary>A <see cref="Status"/> at a place; takes no room.</summary>
    /// <returns>Its width in screen pixels.</returns>
    public float StatusAt(Vector2 at, Tone tone, string text, Icon? icon = null, float width = 0)
    {
        if (width <= 0)
            width = this.StatusWidth(text, icon);
        var height = this.S(TypeSpec.Of(TextStyle.Caption).Line);
        var (tint, ink) = this.ToneColors(tone);
        var list = ImGui.GetWindowDrawList();
        list.AddRectFilled(at, at + new Vector2(width, height), U32(tint), height / 2f);
        var x = at.X + this.S(Space.X100);
        if (icon != null)
        {
            var size = this.S(Sizes.IconSmall);
            icon.Draw(list, new Vector2(x, at.Y + MathF.Floor((height - size) / 2f)), size, ink);
            x += size + this.S(Space.X050);
        }

        this.TextAt(new Vector2(x, at.Y), text, TextStyle.Caption, this.Colors.Ink, at.X + width - this.S(Space.X100) - x + 1);
        return width;
    }

    /// <summary>
    /// A message about the page or a task. Controls drawn before the result is disposed go under the text.
    /// </summary>
    /// <param name="tone">What it is about.</param>
    /// <param name="title">A few words, or null when the text says it all.</param>
    /// <param name="text">One sentence with the next step.</param>
    public Scope Banner(Tone tone, string? title, string text) => this.Banner(tone, title, text, 0);

    private Scope Banner(Tone tone, string? title, string text, float endRoom)
    {
        var (tint, ink) = this.ToneColors(tone);
        var pad = this.S(Space.X200);
        var scope = this.Backed(this.Width, pad, (min, max) => ImGui.GetWindowDrawList().AddRectFilled(min, max, U32(tint), this.S(Radius.X100)));
        var icon = tone switch
        {
            Tone.Success => Icon.Check,
            Tone.Warning => Icon.Warning,
            Tone.Danger => Icon.Alert,
            _ => Icon.Info,
        };
        var at = ImGui.GetCursorScreenPos();
        icon.Draw(ImGui.GetWindowDrawList(), at, this.S(Sizes.Icon), ink);

        // The text stays right of the icon: a group inside the banner's own, closed with it.
        ImGui.SetCursorScreenPos(at + new Vector2(this.S(Sizes.Icon) + this.S(Space.X150), 0));
        ImGui.BeginGroup();
        using (this.Region(this.Width - endRoom))
        {
            if (title != null)
            {
                this.Text(title, TextStyle.Label);
                this.Gap(Space.X050);
            }

            this.Text(text, TextStyle.Subhead);
        }

        return new Scope(() =>
        {
            ImGui.EndGroup();
            scope.Dispose();
        });
    }

    /// <summary>A banner with a cross; true when the player closes it.</summary>
    public bool DismissibleBanner(string id, Tone tone, string? title, string text)
    {
        var at = ImGui.GetCursorScreenPos();
        var right = this.Right;
        var side = this.S(Sizes.ControlCompact);
        bool closed;
        using (this.Banner(tone, title, text, side))
        {
            var end = ImGui.GetCursorScreenPos();
            ImGui.SetCursorScreenPos(new Vector2(right - side - this.S(Space.X100), at.Y + this.S(Space.X100)));
            closed = this.IconButton(id, Icon.Close, "Dismiss", compact: true);
            ImGui.SetCursorScreenPos(end);
            ImGui.Dummy(Vector2.Zero);
        }

        return closed;
    }

    /// <summary>
    /// What a page shows when it has nothing: an icon, what is missing, and what to do about it. An action can follow.
    /// </summary>
    public void Empty(Icon icon, string title, string text)
    {
        var width = this.Width;
        var x = ImGui.GetCursorScreenPos().X;
        this.Gap(Space.X800);
        var large = this.S(Sizes.IconLarge);
        icon.Draw(ImGui.GetWindowDrawList(), new Vector2(x + MathF.Floor((width - large) / 2f), ImGui.GetCursorScreenPos().Y), large, this.Colors.InkSecondary);
        ImGui.Dummy(new Vector2(width, large));
        this.Gap(Space.X300);
        this.Centered(title, TextStyle.Headline, this.Colors.Ink, width);
        this.Gap(Space.X100);
        this.Centered(text, TextStyle.Subhead, this.Colors.InkSecondary, width);
        this.Gap(Space.X300);
    }

    /// <summary>Long text that scrolls by itself, such as a log, on a sunken surface.</summary>
    public void Report(string id, string text, float height)
    {
        ImGui.PushStyleColor(ImGuiCol.ChildBg, this.Colors.SurfaceSunken);
        ImGui.PushStyleColor(ImGuiCol.Border, this.Colors.Separator);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, this.S(Radius.X100));
        ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, this.Stroke());
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(this.S(Space.X150)));
        var visible = ImGui.BeginChild(id, new Vector2(this.Width, height), true, ImGuiWindowFlags.HorizontalScrollbar);
        ImGui.PopStyleVar(3);
        ImGui.PopStyleColor(2);
        if (visible)
        {
            using var font = this.Font(TextStyle.Caption);
            ImGui.TextUnformatted(text);
        }

        ImGui.EndChild();
    }

    /// <summary>Centres the next control of <paramref name="width"/> screen pixels in the region.</summary>
    public void CenterNext(float width) =>
        ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vector2(MathF.Max(0, MathF.Floor((this.Width - width) / 2f)), 0));

    // ---- Tabs and steps -----------------------------------------------------------------

    /// <summary>Views of the same content; returns the chosen one.</summary>
    public int Tabs(string id, ReadOnlySpan<string> names, int selected)
    {
        ImGui.PushID(id);
        var at = ImGui.GetCursorScreenPos();
        var width = this.Width;
        var height = this.S(Sizes.Control);
        var pad = this.S(Space.X100);
        var list = ImGui.GetWindowDrawList();
        list.AddRectFilled(at + new Vector2(0, height - this.Stroke()), at + new Vector2(width, height), U32(this.Colors.Separator));
        for (var i = 0; i < names.Length; i++)
        {
            // Sized for the bold label, so nothing moves when another tab is chosen.
            var size = new Vector2(MathF.Max(height, MathF.Ceiling(this.Measure(names[i], TextStyle.Label).X) + (2 * pad)), height);
            if (i > 0)
                ImGui.SameLine(0, this.S(Space.X100));
            if (this.Hit(names[i], size, out var item, out var hovered))
                selected = i;
            var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            var on = i == selected;
            var style = on ? TextStyle.Label : TextStyle.Subhead;
            var x = min.X + ((size.X - this.Measure(names[i], style).X) / 2f);
            this.TextAt(new Vector2(x, this.Middle(min, max, 20)), names[i], style, on || hovered ? this.Colors.Ink : this.Colors.InkSecondary);
            if (on)
                list.AddRectFilled(new Vector2(min.X, max.Y - this.Stroke(2)), max, U32(this.Colors.Accent));
            this.FocusRing(item, min, max, this.S(Radius.X050), -2);
        }

        ImGui.PopID();
        return selected;
    }

    /// <summary>
    /// The path through a task with several pages, as a breadcrumb.
    /// </summary>
    /// <param name="names">The steps.</param>
    /// <param name="current">The one on screen.</param>
    /// <param name="open">Whether the player can go to each step now.</param>
    /// <returns>The step to show.</returns>
    public int Steps(ReadOnlySpan<string> names, int current, ReadOnlySpan<bool> open)
    {
        var result = current;
        using var _ = this.Row(Space.X100, 20);
        for (var i = 0; i < names.Length; i++)
        {
            if (i > 0)
            {
                var size = new Vector2(this.S(Sizes.IconSmall));
                this.Place(size);
                Icon.ChevronRight.Draw(ImGui.GetWindowDrawList(), ImGui.GetCursorScreenPos(), size.X, this.Colors.InkSecondary);
                ImGui.Dummy(size);
            }

            if (i != current && open[i])
            {
                if (this.Link(names[i], TextStyle.Subhead))
                    result = i;
            }
            else
            {
                this.Text(names[i], i == current ? TextStyle.Label : TextStyle.Subhead, i == current ? this.Colors.Ink : this.Colors.InkSecondary);
            }
        }

        return result;
    }

    // ---- Page shell ---------------------------------------------------------------------

    /// <summary>
    /// The window's places: a bar at the bottom of a compact window, a rail beside a wider one, a sidebar beside a large
    /// one. Leaves the cursor at the page's area.
    /// </summary>
    /// <param name="items">The places.</param>
    /// <param name="selected">The open one; changed when the player picks another.</param>
    /// <param name="windowClass">The window's class.</param>
    /// <param name="pageSize">Screen pixels left for the page.</param>
    public void Nav(ReadOnlySpan<NavItem> items, ref int selected, WindowClass windowClass, out Vector2 pageSize)
    {
        var origin = ImGui.GetCursorScreenPos();
        var area = ImGui.GetContentRegionAvail();
        var list = ImGui.GetWindowDrawList();
        var c = this.Colors;
        var line = this.Stroke();
        var bottom = windowClass == WindowClass.Compact;
        var side = windowClass == WindowClass.Large;
        var pad = this.S(side ? Space.X200 : Space.X100);
        var item = bottom
            ? new Vector2(MathF.Floor((area.X - (2 * pad)) / items.Length), this.S(52))
            : side ? new Vector2(this.S(Sizes.Sidebar) - (2 * pad), this.S(Sizes.Control))
            : new Vector2(this.S(Sizes.Rail) - (2 * pad), this.S(56));
        var thickness = bottom ? item.Y + (2 * this.S(Space.X050)) + line : item.X + (2 * pad);
        var from = bottom ? origin + new Vector2(0, area.Y - thickness) : origin;
        var to = bottom ? origin + area : origin + new Vector2(thickness, area.Y);
        pageSize = bottom ? new Vector2(area.X, area.Y - thickness) : new Vector2(area.X - thickness, area.Y);

        // The bar reaches the window's rounded bottom corners.
        var inset = ImGui.GetStyle().WindowBorderSize;
        var rounding = Math.Max(0, ImGui.GetStyle().WindowRounding - inset);
        list.AddRectFilled(from, to, U32(c.Surface), rounding, bottom ? ImDrawFlags.RoundCornersBottom : ImDrawFlags.RoundCornersBottomLeft);
        if (bottom)
            list.AddRectFilled(from, new Vector2(to.X, from.Y + line), U32(c.Separator));
        else
            list.AddRectFilled(new Vector2(to.X - line, from.Y), to, U32(c.Separator));

        for (var i = 0; i < items.Length; i++)
        {
            var at = bottom
                ? from + new Vector2(pad + (i * item.X), line + this.S(Space.X050))
                : from + new Vector2(pad, pad + (i * (item.Y + (side ? 0 : this.S(Space.X100)))));
            ImGui.SetCursorScreenPos(at);
            if (this.Hit(items[i].Name, item, out var id, out var hovered))
                selected = i;
            var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            var on = i == selected;
            var ink = on ? c.Accent : hovered ? c.Ink : c.InkSecondary;
            if (on)
                list.AddRectFilled(min, max, U32(c.AccentTint), this.S(Radius.X100));
            var icon = this.S(Sizes.IconLarge);
            if (side)
            {
                items[i].Icon.Draw(list, new Vector2(min.X + this.S(Space.X150), this.Middle(min, max, Sizes.IconLarge)), icon, ink);
                this.TextAt(new Vector2(min.X + (2 * this.S(Space.X150)) + icon, this.Middle(min, max, 20)), items[i].Name, on ? TextStyle.Label : TextStyle.Subhead, ink);
            }
            else
            {
                var style = on ? TextStyle.CaptionStrong : TextStyle.Caption;
                var top = MathF.Floor((min.Y + max.Y - icon - this.S(Space.X050) - this.S(20)) / 2f);
                items[i].Icon.Draw(list, new Vector2(MathF.Floor((min.X + max.X - icon) / 2f), top), icon, ink);
                var width = this.Measure(items[i].Name, style).X;
                this.TextAt(new Vector2((min.X + max.X - width) / 2f, top + icon + this.S(Space.X050)), items[i].Name, style, ink, item.X);
            }

            this.FocusRing(id, min, max, this.S(Radius.X100), -2);
        }

        ImGui.SetCursorScreenPos(bottom ? origin : origin + new Vector2(thickness, 0));
    }

    /// <summary>
    /// Where a page's content goes in <paramref name="available"/> screen pixels: between the spec's margins, at most 1280
    /// wide and then centred.
    /// </summary>
    public (float Start, float Width) Content(float available, WindowClass windowClass)
    {
        var width = MathF.Max(1, MathF.Min(available - (2 * this.S(windowClass.Margin())), this.S(Sizes.Content)));
        return (MathF.Floor((available - width) / 2f), width);
    }

    /// <summary>A page that scrolls, with its content between the margins. Dispose the result after the content.</summary>
    /// <param name="id">ImGui id.</param>
    /// <param name="size">Screen pixels.</param>
    /// <param name="windowClass">The window's class.</param>
    /// <param name="top">Space above the content; by default the page's margin.</param>
    /// <param name="restart">The page was just opened: it starts at its top, not where it was scrolled to last time.</param>
    public Scope Page(string id, Vector2 size, WindowClass windowClass, float? top = null, bool restart = false)
    {
        var origin = ImGui.GetCursorScreenPos();
        if (restart)
            ImGuiP.SetNextWindowScroll(new Vector2(-1, 0));
        var visible = ImGui.BeginChild(id, size, false, ImGuiWindowFlags.None);
        if (!visible)
            return new Scope(ImGui.EndChild, false);

        // The margin is wider than the scroll bar, so the content keeps its width when the bar appears.
        var (start, width) = this.Content(size.X, windowClass);
        ImGui.SetCursorScreenPos(new Vector2(origin.X + start, ImGui.GetCursorScreenPos().Y + this.S(top ?? (windowClass >= WindowClass.Expanded ? Space.X400 : Space.X300))));
        this.Region(width);
        return new Scope(() =>
        {
            this.Gap(windowClass >= WindowClass.Expanded ? Space.X800 : Space.X600);
            this.EndRegion();

            // Shows that there is more above, where the content would otherwise be cut without a reason.
            if (ImGui.GetScrollY() > 0)
                ImGui.GetWindowDrawList().AddRectFilled(origin, origin + new Vector2(size.X, this.Stroke()), U32(this.Colors.Separator));
            ImGui.EndChild();
        });
    }

    /// <summary>
    /// A message above a page that stays until the player dismisses it, however far the page is scrolled.
    /// </summary>
    /// <param name="id">ImGui id of its cross.</param>
    /// <param name="tone">What it is about.</param>
    /// <param name="text">One sentence with the next step.</param>
    /// <param name="windowClass">The window's class.</param>
    /// <param name="size">The page's room, which gets smaller; the cursor moves below the banner.</param>
    /// <returns>True when the player dismissed it.</returns>
    public bool PinnedBanner(string id, Tone tone, string text, WindowClass windowClass, ref Vector2 size)
    {
        var origin = ImGui.GetCursorScreenPos();
        var (start, width) = this.Content(size.X, windowClass);
        ImGui.SetCursorScreenPos(origin + new Vector2(start, this.S(Space.X200)));
        bool dismissed;
        using (this.Region(width))
            dismissed = this.DismissibleBanner(id, tone, null, text);
        var used = ImGui.GetItemRectMax().Y - origin.Y;
        ImGui.SetCursorScreenPos(origin + new Vector2(0, used));
        size.Y = Math.Max(1, size.Y - used);
        return dismissed;
    }

    /// <summary>Height of <see cref="ActionBar"/> in screen pixels.</summary>
    public float ActionBarHeight => this.S(Sizes.Control) + (2 * this.S(Space.X150)) + this.Stroke();

    /// <summary>
    /// The page's actions in a bar at the bottom of the window, where they stay while the page scrolls: the main action
    /// first. Draw the buttons, then dispose the result.
    /// </summary>
    public Scope ActionBar(WindowClass windowClass)
    {
        var origin = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.GetContentRegionAvail().X, this.ActionBarHeight);
        var rounding = Math.Max(0, ImGui.GetStyle().WindowRounding - ImGui.GetStyle().WindowBorderSize);
        var list = ImGui.GetWindowDrawList();
        list.AddRectFilled(origin, origin + size, U32(this.Colors.Surface), rounding, ImDrawFlags.RoundCornersBottom);
        list.AddRectFilled(origin, origin + new Vector2(size.X, this.Stroke()), U32(this.Colors.Separator));
        var (start, width) = this.Content(size.X, windowClass);
        ImGui.SetCursorScreenPos(origin + new Vector2(start, this.Stroke() + this.S(Space.X150)));
        this.Region(width);
        this.Row();
        return new Scope(() =>
        {
            this.row = default;
            this.EndRegion();
        });
    }

    /// <summary>The page's title with a line under it about its state.</summary>
    public void PageTitle(string title, string? text = null)
    {
        this.Text(title, TextStyle.Title1);
        if (text == null)
            return;
        this.Gap(Space.X050);
        this.Muted(text);
    }

    /// <summary>A section of a form page: its title beside its fields in a wide window, else above them.</summary>
    /// <param name="windowClass">The window's class.</param>
    /// <param name="title">What the fields are about.</param>
    /// <param name="text">A sentence about them, or null.</param>
    /// <param name="fields">Draws them, in a region of at most 640.</param>
    public void Section(WindowClass windowClass, string title, string? text, Action fields)
    {
        this.Gap(Space.X600);
        this.Panes(
            windowClass >= WindowClass.Expanded,
            windowClass.Gutter(),
            Space.X200,
            () => this.SectionTitle(title, text),
            () =>
            {
                using (this.Region(Math.Min(this.Width, this.S(Sizes.Measure))))
                    fields();
            });
    }

    /// <summary>A section's title with a line under it.</summary>
    public void SectionTitle(string title, string? text = null)
    {
        this.Text(title, TextStyle.Title2);
        if (text == null)
            return;
        this.Gap(Space.X050);
        this.Muted(text);
    }

    // ---- Dialogs ------------------------------------------------------------------------

    /// <summary>
    /// A question that must be answered before anything else in the window, over a darkened window. Open it with
    /// <see cref="ImGui.OpenPopup(ImU8String, ImGuiPopupFlags)"/>; draw its text and <see cref="DialogActions"/> while the
    /// result is true, and dispose it. Escape and a click outside it cancel. Not an ImGui modal: that one darkens the whole
    /// game and blocks other plugins' windows.
    /// </summary>
    public Scope Dialog(string id, string title)
    {
        if (!ImGui.IsPopupOpen(id))
            return new Scope(null, false);

        // The scrim covers MitCue's window; the dialog draws it, above the window's children.
        var root = ImGuiP.GetCurrentWindow().RootWindow;
        var (parentMin, parentSize) = (root.Pos, root.Size);
        var pad = this.S(Space.X300);
        var width = MathF.Min(this.S(Sizes.Dialog), parentSize.X - (2 * this.S(Space.X200)));
        ImGui.SetNextWindowPos(parentMin + (parentSize / 2f), ImGuiCond.Always, new Vector2(0.5f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(pad));
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
        var open = ImGui.BeginPopup(id, ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollbar);
        ImGui.PopStyleVar(2);
        if (!open)
            return new Scope(null, false);

        var (min, max) = (ImGui.GetWindowPos(), ImGui.GetWindowPos() + ImGui.GetWindowSize());
        var list = ImGui.GetWindowDrawList();
        var rounding = this.S(Radius.X200);
        list.PushClipRect(parentMin, parentMin + parentSize, false);
        list.AddRectFilled(parentMin, parentMin + parentSize, U32(this.Colors.Shadow), rounding);
        this.Shadow(min, max, rounding);
        list.AddRectFilled(min, max, U32(this.Colors.Surface), rounding);
        list.PopClipRect();

        this.Region(width - (2 * pad));
        ImGui.Dummy(new Vector2(width - (2 * pad), 0));
        if (this.TakeEscape())
            ImGui.CloseCurrentPopup();
        this.Text(title, TextStyle.Title2);
        this.Gap(Space.X300);
        return new Scope(this.endDialog);
    }

    /// <summary>
    /// The dialog's two buttons, which repeat the question's verb. A gamepad starts on the safe one: cancel when the action
    /// destroys something.
    /// </summary>
    /// <returns>True when confirmed, false when cancelled, null until a button is pressed. Both close the dialog.</returns>
    public bool? DialogActions(string cancel, string confirm, ButtonKind kind = ButtonKind.Primary)
    {
        this.Gap(Space.X300);
        var gap = this.S(Space.X150);
        var widths = this.ButtonWidth(cancel) + gap + this.ButtonWidth(confirm);
        bool confirmed;
        bool cancelled;
        if (widths > this.Width)
        {
            confirmed = Confirm(true);
            this.Gap(Space.X150);
            cancelled = Cancel(true);
        }
        else
        {
            ImGui.SetCursorScreenPos(new Vector2(this.Right - widths, ImGui.GetCursorScreenPos().Y));
            cancelled = Cancel(false);
            ImGui.SameLine(0, gap);
            confirmed = Confirm(false);
        }

        if (!confirmed && !cancelled)
            return null;
        ImGui.CloseCurrentPopup();
        return confirmed;

        bool Confirm(bool wide)
        {
            var pressed = this.Button(confirm, kind, wide: wide);
            if (kind != ButtonKind.Danger)
                ImGui.SetItemDefaultFocus();
            return pressed;
        }

        bool Cancel(bool wide)
        {
            var pressed = this.Button(cancel, wide: wide);
            if (kind == ButtonKind.Danger)
                ImGui.SetItemDefaultFocus();
            return pressed;
        }
    }

    private void EndDialog()
    {
        this.EndRegion();
        ImGui.EndPopup();
    }

    private void Centered(string text, TextStyle style, Vector4 color, float width)
    {
        using var font = this.Font(style);
        var wrap = Wrap(text, MathF.Min(width, this.S(Sizes.Measure)));
        var size = ImGui.CalcTextSize(text, false, wrap);
        var at = ImGui.GetCursorScreenPos();
        ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), ImGui.GetFontSize(), at + new Vector2(MathF.Floor((width - size.X) / 2f), 0), U32(color), text, Math.Max(0, wrap));
        ImGui.Dummy(new Vector2(width, size.Y));
    }

    private (Vector4 Tint, Vector4 Ink) ToneColors(Tone tone) => tone switch
    {
        Tone.Info => (this.Colors.AccentTint, this.Colors.Accent),
        Tone.Success => (this.Colors.SuccessTint, this.Colors.Success),
        Tone.Warning => (this.Colors.WarningTint, this.Colors.Warning),
        Tone.Danger => (this.Colors.DangerTint, this.Colors.Danger),
        _ => (this.Colors.SurfaceSunken, this.Colors.InkSecondary),
    };
}
