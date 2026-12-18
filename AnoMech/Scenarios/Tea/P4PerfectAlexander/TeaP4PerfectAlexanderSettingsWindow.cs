using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

public sealed class TeaP4PerfectAlexanderSettingsWindow
{
    private static readonly string[] PartLabels = ["The Final Word", "Fate Calibration alpha", "Fate Calibration beta", "Almighty Judgment", "Temporal Prison"];
    private static readonly string[] FinalWordLabels = ["Auto", "Light beacon", "Light follower", "Dark beacon", "Dark follower"];
    private static readonly string[] OrderLabels = ["Auto", "Motion", "Stillness"];
    private static readonly string[] OpticalSightLabels = ["Auto", "Spread", "Stack"];
    private static readonly string[] YesNoLabels = ["Auto", "Yes", "No"];
    private static readonly string[] AlphaRoleLabels = ["Auto", "Defamation", "Shared Sentence", "Aggravated Assault", "Nothing"];
    private static readonly string[] SafeCloneLabels = ["Auto", "North-north-west", "North-north-east"];
    private static readonly string[] BetaRoleLabels =
    [
        "Auto", "Light beacon", "Light long", "Light short", "Light Shared Sentence",
        "Dark beacon", "Dark long", "Dark short", "Dark nothing",
    ];
    private static readonly string[] RadiantSideLabels = ["Auto", "West", "South", "East"];

    public TeaP4PerfectAlexanderStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, TeaP4PerfectAlexanderParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.FirstOrder = null;
            Overrides.FirstOpticalSight = null;
            Overrides.AlphaFirst = null;
            Overrides.AlphaSecond = null;
            Overrides.AlphaSafeClone = null;
            Overrides.BetaOpticalSight = null;
            Overrides.BetaRadiantSacrament = null;
            if (solo)
            {
                Overrides.FinalWord.Mine = null;
                Overrides.StackMarker.Mine = null;
                Overrides.AlphaRole.Mine = null;
                Overrides.BetaRole.Mine = null;
            }
        }
        if (SettingsGrid.Begin("##teap4"))
        {
            DrawStartFrom();
            SettingsGrid.Section("The Final Word");
            if (solo) DrawFinalWord();
            Overrides.FirstOrder = Combo("First order:", "##teap4firstorder", Overrides.FirstOrder, OrderLabels, 140,
                "Which of Ordained Motion and Stillness the Final Word's first order is; the second is the other.");
            Overrides.FirstOpticalSight = Combo("First Optical Sight:", "##teap4firstsight", Overrides.FirstOpticalSight, OpticalSightLabels, 140,
                "Which of the spread and the stack comes first; the second is the other.");
            if (solo) DrawStackMarker();
            SettingsGrid.Section("Fate Calibration alpha");
            if (solo) DrawAlphaRole();
            Overrides.AlphaFirst = Combo("First order:", "##teap4alphafirst", Overrides.AlphaFirst, OrderLabels, 140);
            Overrides.AlphaSecond = Combo("Second order:", "##teap4alphasecond", Overrides.AlphaSecond, OrderLabels, 140);
            Overrides.AlphaSafeClone = Combo("Safe clone:", "##teap4safeclone", Overrides.AlphaSafeClone, SafeCloneLabels, 160,
                "The north clone whose cross does not fire.");
            SettingsGrid.Section("Fate Calibration beta");
            if (solo) DrawBetaRole();
            Overrides.BetaOpticalSight = Combo("Optical Sight:", "##teap4betasight", Overrides.BetaOpticalSight, OpticalSightLabels, 140);
            Overrides.BetaRadiantSacrament = Combo("Radiant Sacrament:", "##teap4radiant", Overrides.BetaRadiantSacrament, RadiantSideLabels, 140,
                "The side of the arena Radiant Sacrament goes off on.");
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.FinalWord.Clear();
            Overrides.StackMarker.Clear();
            Overrides.AlphaRole.Clear();
            Overrides.BetaRole.Clear();
        }
        if (SettingsGrid.Begin("##teap4players"))
        {
            editingSeat = SettingsGrid.SeatRow("##teap4seat", editingSeat);
            DrawFinalWord();
            DrawStackMarker();
            DrawAlphaRole();
            DrawBetaRole();
            SettingsGrid.ForcedRecapRow("Final Word set:", Overrides.FinalWord);
            SettingsGrid.ForcedRecapRow("Stack marker set:", Overrides.StackMarker);
            SettingsGrid.ForcedRecapRow("Alpha set:", Overrides.AlphaRole);
            SettingsGrid.ForcedRecapRow("Beta set:", Overrides.BetaRole);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawFinalWord()
        => Overrides.FinalWord.Set(editingSeat, Combo(PerRole.SeatsActive ? "Final Word:" : "Your Final Word:", "##teap4finalword",
            Overrides.FinalWord.Effective(editingSeat), FinalWordLabels, 160));

    private void DrawStackMarker()
    {
        var marked = Overrides.StackMarker.Effective(editingSeat) switch { true => 1, false => 2, _ => 0 };
        SettingsGrid.Row(PerRole.SeatsActive ? "Stack marker:" : "Your stack marker:");
        SettingsGrid.ItemWidth(100);
        if (ImGui.Combo("##teap4stackmarker", ref marked, YesNoLabels, YesNoLabels.Length))
            Overrides.StackMarker.Set(editingSeat, marked switch { 1 => true, 2 => false, _ => null });
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Whether the stack's Optical Sight marks this seat.");
    }

    private void DrawAlphaRole()
        => Overrides.AlphaRole.Set(editingSeat, Combo(PerRole.SeatsActive ? "Alpha role:" : "Your alpha role:", "##teap4alpharole",
            Overrides.AlphaRole.Effective(editingSeat), AlphaRoleLabels, 180));

    private void DrawBetaRole()
        => Overrides.BetaRole.Set(editingSeat, Combo(PerRole.SeatsActive ? "Beta role:" : "Your beta role:", "##teap4betarole",
            Overrides.BetaRole.Effective(editingSeat), BetaRoleLabels, 180));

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
        => Overrides.StartFrom = StartFromSetting.Row("##teap4start", Overrides.StartFrom, TeaP4PerfectAlexanderParts.All, PartLabels,
            "The Final Word plays the whole phase. A later start puts Perfect Alexander on the tank the last Provoke left him on and the party on its spots where that part begins, with what the phase so far leaves; Almighty Judgment starts at the busters before it.");
}
