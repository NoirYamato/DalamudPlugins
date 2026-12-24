
namespace AnoMech.Scenarios.Dsr.IntermissionRewind;

public sealed class DsrRewindSettingsWindow
{
    private static readonly string[] PartLabels = ["Planar Prison", "Haurchefant", "Brightwings", "The spear"];
    private static readonly string[] TankLabels = ["By LPDU's list", "You", "Main tank", "Off tank"];
    private static readonly string[] SideLabels = ["East", "West"];

    public DsrRewindStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "Planar Prison plays the whole intermission. Haurchefant starts inside the prison as he runs in, Brightwings with the limit break already on him, and the spear at the end of Pure of Heart.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        DsrRewindParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Begin("##dsrrewind"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##dsrrewindstart", Overrides.StartFrom, DsrRewindParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("The party");
            Overrides.LimitBreak = SettingsGrid.Combo("Tank limit break:", "##dsrrewindlimitbreak", Overrides.LimitBreak, TankLabels,
                "Who presses the limit break 3 that holds Haurchefant up. LPDU's list goes by the two tanks' jobs: Warrior, Dark Knight, Paladin, Gunbreaker. A bot presses its own; you press yours, before the spear lands.");
            Overrides.GroupOneBaits = Side(Overrides.GroupOneBaits);
            SettingsGrid.End();
        }
        SettingsGrid.Note("Haurchefant's health and the spear's go down and up on their own, whatever the party does.");
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private static DsrRewindSide? Side(DsrRewindSide? current)
    {
        SettingsGrid.Row("Group one baits:");
        var index = (int)(current ?? DsrRewindSide.East);
        var changed = SettingsGrid.Pick("##dsrrewindside", ref index, SideLabels);
        SettingsGrid.Tip("Which side of Ser Charibert group one's player of each pair takes; group two takes the other.");
        return !changed ? current : index == 0 ? null : (DsrRewindSide)index;
    }
}
