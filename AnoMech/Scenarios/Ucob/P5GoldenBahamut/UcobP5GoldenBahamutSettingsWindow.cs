
namespace AnoMech.Scenarios.Ucob.P5GoldenBahamut;

public sealed class UcobP5GoldenBahamutSettingsWindow
{
    private static readonly string[] PartLabels = ["The start", "Second Exaflare", "Third Exaflare", "Fourth Exaflare"];

    public UcobP5GoldenBahamutStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The start plays the whole phase. A later start begins 2 s before that Exaflare, the party under him with Phoenix's Blessing, on the tank that holds him then, the gauge as the phase so far left it.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UcobP5GoldenBahamutParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset())
        {
            Overrides.ExaflareDodge = null;
            Overrides.TankLimitBreak3ForMornAfah3 = null;
        }

        if (!SettingsGrid.Begin("##ucobp5goldenbahamut")) return;
        Overrides.StartFrom = StartFromSetting.Row("##ucobp5start", Overrides.StartFrom, UcobP5GoldenBahamutParts.All, PartLabels, StartFromTip);
        SettingsGrid.FightOnlyNote();
        SettingsGrid.Row("Exaflare dodge:");
        var dodge = Overrides.ExaflareDodge ?? UcobP5ExaflareDodge.Wall;
        if (SettingsGrid.Option("Wall##ucobp5exadodge", dodge == UcobP5ExaflareDodge.Wall)) Overrides.ExaflareDodge = UcobP5ExaflareDodge.Wall;
        if (SettingsGrid.Option("Middle##ucobp5exadodge", dodge == UcobP5ExaflareDodge.Middle)) Overrides.ExaflareDodge = UcobP5ExaflareDodge.Middle;
        SettingsGrid.Tip("Where the bots wait for each Exaflare's lanes: by the wall they start from, or in the middle.");

        SettingsGrid.Row("Morn Afah 3 tank LB3:");
        var limitBreak = Overrides.TankLimitBreak3ForMornAfah3 ?? true;
        if (SettingsGrid.Option("On##ucobp5ma3lb", limitBreak)) Overrides.TankLimitBreak3ForMornAfah3 = true;
        if (SettingsGrid.Option("Off##ucobp5ma3lb", !limitBreak)) Overrides.TankLimitBreak3ForMornAfah3 = false;
        SettingsGrid.Tip("The main tank's limit break 3 for the third Morn Afah. On, a main tank you play presses its own, and with "
                             + "\"Require tank mitigation\" on you die without one.");
        SettingsGrid.End();
    }
}
