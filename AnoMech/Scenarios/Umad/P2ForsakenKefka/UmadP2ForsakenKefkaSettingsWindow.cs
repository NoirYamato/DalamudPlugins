using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;
using static AnoMech.Scenarios.Umad.UmadConstants;
using static AnoMech.Scenarios.Umad.UmadSettings;

namespace AnoMech.Scenarios.Umad.P2ForsakenKefka;

public sealed class UmadP2ForsakenKefkaSettingsWindow
{
    private static readonly string[] PartLabels = ["Pull", "Forsaken", "Trines"];
    private static readonly (string Label, uint? Value)[] LockonLabels =
        [("Auto", null), ("Circle", LockonId.ForsakenChariot), ("Cone", LockonId.ForsakenCone)];
    private static readonly (string Label, PartyRole? Value)[] SupportLabels =
    [
        ("Auto", null), ("MT", PartyRole.MainTank), ("OT", PartyRole.OffTank), ("H1", PartyRole.RegenHealer),
        ("H2", PartyRole.ShieldHealer),
    ];
    private static readonly (string Label, PartyRole? Value)[] DpsLabels =
    [
        ("Auto", null), ("M1", PartyRole.MeleeDpsA), ("M2", PartyRole.MeleeDpsB), ("R1", PartyRole.PhysRangedDps),
        ("R2", PartyRole.CasterDps),
    ];
    private static readonly string[] TrineLabels = ["Auto", "1-1-1", "2-1", "3"];
    private static readonly string[] WingLabels = ["Auto", "Left", "Right"];
    private static readonly string[] TankLabels = ["Auto", "MT", "OT"];

    public UmadP2ForsakenKefkaStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick
        => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UmadP2ForsakenKefkaParts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto")) Reset();
        if (!SettingsGrid.Begin("##umadp2kefka")) return;

        Overrides.StartFrom = StartFromSetting.Row("##umadp2start", Overrides.StartFrom, UmadP2ForsakenKefkaParts.All, PartLabels,
            "Pull plays the whole phase. Forsaken starts just before he casts it, Trines after the Light of Judgment that ends it.");
        SettingsGrid.FightOnlyNote();

        SettingsGrid.Section("Forsaken");
        Overrides.SupportLockon = Choose("Supports:", "##umadp2supports", Overrides.SupportLockon, LockonLabels,
            "What the supports without a stack start with; the DPS get the other.");
        Overrides.SupportStackRole = Choose("Support stack:", "##umadp2supportstack", Overrides.SupportStackRole, SupportLabels,
            "Which support starts with a stack.");
        Overrides.DpsStackRole = Choose("DPS stack:", "##umadp2dpsstack", Overrides.DpsStackRole, DpsLabels,
            "Which DPS starts with a stack.");

        SettingsGrid.Section("Trines");
        Overrides.TrinePattern = Pick("First Trines:", "##umadp2trines", Overrides.TrinePattern, TrineLabels,
            "How the first three lie around the arena: all apart, two side by side, or three side by side.");
        Overrides.Wing = Pick("Glowing wing:", "##umadp2wing", Overrides.Wing, WingLabels,
            "Which of Kefka's wings glows, and so which side of him the half-room cleave takes.");
        Overrides.CloseTank = Pick("Close tank:", "##umadp2close", Overrides.CloseTank, TankLabels,
            "Which tank takes the near Wings of Destruction beside the middle Trine; the other takes the far one at the wall. Auto is the MT.");
        SettingsGrid.End();
    }

    private void Reset()
    {
        Overrides.SupportLockon = null;
        Overrides.SupportStackRole = Overrides.DpsStackRole = null;
        Overrides.TrinePattern = null;
        Overrides.Wing = null;
        Overrides.CloseTank = null;
    }

    private static T? Choose<T>(string label, string id, T? current, (string Label, T? Value)[] choices, string tooltip) where T : struct
    {
        SettingsGrid.Row(label);
        var index = Math.Max(0, Array.FindIndex(choices, choice => Nullable.Equals(choice.Value, current)));
        SettingsGrid.ItemWidth(120);
        if (ImGui.Combo(id, ref index, choices.Select(choice => choice.Label).ToArray(), choices.Length)) current = choices[index].Value;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return current;
    }
}
