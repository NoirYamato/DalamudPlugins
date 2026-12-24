
namespace AnoMech.Scenarios.Fru.P5FulgentBlade;

public sealed class FruP5FulgentBladeSettingsWindow
{
    private static readonly string[] Pockets = ["S", "N", "E", "W"];

    public FruP5FulgentBladeStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset()) ResetAll();
        if (SettingsGrid.Begin("##frup5fulgentblade"))
        {
            SettingsGrid.FightOnlyNote();
            DrawPocket();
            DrawMirrored();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.PositionIndex = null;
        Overrides.RotationIndex = null;
        Overrides.Mirrored = null;
    }

    private void DrawPocket()
    {
        SettingsGrid.Row("Starting pocket:");
        if (SettingsGrid.Option("Auto##fbpocket", Overrides.PositionIndex == null)) Overrides.PositionIndex = null;
        for (var i = 0; i < Pockets.Length; i++)
        {
            if (SettingsGrid.Option($"{Pockets[i]}##fbpocket", Overrides.PositionIndex == i)) Overrides.PositionIndex = i;
        }
    }

    private void DrawMirrored()
    {
        var v = Overrides.Mirrored;
        SettingsGrid.Row("Mirrored:");
        if (SettingsGrid.Option("Auto##fbmirror", v == null)) Overrides.Mirrored = null;
        if (SettingsGrid.Option("No##fbmirror", v == false)) Overrides.Mirrored = false;
        if (SettingsGrid.Option("Yes##fbmirror", v == true)) Overrides.Mirrored = true;
    }
}
