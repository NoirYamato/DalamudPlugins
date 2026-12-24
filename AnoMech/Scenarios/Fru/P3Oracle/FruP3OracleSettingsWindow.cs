
namespace AnoMech.Scenarios.Fru.P3Oracle;

public sealed class FruP3OracleSettingsWindow
{
    private static readonly string[] PartLabels = ["Ultimate Relativity", "Apocalypse"];
    private static readonly string[] FirstLightLabels = ["Auto", "N/S", "NE/SW", "E/W", "SE/NW"];

    public FruP3OracleStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "Ultimate Relativity plays the whole phase from its cast. Apocalypse puts the Oracle in the middle on the main tank and the party on its spots.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, FruP3OracleParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) ResetAll();
        if (!SettingsGrid.Begin("##frup3oracle")) return;
        Overrides.StartFrom = StartFromSetting.Row("##frup3start", Overrides.StartFrom, FruP3OracleParts.All, PartLabels, StartFromTip);
        SettingsGrid.Section("Ultimate Relativity");
        Overrides.DpsIce = SettingsGrid.Either("Dark Blizzard:", "##frup3ice", Overrides.DpsIce, "Long DPS", "Short support",
            "Who holds Dark Blizzard III in place of a fire.");
        SettingsGrid.Section("Apocalypse");
        Overrides.FirstLights = Index("First lights:", "##frup3lights", Overrides.FirstLights, FirstLightLabels,
            "The pair of spokes whose lights go up first.");
        Overrides.Clockwise = SettingsGrid.Either("Rotation:", "##frup3turn", Overrides.Clockwise, "Clockwise", "Counterclockwise",
            "The way the lights roll around the ring.");
        DrawSpiritTaker();
        SettingsGrid.End();
    }

    private void ResetAll()
    {
        Overrides.DpsIce = null;
        Overrides.FirstLights = null;
        Overrides.Clockwise = null;
        Overrides.SpiritTaker = null;
    }

    private void DrawSpiritTaker()
    {
        SettingsGrid.Row("Spirit Taker:");
        if (SettingsGrid.Option("Auto##frup3spirit", Overrides.SpiritTaker == null)) Overrides.SpiritTaker = null;
        SettingsGrid.Tip("Who the Oracle jumps on.");
        foreach (var role in PerRole.All)
        {
            if (SettingsGrid.Option($"{SettingsGrid.RoleLabel(role)}##frup3spirit", Overrides.SpiritTaker == role))
                Overrides.SpiritTaker = role;
        }
    }

    private static int? Index(string label, string id, int? current, string[] labels, string tooltip)
    {
        SettingsGrid.Row(label);
        var selected = (current ?? -1) + 1;
        var changed = SettingsGrid.Pick(id, ref selected, labels);
        SettingsGrid.Tip(tooltip);
        return changed ? (selected == 0 ? null : selected - 1) : current;
    }
}
