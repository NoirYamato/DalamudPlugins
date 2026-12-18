using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P3Oracle;

public sealed class FruP3OracleSettingsWindow
{
    private static readonly string[] PartLabels = ["Ultimate Relativity", "Apocalypse"];
    private static readonly string[] FirstLightLabels = ["Auto", "N/S", "NE/SW", "E/W", "SE/NW"];

    public FruP3OracleStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, FruP3OracleParts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (!SettingsGrid.Begin("##frup3oracle")) return;
        Overrides.StartFrom = StartFromSetting.Row("##frup3start", Overrides.StartFrom, FruP3OracleParts.All, PartLabels,
            "Ultimate Relativity plays the whole phase from its cast. Apocalypse puts the Oracle in the middle on the main tank and the party on its spots.");
        SettingsGrid.Section("Ultimate Relativity");
        Overrides.DpsIce = Either("Dark Blizzard:", "##frup3ice", Overrides.DpsIce, "Long DPS", "Short support",
            "Who holds Dark Blizzard III in place of a fire.");
        SettingsGrid.Section("Apocalypse");
        Overrides.FirstLights = Index("First lights:", "##frup3lights", Overrides.FirstLights, FirstLightLabels,
            "The pair of spokes whose lights go up first.");
        Overrides.Clockwise = Either("Rotation:", "##frup3turn", Overrides.Clockwise, "Clockwise", "Counterclockwise",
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
        if (ImGui.RadioButton("Auto##frup3spirit", Overrides.SpiritTaker == null)) Overrides.SpiritTaker = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Who the Oracle jumps on.");
        foreach (var role in PerRole.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{SettingsGrid.RoleLabel(role)}##frup3spirit", Overrides.SpiritTaker == role))
                Overrides.SpiritTaker = role;
        }
    }

    private static bool? Either(string label, string id, bool? current, string yes, string no, string tooltip)
    {
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto{id}", current == null)) current = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{yes}{id}", current == true)) current = true;
        ImGui.SameLine();
        if (ImGui.RadioButton($"{no}{id}", current == false)) current = false;
        return current;
    }

    private static int? Index(string label, string id, int? current, string[] labels, string tooltip)
    {
        SettingsGrid.Row(label);
        var selected = (current ?? -1) + 1;
        SettingsGrid.ItemWidth(140);
        var changed = ImGui.Combo(id, ref selected, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? (selected == 0 ? null : selected - 1) : current;
    }
}
