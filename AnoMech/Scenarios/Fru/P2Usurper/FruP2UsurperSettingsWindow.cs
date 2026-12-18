using System;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P2LightRampant;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P2Usurper;

public sealed class FruP2UsurperSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Diamond Dust", "Mirror, Mirror", "Light Rampant", "Crystals"];
    private static readonly string[] OctantLabels = ["Auto", "N", "NE", "E", "SE", "S", "SW", "W", "NW"];
    private static readonly string[] IcicleLabels = ["Auto", "N/S", "NE/SW", "E/W", "SE/NW"];
    private static readonly string[] RedMirrorLabels =
        ["Auto", "Either side of blue", "Quarter clockwise + opposite", "Opposite + quarter counterclockwise", "Both clockwise", "Both counterclockwise"];
    private static readonly string[] BanishLabels = ["Auto", "Pairs", "Spread"];

    public FruP2UsurperStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, FruP2UsurperParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (!SettingsGrid.Begin("##frup2usurper")) return;
        Overrides.StartFrom = StartFromSetting.Row("##frup2start", Overrides.StartFrom, FruP2UsurperParts.All, PartLabels,
            "The pull plays the whole phase. A later start puts the Usurper on the main tank (turned to light from Mirror, Mirror on), the party on its spots, the slap's vulnerability on the main tank (Diamond Dust) or Light Rampant's four Lightsteeped stacks on everyone (Crystals).");
        SettingsGrid.Section("Diamond Dust");
        Overrides.Axe = Either("Kick:", "##frup2kick", Overrides.Axe, "Axe (out)", "Scythe (in)",
            "The oracle's reflection's opening kick, which its voice line names.");
        Overrides.Stillness = Either("Twin:", "##frup2twin", Overrides.Stillness, "Stillness", "Silence",
            "Stillness cleaves the front first, Silence the back.");
        Overrides.SupportsMarked = Either("Frigid Stone:", "##frup2stone", Overrides.SupportsMarked, "Supports", "DPS",
            "Who carries the Frigid Stone markers; the others bait the House of Light.");
        Overrides.FirstIcicle = Index("First icicles:", "##frup2icicle", Overrides.FirstIcicle, IcicleLabels,
            "The axis the first icicles fall on.");
        Overrides.ReflectionOctant = Index("Reflection:", "##frup2reflection", Overrides.ReflectionOctant, OctantLabels,
            "Where the oracle's reflection stands for Sinbound Holy and the Twin cleaves.");
        Overrides.GazeOctant = Index("Gaze:", "##frup2gaze", Overrides.GazeOctant, OctantLabels,
            "Where the Usurper stands for Shining Armor.");
        SettingsGrid.Section("Mirror, Mirror");
        Overrides.BlueMirror = Index("Blue mirror:", "##frup2blue", Overrides.BlueMirror, OctantLabels,
            "The blue mirror kicks with the Usurper, who stands opposite it.");
        Overrides.RedMirrors = Pick<FruP2RedMirrors>("Red mirrors:", "##frup2red", Overrides.RedMirrors, RedMirrorLabels,
            "Where the two red mirrors stand from the blue one, a quarter apart.");
        Overrides.FirstBanish = Pick<FruP2Banish>("Banish III:", "##frup2banish1", Overrides.FirstBanish, BanishLabels,
            "Pairs on the supports or the DPS, or a spread on everyone.");
        SettingsGrid.Section("Light Rampant");
        if (!PerRole.SeatsActive) DrawDuty();
        Overrides.NorthOrbsFirst = Either("First orbs:", "##frup2orbs", Overrides.NorthOrbsFirst, "North", "South",
            "The side whose three orbs burst first.");
        Overrides.SecondBanish = Pick<FruP2Banish>("Banish III:", "##frup2banish2", Overrides.SecondBanish, BanishLabels,
            "Light Rampant's own Banish III.");
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) Overrides.Duty.Clear();
        if (SettingsGrid.Begin("##frup2usurperplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##frup2seat", editingSeat);
            DrawDuty();
            SettingsGrid.ForcedRecapRow("Duties set:", Overrides.Duty);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    // Solo's own pick only: a host's seat assignments are kept apart.
    private void ResetAll()
    {
        Overrides.Axe = null;
        Overrides.Stillness = null;
        Overrides.SupportsMarked = null;
        Overrides.FirstIcicle = null;
        Overrides.ReflectionOctant = null;
        Overrides.GazeOctant = null;
        Overrides.BlueMirror = null;
        Overrides.RedMirrors = null;
        Overrides.FirstBanish = null;
        Overrides.NorthOrbsFirst = null;
        Overrides.SecondBanish = null;
        Overrides.Duty.Mine = null;
    }

    private void DrawDuty()
    {
        var v = Overrides.Duty.Effective(editingSeat);
        SettingsGrid.PlayerRow("Light Rampant:");
        if (ImGui.RadioButton("Auto##frup2duty", v == null)) Overrides.Duty.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Tether##frup2duty", v == LightRampantDuty.Tether)) Overrides.Duty.Set(editingSeat, LightRampantDuty.Tether);
        ImGui.SameLine();
        if (ImGui.RadioButton("Bait##frup2duty", v == LightRampantDuty.Bait)) Overrides.Duty.Set(editingSeat, LightRampantDuty.Bait);
    }

    private static bool? Either(string label, string id, bool? current, string yes, string no, string tooltip)
    {
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto{id}", current == null)) current = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{yes}{id}", current == true)) current = true;
        ImGui.SameLine();
        if (ImGui.RadioButton($"{no}{id}", current == false)) current = false;
        return current;
    }

    private static int? Index(string label, string id, int? current, string[] labels, string tooltip)
    {
        SettingsGrid.Row(label);
        var selected = (current ?? -1) + 1;
        SettingsGrid.ItemWidth(140);
        var changed = ImGui.Combo(id, ref selected, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? (selected == 0 ? null : selected - 1) : current;
    }

    private static T? Pick<T>(string label, string id, T? current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = current is { } forced ? Convert.ToInt32(forced) + 1 : 0;
        SettingsGrid.ItemWidth(200);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (!changed) return current;
        return index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1);
    }
}
