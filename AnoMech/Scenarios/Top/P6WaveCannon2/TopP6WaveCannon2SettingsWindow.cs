
namespace AnoMech.Scenarios.Top.P6WaveCannon2;

// ImGui panel rendered in the main window's "Scenario config" pane when this
// scenario is active. Owns the StateOverrides instance and writes user choices
// into it. See TopP5DeltaSettingsWindow for the canonical shape.
public sealed class TopP6WaveCannon2SettingsWindow
{
    public TopP6WaveCannon2StateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset()) ResetAll();
        if (SettingsGrid.Begin("##p6wavecannon2"))
        {
            SettingsGrid.FightOnlyNote();
            DrawCosmoArrow();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.InFirst = null;
    }

    private void DrawCosmoArrow()
    {
        var v = Overrides.InFirst;
        SettingsGrid.Row("Cosmo Arrow:");
        if (SettingsGrid.Option("Auto##cosmo", v == null))  Overrides.InFirst = null;
        if (SettingsGrid.Option("In##cosmo",   v == true))  Overrides.InFirst = true;
        if (SettingsGrid.Option("Out##cosmo",  v == false)) Overrides.InFirst = false;
    }
}
