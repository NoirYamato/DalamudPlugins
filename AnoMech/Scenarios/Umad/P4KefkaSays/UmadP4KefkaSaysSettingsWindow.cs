using System;

namespace AnoMech.Scenarios.Umad.P4KefkaSays;

// ImGui panel rendered in the main window's "Scenario config" pane when this
// scenario is active. Owns the StateOverrides instance and writes user choices into
// it. See UmadP2ForsakenSettingsWindow for the canonical shape.
public sealed class UmadP4KefkaSaysSettingsWindow
{
    public UmadP4KefkaSaysStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset()) ResetAll();
        if (SettingsGrid.Begin("##umadp4kefkasays"))
        {
            SettingsGrid.FightOnlyNote();
#if DEBUG
            DrawFirstBlizzard();
            DrawFirstLightning();
            DrawFirstBlizzardOffset();
#endif
            RealFakeRow("Exdeath 1:", "ex1", Overrides.ExdeathCast1Real, v => Overrides.ExdeathCast1Real = v);
            DrawExdeath2();
            RealFakeRow("Exdeath 3:", "ex3", Overrides.ExdeathCast3Real, v => Overrides.ExdeathCast3Real = v);
            RealFakeRow("Exdeath 4:", "ex4", Overrides.ExdeathCast4Real, v => Overrides.ExdeathCast4Real = v);
            RealFakeRow("Chaos 1:",   "chaos1", Overrides.ChaosCast1Real, v => Overrides.ChaosCast1Real = v);
            RealFakeRow("Chaos 2:",   "chaos2", Overrides.ChaosCast2Real, v => Overrides.ChaosCast2Real = v);
            SettingsGrid.End();
        }
    }

    // Auto / Real / Fake tri-state row writing a nullable-bool override
    // (null = Auto/random, true = Real, false = Fake).
    private static void RealFakeRow(string label, string id, bool? value, Action<bool?> set)
    {
        SettingsGrid.Row(label);
        if (SettingsGrid.Option($"Auto##{id}", value == null))  set(null);
        if (SettingsGrid.Option($"Real##{id}", value == true))  set(true);
        if (SettingsGrid.Option($"Fake##{id}", value == false)) set(false);
    }

    // Exdeath 2 gets a fourth choice: mirror cast 1's resolution (Wave2True = !Wave1True).
    private void DrawExdeath2()
    {
        var v = Overrides.ExdeathCast2;
        SettingsGrid.Row("Exdeath 2:");
        if (SettingsGrid.Option("Auto##ex2", v == ExdeathCast2Mode.Auto)) Overrides.ExdeathCast2 = ExdeathCast2Mode.Auto;
        if (SettingsGrid.Option("Real##ex2", v == ExdeathCast2Mode.Real)) Overrides.ExdeathCast2 = ExdeathCast2Mode.Real;
        if (SettingsGrid.Option("Fake##ex2", v == ExdeathCast2Mode.Fake)) Overrides.ExdeathCast2 = ExdeathCast2Mode.Fake;
        if (SettingsGrid.Option("Opposite to 1##ex2", v == ExdeathCast2Mode.OppositeTo1)) Overrides.ExdeathCast2 = ExdeathCast2Mode.OppositeTo1;
    }

#if DEBUG
    private void DrawFirstBlizzard()
    {
        var v = Overrides.BlizzardReal[0];
        SettingsGrid.Row("1st Blizzard:");
        if (SettingsGrid.Option("Auto##firstblizz", v == null))  Overrides.BlizzardReal[0] = null;
        if (SettingsGrid.Option("Real##firstblizz", v == true))  Overrides.BlizzardReal[0] = true;
        if (SettingsGrid.Option("Fake##firstblizz", v == false)) Overrides.BlizzardReal[0] = false;
    }

    private void DrawFirstLightning()
    {
        var v = Overrides.LightningReal[0];
        SettingsGrid.Row("1st Lightning:");
        if (SettingsGrid.Option("Auto##firstlight", v == null))  Overrides.LightningReal[0] = null;
        if (SettingsGrid.Option("Real##firstlight", v == true))  Overrides.LightningReal[0] = true;
        if (SettingsGrid.Option("Fake##firstlight", v == false)) Overrides.LightningReal[0] = false;
    }

    private void DrawFirstBlizzardOffset()
    {
        var v = Overrides.BlizzardOffset[0];
        SettingsGrid.Row("1st Blizz Offset:");
        if (SettingsGrid.Option("Auto##firstoffset", v == null)) Overrides.BlizzardOffset[0] = null;
        if (SettingsGrid.Option("0##firstoffset", v == 0))       Overrides.BlizzardOffset[0] = 0;
        if (SettingsGrid.Option("1##firstoffset", v == 1))       Overrides.BlizzardOffset[0] = 1;
    }
#endif

    private void ResetAll()
    {
#if DEBUG
        Overrides.BlizzardReal[0] = null;
        Overrides.LightningReal[0] = null;
        Overrides.BlizzardOffset[0] = null;
#endif
        Overrides.ExdeathCast1Real = null;
        Overrides.ExdeathCast2 = ExdeathCast2Mode.Auto;
        Overrides.ExdeathCast3Real = null;
        Overrides.ExdeathCast4Real = null;
        Overrides.ChaosCast1Real = null;
        Overrides.ChaosCast2Real = null;
    }
}
