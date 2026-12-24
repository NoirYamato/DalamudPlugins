using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ass.Gladiator;

public sealed class AssGladiatorSettingsWindow
{
    private static readonly string[] PartLabels =
        ["The pull", "Curse of the Fallen", "Hateful Visage", "Accursed Visage", "Curse of the Monument", "Last Specters of Might"];
    private static readonly string[] SpecterLabels =
        ["Auto", "West 1, east 2", "West 2, east 1", "West 1, east 3", "West 3, east 1", "West 2, east 3", "West 3, east 2"];
    private static readonly string[] RingLabels = ["Auto", "One glow (8y)", "Two glows (13y)", "Three glows (18y)"];
    private static readonly string[] VisageLabels = ["Auto", "Layout 1", "Layout 2", "Layout 3", "Layout 4"];
    private static readonly string[] AxisLabels = ["Auto", "North and south", "East and west"];

    private const string SpecterTip = "How often each mirage glows; one more glow is a longer run. The two never glow alike.";

    public AssGladiatorStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The pull plays the whole fight. A later start puts the Gladiator in the middle and the party where they stand by then.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AssGladiatorParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##assgladiator"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##assgladstart", Overrides.StartFrom, AssGladiatorParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Rolls");
            Overrides.Specters1 = SettingsGrid.Combo("Specters 1 (north):", "##assgladspecters1", Overrides.Specters1, SpecterLabels, SpecterTip);
            Overrides.Specters2 = SettingsGrid.Combo("Specters 2 (south):", "##assgladspecters2", Overrides.Specters2, SpecterLabels, SpecterTip);
            Overrides.SpreadsFirst = SettingsGrid.Either("First curse:", "##assgladorder", Overrides.SpreadsFirst, "Spreads", "Stack and puddle",
                "Which of Curse of the Fallen's debuffs run out first, between the two hits of Ring of Might.");
            Overrides.Ring = SettingsGrid.Combo("Ring of Might:", "##assgladring", Overrides.Ring, RingLabels, "How far the first ring reaches; the second hits all outside it.");
            Overrides.Hateful = SettingsGrid.Combo("Hateful Visage:", "##assgladhateful", Overrides.Hateful, VisageLabels,
                "Which of the four ways the eight heads come in. The two casts never bring the same.");
            Overrides.Accursed = SettingsGrid.Combo("Accursed Visage:", "##assgladaccursed", Overrides.Accursed, VisageLabels,
                "Which of the four ways the eight heads come in with the Fates out.");
            Overrides.FirstCircles = SettingsGrid.Combo("Sundered Remains:", "##assgladcircles", Overrides.FirstCircles, AxisLabels,
                "Where the first pair of circles goes off after the middle; the pairs turn clockwise from there.");
            Overrides.FirstTowers = SettingsGrid.Combo("First towers:", "##assgladtowers", Overrides.FirstTowers, AxisLabels, "Where the first two towers stand.");
            Overrides.Specters3 = SettingsGrid.Combo("Specters 3 (north):", "##assgladspecters3", Overrides.Specters3, SpecterLabels, SpecterTip);
            Overrides.Specters4 = SettingsGrid.Combo("Specters 4 (south):", "##assgladspecters4", Overrides.Specters4, SpecterLabels, SpecterTip);
            SettingsGrid.Section("Yours");
            SettingsGrid.PlayerRadios("curse:", "##assgladcurse", Overrides.Curse, PartyRole.MainTank,
                [AssCurse.Stack, AssCurse.Puddle, AssCurse.SpreadAlone], ["Stack", "Puddle", "Spread alone"], "Everyone has the spread; the stack never goes to the tank.");
            SettingsGrid.PlayerRadios("Fates:", "##assgladfate", Overrides.Fate, PartyRole.MainTank,
                [AssFate.GildedTwice, AssFate.SilveredTwice, AssFate.OneOfEach], ["Gilded x2", "Silvered x2", "One of each"]);
            SettingsGrid.PlayerRadios("line:", "##assgladline", Overrides.Line, PartyRole.MainTank, [AssLine.First, AssLine.Second], ["First", "Second"],
                "Whose Scream of the Fallen goes off with the first towers.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void Reset()
    {
        Overrides.Specters1 = Overrides.Specters2 = Overrides.Specters3 = Overrides.Specters4 = null;
        Overrides.SpreadsFirst = null;
        Overrides.Ring = null;
        Overrides.Hateful = Overrides.Accursed = null;
        Overrides.FirstCircles = Overrides.FirstTowers = null;
        Overrides.Curse.Mine = null;
        Overrides.Fate.Mine = null;
        Overrides.Line.Mine = null;
    }
}
