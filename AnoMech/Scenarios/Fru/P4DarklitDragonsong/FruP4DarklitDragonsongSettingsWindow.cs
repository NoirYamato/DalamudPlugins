
namespace AnoMech.Scenarios.Fru.P4DarklitDragonsong;

public sealed class FruP4DarklitDragonsongSettingsWindow
{
    public FruP4DarklitDragonsongStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset()) Overrides.EastWing = null;
        if (SettingsGrid.Begin("##frup4darklit"))
        {
            SettingsGrid.FightOnlyNote();
            var v = Overrides.EastWing;
            SettingsGrid.Row("Hallowed Wings:");
            if (SettingsGrid.Option("Auto##dlwing", v == null)) Overrides.EastWing = null;
            if (SettingsGrid.Option("East##dlwing", v == true)) Overrides.EastWing = true;
            if (SettingsGrid.Option("West##dlwing", v == false)) Overrides.EastWing = false;
            SettingsGrid.End();
        }
    }
}
