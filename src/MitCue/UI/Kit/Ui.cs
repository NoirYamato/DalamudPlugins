using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Plugin.Services;

namespace MitCue.UI.Kit;

/// <summary>Something opened with a <c>using</c> statement; converts to false when its content must not be drawn.</summary>
internal readonly struct Scope(Action? end, bool open = true) : IDisposable
{
    public static implicit operator bool(Scope scope) => scope.IsOpen;

    private bool IsOpen => open;

    /// <inheritdoc/>
    public void Dispose() => end?.Invoke();
}

/// <summary>
/// The Unified UI spec drawn with ImGui (docs/UI.md): theme, fonts, layout and components, shared by MitCue's windows.
/// Sizes are the spec's pixels; <see cref="S"/> turns them into screen pixels. Every distance comes from
/// <see cref="Space"/> through <see cref="Gap"/>, <see cref="Row"/> and the components, so ImGui's own item spacing is 0.
/// Draw thread only.
/// </summary>
internal sealed partial class Ui : IDisposable
{
    private readonly IUiBuilder builder;
    private readonly IKeyState keys;
    private readonly UiFonts fonts;

    /// <summary>Right edges of the open regions, in screen pixels.</summary>
    private readonly Stack<float> rights = new();

    /// <summary>One splitter per open <see cref="Backed"/> level: draws what is behind some content after it.</summary>
    private readonly List<ImDrawListSplitterPtr> splitters = [];

    private readonly Stack<(Vector2 Min, float Right, float Pad, Action<Vector2, Vector2> Draw)> backed = new();
    private readonly Action endRegion;
    private readonly Action endBacked;
    private readonly Action endDisabled;
    private readonly Action endRow;
    private int themeColors;
    private int themeVars;
    private IDisposable? themeFont;
    private ImGuiStyle playerStyle;
    private bool escapeTaken;
    private float zoom = 1f;
    private bool overlayFonts;
    private bool reducedMotion;
    private int disabled;
    private (bool Active, bool Started, float Gap, float Height) row;

    /// <summary>Creates the components and asks for their fonts.</summary>
    /// <param name="builder">The plugin's UI builder.</param>
    /// <param name="keys">The keyboard, for Escape in a dialog: ImGui only hears of keys while a text is typed.</param>
    /// <param name="fontFolder">The Windows fonts folder.</param>
    public Ui(IUiBuilder builder, IKeyState keys, string fontFolder)
    {
        this.builder = builder;
        this.keys = keys;
        this.fonts = new UiFonts(builder, fontFolder);
        this.endRegion = this.EndRegion;
        this.endBacked = this.EndBacked;
        this.endDisabled = () =>
        {
            this.disabled--;
            ImGui.EndDisabled();
        };
        this.endRow = () => this.row = default;
        this.endCard = this.EndCard;
        this.endSelect = this.EndSelect;
        this.endDialog = this.EndDialog;
    }

    /// <summary>The colours that fit the player's Dalamud style.</summary>
    public Palette Colors { get; private set; } = Palette.Dark;

    /// <summary>Screen pixels per spec pixel: Dalamud's global scale, times the overlay's size setting in the overlay.</summary>
    public float Scale => ImGuiHelpers.GlobalScale * this.zoom;

    /// <summary>Right edge of the current region, in screen pixels.</summary>
    public float Right => this.rights.Count > 0 ? this.rights.Peek() : ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;

    /// <summary>Screen pixels from the cursor to the right edge of the current region.</summary>
    public float Width => Math.Max(1, this.Right - ImGui.GetCursorScreenPos().X);

    /// <inheritdoc/>
    public void Dispose()
    {
        this.fonts.Dispose();
        foreach (var splitter in this.splitters)
            splitter.Destroy();
        this.splitters.Clear();
    }

    /// <summary>Whole screen pixels for <paramref name="pixels"/> of the spec.</summary>
    public float S(float pixels) => MathF.Round(pixels * this.Scale);

