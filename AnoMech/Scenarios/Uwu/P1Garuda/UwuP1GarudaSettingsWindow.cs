using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Uwu.P1Garuda;

public sealed class UwuP1GarudaSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Mistral Shriek", "Suparna and Chirada", "Mesohigh", "Woken Garuda"];
    private static readonly string[] HealerLabels = ["Auto", "H1", "H2"];
    private static readonly string[] SisterLabels = ["Auto", "North + East", "North + South", "North + West", "East + South", "East + West", "South + West"];
    private static readonly string[] YesNoLabels = ["Auto", "Yes", "No"];
    private static readonly string[] MeleeChoices = ["M1", "M2"];
    private static readonly string[] HealerChoices = ["H1", "H2"];

    public UwuP1GarudaStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UwuP1GarudaParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.RegenHealer;

    // Solo, the player's own row sits in this panel beside the shared ones.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.MistralSongHealer = null;
            Overrides.Sisters = null;
            if (solo) Overrides.SistersMistralSong.Mine = null;
        }
        if (SettingsGrid.Begin("##uwup1garuda"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##uwup1start", Overrides.StartFrom, UwuP1GarudaParts.All, PartLabels,
                "The pull plays the whole phase. A later start puts Garuda, her plumes and sisters, the party and their Thermal Lows where the phase so far leaves them.");
            SettingsGrid.Section("Rolls");
            Overrides.MistralSongHealer = Combo("Mistral Song:", "##uwup1song", Overrides.MistralSongHealer, HealerLabels, 140,
                "The healer Garuda's opening Mistral Song marks.");
            Overrides.Sisters = Combo("Sisters:", "##uwup1sisters", Overrides.Sisters, SisterLabels, 160,
                "The two cardinals Suparna and Chirada sing from.");
            if (solo) DrawSistersMistralSong();
            SettingsGrid.Section("Strat");
            Overrides.CleansesFirst = Pick("Cleanses first:", "##uwup1cleanse", Overrides.CleansesFirst, MeleeChoices,
                "The melee who takes its two Thermal Low into the bubble first; the other waits for a heal.");
            Overrides.TakesTheLight = Pick("Garuda's light:", "##uwup1light", Overrides.TakesTheLight, HealerChoices,
                "The healer who walks into the light Garuda leaves as she falls.");
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) Overrides.SistersMistralSong.Clear();
        if (SettingsGrid.Begin("##uwup1garudaplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##uwup1seat", editingSeat);
            DrawSistersMistralSong();
            SettingsGrid.ForcedRecapRow("Songs set:", Overrides.SistersMistralSong);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private string Your => PerRole.SeatsActive ? "" : "Your ";

    private void DrawSistersMistralSong()
    {
        SettingsGrid.Row($"{Your}Sisters' song:");
        var current = Overrides.SistersMistralSong.Effective(editingSeat);
        var index = current switch { true => 1, false => 2, _ => 0 };
        SettingsGrid.ItemWidth(140);
        var changed = ImGui.Combo("##uwup1sistersong", ref index, YesNoLabels, YesNoLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Whether a sister's Mistral Song marks this seat (two non-tanks).");
        if (changed) Overrides.SistersMistralSong.Set(editingSeat, index switch { 1 => true, 2 => false, _ => null });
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
