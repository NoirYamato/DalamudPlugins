using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Ucob.P5GoldenBahamut;

public sealed class UcobP5GoldenBahamutSettingsWindow
{
    private static readonly string[] PartLabels = ["The start", "Second Exaflare", "Third Exaflare", "Fourth Exaflare"];

    public UcobP5GoldenBahamutStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UcobP5GoldenBahamutParts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.ExaflareDodge = null;
            Overrides.TankLimitBreak3ForMornAfah3 = null;
        }

        if (!SettingsGrid.Begin("##ucobp5goldenbahamut")) return;
        Overrides.StartFrom = StartFromSetting.Row("##ucobp5start", Overrides.StartFrom, UcobP5GoldenBahamutParts.All, PartLabels,
            "The start plays the whole phase. A later start begins 2 s before that Exaflare, the party under him with Phoenix's Blessing, on the tank that holds him then, the gauge as the phase so far left it.");
        SettingsGrid.FightOnlyNote();
        SettingsGrid.Row("Exaflare dodge:");
        var dodge = Overrides.ExaflareDodge ?? UcobP5ExaflareDodge.Wall;
        if (ImGui.RadioButton("Wall##ucobp5exadodge", dodge == UcobP5ExaflareDodge.Wall)) Overrides.ExaflareDodge = UcobP5ExaflareDodge.Wall;
        ImGui.SameLine();
        if (ImGui.RadioButton("Middle##ucobp5exadodge", dodge == UcobP5ExaflareDodge.Middle)) Overrides.ExaflareDodge = UcobP5ExaflareDodge.Middle;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Where the bots wait for each Exaflare's lanes: by the wall they start from, or in the middle.");

        SettingsGrid.Row("Morn Afah 3 tank LB3:");
        var limitBreak = Overrides.TankLimitBreak3ForMornAfah3 ?? true;
        if (ImGui.RadioButton("On##ucobp5ma3lb", limitBreak)) Overrides.TankLimitBreak3ForMornAfah3 = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Off##ucobp5ma3lb", !limitBreak)) Overrides.TankLimitBreak3ForMornAfah3 = false;
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("The main tank's limit break 3 for the third Morn Afah. On, a main tank you play presses its own, and with "
                             + "\"Require tank mitigation\" on you die without one.");
        SettingsGrid.End();
    }
}