    /// <summary>Thickness of a line of the spec: at least one screen pixel.</summary>
    public float Stroke(float pixels = 1) => MathF.Max(1, MathF.Round(pixels * this.Scale));

    // ---- Theme --------------------------------------------------------------------------

    /// <summary>
    /// Pushes the theme for a normal window. Called from PreDraw, so it also covers the window's frame and title bar;
    /// <see cref="PopTheme"/> in PostDraw undoes it.
    /// </summary>
    /// <param name="window">The window's ImGui name.</param>
    public unsafe void PushTheme(string window)
    {
        this.ReleaseEscape();
        this.playerStyle = *ImGui.GetStyle().Handle;
        this.zoom = 1f;
        this.overlayFonts = false;
        this.PushColors(1f);
        this.Var(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        this.Var(ImGuiStyleVar.WindowRounding, this.S(Radius.X200));
        this.Var(ImGuiStyleVar.WindowBorderSize, this.Stroke());
        this.Var(ImGuiStyleVar.WindowTitleAlign, new Vector2(0, 0.5f));
        this.CommonVars();

        // The title bar is as tall as a control: 12 above and below a 20 line.
        this.Var(ImGuiStyleVar.FramePadding, new Vector2(this.S(Space.X200), this.S(Space.X150)));
        this.themeFont = this.fonts.Push(TextStyle.Label);

        // A collapsed window has a title bar and its menu, but no Draw that would end the theme.
        var last = ImGuiP.FindWindowByName(window);
        if (!last.IsNull && last.Collapsed && !last.WantCollapseToggle)
            this.EndTheme();
    }

    /// <summary>
    /// The theme for what is drawn after the window's own content; last thing in the window's Draw. Dalamud then draws its
    /// title-bar menu (pin, click-through, opacity) with ImGui's own widgets, which need fields that can be seen and the
    /// distances that the components bring themselves. Setting the values is safe, since <see cref="PopTheme"/> puts back
    /// what was there before the theme.
    /// </summary>
    public void EndTheme()
    {
        var style = ImGui.GetStyle();
        var c = this.Colors;
        style.Colors[(int)ImGuiCol.FrameBg] = c.SurfaceSunken;
        style.Colors[(int)ImGuiCol.FrameBgHovered] = c.AccentTint;
        style.Colors[(int)ImGuiCol.FrameBgActive] = c.AccentTint;
        style.Colors[(int)ImGuiCol.Button] = c.SurfaceSunken;
        style.Colors[(int)ImGuiCol.Border] = c.BorderControl;
        style.FrameBorderSize = this.Stroke();

        // FramePadding and ItemInnerSpacing stay: Dalamud places its title-bar buttons by them.
        style.WindowPadding = this.playerStyle.WindowPadding;
        style.ItemSpacing = this.playerStyle.ItemSpacing;
        style.DisabledAlpha = this.playerStyle.DisabledAlpha;
    }

    /// <summary>Pushes the theme for the overlay: a card at the player's opacity and size.</summary>
    public void PushOverlayTheme(float opacity, float size)
    {
        this.zoom = size;
        this.overlayFonts = true;
        this.PushColors(opacity);
        this.Var(ImGuiStyleVar.WindowPadding, new Vector2(this.S(Space.X100)));
        this.Var(ImGuiStyleVar.WindowRounding, this.S(Radius.X200));
        this.Var(ImGuiStyleVar.WindowBorderSize, opacity > 0 ? this.Stroke() : 0f);
        this.Var(ImGuiStyleVar.WindowMinSize, Vector2.One);
        this.CommonVars();
        this.Var(ImGuiStyleVar.FramePadding, Vector2.Zero);
    }

    /// <summary>
    /// Asks for the overlay's fonts at its size, and stretches the ones there are until they arrive. First thing in the
    /// overlay's Draw.
    /// </summary>
    public void PrepareOverlayFonts() =>
        ImGui.SetWindowFontScale(this.fonts.PrepareOverlay(this.zoom, !ImGui.IsAnyItemActive()));

    /// <summary>Undoes <see cref="PushTheme"/> or <see cref="PushOverlayTheme"/>.</summary>
    public void PopTheme()
    {
        this.themeFont?.Dispose();
        this.themeFont = null;
        ImGui.PopStyleVar(this.themeVars);
        ImGui.PopStyleColor(this.themeColors);
        this.themeVars = 0;
        this.themeColors = 0;
        this.zoom = 1f;
        this.overlayFonts = false;
    }

    /// <summary>Uses a text style until the result is disposed.</summary>
    public IDisposable Font(TextStyle style) => this.overlayFonts ? this.fonts.PushOverlay(style) : this.fonts.Push(style);

    // ---- Layout -------------------------------------------------------------------------

    /// <summary>Leaves room between two blocks.</summary>
    public void Gap(float space) => ImGui.Dummy(new Vector2(0, this.S(space)));

    /// <summary>
    /// Limits what follows to <paramref name="width"/> screen pixels from the cursor, and keeps new lines at the cursor's X.
    /// </summary>
    public Scope Region(float width)
    {
        this.rights.Push(ImGui.GetCursorScreenPos().X + MathF.Floor(width));
        ImGui.BeginGroup();
        return new Scope(this.endRegion);
    }

    /// <summary>
    /// Lays the buttons, statuses and texts that follow side by side, on a new line when the region is full.
    /// </summary>
    /// <param name="gap">Space between them.</param>
    /// <param name="height">Height of the row, when some of them are lower: those are centred.</param>
    public Scope Row(float gap = Space.X150, float height = 0)
    {
        this.row = (true, false, gap, height);
        return new Scope(this.endRow);
    }

    /// <summary>Greys out and blocks the controls that follow while <paramref name="condition"/> holds.</summary>
    public Scope Disabled(bool condition = true)
    {
        if (!condition)
            return new Scope(null);
        this.disabled++;
        ImGui.BeginDisabled();
        return new Scope(this.endDisabled);
    }

    /// <summary>
    /// Runs the page in two panes when there is room: <paramref name="start"/> on 4 of 12 columns and
    /// <paramref name="main"/> on 8, or one under the other.
    /// </summary>
    public void Panes(bool sideBySide, float gutter, float stackedGap, Action start, Action main)
    {
        if (!sideBySide)
        {
            start();
            this.Gap(stackedGap);
            main();
            return;
        }

        var g = this.S(gutter);
        var column = (this.Width - (11 * g)) / 12f;
        var first = MathF.Floor((4 * column) + (3 * g));
        var origin = ImGui.GetCursorScreenPos();
        var width = this.Width;
        using (this.Region(first))
        {
            start();
            ImGui.Dummy(new Vector2(first, 0));
        }

        ImGui.SameLine(0, 0);
        ImGui.SetCursorScreenPos(new Vector2(origin.X + first + g, origin.Y));
        using (this.Region(width - first - g))
            main();
    }

    // ---- Text ---------------------------------------------------------------------------

    /// <summary>Text that wraps at the region's right edge.</summary>
    public void Text(string text, TextStyle style = TextStyle.Body, Vector4? color = null)
    {
        using var font = this.Font(style);
        this.Place(ImGui.CalcTextSize(text));
        var wrap = Wrap(text, this.Width);
        ImGui.PushStyleColor(ImGuiCol.Text, color ?? this.Colors.Ink);
        if (wrap > 0)
            ImGui.PushTextWrapPos(this.Right - ImGui.GetWindowPos().X + ImGui.GetScrollX());
        ImGui.TextUnformatted(text);
        if (wrap > 0)
            ImGui.PopTextWrapPos();
        ImGui.PopStyleColor();
    }

    /// <summary>Supporting text: a page's or section's description, a hint.</summary>
    public void Muted(string text, TextStyle style = TextStyle.Subhead) => this.Text(text, style, this.Colors.InkSecondary);

    /// <summary>
    /// One line at <paramref name="at"/>, cut with "…" at <paramref name="width"/> screen pixels; the whole text is then
    /// shown under the mouse. Takes no room.
    /// </summary>
    /// <returns>The width of what was drawn.</returns>
    public float TextAt(Vector2 at, string text, TextStyle style, Vector4 color, float width = float.MaxValue, bool tooltip = true)
    {
        using var font = this.Font(style);
        var size = ImGui.CalcTextSize(text);
        var list = ImGui.GetWindowDrawList();
        at = new Vector2(MathF.Floor(at.X), MathF.Floor(at.Y));
        if (size.X <= width)
        {
            list.AddText(at, ImGui.GetColorU32(color), text);
            return size.X;
        }

        // The longest start that fits; text is one glyph after the other, so its width only grows.
        var room = width - ImGui.CalcTextSize("…").X;
        var (fits, over) = (0, text.Length);
        while (over - fits > 1)
        {
            var middle = (fits + over) / 2;
            if (ImGui.CalcTextSize(text.AsSpan(0, middle)).X <= room)
                fits = middle;
            else
                over = middle;
        }

        if (fits > 0 && char.IsHighSurrogate(text[fits - 1]))
            fits--;
        var cut = string.Concat(text.AsSpan(0, fits).TrimEnd(), "…");
        list.AddText(at, ImGui.GetColorU32(color), cut);
        var drawn = ImGui.CalcTextSize(cut).X;
        if (tooltip && ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) && ImGui.IsMouseHoveringRect(at, at + new Vector2(drawn, size.Y)))
            this.Tooltip(text);
        return drawn;
    }

