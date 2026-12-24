using System;
using AnoMech.Core.SimObjects;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Umad.P1TeleTrouncing;

public sealed class UmadP1TeleTrouncingSettingsWindow
{
    public UmadP1TeleTrouncingStateOverrides Overrides { get; } = new();

    // fireAppear/fireWindUp: fire the statue beats right now (null while no run is active), so
    // the props can be exercised without waiting out the timeline each time.
    public void Draw(Action? fireAppear = null, Action? fireWindUp = null)
    {
        if (SettingsGrid.Reset()) ResetAll();
        if (SettingsGrid.Begin("##p1teletrouncing"))
        {
            SettingsGrid.FightOnlyNote();
            DrawDifferentArrows();
            TriStateRow("Confused:", "confused", "DPS", "Support", Overrides.DpsGetsConfused, v => Overrides.DpsGetsConfused = v);
            TriStateRow("Gaze:", "gaze", "Inverted", "Normal", Overrides.GazeInverted, v => Overrides.GazeInverted = v);
            TriStateRow("Fire:", "fire", "Stack", "Spread", Overrides.FireIsStack, v => Overrides.FireIsStack = v);
            TriStateRow("Fire orb:", "firelie", "Lie", "Truth", Overrides.FireIsLie, v => Overrides.FireIsLie = v);
            TriStateRow("Thunder orb:", "thunlie", "Lie", "Truth", Overrides.ThunderIsLie, v => Overrides.ThunderIsLie = v);
            TriStateRow("Thunder flip:", "thunflip", "Flipped", "Normal", Overrides.ThunderOrientationFlipped, v => Overrides.ThunderOrientationFlipped = v);
            DrawThunderOffset();
#if DEBUG
            DrawPropKnobs();
            DrawPropBeatRow(fireAppear, fireWindUp);
#endif
            SettingsGrid.End();
        }
    }

#if DEBUG
    private void DrawPropBeatRow(Action? fireAppear, Action? fireWindUp)
    {
        SettingsGrid.Row("Statue beats (debug):");
        ImGui.BeginDisabled(fireAppear == null);
        if (SettingsGrid.Button("Appear now##propappear")) fireAppear?.Invoke();
        if (SettingsGrid.Button("Wind-up now##propwindup")) fireWindUp?.Invoke();
        ImGui.EndDisabled();
    }
#endif

    private void ResetAll()
    {
        Overrides.DpsGetsDifferent = null;
        Overrides.DpsGetsConfused = null;
        Overrides.GazeInverted = null;
        Overrides.FireIsStack = null;
        Overrides.FireIsLie = null;
        Overrides.ThunderIsLie = null;
        Overrides.ThunderOrientationFlipped = null;
        Overrides.ThunderRealOffset = null;
        Overrides.PropsBindDirector = true;
    }

#if DEBUG
    private void DrawPropKnobs()
    {
        SettingsGrid.Row("Bind the statues to the director (debug):");
        var bind = Overrides.PropsBindDirector;
        if (SettingsGrid.Switch("##propbind", ref bind)) Overrides.PropsBindDirector = bind;
    }
#endif

    private void DrawDifferentArrows()
    {
        var d = Overrides.DpsGetsDifferent;
        SettingsGrid.Row("Different arrows:");
        if (SettingsGrid.Option("Auto##diffarrows", d == null)) Overrides.DpsGetsDifferent = null;
        if (SettingsGrid.Option("DPS##diffarrows", d == true)) Overrides.DpsGetsDifferent = true;
        if (SettingsGrid.Option("Support##diffarrows", d == false)) Overrides.DpsGetsDifferent = false;
    }

    // Auto / <trueLabel> / <falseLabel> tri-state row over a nullable-bool override
    // (null = Auto/random). Mirrors UmadP4KefkaSaysSettingsWindow.RealFakeRow.
    private static void TriStateRow(string label, string id, string trueLabel, string falseLabel, bool? value, Action<bool?> set)
    {
        SettingsGrid.Row(label);
        if (SettingsGrid.Option($"Auto##{id}", value == null)) set(null);
        if (SettingsGrid.Option($"{trueLabel}##{id}", value == true)) set(true);
        if (SettingsGrid.Option($"{falseLabel}##{id}", value == false)) set(false);
    }

    private void DrawThunderOffset()
    {
        var v = Overrides.ThunderRealOffset;
        SettingsGrid.Row("Thunder reals:");
        if (SettingsGrid.Option("Auto##thunoff", v == null)) Overrides.ThunderRealOffset = null;
        if (SettingsGrid.Option("Slots 0,2##thunoff", v == 0)) Overrides.ThunderRealOffset = 0;
        if (SettingsGrid.Option("Slots 1,3##thunoff", v == 1)) Overrides.ThunderRealOffset = 1;
    }
}
