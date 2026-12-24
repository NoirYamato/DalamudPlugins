
namespace AnoMech.Scenarios.Uwu.UltimateAnnihilation;

public class UltimateAnnihilationSettingsWindow
{
    public UltimateAnnihilationStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset())
        {
            ResetAll();
        }

        if (SettingsGrid.Begin("##ultimateannihilation"))
        {
            DrawIfritCorner();
            DrawSearingWind();
            DrawFlamingCrush();
            SettingsGrid.End();
        }
    }

    private void DrawIfritCorner()
    {
        var v = Overrides.IfritCorner;
        SettingsGrid.Row("Ifrit:");
        if (SettingsGrid.Option("Random##ifritcorner", v == IfritCorner.Random)) Overrides.IfritCorner = IfritCorner.Random;
        if (SettingsGrid.Option("South-east##ifritcorner", v == IfritCorner.SouthEast)) Overrides.IfritCorner = IfritCorner.SouthEast;
        if (SettingsGrid.Option("South-west##ifritcorner", v == IfritCorner.SouthWest)) Overrides.IfritCorner = IfritCorner.SouthWest;
    }

    private void DrawSearingWind()
    {
        var v = Overrides.SearingWindOnPlayer;
        SettingsGrid.Row("Searing Wind (Healer Only):");
        if (SettingsGrid.Option("Random##searingwind", !v)) Overrides.SearingWindOnPlayer = false;
        if (SettingsGrid.Option("Me##searingwind", v)) Overrides.SearingWindOnPlayer = true;
    }

    private void DrawFlamingCrush()
    {
        var v = Overrides.FlamingCrushOnPlayer;
        SettingsGrid.Row("Flaming Crush (DPS Only):");
        if (SettingsGrid.Option("Random##flamingcrush", !v)) Overrides.FlamingCrushOnPlayer = false;
        if (SettingsGrid.Option("Me##flamingcrush", v)) Overrides.FlamingCrushOnPlayer = true;
    }

    private void ResetAll()
    {
        Overrides.IfritCorner = IfritCorner.Random;
        Overrides.SearingWindOnPlayer = false;
        Overrides.FlamingCrushOnPlayer = false;
    }
}
