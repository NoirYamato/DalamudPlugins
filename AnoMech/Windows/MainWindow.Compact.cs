using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows;

// Auto-collapse leaves the run buttons showing: while a run stands the window shrinks to its Start, Retry, Stop, Pause
// and Leave row, rather than to its title bar, so they stay one click away mid-fight. The whole window comes back once
// the run is stopped or left, for the settings.
public unsafe partial class MainWindow
{
    private readonly CompactRunView compactView = new();

    // Only the run buttons show.
    internal bool Compact => compactView.On;

    // PreOpenCheck, every frame. In a session the run counts from the start handshake, before Game has one.
    private void TrackCompact(bool runActive, bool runJustActive)
        => compactView.Track(runActive, runJustActive, Plugin.Game.LastRun, Plugin.Config.AutoCollapseWhileRunning);

    private void OnAutoCollapseToggled() => compactView.SettingChanged(Plugin.Config.AutoCollapseWhileRunning, RunActive);

    private static string AutoCollapseTooltip()
        => $"Auto-collapse while running: {(Plugin.Config.AutoCollapseWhileRunning ? "On" : "Off")}\n"
           + "During a run the window shows only its run buttons. Stop or Leave brings the whole window back.";

    // At the end of the run buttons, during a run: down to show the whole window, up to show only the buttons.
    private void DrawCompactToggle()
    {
        if (!RunActive) return;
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

// When the main window shows only its run buttons.
internal sealed class CompactRunView
{
    public bool On { get; private set; }

    // The run last seen: a restart, Retry or Drill's replay replaces the standing run without its ever stopping.
    private object? seenRun;

    // Each run that starts with auto-collapse on shows only the buttons, though the whole window was asked for during
    // the run before; once no run stands the whole window shows.
    public void Track(bool runActive, bool runJustActive, object? run, bool autoCollapse)
    {
        var started = runJustActive || (runActive && run != null && run != seenRun);
        seenRun = run;
        if (!runActive) On = false;
        else if (started && autoCollapse) On = true;
    }

    // The window's chevron, mid-run.
    public void Toggle() => On = !On;

    // The title-bar toggle applies at once to a standing run.
    public void SettingChanged(bool autoCollapse, bool runActive) => On = autoCollapse && runActive;
}
