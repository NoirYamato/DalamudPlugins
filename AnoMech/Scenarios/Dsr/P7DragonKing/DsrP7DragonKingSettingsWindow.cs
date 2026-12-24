using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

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

    private const string StartFromTip =
        "Exaflare's Edge 1 plays the whole phase from Thordan's arrival. A later start puts the party on its spots, the right tank "
        + "first in his enmity, and the Trinities' debuffs on whoever has them by then.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, DsrP7DragonKingParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) ResetAll();
        if (!SettingsGrid.Begin("##dsrp7dragonking")) return;
        Overrides.StartFrom = StartFromSetting.Row("##dsrp7start", Overrides.StartFrom, DsrP7DragonKingParts.All, PartLabels, StartFromTip);
        Overrides.Facing = SettingsGrid.Radios("Tanks face him:", "##dsrp7facing", Overrides.Facing,
            [DsrP7Facing.AlwaysNorth, DsrP7Facing.AlwaysSouth], ["Always north", "Always south"],
            "Auto: north, south from the first Akh Morn's Edge to the second, then north again.\nHe always faces north until the first.");
        SettingsGrid.Section("Swords");
        Overrides.ExaflareFlames = SettingsGrid.Either("Exaflare's Edge:", "##dsrp7exaflaresword", Overrides.ExaflareFlames, "Red (out)", "Blue (in)",
            "The sword with every Exaflare's Edge.");
        Overrides.AkhMornFlames = SettingsGrid.Either("Akh Morn's Edge:", "##dsrp7akhmornsword", Overrides.AkhMornFlames, "Red (out)", "Blue (in)",
            "The sword with every Akh Morn's Edge.");
        Overrides.GigaflareFlames = SettingsGrid.Either("Gigaflare's Edge:", "##dsrp7gigaflaresword", Overrides.GigaflareFlames, "Red (out)", "Blue (in)",
            "The sword with every Gigaflare's Edge.");
        SettingsGrid.Section("Exaflare's Edge");
        Overrides.SafeExaflare = SettingsGrid.Radios("Safe exaflare:", "##dsrp7safe", Overrides.SafeExaflare, DsrP7Corners.All, Corners,
            "The exaflare neither of the others reaches, seen from Thordan, in every Exaflare's Edge.");
        SettingsGrid.Section("Gigaflare's Edge");
        Overrides.GigaflareFirst = SettingsGrid.Radios("First blast:", "##dsrp7first", Overrides.GigaflareFirst, DsrP7Corners.All, Corners,
            "Where the first blast lands, seen from Thordan, in both.");
        Overrides.GigaflareClockwise = SettingsGrid.Either("Goes round:", "##dsrp7turn", Overrides.GigaflareClockwise, "Clockwise", "Counter-clockwise",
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
}
