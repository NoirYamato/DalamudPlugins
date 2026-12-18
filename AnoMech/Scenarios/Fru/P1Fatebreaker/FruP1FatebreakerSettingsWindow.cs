using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P1Fatebreaker;

public sealed class FruP1FatebreakerSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Utopian Sky", "Fall of Faith", "Burnt Strike towers"];
    private static readonly string[] ElementLabels = ["Auto", "Fire", "Lightning"];
    private static readonly string[] AxisLabels = ["Auto", "North + South", "Northeast + Southwest", "East + West", "Southeast + Northwest"];
    private static readonly string[] SideLabels = ["Auto", "West", "East"];

    public FruP1FatebreakerStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, FruP1FatebreakerParts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto"))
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
        Overrides.StartFrom = StartFromSetting.Row("##frup1start", Overrides.StartFrom, FruP1FatebreakerParts.All, PartLabels,
            "The pull plays the whole phase. A later start puts Fatebreaker on the tank he has by then, the party on its spots and the Powder Mark Trail or Burnished Glory bleed the phase so far leaves.");
        SettingsGrid.Section("Rolls");
        Overrides.FirstCyclonicBreak = Combo("Cyclonic Break:", "##frup1cyclone", Overrides.FirstCyclonicBreak, ElementLabels,
            "Fatebreaker's own Cyclonic Break: fire pairs, lightning spreads.");
        Overrides.UtopianSky = Combo("Utopian Sky:", "##frup1sky", Overrides.UtopianSky, ElementLabels,
            "Fire stacks both light parties on the healers; lightning spreads everyone.");
        Overrides.SafeAxis = Combo("Safe ends:", "##frup1axis", Overrides.SafeAxis, AxisLabels,
            "The axis whose images keep their swords down, so both its ends stay safe.");
        Overrides.SecondCyclonicBreak = Combo("Image's Cyclonic Break:", "##frup1cyclone2", Overrides.SecondCyclonicBreak, ElementLabels,
            "The middle image's Cyclonic Break.");
        Overrides.TurnOfTheHeavens = Combo("Turn of the Heavens:", "##frup1turn", Overrides.TurnOfTheHeavens, ElementLabels,
            "The north image's element. The small halos are the other one.");
        Overrides.SmallHalos = Combo("Small halos:", "##frup1halos", Overrides.SmallHalos, SideLabels,
            "The side whose halos' Brightfires are small, where both light parties go for Bound of Faith.");
        Overrides.BurntStrike = Combo("Towers' Burnt Strike:", "##frup1burnt", Overrides.BurntStrike, ElementLabels,
            "Fire throws everyone out from his line into the towers; lightning widens the line.");
        Overrides.Towers = Combo("Towers:", "##frup1towers", Overrides.Towers, SideLabels,
            "The side the three towers come up on.");
        SettingsGrid.End();
    }

    private static T? Combo<T>(string label, string id, T? current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = current is { } forced ? Convert.ToInt32(forced) + 1 : 0;
        SettingsGrid.ItemWidth(170);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (!changed) return current;
        return index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1);
    }
}
