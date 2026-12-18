using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

public sealed class UwuP4UltimaSettingsWindow
{
    private static readonly string[] PartLabels = ["Beyond Limits", "Ultimate Predation", "Ultimate Annihilation", "Ultimate Suppression", "Aetheric Boom"];
    private static readonly string[] CornerLabels = ["Auto", "North-east", "South-east", "South-west", "North-west"];
    private static readonly string[] CardinalLabels = ["Auto", "North", "East", "South", "West"];
    private static readonly string[] HealerChoices = ["H1", "H2"];
    private static readonly string[] RangedChoices = ["R1", "R2"];
    private static readonly string[] MeleeChoices = ["M1", "M2"];
    private static readonly string[] TankChoices = ["MT", "OT"];
    private static readonly string[] SideLabels = ["Auto", "West", "East"];
    private static readonly string[] HealerLabels = ["Auto", "H1", "H2"];
    private static readonly string[] DutyLabels = ["Auto", "Light Pillar", "Mistral Song", "Eruption", "Gaol"];
    private static readonly string[] LineupChoices = ["H1 H2 M1 M2 R1 R2", "H1 H2 R1 R2 M1 M2", "M1 M2 R1 R2 H1 H2", "R1 R2 M1 M2 H1 H2"];
    private static readonly string[] RouletteLabels = ["Auto", "Garuda, Ifrit, Titan", "Ifrit, Garuda, Titan", "Titan, Ifrit, Garuda"];

    public UwuP4UltimaStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UwuP4Parts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.GarudaCorner = null;
            Overrides.UltimaCorner = null;
            Overrides.IfritCorner = null;
            Overrides.TitanCardinal = null;
            Overrides.AnnihilationTitan = null;
            Overrides.SearingWind = null;
            Overrides.YourSuppressionDuty = null;
            Overrides.Roulette = null;
        }
        if (SettingsGrid.Begin("##uwup4ultima"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##uwup4start", Overrides.StartFrom, UwuP4Parts.All, PartLabels,
                "Beyond Limits plays the whole phase. A later start puts Ultima, the party and their statuses where the phase so far leaves them.");
            SettingsGrid.Section("Ultimate Predation");
            Overrides.GarudaCorner = Combo("Garuda:", "##uwup4garuda", Overrides.GarudaCorner, CornerLabels,
                "The corner Garuda stands in, 3 y off the middle.");
            Overrides.UltimaCorner = Combo("Ultima:", "##uwup4ultimacorner", Overrides.UltimaCorner, CornerLabels,
                "The corner Ultima vents from.");
            Overrides.IfritCorner = Combo("Ifrit:", "##uwup4ifrit", Overrides.IfritCorner, CornerLabels,
                "The corner Ifrit dashes from; never Ultima's.");
            Overrides.TitanCardinal = Combo("Titan:", "##uwup4titan", Overrides.TitanCardinal, CardinalLabels,
                "The wall Titan sends his Landslides from.");
            SettingsGrid.Section("Ultimate Annihilation");
            Overrides.AnnihilationTitan = Combo("Titan:", "##uwup4annihilationtitan", Overrides.AnnihilationTitan, SideLabels,
                "The south corner Titan stands in; Ifrit takes the other.");
            Overrides.SearingWind = Combo("Searing Wind:", "##uwup4searingwind", Overrides.SearingWind, HealerLabels,
                "The healer Inferno Howl gives Searing Wind to.");
            SettingsGrid.Section("Ultimate Suppression");
            Overrides.YourSuppressionDuty = Combo("Your duty:", "##uwup4duty", Overrides.YourSuppressionDuty, DutyLabels,
                "Your own duty; a tank's seat has none.");
            SettingsGrid.Section("Primal Roulette");
            Overrides.Roulette = Combo("Order:", "##uwup4roulette", Overrides.Roulette, RouletteLabels,
                "The order Ultima calls the primals in after Aetheric Boom.");
            SettingsGrid.Section("Strat");
            Overrides.TakesGarudasLight = Pick("Garuda's light:", "##uwup4garudalight", Overrides.TakesGarudasLight, HealerChoices,
                "The healer holding Garuda's light, who presses the healer limit break 3.");
            Overrides.TakesIfritsLight = Pick("Ifrit's light:", "##uwup4ifritlight", Overrides.TakesIfritsLight, RangedChoices,
                "The ranged holding Ifrit's light, who presses the caster limit break 3.");
            Overrides.TakesTitansLight = Pick("Titan's light:", "##uwup4titanlight", Overrides.TakesTitansLight, MeleeChoices,
                "The melee holding Titan's light, who presses the melee limit break 3.");
            Overrides.AnnihilationMelee = Pick("Annihilation melee:", "##uwup4annihilationmelee", Overrides.AnnihilationMelee, MeleeChoices,
                "The melee who pops the first two orbs in Ultimate Annihilation with the tanks.");
            Overrides.TankLimitBreak = Pick("Tank limit break 3:", "##uwup4tanklb", Overrides.TankLimitBreak, TankChoices,
                "The tank who presses limit break 3 for both of Ultima's Ultimas.");
            Overrides.SuppressionLineup = Pick("Suppression lineup:", "##uwup4lineup", Overrides.SuppressionLineup, LineupChoices,
                "The order the six non-tanks line up in along the north-west wall in Ultimate Suppression, west to north.");
            SettingsGrid.End();
        }
    }

    private static T Pick<T>(string label, string id, T current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = Convert.ToInt32(current);
        SettingsGrid.ItemWidth(160);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? (T)Enum.ToObject(typeof(T), index) : current;
    }

    private static T? Combo<T>(string label, string id, T? current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = current is { } forced ? Convert.ToInt32(forced) + 1 : 0;
        SettingsGrid.ItemWidth(160);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (!changed) return current;
        return index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1);
    }
}
