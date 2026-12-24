
namespace AnoMech.Scenarios.Uwu.UltimatePredation;

public class UltimatePredationSettingsWindow
{
    public UltimatePredationStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset())
        {
            ResetAll();
        }

        if (SettingsGrid.Begin("##ultimatepredation"))
        {
            SettingsGrid.FightOnlyNote();
            DrawCenterDodge();
            SettingsGrid.End();
        }
    }

    private void DrawCenterDodge()
    {
        var v = Overrides.CenterDodge;
        SettingsGrid.Row("Boss Positions:");
        if (SettingsGrid.Option("Random##centerdodge", v == null)) Overrides.CenterDodge = null;
        if (SettingsGrid.Option("Center Dodge##centerdodge", v == true)) Overrides.CenterDodge = true;
    }

    private void ResetAll()
    {
        Overrides.CenterDodge = null;
    }
}
