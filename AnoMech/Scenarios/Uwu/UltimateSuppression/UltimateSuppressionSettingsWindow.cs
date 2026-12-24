
namespace AnoMech.Scenarios.Uwu.UltimateSuppression;

public class UltimateSuppressionSettingsWindow
{
    public UltimateSuppressionStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset())
        {
            ResetAll();
        }

        if (SettingsGrid.Begin("##ultimatesuppression"))
        {
            DrawAssignment();
            SettingsGrid.End();
        }
    }

    private void DrawAssignment()
    {
        var v = Overrides.Assignment;
        SettingsGrid.Row("Assignment (Non-Tank Only):");
        if (SettingsGrid.Option("Auto##assignment", v == UltimateSuppressionAssignment.Auto)) Overrides.Assignment = UltimateSuppressionAssignment.Auto;
        if (SettingsGrid.Option("Light Pillar##assignment", v == UltimateSuppressionAssignment.LightPillar)) Overrides.Assignment = UltimateSuppressionAssignment.LightPillar;
        if (SettingsGrid.Option("Mistral Song##assignment", v == UltimateSuppressionAssignment.MistralSong)) Overrides.Assignment = UltimateSuppressionAssignment.MistralSong;
        if (SettingsGrid.Option("Eruption##assignment", v == UltimateSuppressionAssignment.Eruption)) Overrides.Assignment = UltimateSuppressionAssignment.Eruption;
        if (SettingsGrid.Option("Gaol##assignment", v == UltimateSuppressionAssignment.Gaol)) Overrides.Assignment = UltimateSuppressionAssignment.Gaol;
    }

    private void ResetAll()
    {
        Overrides.Assignment = UltimateSuppressionAssignment.Auto;
    }
}
