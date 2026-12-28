using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Look;
using AnoMech.Scenarios;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using RollReplay = AnoMech.Core.Game.RollReplay;
using SessionStatus = AnoMech.Core.Game.SessionStatus;
using static AnoMech.Look.Theme;

namespace AnoMech.Windows;

// What starts, stops and repeats a run: the buttons of the bar under the page and of the run bar, and the switches that
// say how runs follow each other.
internal partial class MainWindow
{
    // One button of either bar. A refusal greys it out and says why.
    private sealed record RunButton(string Id, string Label, FontAwesomeIcon Icon, Action Press, Weight Weight = Weight.Glass, string? Refusal = null, string? Tip = null)
    {
        public string Named => $"{Label}###{Id}";
    }

    private const float RunButtonHeight = 36f;

    // ---- The buttons ----------------------------------------------------------------------------------------------

    private List<RunButton> RunButtons()
    {
        var game = Plugin.Game;
        var buttons = new List<RunButton>();
        if (InSession)
        {
            buttons.Add(RunActive
                ? new RunButton("start", "Stop", Icon.Stop, plugin.Runs.Reset, Weight.Destructive)
                : multiplayerUi.StartButton(Selection) is var (label, refusal, press) ? new RunButton("start", label, Icon.Play, press, Weight.Prominent, refusal) : null!);
            if (game.World.Map.IsInInstance)
                buttons.Add(new RunButton("leave-instance", "Return to inn", Icon.Leave, plugin.Runs.Leave, Weight.Glass, null,
                    "Takes the whole party back to the inn. Everyone stays in the session."));
            return buttons;
        }
        buttons.Add(StartButton(game));
        buttons.Add(new RunButton("retry", "Retry this roll", Icon.Retry, Retry, Weight.Glass, plugin.Runs.RetryRefusal, plugin.Runs.RetryRefusal is null ? RetryTooltip() : null));
        if (RunLive(game) || game.StartPending)
            buttons.Add(new RunButton("stop", "Stop", Icon.Stop, plugin.Runs.Reset, Weight.Destructive, null,
                game.StartPending ? "Call off the start and stay in the arena." : "End the run and stay in the arena."));
        if (RunLive(game) || game.UserPaused || (RunActive && plugin.Runs.PauseRefusal is null)) buttons.Add(PauseButton(game));
        if (!RunLive(game) && game.World.Map.IsInInstance)
            buttons.Add(new RunButton("leave-instance", "Leave", Icon.Leave, plugin.Runs.Leave, Weight.Glass, null, "Back to the inn."));
#if DEBUG
        // Sessions start from the inn, like any scenario.
        if (!RunActive && Natives.Zone.IsInInn() && !game.World.Map.IsInInstance)
            buttons.Add(new RunButton("multiplayer", "Multiplayer", Icon.Party, () => _showMultiplayerSetup = true));
#endif
        return buttons;
    }

    // A start replaces whatever run is standing, so it needs no Stop first.
    private RunButton StartButton(AnoMech.Core.Game.Game game)
    {
        var selection = Selection;
        var restarts = game.ActiveScenario is { } active && active == _selectedScenario;
        var label = plugin.Runs.StartWaitingOn != null ? "Waiting to start…" : restarts ? "Restart" : "Start";
        var tip = _selectedScenario is { } scenario && plugin.Runs.LeavesARoomFor(scenario) ? $"Takes you to {scenario.Phase.Zone.Room} first." : null;
        return new RunButton("start", label, restarts ? Icon.Restart : Icon.Play, () => plugin.Runs.Start(selection, SoloSelected),
            RunLive(game) ? Weight.Glass : Weight.Prominent,
            plugin.Runs.StartRefusal(selection, SoloSelected), tip);
    }

