using System.Numerics;
using AnoMech.Look;
using AnoMech.Scenarios;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using static AnoMech.Look.Theme;

namespace AnoMech.Windows;

// While a run stands the window makes way for the run bar, its Start, Retry, Stop, Pause and Leave alone, so they stay
// one click away mid-fight. The whole window comes back once the run is stopped or left. Each keeps a spot of its own.
internal partial class MainWindow
{
    private readonly CompactRunView compactView = new(Plugin.Config.CompactRunViewSpot);
    private Vector2? _stands;

    // The run bar is up in the window's place.
    internal bool Compact => compactView.On;

    // PreOpenCheck, every frame.
    private void TrackCompact(bool runActive, bool runJustActive)
    {
        compactView.Track(runActive, runJustActive, Plugin.Game.LastRun, Plugin.Config.AutoCollapseWhileRunning);
        if (!compactView.On) KeepCompactSpot();
    }

    // Where the run bar comes up: its own spot, or where the window stands until it has one. A run can start by command
    // before the window has ever been drawn.
    internal Vector2 RunBarSpot()
        => compactView.TakeMove() ?? compactView.RowSpot ?? _stands ?? ImGui.GetMainViewport().Pos + ImGui.GetMainViewport().Size * new Vector2(0.35f, 0.1f);

    private void SeeCompactSpot(Vector2 at)
    {
        _stands = at;
        if (!Compact) compactView.Seen(at);
    }

    // Saved once the bar is left, rather than on every frame of a drag.
    private void KeepCompactSpot()
    {
        if (compactView.RowSpot is not { } spot || spot == Plugin.Config.CompactRunViewSpot) return;
        Plugin.Config.CompactRunViewSpot = spot;
        Plugin.Config.Save();
    }

    // The settings' switch for it applies at once to a standing run.
    internal void OnAutoCollapseToggled() => compactView.SettingChanged(Plugin.Config.AutoCollapseWhileRunning, RunActive);

    internal void DrawRunBar()
    {
        compactView.Seen(ImGui.GetWindowPos());
        var gap = Px(Gap);
        var middle = ImGui.GetCursorScreenPos().Y + Px(RunButtonHeight / 2f);
        var (label, color) = _selectedScenario is { } scenario ? RunStatus(scenario) : ("", Text);
        Paint.Disc(new Vector2(ImGui.GetCursorScreenPos().X + Px(7f), middle), Px(4f), color);
        ImGui.Dummy(new Vector2(Px(14f), Px(RunButtonHeight)));
        if (label.Length > 0) Ui.Tooltip(Issues() is { Length: > 0 } issues ? $"{label}\n{issues}" : label);
        foreach (var button in RunButtons())
        {
            ImGui.SameLine(0f, gap);
            Draw(button.Id == "retry" ? button with { Label = "Retry" } : button);
        }
        if (!InSession) DrawRunBarStartFrom(gap);
        ImGui.SameLine(0f, gap);
        if (Ui.Round("whole", Icon.Expand, RunButtonHeight)) compactView.Toggle();
        Ui.Tooltip("Show the whole window");
    }

    // The next Start, Restart or Retry plays from the part picked here, as from the setup's own row. A session's Start
    // from is the host's, in its settings.
    private void DrawRunBarStartFrom(float gap)
    {
        if (_selectedScenario is not IStartsFromAPart { StartFrom: var pick }) return;
        ImGui.SameLine(0f, gap + Px(4f));
        var from = ImGui.GetCursorScreenPos();
        var words = Paint.TextOnLine(Fonts.Caption, from.X, from.Y + Px(RunButtonHeight / 2f), "From", Secondary);
        ImGui.SetCursorScreenPos(from + new Vector2(words + Px(7f), Px((RunButtonHeight - ControlHeight) / 2f)));
        var index = pick.Index;
        if (Ui.Pick("start-from", ref index, pick.Labels)) pick.Index = index;
        Ui.Tooltip("Start from: the next Start, Restart or Retry plays from this part, as the setup's Start from row does.");
    }
}

// The run buttons alone, in a capsule.
internal sealed class RunBarWindow : GlassWindow
{
    private readonly MainWindow main;

    internal RunBarWindow(MainWindow main) : base("NoirMech###NoirMechRunBar", 27f, new Vector2(12f, 9f),
        ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing)
    {
        this.main = main;
        RespectCloseHotkey = false;
        DisableWindowSounds = true;
        PositionCondition = ImGuiCond.Always;
    }

    public override void PreOpenCheck()
    {
        var up = main.IsOpen && main.Compact && !main.ShowingMultiplayerSetup;
        if (up && !IsOpen) Position = main.RunBarSpot();
        IsOpen = up;
    }

    protected override void DrawContent()
    {
        // ImGui has the spot now, and the bar is the user's to move again.
        Position = null;
        main.DrawRunBar();
    }
}

// When the main window shows only its run buttons, and where it stands in each view: the row's spot, kept across game
// restarts, and the whole window's.
internal sealed class CompactRunView(Vector2? rowSpot = null)
{
    public bool On { get; private set; }

    public Vector2? RowSpot { get; private set; } = rowSpot;

    private Vector2? wholeSpot;

    // Where the window goes as the view changes: the view's own spot, once it has one.
    private Vector2? move;

    // The run last seen: a restart, Retry or Drill's replay replaces the standing run without its ever stopping.
    private object? seenRun;

    // Each run that starts with auto-collapse on shows only the buttons, though the whole window was asked for during
    // the run before; once no run stands the whole window shows.
    public void Track(bool runActive, bool runJustActive, object? run, bool autoCollapse)
    {
        var started = runJustActive || (runActive && run != null && run != seenRun);
        seenRun = run;
        if (!runActive) Show(false);
        else if (started && autoCollapse) Show(true);
    }

    // The window's chevron, mid-run.
    public void Toggle() => Show(!On);

    // The title-bar toggle applies at once to a standing run.
    public void SettingChanged(bool autoCollapse, bool runActive) => Show(autoCollapse && runActive);

    // Where the window stood as it was drawn, which is the spot of the view it showed.
    public void Seen(Vector2 windowPos)
    {
        if (On) RowSpot = windowPos;
        else wholeSpot = windowPos;
    }

    // The spot to send the window to, once.
    public Vector2? TakeMove()
    {
        var spot = move;
        move = null;
        return spot;
    }

    private void Show(bool compact)
    {
        if (compact == On) return;
        On = compact;
        move = On ? RowSpot : wholeSpot;
    }
}
