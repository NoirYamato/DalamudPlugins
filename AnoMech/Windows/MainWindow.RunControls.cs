using System.Numerics;
using AnoMech.Scenarios;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using PracticeLoop = AnoMech.Core.Game.PracticeLoop;
using RollReplay = AnoMech.Core.Game.RollReplay;

namespace AnoMech.Windows;

// Retry and Drill, and why nothing starts while AnoMech is loaded or NoirMech came from elsewhere than its repository.
public unsafe partial class MainWindow
{
    private static readonly Vector4 RetryColor = new(0.17f, 0.30f, 0.48f, 0.92f);
    private static readonly Vector4 RefusedColor = new(1f, 0.45f, 0.35f, 1f);

    private static void DrawStartWarnings()
    {
        DrawStartWarning(Plugin.AnoMechPresence.Refusal);
        DrawStartWarning(Plugin.InstallSource.Refusal);
    }

    // Wrapped at the window's edge, or the sentence would widen the auto-sized window.
    private static void DrawStartWarning(string? refusal)
    {
        if (refusal is null) return;
        ImGui.PushTextWrapPos(0f);
        ImGui.TextColored(RefusedColor, refusal);
        ImGui.PopTextWrapPos();
    }

    // Beside Start, or beside Stop and Pause during a run.
    private void DrawRetryButton()
    {
        var uiScale = ImGuiHelpers.GlobalScale;
        var refusal = plugin.Runs.RetryRefusal;
        ImGui.SameLine();
        ImGui.BeginDisabled(refusal != null);
        if (DrawSemanticButton("Retry this roll###retry", new Vector2(120f * uiScale, 32f * uiScale), RetryColor))
            Retry();
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(refusal ?? RetryTooltip());
    }

    private static string RetryTooltip()
    {
        var scenario = Plugin.Practice.Rolls.Last!.AsPlayed.Scenario;
        var settings = scenario is IStartsFromAPart
            ? "its settings as they were, but Start from, which plays from the part picked now"
            : "its settings as they were";
        return $"Play the last run's roll of {scenario.DisplayName()} again: its seed, your seat and {settings}.\n"
               + "A replayed roll doesn't extend the streak. Also /noir retry.";
    }

    // The window shows the scenario the replay plays, as it does for a Start.
    internal void Retry()
    {
        if (plugin.Runs.RetryRefusal is null && Plugin.Practice.Rolls.Last?.AsPlayed.Scenario is { } scenario && scenario != _selectedScenario)
            SelectScenario(scenario);
        plugin.Runs.Retry();
    }

    // Solo-only, like Auto-restart, and forced off in a session so a stale value can't apply.
    private static void DrawDrillOption(PracticeLoop practice, bool mpActive)
    {
        var rolls = practice.Rolls;
        ImGui.SameLine();
        if (mpActive) rolls.Drill = false;
        ImGui.BeginDisabled(mpActive);
        var drill = rolls.Drill;
        if (ImGui.Checkbox("Drill", ref drill)) rolls.Drill = drill;
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(mpActive
                ? MpDisabledReason
                : $"After a run in which anyone died or a mechanic failed, play the same roll again {RollReplay.FreezeHoldSeconds:0} s "
                  + "after it freezes or ends (or after your resume, if you pause the ended run); after a clean run, a fresh one.\n"
                  + "A death or a failed mechanic doesn't turn this off, and a replayed roll doesn't extend the streak.");
    }
}
