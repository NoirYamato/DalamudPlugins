using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using MitCue.Core.Reminders;
using MitCue.Runtime;
using MitCue.UI.Kit;

namespace MitCue.UI;

/// <summary>
/// The small reminder window, a card of the Unified UI spec (docs/UI.md): up to MaxRows rows with the icon, the action,
/// its mechanic, target and note under it, and the countdown or the outcome at the end. The player's row to press now is
/// filled with the accent. Renders the <see cref="OverlayModel"/> snapshot built in Framework.Update. Position is saved in
/// MitCue's config (NoSavedSettings), Dalamud's pin/click-through toggles are disabled, and flags are switched in
/// <see cref="PreDraw"/> (dalamud-api.md §13-14).
/// </summary>
internal sealed class OverlayWindow : Window
{
    private const ImGuiWindowFlags BaseFlags =
        ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoCollapse
        | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoFocusOnAppearing
        | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoDocking | ImGuiWindowFlags.NoNav;

    private const ImGuiWindowFlags MovableFlags = BaseFlags;

    private const ImGuiWindowFlags LockedFlags = BaseFlags | ImGuiWindowFlags.NoMove;

    private const ImGuiWindowFlags ClickThroughFlags = BaseFlags | ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoMove;

    /// <summary>Widths of the content, in the spec's pixels: longer texts wrap.</summary>
    private const float NarrowestContent = 256;

    private const float WidestContent = 480;

    private const float RowIcon = Space.X400;

    /// <summary>The height of a row, and of the header with the window's own padding.</summary>
    private const float FullRow = 48;

    private const float OtherAlpha = 0.6f;

    private readonly Plugin plugin;
    private Vector2? pendingPosition;
    private float width;
    private (int Revision, OverlaySource Source, string Plan, float Scale) widthOf;

    /// <summary>Creates the overlay at the saved position.</summary>
    public OverlayWindow(Plugin plugin)
        : base("MitCue###MitCueOverlay", MovableFlags, forceMainWindow: true)
    {
        this.plugin = plugin;
        this.IsOpen = true;
        this.RespectCloseHotkey = false;
        this.ShowCloseButton = false;
        this.AllowPinning = false;
        this.AllowClickthrough = false;
        this.DisableWindowSounds = true;
        this.DisableFadeInFadeOut = true;
        var cfg = plugin.Config;
        this.pendingPosition = new Vector2(cfg.OverlayX, cfg.OverlayY);
    }

    /// <summary>Moves the overlay back to the default position.</summary>
    public void ResetPosition()
    {
        var cfg = this.plugin.Config;
        cfg.OverlayX = 100f;
        cfg.OverlayY = 300f;
        cfg.HasOverlayPosition = false;
        this.plugin.SaveConfig();
        this.pendingPosition = new Vector2(cfg.OverlayX, cfg.OverlayY);
    }

    /// <inheritdoc/>
    public override bool DrawConditions()
    {
        try
        {
            return Plugin.ClientState.IsLoggedIn && this.plugin.Config.OverlayEnabled && this.plugin.Overlay.Visible;
        }
        catch (Exception ex)
        {
            this.plugin.Errors.Report("ui.overlay.conditions", "Showing the overlay", ex);
            return false;
        }
    }

    /// <inheritdoc/>
    public override void PreDraw()
    {
        var cfg = this.plugin.Config;
        this.Flags = cfg.OverlayClickThrough ? ClickThroughFlags : cfg.OverlayLocked ? LockedFlags : MovableFlags;
        this.BgAlpha = cfg.OverlayOpacity;
        this.FitSavedPosition(cfg);

        if (this.pendingPosition is { } position)
        {
            this.Position = position;
            this.PositionCondition = ImGuiCond.Always;
            this.pendingPosition = null;
        }
        else
        {
            this.Position = null;
        }

        this.plugin.Ui.PushOverlayTheme(cfg.OverlayOpacity, cfg.OverlayScale);
    }

    /// <inheritdoc/>
    public override void PostDraw() => this.plugin.Ui.PopTheme();

    /// <inheritdoc/>
    public override void Draw()
    {
        try
        {
            this.DrawContent();
        }
        catch (Exception ex)
        {
            this.plugin.Errors.Report("ui.overlay", "Drawing the overlay", ex);
        }
    }

    private static bool IsFinished(in OverlayRow row) =>
        row.State is ReminderState.Done or ReminderState.Missed or ReminderState.Skipped or ReminderState.Passed;

    /// <summary>The countdown of a row that is not over: "Now", "4.2 s", "12 s".</summary>
    internal static string Countdown(in OverlayRow row)
    {
        if (row.State == ReminderState.Due)
            return "Now";
        var s = Math.Max(0, row.Seconds);
        return s < 10 ? $"{s:0.0} s" : $"{s:0} s";
    }

