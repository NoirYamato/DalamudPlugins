using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Uwu.P3Titan;

public sealed class UwuP3TitanSettingsWindow
{
    private static readonly string[] PartLabels = ["His landing", "First jump", "Woken Landslide", "Second jump", "Merry-go-round"];
    private static readonly string[] CardinalLabels = ["Auto", "North", "East", "South", "West"];
    private static readonly string[] HealerLabels = ["Auto", "H1", "H2"];
    private static readonly string[] YesNoLabels = ["Auto", "Yes", "No"];
    private static readonly string[] RangedChoices = ["R1", "R2"];
    private static readonly string[] MeleeChoices = ["M1", "M2"];

    public UwuP3TitanStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UwuP3TitanParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MeleeDpsA;

    // Solo, the player's own row sits in this panel beside the shared ones.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.FirstJump = null;
            Overrides.SecondJump = null;
            Overrides.HealerGaol = null;
            if (solo) Overrides.Gaol.Mine = null;
        }
        if (SettingsGrid.Begin("##uwup3titan"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##uwup3start", Overrides.StartFrom, UwuP3TitanParts.All, PartLabels,
                "His landing plays the whole phase. A later start puts Titan, his shrunken floor, the party and Ifrit's light where the phase so far leaves them.");
            SettingsGrid.Section("Rolls");
            Overrides.FirstJump = Combo("First jump:", "##uwup3jump1", Overrides.FirstJump, CardinalLabels,
                "The cardinal Titan jumps to after the first weights.");
            Overrides.SecondJump = Combo("Second jump:", "##uwup3jump2", Overrides.SecondJump, CardinalLabels,
                "The cardinal Titan jumps to after the woken Landslide.");
            Overrides.HealerGaol = Combo("Healer gaol:", "##uwup3healer", Overrides.HealerGaol, HealerLabels,
                "The healer the gaol after the second jump takes.");
            if (solo) DrawGaol();
            SettingsGrid.Section("Strat");
            Overrides.TakesIfritsLight = Pick("Ifrit's light:", "##uwup3ifritlight", Overrides.TakesIfritsLight, RangedChoices,
                "The ranged who walks into Ifrit's light after the landing.");
            Overrides.TakesTitansLight = Pick("Titan's light:", "##uwup3titanlight", Overrides.TakesTitansLight, MeleeChoices,
                "The melee who walks into Titan's light as he falls.");
            Overrides.Automarkers = AutomarkersRow.Draw(Overrides.Automarkers);
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) Overrides.Gaol.Clear();
        if (SettingsGrid.Begin("##uwup3titanplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##uwup3seat", editingSeat);
            DrawGaol();
            SettingsGrid.ForcedRecapRow("Gaols set:", Overrides.Gaol);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private string Your => PerRole.SeatsActive ? "" : "Your ";

    private void DrawGaol()
    {
        SettingsGrid.Row($"{Your}gaol:");
        var current = Overrides.Gaol.Effective(editingSeat);
        var index = current switch { true => 1, false => 2, _ => 0 };
        SettingsGrid.ItemWidth(140);
        var changed = ImGui.Combo("##uwup3gaol", ref index, YesNoLabels, YesNoLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Whether one of the first three Granite Gaols takes this seat (never the main tank).");
        if (changed) Overrides.Gaol.Set(editingSeat, index switch { 1 => true, 2 => false, _ => null });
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

    private static T? Combo<T>(string label, string id, T? current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = current is { } forced ? Convert.ToInt32(forced) + 1 : 0;
        SettingsGrid.ItemWidth(140);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (!changed) return current;
        return index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1);
    }
}
