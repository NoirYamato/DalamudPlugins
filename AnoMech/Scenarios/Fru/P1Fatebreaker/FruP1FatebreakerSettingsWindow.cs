
namespace AnoMech.Scenarios.Fru.P1Fatebreaker;

public sealed class FruP1FatebreakerSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Utopian Sky", "Fall of Faith", "Burnt Strike towers"];
    private static readonly string[] ElementLabels = ["Auto", "Fire", "Lightning"];
    private static readonly string[] AxisLabels = ["Auto", "North + South", "Northeast + Southwest", "East + West", "Southeast + Northwest"];
    private static readonly string[] SideLabels = ["Auto", "West", "East"];

    public FruP1FatebreakerStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The pull plays the whole phase. A later start puts Fatebreaker on the tank he has by then, the party on its spots and the Powder Mark Trail or Burnished Glory bleed the phase so far leaves.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, FruP1FatebreakerParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset())
        {
            Overrides.FirstCyclonicBreak = null;
            Overrides.UtopianSky = null;
            Overrides.SafeAxis = null;
            Overrides.SecondCyclonicBreak = null;
            Overrides.TurnOfTheHeavens = null;
            Overrides.SmallHalos = null;
            Overrides.BurntStrike = null;
            Overrides.Towers = null;
        }
        if (!SettingsGrid.Begin("##frup1fatebreaker")) return;
        Overrides.StartFrom = StartFromSetting.Row("##frup1start", Overrides.StartFrom, FruP1FatebreakerParts.All, PartLabels, StartFromTip);
        SettingsGrid.Section("Rolls");
        Overrides.FirstCyclonicBreak = SettingsGrid.Combo("Cyclonic Break:", "##frup1cyclone", Overrides.FirstCyclonicBreak, ElementLabels,
            "Fatebreaker's own Cyclonic Break: fire pairs, lightning spreads.");
        Overrides.UtopianSky = SettingsGrid.Combo("Utopian Sky:", "##frup1sky", Overrides.UtopianSky, ElementLabels,
            "Fire stacks both light parties on the healers; lightning spreads everyone.");
        Overrides.SafeAxis = SettingsGrid.Combo("Safe ends:", "##frup1axis", Overrides.SafeAxis, AxisLabels,
            "The axis whose images keep their swords down, so both its ends stay safe.");
        Overrides.SecondCyclonicBreak = SettingsGrid.Combo("Image's Cyclonic Break:", "##frup1cyclone2", Overrides.SecondCyclonicBreak, ElementLabels,
            "The middle image's Cyclonic Break.");
        Overrides.TurnOfTheHeavens = SettingsGrid.Combo("Turn of the Heavens:", "##frup1turn", Overrides.TurnOfTheHeavens, ElementLabels,
            "The north image's element. The small halos are the other one.");
        Overrides.SmallHalos = SettingsGrid.Combo("Small halos:", "##frup1halos", Overrides.SmallHalos, SideLabels,
            "The side whose halos' Brightfires are small, where both light parties go for Bound of Faith.");
        Overrides.BurntStrike = SettingsGrid.Combo("Towers' Burnt Strike:", "##frup1burnt", Overrides.BurntStrike, ElementLabels,
            "Fire throws everyone out from his line into the towers; lightning widens the line.");
        Overrides.Towers = SettingsGrid.Combo("Towers:", "##frup1towers", Overrides.Towers, SideLabels,
            "The side the three towers come up on.");
        SettingsGrid.End();
    }
}