    /// <summary>How a finished row ended.</summary>
    internal static (Tone Tone, string Text, Icon Icon) Outcome(in OverlayRow row) => row.State switch
    {
        ReminderState.Done => (Tone.Success, row.UsedEarly ? "Done early" : "Done", Icon.Check),
        ReminderState.Missed => (Tone.Danger, "Missed", Icon.Alert),
        ReminderState.Skipped => (Tone.Neutral, "Skipped", Icon.Dash),
        _ => (Tone.Neutral, "Passed", Icon.Dash),
    };

    /// <summary>What keeps the player from pressing the action, or null.</summary>
    internal static string? WarningText(Configuration cfg, in OverlayRow row)
    {
        if (!cfg.ShowCooldownWarnings || row.IsOther || IsFinished(row))
            return null;
        if (row.ReadyIn is { } readyIn && readyIn > 0)
            return $"Ready in {Math.Ceiling(readyIn):0} s";
        if (row.MissingResources)
            return row.Labels.Resource != null ? $"No {row.Labels.Resource}" : "No resource";
        return null;
    }

    internal static string NameText(in OverlayRow row) =>
        row.IsOther && row.Labels.Tag != null ? $"{row.Labels.Tag} · {row.Labels.Name}" : row.Labels.Name;

    /// <summary>The second line: "Cosmo Memory · on MT · after the 1st stack", or null.</summary>
    internal static string? DetailText(Configuration cfg, ReminderLabels labels)
    {
        var mechanic = cfg.ShowMechanic && labels.Mechanic.Length > 0 ? labels.Mechanic : null;
        var target = cfg.ShowTargetAndNotes ? labels.TargetAndNote : null;
        return mechanic != null && target != null ? mechanic + " · " + target : mechanic ?? target;
    }

    private void DrawContent()
    {
        var cfg = this.plugin.Config;
        var model = this.plugin.Overlay;
        var ui = this.plugin.Ui;
        ui.PrepareOverlayFonts();

        // As wide as the widest content so far, so that nothing moves sideways while rows come and go in a pull.
        var key = (cfg.Revision, model.Source, model.PlanName, ui.Scale);
        if (this.widthOf != key)
        {
            this.widthOf = key;
            this.width = 0;
        }

        // Sample rows always keep their "Sample" header, so they are never mistaken for real calls.
        var header = cfg.ShowHeader || model.Rows.Count == 0 || model.Source == OverlaySource.Sample;
        this.width = Math.Max(this.width, this.ContentWidth(cfg, model, header));
        using (ui.Region(this.width))
        {
            ImGui.Dummy(new Vector2(this.width, 0));
            if (header)
            {
                ui.Gap(Space.X050);
                this.DrawHeader(cfg, model);
                ui.Gap(model.Rows.Count > 0 ? Space.X100 : Space.X050);
            }

            foreach (var row in model.Rows)
                this.DrawRow(cfg, row);

            // Own calls that did not fit in MaxRows (finished rows are dropped first, so this is rare).
            if (model.MoreCount > 0)
            {
                var at = ImGui.GetCursorScreenPos();
                var x = ui.S(Space.X100) + (cfg.ShowIcons ? ui.S(RowIcon) + ui.S(Space.X150) : 0);
                ui.TextAt(at + new Vector2(x, 0), $"+{model.MoreCount} more", TextStyle.Caption, ui.Colors.InkSecondary);
                ui.Gap(20);
            }
        }

        if (!cfg.OverlayClickThrough && !cfg.OverlayLocked)
            this.TrackPosition(cfg);

        ImGui.SetWindowFontScale(1f);
    }

    /// <summary>The width this frame's texts need, within the overlay's limits; in screen pixels.</summary>
    private float ContentWidth(Configuration cfg, OverlayModel model, bool header)
    {
        var ui = this.plugin.Ui;
        if (model.Source == OverlaySource.Error)
            return ui.S(320);
        var gap = ui.S(Space.X200);
        var need = header ? ui.Measure(HeaderStart(model), TextStyle.Label).X + gap + ui.Measure(HeaderEnd(cfg, model), TextStyle.Subhead).X + this.PillWidth(model) : 0;
        foreach (var row in model.Rows)
        {
            var warning = WarningText(cfg, row);
            var pill = warning == null ? 0 : ui.StatusWidth(warning, Icon.Clock) + gap;
            var first = ui.Measure(NameText(row), row.IsOther ? TextStyle.Subhead : TextStyle.Label).X + gap + this.EndWidth(row);
            var detail = DetailText(cfg, row.Labels);
            var text = detail == null ? first + pill : Math.Max(first, ui.Measure(detail, TextStyle.Caption).X + pill);
            need = Math.Max(need, text + (cfg.ShowIcons ? ui.S(RowIcon) + ui.S(Space.X150) : 0));
        }

        return Math.Clamp(MathF.Ceiling(need) + (2 * ui.S(Space.X100)), ui.S(NarrowestContent), ui.S(WidestContent));
    }

