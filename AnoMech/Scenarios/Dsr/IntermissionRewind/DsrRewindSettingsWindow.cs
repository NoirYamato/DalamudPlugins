using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.IntermissionRewind;

public sealed class DsrRewindSettingsWindow
{
    private static readonly string[] PartLabels = ["Planar Prison", "Haurchefant", "Brightwings", "The spear"];
    private static readonly string[] TankLabels = ["By LPDU's list", "You", "Main tank", "Off tank"];
    private static readonly string[] SideLabels = ["East", "West"];

    public DsrRewindStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        DsrRewindParts.All, PartLabels);

    public void Draw()
    {
        if (SettingsGrid.Begin("##dsrrewind"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##dsrrewindstart", Overrides.StartFrom, DsrRewindParts.All, PartLabels,
                "Planar Prison plays the whole intermission. Haurchefant starts inside the prison as he runs in, Brightwings with the limit break already on him, and the spear at the end of Pure of Heart.");
            SettingsGrid.Section("The party");
            Overrides.LimitBreak = Tank(Overrides.LimitBreak);
            Overrides.GroupOneBaits = Side(Overrides.GroupOneBaits);
            SettingsGrid.End();
        }
        ImGui.TextDisabled("Haurchefant's health and the spear's go down and up on their own, whatever the party does.");
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private static DsrRewindTank? Tank(DsrRewindTank? current)
    {
        SettingsGrid.Row("Tank limit break:");
        var index = current is { } picked ? (int)picked + 1 : 0;
        SettingsGrid.ItemWidth(170);
        var changed = ImGui.Combo("##dsrrewindlimitbreak", ref index, TankLabels, TankLabels.Length);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Who presses the limit break 3 that holds Haurchefant up. LPDU's list goes by the two tanks' jobs: Warrior, Dark Knight, Paladin, Gunbreaker. A bot presses its own; you press yours, before the spear lands.");
        return !changed ? current : index == 0 ? null : (DsrRewindTank)(index - 1);
    }

    private static DsrRewindSide? Side(DsrRewindSide? current)
    {
        SettingsGrid.Row("Group one baits:");
        var index = (int)(current ?? DsrRewindSide.East);
        SettingsGrid.ItemWidth(170);
        var changed = ImGui.Combo("##dsrrewindside", ref index, SideLabels, SideLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Which side of Ser Charibert group one's player of each pair takes; group two takes the other.");
        return !changed ? current : index == 0 ? null : (DsrRewindSide)index;
    }
}
