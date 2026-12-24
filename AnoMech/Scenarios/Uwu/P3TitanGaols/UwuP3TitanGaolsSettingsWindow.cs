namespace AnoMech.Scenarios.Uwu.P3TitanGaols;

public sealed class UwuP3TitanGaolsSettingsWindow
{
    public UwuP3TitanGaolsStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        SettingsGrid.Begin("##titangaols");
        SettingsGrid.Row("Always one of the three first gaols");
        var always = Overrides.PlayerAlwaysInFirstGaols;
        if (SettingsGrid.Switch("##titangaolsalways", ref always))
            Overrides.PlayerAlwaysInFirstGaols = always;
        SettingsGrid.Tip("The main tank is never gaoled, so this does nothing when you play main tank.");

        SettingsGrid.Row("Titan jumps to:");
        if (SettingsGrid.Option("Auto##titangaolsjump", Overrides.FirstJump == null)) Overrides.FirstJump = null;
        foreach (var d in Direction.Cardinal)
        {
            if (SettingsGrid.Option($"{d.Name()}##titangaolsjump", Overrides.FirstJump == d)) Overrides.FirstJump = d;
        }
        SettingsGrid.End();
    }
}