    private float EndWidth(in OverlayRow row)
    {
        var ui = this.plugin.Ui;
        if (!IsFinished(row))
            return ui.Measure(Countdown(row), TextStyle.Label).X;
        var (_, text, icon) = Outcome(row);
        return ui.StatusWidth(text, icon);
    }

    // ---- Header -------------------------------------------------------------------------

    private static string HeaderStart(OverlayModel model) => model.Source == OverlaySource.Sample ? string.Empty
        : model.Mode == SessionMode.Running && model.PhaseName != null ? $"{model.FightShort} · {model.PhaseName}"
        : model.FightShort;

    private static string HeaderEnd(Configuration cfg, OverlayModel model)
    {
        if (model.Source == OverlaySource.Sample)
            return cfg.OverlayLocked || cfg.OverlayClickThrough ? "Unlock it in the settings to move it" : "Drag to move";
        switch (model.Mode)
        {
            case SessionMode.Countdown:
                return $"Pull in {model.Countdown:0.0} s";
            case SessionMode.Running:
                var t = Math.Max(0, model.TimelineTime);
                var minutes = (int)(t / 60);
                var seconds = (int)(t - (minutes * 60));
                return $"{minutes}:{seconds:00}";
            default:
                return "Waiting for the pull";
        }
    }

    private static string? HeaderPill(OverlayModel model) => model.Source switch
    {
        OverlaySource.Preview => $"Preview {model.PreviewSpeed:0}x",
        OverlaySource.Sample => "Sample",
        _ => null,
    };

    private float PillWidth(OverlayModel model) =>
        HeaderPill(model) is { } pill ? this.plugin.Ui.StatusWidth(pill, null) + this.plugin.Ui.S(Space.X100) : 0;

    private void DrawHeader(Configuration cfg, OverlayModel model)
    {
        var ui = this.plugin.Ui;
        var pad = ui.S(Space.X100);
        var at = ImGui.GetCursorScreenPos() + new Vector2(pad, 0);
        if (model.Source == OverlaySource.Error)
        {
            ImGui.SetCursorScreenPos(at);
            using (ui.Region(ui.Width - pad))
                ui.Notice(Icon.Alert, model.Message ?? "MitCue stopped after an error.", ui.Colors.Danger, TextStyle.Subhead);
            return;
        }

        var x = at.X;
        var end = HeaderEnd(cfg, model);
        var endWidth = ui.Measure(end, TextStyle.Subhead).X;
        var right = at.X + this.width - (2 * pad);
        if (HeaderPill(model) is { } pill)
            x += ui.StatusAt(at, Tone.Neutral, pill) + ui.S(Space.X100);
        ui.TextAt(new Vector2(x, at.Y), HeaderStart(model), TextStyle.Label, ui.Colors.Ink, right - endWidth - ui.S(Space.X100) - x, tooltip: false);
        ui.TextAt(new Vector2(right - endWidth, at.Y), end, TextStyle.Subhead, ui.Colors.InkSecondary);
        ui.Gap(20);

        // Before the pull, the plan the reminders will come from.
        if (model.Source != OverlaySource.Sample && model.Mode is not (SessionMode.Countdown or SessionMode.Running))
        {
            ImGui.SetCursorScreenPos(at + new Vector2(0, ui.S(20)));
            using (ui.Region(this.width - (2 * pad)))
                ui.Muted(model.PlanName, TextStyle.Caption);
        }
    }

    // ---- Rows ---------------------------------------------------------------------------

