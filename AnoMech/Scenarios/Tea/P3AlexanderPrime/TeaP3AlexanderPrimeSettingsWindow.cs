using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

public sealed class TeaP3AlexanderPrimeSettingsWindow
{
    private static readonly string[] PartLabels = ["Temporal Stasis", "Inception", "Wormhole", "Divine Judgment"];
    private static readonly string[] StasisDebuffLabels = ["Auto", "House Arrest", "Restraining Order", "Aggravated Assault", "Nothing"];
    private static readonly string[] RobotSideLabels = ["Auto", "West", "East"];
    private static readonly string[] InceptionSideLabels = ["Auto", "North", "South"];
    private static readonly string[] InceptionDebuffLabels = ["Auto", "Restraining Order", "Shared Sentence", "Aggravated Assault", "Nothing"];
    private static readonly string[] WormholeBruteJusticeLabels = ["Auto", "NW (4/1)", "NE (3/2)"];
    private static readonly string[] WormholePairLabels = ["Auto", "WNW + ESE", "WSW + ENE"];
    private static readonly string[] NumberLabels = ["Auto", "1", "2", "3", "4", "5", "6", "7", "8"];
    private static readonly string[] YesNoLabels = ["Auto", "Yes", "No"];

    public TeaP3AlexanderPrimeStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, TeaP3AlexanderPrimeParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own rows sit in this panel beside the shared ones.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.BruteJusticeOn = null;
            Overrides.AlexanderPrimeForInception = null;
            Overrides.BruteJusticeForWormhole = null;
            Overrides.Wormholes = null;
            if (solo)
            {
                Overrides.StasisDebuff.Mine = null;
                Overrides.Plasmasphere.Mine = null;
                Overrides.InceptionDebuff.Mine = null;
                Overrides.LimitCutNumber.Mine = null;
                Overrides.Enumeration.Mine = null;
            }
        }
        if (SettingsGrid.Begin("##teap3ap"))
        {
            DrawStartFrom();
            SettingsGrid.Section("Temporal Stasis");
            if (solo) DrawStasisDebuff();
            Overrides.BruteJusticeOn = Combo("Brute Justice:", "##teap3apstasisbj", Overrides.BruteJusticeOn, RobotSideLabels, 140,
                "The side Brute Justice shows on; Cruise Chaser takes the other.");
            SettingsGrid.Section("Inception");
            Overrides.AlexanderPrimeForInception = Combo("Alexander Prime:", "##teap3apinceptionside", Overrides.AlexanderPrimeForInception,
                InceptionSideLabels, 140, "The side of the arena he stands on for Inception.");
            if (solo)
            {
                DrawPlasmasphere();
                DrawInceptionDebuff();
            }
            SettingsGrid.Section("Wormhole");
            Overrides.BruteJusticeForWormhole = Combo("Brute Justice:", "##teap3apwormholebj", Overrides.BruteJusticeForWormhole,
                WormholeBruteJusticeLabels, 140);
            Overrides.Wormholes = Combo("Wormholes:", "##teap3apwormholes", Overrides.Wormholes, WormholePairLabels, 140);
            if (solo)
            {
                DrawLimitCutNumber();
                DrawEnumeration();
            }
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.StasisDebuff.Clear();
            Overrides.Plasmasphere.Clear();
            Overrides.InceptionDebuff.Clear();
            Overrides.LimitCutNumber.Clear();
            Overrides.Enumeration.Clear();
        }
        if (SettingsGrid.Begin("##teap3applayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##teap3apseat", editingSeat);
            DrawStasisDebuff();
            DrawPlasmasphere();
            DrawInceptionDebuff();
            DrawLimitCutNumber();
            DrawEnumeration();
            SettingsGrid.ForcedRecapRow("Stasis set:", Overrides.StasisDebuff);
            SettingsGrid.ForcedRecapRow("Plasmaspheres set:", Overrides.Plasmasphere);
            SettingsGrid.ForcedRecapRow("Inception set:", Overrides.InceptionDebuff);
            SettingsGrid.ForcedRecapRow("Numbers set:", Overrides.LimitCutNumber);
            SettingsGrid.ForcedRecapRow("Enumerations set:", Overrides.Enumeration);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private string Your => PerRole.SeatsActive ? "" : "Your ";

    private void DrawStasisDebuff()
        => Overrides.StasisDebuff.Set(editingSeat, Combo($"{Your}Stasis debuff:", "##teap3apstasisdebuff",
            Overrides.StasisDebuff.Effective(editingSeat), StasisDebuffLabels, 160, "The future Temporal Stasis deals this seat."));

    private void DrawPlasmasphere()
        => Overrides.Plasmasphere.Set(editingSeat, YesNo($"{Your}Plasmasphere:", "##teap3aporb", Overrides.Plasmasphere.Effective(editingSeat),
            "Whether Inception tethers a Plasmasphere to this seat; one without drops a crystal."));

    private void DrawInceptionDebuff()
        => Overrides.InceptionDebuff.Set(editingSeat, Combo($"{Your}Inception debuff:", "##teap3apinceptiondebuff",
            Overrides.InceptionDebuff.Effective(editingSeat), InceptionDebuffLabels, 160,
            "Restraining Order goes on a tank and a damage dealer, Shared Sentence and Aggravated Assault on damage dealers."));

    private void DrawLimitCutNumber()
    {
        SettingsGrid.Row($"{Your}Wormhole number:");
        var number = Overrides.LimitCutNumber.Effective(editingSeat) ?? 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teap3apnumber", ref number, NumberLabels, NumberLabels.Length))
            Overrides.LimitCutNumber.Set(editingSeat, number == 0 ? null : number);
    }

    private void DrawEnumeration()
        => Overrides.Enumeration.Set(editingSeat, YesNo($"{Your}Enumeration (DPS):", "##teap3apenumeration", Overrides.Enumeration.Effective(editingSeat),
            "Whether Wormhole's Enumeration marks this seat."));

    private static bool? YesNo(string label, string id, bool? current, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = current switch { true => 1, false => 2, _ => 0 };
        SettingsGrid.ItemWidth(140);
        var changed = ImGui.Combo(id, ref index, YesNoLabels, YesNoLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (!changed) return current;
        return index switch { 1 => true, 2 => false, _ => null };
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

    private void DrawStartFrom()
        => Overrides.StartFrom = StartFromSetting.Row("##teap3apstart", Overrides.StartFrom, TeaP3AlexanderPrimeParts.All, PartLabels,
            "Temporal Stasis plays the whole phase. A later start puts Alexander Prime on the tank the last Provoke left him on and the party on its spots where that part begins; Divine Judgment starts at Mega Holy, before Summon Alexander.");
}