    private RunButton PauseButton(AnoMech.Core.Game.Game game)
    {
        var paused = game.UserPaused;
        return new RunButton("pause", paused ? "Resume" : "Pause", paused ? Icon.Play : Icon.Pause, plugin.Runs.TogglePause, Weight.Glass,
            paused ? null : plugin.Runs.PauseRefusal,
            paused
                ? "Resume the run. Hits land where you're standing now (outside the arena ring kills you)."
                : "Freeze the run to study it. You can still walk around, but not use actions.\nAlso /noir toggle, which you can put in a macro to bind a key.");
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

    private static void Draw(RunButton button, float width = 0f, bool wordless = false)
    {
        if (button.Refusal is not null) ImGui.BeginDisabled();
        var pressed = Ui.Button(wordless ? $"###{button.Id}" : button.Named, button.Weight, button.Icon, width, RunButtonHeight);
        if (button.Refusal is not null) ImGui.EndDisabled();
        if ((button.Refusal ?? button.Tip) is { } tip) Ui.Tooltip(wordless && button.Refusal is null ? $"{button.Label}. {tip}" : tip);
        else if (wordless) Ui.Tooltip(button.Label);
        if (pressed) button.Press();
    }

    // Under the page: the first button takes what the others leave, and those give up their words when it gets tight.
    private void DrawBar(float left, Vector2 window)
    {
        var width = window.X - left - Px(Margin - Inset) * 2f;
        ImGui.SetCursorPos(new Vector2(left + Px(Margin - Inset), window.Y - Px(BarHeight + Inset)));
        using var bare = new StyleScope().Var(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.BeginChild("bar", new Vector2(width, Px(BarHeight)), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollWithMouse);
        var min = ImGui.GetWindowPos();
        Paint.Frost(min, min + ImGui.GetWindowSize(), Px(BarHeight / 2f), new Vector4(0.13f, 0.13f, 0.14f, 0.50f));

        var buttons = RunButtons();
        var edge = Px((BarHeight - RunButtonHeight) / 2f);
        var gap = Px(Gap);
        var room = width - edge * 2f - (RunActive ? Px(RunButtonHeight) + gap : 0f);
        var others = buttons.Skip(1).ToList();
        var least = MathF.Max(Px(130f), Ui.ButtonWidth(buttons[0].Label, buttons[0].Icon));
        var wordless = others.Sum(button => Ui.ButtonWidth(button.Label, button.Icon) + gap) + least > room;
        var rest = others.Sum(button => (wordless ? Px(RunButtonHeight * 1.3f) : Ui.ButtonWidth(button.Label, button.Icon)) + gap);
        ImGui.SetCursorPos(new Vector2(edge));
        Draw(buttons[0], MathF.Max(room - rest, Px(RunButtonHeight)));
        foreach (var button in others)
        {
            ImGui.SameLine(0f, gap);
            Draw(button, wordless ? Px(RunButtonHeight * 1.3f) : 0f, wordless);
        }
        if (RunActive)
        {
            ImGui.SameLine(0f, gap);
            if (Ui.Round("compact", Icon.Compress, RunButtonHeight)) compactView.Toggle();
            Ui.Tooltip("Show only the run buttons until the run stops");
        }
        ImGui.EndChild();
    }

    // ---- The switches ---------------------------------------------------------------------------------------------

    private bool SoloSelected => _selectedScenario is { SupportsSolo: true } && _soloMode;

    private void DrawSwitches()
    {
        var practice = Plugin.Practice;
        var solo = _selectedScenario is { SupportsSolo: true } && !InSession;
        var count = solo ? 4 : 3;
        var gap = Px(Gap);
        var size = new Vector2(MathF.Floor((ImGui.GetContentRegionAvail().X - gap * (count - 1)) / count), Px(56f));
        var off = InSession ? MpDisabledReason : null;

        var god = Plugin.Game.GodMode;
        if (Tile("God mode", Icon.GodMode, ref god, size, off, "Nothing kills you or the party.")) Plugin.Game.GodMode = god;
        ImGui.SameLine(0f, gap);
        var again = practice.AutoRestart;
        if (Tile("Auto-restart", Icon.AutoRestart, ref again, size, off, practice.AutoDisableAutoRestart
                ? "Restart the same scenario immediately after a successful run. A failed run turns this back off."
                : "Restart the same scenario after every run, failed or not (Settings: Turn off auto-restart after a failed run is off).")) practice.AutoRestart = again;
        ImGui.SameLine(0f, gap);
        var drill = practice.Rolls.Drill;
        if (Tile("Drill", Icon.Drill, ref drill, size, off,
                $"After a run in which anyone died or a mechanic failed, play the same roll again {RollReplay.FreezeHoldSeconds:0} s "
                + "after it freezes or ends (or after your resume, if you pause the ended run); after a clean run, a fresh one.\n"
                + "A death or a failed mechanic doesn't turn this off, and a replayed roll doesn't extend the streak.")) practice.Rolls.Drill = drill;
        if (!solo) return;
        ImGui.SameLine(0f, gap);
        Tile("Solo", Icon.Solo, ref _soloMode, size, RunLive(Plugin.Game) ? "Stop the current scenario before changing the run mode." : null,
            "Run without simulated party members or party AI.");
    }

    private static bool Tile(string label, FontAwesomeIcon icon, ref bool on, Vector2 size, string? refusal, string tip)
    {
        if (refusal is not null) ImGui.BeginDisabled();
        var changed = Ui.Tile(label, icon, ref on, size);
        if (refusal is not null) ImGui.EndDisabled();
        Ui.Tooltip(refusal ?? tip);
        return changed;
    }

    // ---- How the run stands ---------------------------------------------------------------------------------------

    // The live run's state, else how the scenario's last run ended; nothing before there was one.
    private (string Label, Vector4 Color) RunStatus(IScenario scenario)
    {
        var game = Plugin.Game;
        if (game.UserPaused) return ("Paused", Orange);
        if (game.StartPending) return ("Starting", Secondary);
        if (game.LastRun is not { } run) return RunActive ? ("Running", Green) : ("", Text);
        if (run.Ended && run.Scenario != scenario) return ("", Text);
        var status = run.Status;
        if (IsFailed(status)) return ("Failed", Red);
        return status switch
        {
            SessionStatus.Succeeded => ("Cleared", Green),
            SessionStatus.CompletedWithMistake => ("Cleared with mistakes", Orange),
            _ when run.Ended => ("Stopped", Secondary),
            SessionStatus.RunningWithMistake => ("Running with mistakes", Orange),
            _ => ("Running", Green),
        };
    }

    private static bool IsFailed(SessionStatus status)
        => status is SessionStatus.Failed or SessionStatus.Frozen or SessionStatus.CompletedFailed;

    // A run still playing, as opposed to one frozen or finished and only left standing.
    private static bool RunLive(AnoMech.Core.Game.Game game)
        => game.Status is SessionStatus.Running or SessionStatus.RunningWithMistake or SessionStatus.Failed;
}