    private void DrawRow(Configuration cfg, in OverlayRow row)
    {
        var ui = this.plugin.Ui;
        var c = ui.Colors;
        var labels = row.Labels;
        var finished = IsFinished(row);
        var due = row.State == ReminderState.Due && !row.IsOther;
        var quiet = finished || row.IsOther;

        var name = NameText(row);
        var nameStyle = row.IsOther ? TextStyle.Subhead : TextStyle.Label;
        var detail = DetailText(cfg, labels);
        var warning = WarningText(cfg, row);
        var gap = ui.S(Space.X200);
        var padX = ui.S(Space.X100);
        var padY = ui.S(Space.X050);
        var icon = ui.S(RowIcon);

        // The first line is the action and its countdown, the second the mechanic and the warning. Texts longer than the
        // overlay's widest wrap instead of being cut.
        var origin = ImGui.GetCursorScreenPos();
        var right = origin.X + this.width - padX;
        var x = origin.X + padX + (cfg.ShowIcons ? icon + ui.S(Space.X150) : 0);
        var endWidth = this.EndWidth(row);
        var pillWidth = warning == null ? 0 : ui.StatusWidth(warning, Icon.Clock);
        var nameRoom = right - x - endWidth - gap - (warning != null && detail == null ? pillWidth + ui.S(Space.X100) : 0);
        var detailRoom = right - x - (warning != null ? pillWidth + ui.S(Space.X100) : 0);
        var nameHeight = ui.Measure(name, nameStyle, nameRoom).Y;
        var detailHeight = detail == null ? 0 : ui.Measure(detail, TextStyle.Caption, detailRoom).Y;
        var height = Math.Max(cfg.ShowIcons ? icon : 0, nameHeight + detailHeight);
        var size = new Vector2(this.width, height + (2 * padY));
        var y = origin.Y + padY + MathF.Floor((height - nameHeight - detailHeight) / 2f);

        var list = ImGui.GetWindowDrawList();
        if (due)
            list.AddRectFilled(origin, origin + size, ImGui.GetColorU32(c.Accent), ui.S(Radius.X100));

        // Icon (fetched every frame, never cached or disposed).
        if (cfg.ShowIcons && labels.IconId != 0)
        {
            var wrap = Plugin.TextureProvider.GetFromGameIcon(new GameIconLookup(labels.IconId)).GetWrapOrEmpty();
            var alpha = (finished ? 0.45f : 1f) * (row.IsOther ? OtherAlpha : 1f);
            var at = origin + new Vector2(padX, padY + MathF.Floor((height - icon) / 2f));
            list.AddImageRounded(wrap.Handle, at, at + new Vector2(icon), Vector2.Zero, Vector2.One, ImGui.GetColorU32(new Vector4(1, 1, 1, alpha)), ui.S(Radius.X050));
        }

        var ink = due ? c.OnAccent : quiet ? c.InkSecondary : c.Ink;
        ui.Block(new Vector2(x, y), name, nameStyle, ink, nameRoom);
        if (detail != null)
            ui.Block(new Vector2(x, y + nameHeight), detail, TextStyle.Caption, due ? c.OnAccent : c.InkSecondary, detailRoom);

        if (finished)
        {
            // Another player's outcome is as dim as their icon.
            var (tone, text, glyph) = Outcome(row);
            ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * (row.IsOther ? OtherAlpha : 1f));
            ui.StatusAt(new Vector2(right - endWidth, y), tone, text, glyph);
            ImGui.PopStyleVar();
        }
        else
        {
            ui.TextAt(new Vector2(right - endWidth, y), Countdown(row), TextStyle.Label, ink);
        }

        if (warning != null)
        {
            var at = detail == null ? new Vector2(right - endWidth - ui.S(Space.X100) - pillWidth, y) : new Vector2(right - pillWidth, y + nameHeight);
            ui.StatusAt(at, Tone.Warning, warning, Icon.Clock);
        }

        ImGui.Dummy(size);
    }

    /// <summary>
    /// Once per configuration: rows were lower up to 0.1.0.10, so an overlay placed near the bottom of the screen back
    /// then would now run off it.
    /// </summary>
    private void FitSavedPosition(Configuration cfg)
    {
        var screen = ImGuiHelpers.MainViewport.Size.Y;
        if (cfg.OverlayPositionFitted || screen <= 0)
            return;
        if (cfg.HasOverlayPosition)
        {
            var height = (1 + cfg.MaxRows) * FullRow * ImGuiHelpers.GlobalScale * cfg.OverlayScale;
            cfg.OverlayY = FitTop(cfg.OverlayY, height, screen);
            this.pendingPosition = new Vector2(cfg.OverlayX, cfg.OverlayY);
        }

        cfg.OverlayPositionFitted = true;
        this.plugin.SaveConfig();
    }

    /// <summary>
    /// The top edge at which an overlay of a height is on the screen down to its last row. It never leaves the game's
    /// screen, so a lower one was saved on a larger screen.
    /// </summary>
    internal static float FitTop(float top, float height, float screen) =>
        top + height <= screen ? top : Math.Max(0, screen - height);

    private void TrackPosition(Configuration cfg)
    {
        // Save the position once a drag ends (relative to the main viewport, as Position is applied).
        if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
            return;
        var position = ImGui.GetWindowPos() - ImGuiHelpers.MainViewport.Pos;
        if (Math.Abs(position.X - cfg.OverlayX) > 0.5f || Math.Abs(position.Y - cfg.OverlayY) > 0.5f)
        {
            cfg.OverlayX = position.X;
            cfg.OverlayY = position.Y;
            cfg.HasOverlayPosition = true;
            this.plugin.SaveConfig();
        }
    }
}
