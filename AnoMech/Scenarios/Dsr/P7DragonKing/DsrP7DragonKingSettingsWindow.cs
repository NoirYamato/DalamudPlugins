using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P7DragonKing;

public sealed class DsrP7DragonKingSettingsWindow
{
    private static readonly string[] PartLabels =
    [
        "Exaflare's Edge 1", "Akh Morn's Edge 1", "Gigaflare's Edge 1", "Exaflare's Edge 2", "Akh Morn's Edge 2", "Gigaflare's Edge 2",
        "Exaflare's Edge 3", "Akh Morn's Edge 3",
    ];
    private static readonly string[] Corners = ["Rear", "Front left", "Front right"];

    public DsrP7DragonKingStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, DsrP7DragonKingParts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (!SettingsGrid.Begin("##dsrp7dragonking")) return;
        Overrides.StartFrom = StartFromSetting.Row("##dsrp7start", Overrides.StartFrom, DsrP7DragonKingParts.All, PartLabels,
            "Exaflare's Edge 1 plays the whole phase from Thordan's arrival. A later start puts the party on its spots, the right tank "
            + "first in his enmity, and the Trinities' debuffs on whoever has them by then.");
        Overrides.Facing = Facing(Overrides.Facing);
        SettingsGrid.Section("Swords");
        Overrides.ExaflareFlames = Either("Exaflare's Edge:", "##dsrp7exaflaresword", Overrides.ExaflareFlames, "Red (out)", "Blue (in)",
            "The sword with every Exaflare's Edge.");
        Overrides.AkhMornFlames = Either("Akh Morn's Edge:", "##dsrp7akhmornsword", Overrides.AkhMornFlames, "Red (out)", "Blue (in)",
            "The sword with every Akh Morn's Edge.");
        Overrides.GigaflareFlames = Either("Gigaflare's Edge:", "##dsrp7gigaflaresword", Overrides.GigaflareFlames, "Red (out)", "Blue (in)",
            "The sword with every Gigaflare's Edge.");
        SettingsGrid.Section("Exaflare's Edge");
        Overrides.SafeExaflare = Corner("Safe exaflare:", "##dsrp7safe", Overrides.SafeExaflare,
            "The exaflare neither of the others reaches, seen from Thordan, in every Exaflare's Edge.");
        SettingsGrid.Section("Gigaflare's Edge");
        Overrides.GigaflareFirst = Corner("First blast:", "##dsrp7first", Overrides.GigaflareFirst,
            "Where the first blast lands, seen from Thordan, in both.");
        Overrides.GigaflareClockwise = Either("Goes round:", "##dsrp7turn", Overrides.GigaflareClockwise, "Clockwise", "Counter-clockwise",
            "The way the blasts go round, seen from above, in both.");
        SettingsGrid.End();
    }

    private void ResetAll()
    {
        Overrides.Facing = null;
        Overrides.ExaflareFlames = null;
        Overrides.AkhMornFlames = null;
        Overrides.GigaflareFlames = null;
        Overrides.SafeExaflare = null;
        Overrides.GigaflareFirst = null;
        Overrides.GigaflareClockwise = null;
    }

    private static DsrP7Facing? Facing(DsrP7Facing? current)
    {
        SettingsGrid.Row("Tanks face him:");
        if (ImGui.RadioButton("Auto##dsrp7facing", current == null)) current = null;
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Auto: north, south from the first Akh Morn's Edge to the second, then north again.\nHe always faces north until the first.");
        ImGui.SameLine();
        if (ImGui.RadioButton("Always north##dsrp7facing", current == DsrP7Facing.AlwaysNorth)) current = DsrP7Facing.AlwaysNorth;
        ImGui.SameLine();
        if (ImGui.RadioButton("Always south##dsrp7facing", current == DsrP7Facing.AlwaysSouth)) current = DsrP7Facing.AlwaysSouth;
        return current;
    }

    private static DsrP7Corner? Corner(string label, string id, DsrP7Corner? current, string tooltip)
    {
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto{id}", current == null)) current = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        foreach (var corner in DsrP7Corners.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Corners[(int)corner]}{id}", current == corner)) current = corner;
        }
        return current;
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
}
