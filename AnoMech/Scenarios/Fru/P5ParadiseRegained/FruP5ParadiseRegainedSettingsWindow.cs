
namespace AnoMech.Scenarios.Fru.P5ParadiseRegained;

public sealed class FruP5ParadiseRegainedSettingsWindow
{
    public FruP5ParadiseRegainedStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset()) ResetAll();
        if (SettingsGrid.Begin("##frup5paradise"))
        {
            SettingsGrid.FightOnlyNote();
            DrawWings();
            DrawSecondTower();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Rotation = null;
        Overrides.EastSecond = null;
        Overrides.DarkFirst = null;
    }

    private void DrawWings()
    {
        var v = Overrides.DarkFirst;
        SettingsGrid.Row("First wing:");
        if (SettingsGrid.Option("Auto##prwing", v == null)) Overrides.DarkFirst = null;
        if (SettingsGrid.Option("Dark##prwing", v == true)) Overrides.DarkFirst = true;
        if (SettingsGrid.Option("Light##prwing", v == false)) Overrides.DarkFirst = false;
    }

    private void DrawSecondTower()
    {
        var v = Overrides.EastSecond;
        SettingsGrid.Row("Second tower:");
        if (SettingsGrid.Option("Auto##prtower", v == null)) Overrides.EastSecond = null;
        if (SettingsGrid.Option("East##prtower", v == true)) Overrides.EastSecond = true;
        if (SettingsGrid.Option("West##prtower", v == false)) Overrides.EastSecond = false;
    }
}
