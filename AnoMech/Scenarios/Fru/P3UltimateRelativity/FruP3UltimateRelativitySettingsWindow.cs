
namespace AnoMech.Scenarios.Fru.P3UltimateRelativity;

public sealed class FruP3UltimateRelativitySettingsWindow
{
    public FruP3UltimateRelativityStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset()) Overrides.DpsIce = null;
        if (SettingsGrid.Begin("##frup3relativity"))
        {
            SettingsGrid.FightOnlyNote();
            var v = Overrides.DpsIce;
            SettingsGrid.Row("Dark Blizzard:");
            if (SettingsGrid.Option("Auto##urice", v == null)) Overrides.DpsIce = null;
            if (SettingsGrid.Option("Long DPS##urice", v == true)) Overrides.DpsIce = true;
            if (SettingsGrid.Option("Short support##urice", v == false)) Overrides.DpsIce = false;
            SettingsGrid.End();
        }
    }
}