    /// <summary>One line that takes the region's width (or <paramref name="width"/> screen pixels), cut with "…".</summary>
    public void Line(string text, TextStyle style = TextStyle.Subhead, Vector4? color = null, float width = 0)
    {
        var w = width > 0 ? width : this.Width;
        var at = ImGui.GetCursorScreenPos();
        var drawn = this.TextAt(at, text, style, color ?? this.Colors.Ink, w);
        ImGui.Dummy(new Vector2(MathF.Min(w, drawn), this.S(TypeSpec.Of(style).Line)));
    }

    /// <summary>Size of <paramref name="text"/> in a text style, wrapped at <paramref name="wrap"/> screen pixels when above 0.</summary>
    public Vector2 Measure(string text, TextStyle style, float wrap = -1)
    {
        using var font = this.Font(style);
        return ImGui.CalcTextSize(text, false, Wrap(text, wrap));
    }

    /// <summary>
    /// <paramref name="wrap"/> when the text is wider, else no wrapping (-1): with a scaled font, Dalamud's ImGui already
    /// breaks a line that only just fits. The font must be pushed.
    /// </summary>
    private static float Wrap(string text, float wrap) => wrap > 0 && ImGui.CalcTextSize(text).X > wrap ? wrap : -1;

    /// <summary>A short explanation next to the mouse.</summary>
    public void Tooltip(string text)
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(this.S(Space.X150), this.S(Space.X100)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, this.S(Radius.X100));
        ImGui.BeginTooltip();
        using (this.Font(TextStyle.Caption))
        {
            ImGui.PushTextWrapPos(this.S(360));
            ImGui.TextUnformatted(text);
            ImGui.PopTextWrapPos();
        }

