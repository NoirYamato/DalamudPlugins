using System;
using System.Numerics;
using AnoMech.Scenarios;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows;

// Auto-collapse leaves the run buttons showing: while a run stands the window shrinks to its Start, Retry, Stop, Pause
// and Leave row, rather than to its title bar, so they stay one click away mid-fight. The whole window comes back once
// the run is stopped or left, for the settings. The row keeps a spot on screen of its own, and the whole window goes
// back to where it stood.
public unsafe partial class MainWindow
{
    private readonly CompactRunView compactView = new(Plugin.Config.CompactRunViewSpot);

    // A spot the window was sent to this frame, let go once the window has been drawn there.
    private bool _clearCompactMove;

    // Only the run buttons show.
    internal bool Compact => compactView.On;

    // PreOpenCheck, every frame. In a session the run counts from the start handshake, before Game has one.
    private void TrackCompact(bool runActive, bool runJustActive)
    {
        compactView.Track(runActive, runJustActive, Plugin.Game.LastRun, Plugin.Config.AutoCollapseWhileRunning);
        if (compactView.TakeMove() is { } spot)
        {
            Position = spot;
            PositionCondition = ImGuiCond.Always;
            _clearCompactMove = true;
        }
        if (!compactView.On) KeepCompactSpot();
    }

    // Draw, with where the window stands.
    private void SeeCompactSpot(Vector2 windowPos) => compactView.Seen(windowPos);

    // PostDraw: ImGui has the spot now, and the window is the user's to move again.
    private void LetGoOfCompactMove()
    {
        if (!_clearCompactMove) return;
        Position = null;
        PositionCondition = ImGuiCond.None;
        _clearCompactMove = false;
    }

    // Saved once the row is left, rather than on every frame of a drag.
    private void KeepCompactSpot()
    {
        if (compactView.RowSpot is not { } spot || spot == Plugin.Config.CompactRunViewSpot) return;
        Plugin.Config.CompactRunViewSpot = spot;
        Plugin.Config.Save();
    }

    private void OnAutoCollapseToggled() => compactView.SettingChanged(Plugin.Config.AutoCollapseWhileRunning, RunActive);

    private static string AutoCollapseTooltip()
        => $"Auto-collapse while running: {(Plugin.Config.AutoCollapseWhileRunning ? "On" : "Off")}\n"
           + "During a run the window shows only its run buttons, where you last left them. Stop or Leave brings the whole window back.";

    // At the end of the run buttons, during a run: Start from, while only the buttons show, then the chevron.
    private void DrawCompactRowEnd(bool inSession)
    {
        if (!RunActive) return;
        if (Compact && !inSession) DrawCompactStartFrom();
        DrawCompactToggle();
    }

    // The next Start, Restart or Retry plays from the part picked here, as from the settings' own row. A session's
    // Start from is the host's, in its settings.
    private void DrawCompactStartFrom()
    {
        if (_selectedScenario is not IStartsFromAPart { StartFrom: var pick }) return;
        var uiScale = ImGuiHelpers.GlobalScale;
        ImGui.SameLine();
        var top = ImGui.GetCursorPosY() + MathF.Max(0f, (32f * uiScale - ImGui.GetFrameHeight()) / 2f);
        ImGui.SetCursorPosY(top);
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted("Start from");
        ImGui.SameLine();
        ImGui.SetCursorPosY(top);
        ImGui.SetNextItemWidth(150f * uiScale);
        var index = pick.Index;
        if (ImGui.Combo("###compact-start-from", ref index, pick.Labels, pick.Labels.Length))
            pick.Index = index;
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("The next Start, Restart or Retry plays from this part, as the settings' Start from row does.");
    }

    // Down to show the whole window, up to show only the buttons.
    private void DrawCompactToggle()
    {
        var uiScale = ImGuiHelpers.GlobalScale;
        ImGui.SameLine();
        // Centred on the 32-high run buttons beside it.
        var iconHeight = ImGui.GetFontSize() + 4f * uiScale;
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + MathF.Max(0f, (32f * uiScale - iconHeight) / 2f));
        if (DrawQuietIconButton("compact-toggle", Compact ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronUp))
            compactView.Toggle();
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(Compact ? "Show the whole window" : "Show only the run buttons until the run stops");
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
