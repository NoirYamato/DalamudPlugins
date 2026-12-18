using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Uwu.P2Ifrit;

public sealed class UwuP2IfritSettingsWindow
{
    private static readonly string[] PartLabels = ["The opening dash", "Infernal Nails", "Second Hellfire", "Woken dashes"];
    private static readonly string[] CardinalLabels = ["Auto", "North", "East", "South", "West"];
    private static readonly string[] NailsLabels = ["Auto", "N + NE close", "E + SE close", "S + SW close", "W + NW close"];
    private static readonly string[] HealerLabels = ["Auto", "H1", "H2"];
    private static readonly string[] BlueLabels = ["Auto", "1st", "2nd", "3rd", "4th"];
    private static readonly string[] YesNoLabels = ["Auto", "Yes", "No"];
    private static readonly string[] SideChoices = ["R1 south-east", "R1 south-west"];

    public UwuP2IfritStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UwuP2IfritParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MeleeDpsA;

    // Solo, the player's own row sits in this panel beside the shared ones.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.OpeningDash = null;
            Overrides.Nails = null;
            Overrides.FirstSearingWind = null;
            Overrides.BlueDash = null;
            if (solo) Overrides.FlamingCrush.Mine = null;
        }
        if (SettingsGrid.Begin("##uwup2ifrit"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##uwup2start", Overrides.StartFrom, UwuP2IfritParts.All, PartLabels,
                "The opening dash plays the whole phase. A later start puts Ifrit, his arena, the party and the Searing Wind where the phase so far leaves them.");
            SettingsGrid.Section("Rolls");
            Overrides.OpeningDash = Combo("Opening dash:", "##uwup2dash", Overrides.OpeningDash, CardinalLabels, 140,
                "The cardinal Ifrit dashes from as the phase opens.");
            Overrides.Nails = Combo("Nails:", "##uwup2nails", Overrides.Nails, NailsLabels, 160,
                "Where the close pair of Infernal Nails stands: the strat's relative north lies between them.");
            Overrides.FirstSearingWind = Combo("First Searing Wind:", "##uwup2wind", Overrides.FirstSearingWind, HealerLabels, 140,
                "The healer the first Inferno Howl marks.");
            Overrides.BlueDash = BlueRow();
            if (solo) DrawFlamingCrush();
            SettingsGrid.Section("Strat");
            Overrides.EruptionSides = Pick("Eruptions:", "##uwup2sides", Overrides.EruptionSides, SideChoices,
                "Which nail R1 baits its Eruptions from at the nails; R2 takes the other.");
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) Overrides.FlamingCrush.Clear();
        if (SettingsGrid.Begin("##uwup2ifritplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##uwup2seat", editingSeat);
            DrawFlamingCrush();
            SettingsGrid.ForcedRecapRow("Crushes set:", Overrides.FlamingCrush);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private string Your => PerRole.SeatsActive ? "" : "Your ";

    private int? BlueRow()
    {
        SettingsGrid.Row("Blue Ifrit:");
        var index = Overrides.BlueDash is { } forced ? forced + 1 : 0;
        SettingsGrid.ItemWidth(140);
        var changed = ImGui.Combo("##uwup2blue", ref index, BlueLabels, BlueLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Which of the four woken dashes is the blue one that leaves a cross.");
        if (!changed) return Overrides.BlueDash;
        return index == 0 ? null : index - 1;
    }

    private void DrawFlamingCrush()
    {
        SettingsGrid.Row($"{Your}Flaming Crush:");
        var current = Overrides.FlamingCrush.Effective(editingSeat);
        var index = current switch { true => 1, false => 2, _ => 0 };
        SettingsGrid.ItemWidth(140);
        var changed = ImGui.Combo("##uwup2crush", ref index, YesNoLabels, YesNoLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Whether a Flaming Crush marks this seat (two non-healers, one each).");
        if (changed) Overrides.FlamingCrush.Set(editingSeat, index switch { 1 => true, 2 => false, _ => null });
    }

    private static T Pick<T>(string label, string id, T current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = Convert.ToInt32(current);
        SettingsGrid.ItemWidth(140);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? (T)Enum.ToObject(typeof(T), index) : current;
    }

    private static T? Combo<T>(string label, string id, T? current, string[] labels, float width, string? tooltip = null) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = current is { } forced ? Convert.ToInt32(forced) + 1 : 0;
        SettingsGrid.ItemWidth(width);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (tooltip is not null && ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (!changed) return current;
        return index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1);
    }
}