        ImGui.EndTooltip();
        ImGui.PopStyleVar(2);
    }

    /// <summary>A hairline across the region.</summary>
    public void Hairline(Vector4? color = null)
    {
        var at = ImGui.GetCursorScreenPos();
        var size = new Vector2(this.Width, this.Stroke());
        ImGui.GetWindowDrawList().AddRectFilled(at, at + size, ImGui.GetColorU32(color ?? this.Colors.Separator));
        ImGui.Dummy(size);
    }

    /// <summary><paramref name="b"/> over <paramref name="a"/>, by <paramref name="t"/>.</summary>
    private static Vector4 Mix(Vector4 a, Vector4 b, float t) => t <= 0 ? a : t >= 1 ? b : Vector4.Lerp(a, b, t);

    /// <summary>The part of an ImGui label the player sees (before "##").</summary>
    private static string Visible(string label)
    {
        var end = label.IndexOf("##", StringComparison.Ordinal);
        return end < 0 ? label : label[..end];
    }

    private static uint U32(Vector4 color) => ImGui.GetColorU32(color);

    /// <summary>
    /// Moves to where the next item of a <see cref="Row"/> goes: beside the last one when it fits, else on a new line.
    /// </summary>
    private void Place(Vector2 size)
    {
        if (!this.row.Active)
            return;
        var height = this.S(this.row.Height);
        var gap = this.S(this.row.Gap);
        var fresh = !this.row.Started;
        if (this.row.Started)
        {
            ImGui.SameLine(0, gap);
            if (ImGui.GetCursorScreenPos().X + size.X > this.Right + 1)
            {
                ImGui.NewLine();
                ImGui.Dummy(new Vector2(0, MathF.Min(gap, this.S(Space.X150))));
                fresh = true;
            }
        }

        this.row.Started = true;
        if (fresh && height > size.Y)
        {
            ImGui.Dummy(new Vector2(0, height));
            ImGui.SameLine(0, 0);
        }

        if (height > size.Y)
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + MathF.Floor((height - size.Y) / 2f));
    }

    /// <summary>
    /// Draws the content that follows on top of something drawn afterwards, once its size is known: <paramref name="draw"/>
    /// gets the corners of the content with <paramref name="pad"/> around it.
    /// </summary>
    private Scope Backed(float width, float pad, Action<Vector2, Vector2> draw)
    {
        var depth = this.backed.Count;
        if (this.splitters.Count <= depth)
            this.splitters.Add(ImGui.ImDrawListSplitter());
        var list = ImGui.GetWindowDrawList();
        this.splitters[depth].Split(list, 2);
        this.splitters[depth].SetCurrentChannel(list, 1);

        var min = ImGui.GetCursorScreenPos();
        var right = min.X + MathF.Floor(width);
        this.backed.Push((min, right, pad, draw));
        ImGui.SetCursorScreenPos(min + new Vector2(pad, pad));
        this.rights.Push(right - pad);
        ImGui.BeginGroup();
        return new Scope(this.endBacked);
    }

    private void EndBacked()
    {
        this.EndRegion();
        var (min, right, pad, draw) = this.backed.Pop();
        var max = new Vector2(right, ImGui.GetItemRectMax().Y + pad);
        var list = ImGui.GetWindowDrawList();
        var splitter = this.splitters[this.backed.Count];
        splitter.SetCurrentChannel(list, 0);
        draw(min, max);
        splitter.Merge(list);
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(max - min);
    }

    private void EndRegion()
    {
        ImGui.EndGroup();
        this.rights.Pop();
    }

    /// <summary>0 to 1 for a state that is off or on: colours take 150 ms to change, unless the player wants less motion.</summary>
    private float Fade(uint id, bool on)
    {
        var target = on ? 1f : 0f;
        if (this.reducedMotion)
            return target;
        var storage = ImGui.GetStateStorage();
        var key = id ^ 0x5bd1e995;
        var value = storage.GetFloat(key, -1f);
        if (value == target)
            return target;
        var step = ImGui.GetIO().DeltaTime / 0.15f;
        value = value < 0 ? target : on ? Math.Min(1f, value + step) : Math.Max(0f, value - step);
        storage.SetFloat(key, value);
        return value;
    }

    /// <summary>The outline around the control the keyboard or gamepad is on (never for the mouse).</summary>
    private void FocusRing(uint id, Vector2 min, Vector2 max, float rounding, float offset = 2)
    {
        var context = ImGui.GetCurrentContext();
        if (context.NavId != id || context.NavDisableHighlight || !ImGui.IsWindowFocused())
            return;
        var thickness = this.Stroke(2);
        var around = new Vector2(this.S(offset) + (thickness / 2f));
        ImGui.GetWindowDrawList().AddRect(min - around, max + around, U32(this.Colors.Accent), rounding + around.X, ImDrawFlags.None, thickness);
    }

    /// <summary>A soft shadow (menus and dialogs only), to be drawn before what casts it.</summary>
    private void Shadow(Vector2 min, Vector2 max, float rounding)
    {
        const int Steps = 12;
        var list = ImGui.GetWindowDrawList();
        var blur = this.S(32);
        var down = new Vector2(0, this.S(8));
        var color = U32(this.Colors.Shadow with { W = this.Colors.Shadow.W / Steps });
        for (var i = 1; i <= Steps; i++)
        {
            // Closer together near the edge: the shadow falls off quickly, then slowly.
            var t = i / (float)Steps;
            var spread = new Vector2((blur / 2f * t * t) + (blur / 4f * t));
            list.AddRectFilled(min + down - spread, max + down + spread, color, rounding + spread.X);
        }
    }

    /// <summary>The same around a window that ImGui has drawn already: only outside its edges.</summary>
    private void ShadowAround(Vector2 min, Vector2 max, float rounding)
    {
        var list = ImGui.GetWindowDrawList();
        var far = new Vector2(this.S(48));
        Span<(Vector2 Min, Vector2 Max)> outside =
        [
            (min - far, new Vector2(max.X + far.X, min.Y)),
            (new Vector2(min.X - far.X, max.Y), max + far),
            (new Vector2(min.X - far.X, min.Y), new Vector2(min.X, max.Y)),
            (new Vector2(max.X, min.Y), new Vector2(max.X + far.X, max.Y)),
        ];
        foreach (var (from, to) in outside)
        {
            list.PushClipRect(from, to, false);
            this.Shadow(min, max, rounding);
            list.PopClipRect();
        }
    }

    /// <summary>
    /// Escape cancelled a dialog: nothing else hears of that press. Dalamud closes the focused window whenever it sees the
    /// key down, also frames later, so the key is taken from it until the player lets go.
    /// </summary>
    private bool TakeEscape()
    {
        if (!this.keys[VirtualKey.ESCAPE])
            return false;
        this.keys[VirtualKey.ESCAPE] = false;
        return this.escapeTaken = true;
    }

    private void ReleaseEscape()
    {
        if (this.escapeTaken && !this.TakeEscape())
            this.escapeTaken = OperatingSystem.IsWindows() && GetAsyncKeyState((int)VirtualKey.ESCAPE) < 0;
    }

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    private void PushColors(float opacity)
    {
        this.reducedMotion = this.builder.ShouldUseReducedMotion;
        this.rights.Clear();
        this.backed.Clear();
        this.disabled = 0;
        this.row = default;

        // A see-through overlay stands before the game's picture, which is mostly dark: light text then.
        var c = this.Colors = opacity < 0.5f ? Palette.Dark : Palette.For(ImGui.GetStyle().Colors[(int)ImGuiCol.WindowBg]);
        var none = Vector4.Zero;
        this.Color(ImGuiCol.Text, c.Ink);
        this.Color(ImGuiCol.TextDisabled, c.InkSecondary);
        this.Color(ImGuiCol.TextSelectedBg, c.Accent with { W = 0.35f });
        this.Color(ImGuiCol.WindowBg, this.overlayFonts ? c.Surface : c.Background);
        this.Color(ImGuiCol.ChildBg, none);
        this.Color(ImGuiCol.PopupBg, c.Surface);
        this.Color(ImGuiCol.Border, c.Separator with { W = opacity });
        this.Color(ImGuiCol.BorderShadow, none);
        this.Color(ImGuiCol.TitleBg, c.Surface);
        this.Color(ImGuiCol.TitleBgActive, c.Surface);
        this.Color(ImGuiCol.TitleBgCollapsed, c.Surface);
        this.Color(ImGuiCol.FrameBg, c.Surface);
        this.Color(ImGuiCol.FrameBgHovered, c.Surface);
        this.Color(ImGuiCol.FrameBgActive, c.Surface);
        this.Color(ImGuiCol.Button, none);
        this.Color(ImGuiCol.ButtonHovered, c.SurfaceSunken);
        this.Color(ImGuiCol.ButtonActive, c.SurfaceSunken);
        this.Color(ImGuiCol.Header, c.AccentTint);
        this.Color(ImGuiCol.HeaderHovered, c.SurfaceSunken);
        this.Color(ImGuiCol.HeaderActive, c.SurfaceSunken);
        this.Color(ImGuiCol.CheckMark, c.Accent);
        this.Color(ImGuiCol.SliderGrab, c.Accent);
        this.Color(ImGuiCol.SliderGrabActive, c.AccentHover);
        this.Color(ImGuiCol.ScrollbarBg, none);
        this.Color(ImGuiCol.ScrollbarGrab, c.BorderControl);
        this.Color(ImGuiCol.ScrollbarGrabHovered, c.InkSecondary);
        this.Color(ImGuiCol.ScrollbarGrabActive, c.InkSecondary);
        this.Color(ImGuiCol.Separator, c.Separator);
        this.Color(ImGuiCol.SeparatorHovered, c.Accent);
        this.Color(ImGuiCol.SeparatorActive, c.Accent);
        this.Color(ImGuiCol.ResizeGrip, none);
        this.Color(ImGuiCol.ResizeGripHovered, c.Accent);
        this.Color(ImGuiCol.ResizeGripActive, c.AccentHover);
        this.Color(ImGuiCol.TableHeaderBg, c.SurfaceSunken);
        this.Color(ImGuiCol.TableBorderStrong, c.Separator);
        this.Color(ImGuiCol.TableBorderLight, c.Separator);
        this.Color(ImGuiCol.TableRowBg, none);
        this.Color(ImGuiCol.TableRowBgAlt, none);
        this.Color(ImGuiCol.NavHighlight, c.Accent);
    }

    private void CommonVars()
    {
        this.Var(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
        this.Var(ImGuiStyleVar.ItemInnerSpacing, new Vector2(this.S(Space.X100), 0));
        this.Var(ImGuiStyleVar.CellPadding, Vector2.Zero);
        this.Var(ImGuiStyleVar.ChildRounding, 0f);
        this.Var(ImGuiStyleVar.ChildBorderSize, 0f);
        this.Var(ImGuiStyleVar.PopupRounding, this.S(Radius.X100));
        this.Var(ImGuiStyleVar.PopupBorderSize, this.Stroke());
        this.Var(ImGuiStyleVar.FrameRounding, this.S(Radius.X100));
        this.Var(ImGuiStyleVar.FrameBorderSize, 0f);
        this.Var(ImGuiStyleVar.ScrollbarSize, this.S(Space.X150));
        this.Var(ImGuiStyleVar.ScrollbarRounding, this.S(Radius.X100));
        this.Var(ImGuiStyleVar.DisabledAlpha, 1f);
    }

    private void Color(ImGuiCol index, Vector4 color)
    {
        ImGui.PushStyleColor(index, color);
        this.themeColors++;
    }

    private void Var(ImGuiStyleVar index, Vector2 value)
    {
        ImGui.PushStyleVar(index, value);
        this.themeVars++;
    }

    private void Var(ImGuiStyleVar index, float value)
    {
        ImGui.PushStyleVar(index, value);
        this.themeVars++;
    }
}
