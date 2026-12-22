using System;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Umad.P1Kefka;

public sealed class UmadP1KefkaSettingsWindow
{
    private static readonly string[] PartLabels = ["Pull", "Graven Image 1", "Graven Image 2", "Tele-trouncing"];
    private static readonly string[] RoleLabels = ["Auto", "Supports", "DPS"];
    private static readonly string[] OrbLabels = ["Auto", "True", "Fake"];
    private static readonly string[] FireLabels = ["Auto", "Stack", "Spread"];
    private static readonly string[] HalfLabels = ["Auto", "West", "East"];
    private static readonly string[] GazeLabels = ["Auto", "Look away", "Look at it"];

    public UmadP1KefkaStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UmadP1KefkaParts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto")) Reset();
        if (!SettingsGrid.Begin("##umadp1kefka")) return;

        Overrides.StartFrom = StartFromSetting.Row("##umadp1start", Overrides.StartFrom, UmadP1KefkaParts.All, PartLabels,
            "Pull plays the whole phase. The others start just before Kefka casts that Graven Image, or Tele-trouncing, with him on the tank who has him by then and Double-Trouble Trap already on whoever carries it.");
        SettingsGrid.FightOnlyNote();

        SettingsGrid.Section("Graven Image 1");
        Overrides.PulseWave = Pick("Pulse Wave on:", "##umadp1pulse", Overrides.PulseWave, RoleLabels,
            "Whom the statue tethers and throws back.");
        Overrides.FirstIceOrb = Pick("First ice:", "##umadp1ice1", Overrides.FirstIceOrb, OrbLabels, IceTooltip);
        Overrides.FirstFireOrb = Pick("First fire:", "##umadp1fireorb1", Overrides.FirstFireOrb, OrbLabels,
            "True does what the markers show, fake the other of stack and spread.");
        Overrides.FirstFire = Pick("First fire is a:", "##umadp1fire1", Overrides.FirstFire, FireLabels, FireTooltip);
        Overrides.SecondIceOrb = Pick("Second ice:", "##umadp1ice2", Overrides.SecondIceOrb, OrbLabels, IceTooltip);
        Overrides.SecondThunderOrb = Pick("Second thunder:", "##umadp1thunder2", Overrides.SecondThunderOrb, OrbLabels, ThunderTooltip);

        SettingsGrid.Section("Graven Image 2");
        Overrides.ThirdIceOrb = Pick("Third ice:", "##umadp1ice3", Overrides.ThirdIceOrb, OrbLabels, IceTooltip);
        Overrides.FirstMeteors = Pick("First spreads on:", "##umadp1meteors1", Overrides.FirstMeteors, RoleLabels, MeteorTooltip);
        Overrides.FirstCleave = Pick("First cleave:", "##umadp1cleave1", Overrides.FirstCleave, HalfLabels, CleaveTooltip);
        Overrides.SecondMeteors = Pick("Second spreads on:", "##umadp1meteors2", Overrides.SecondMeteors, RoleLabels, MeteorTooltip);
        Overrides.SecondCleave = Pick("Second cleave:", "##umadp1cleave2", Overrides.SecondCleave, HalfLabels, CleaveTooltip);

        SettingsGrid.Section("Tele-trouncing");
        Overrides.DifferentArrows = Pick("Two directions on:", "##umadp1arrows", Overrides.DifferentArrows, RoleLabels,
            "Who gets two different Tele-portents each; the others get the same one twice.");
        Overrides.Confused = Pick("Confused:", "##umadp1confused", Overrides.Confused, RoleLabels,
            "Who is confused; the others fall asleep.");
        var gaze = Overrides.GazeInverted is { } inverted ? (inverted ? GazePick.Toward : GazePick.Away) : (GazePick?)null;
        gaze = Pick("Gaze:", "##umadp1gaze", gaze, GazeLabels, "Which way the last Graven Image has to be faced.");
        Overrides.GazeInverted = gaze is { } way ? way == GazePick.Toward : null;
        Overrides.LastFireOrb = Pick("Last fire:", "##umadp1fireorb2", Overrides.LastFireOrb, OrbLabels,
            "True does what the markers show, fake the other of stack and spread.");
        Overrides.LastFire = Pick("Last fire is a:", "##umadp1fire2", Overrides.LastFire, FireLabels, FireTooltip);
        Overrides.LastThunderOrb = Pick("Last thunder:", "##umadp1thunder3", Overrides.LastThunderOrb, OrbLabels, ThunderTooltip);
        SettingsGrid.End();
    }

    private const string IceTooltip = "True goes off where the ground shows it, fake on the other two quarters.";
    private const string ThunderTooltip = "True goes off where the ground shows it, fake on the strips between.";
    private const string FireTooltip = "What it does in the end, whatever the markers show.";
    private const string MeteorTooltip = "Whom the right statue's Vitrophyres take; the others get the left one's stacks, which leave the puddles.";
    private const string CleaveTooltip = "Which half of the arena goes.";

    private enum GazePick { Away, Toward }

    private void Reset()
    {
        Overrides.PulseWave = Overrides.FirstMeteors = Overrides.SecondMeteors = null;
        Overrides.DifferentArrows = Overrides.Confused = null;
        Overrides.FirstIceOrb = Overrides.SecondIceOrb = Overrides.ThirdIceOrb = null;
        Overrides.FirstFireOrb = Overrides.LastFireOrb = Overrides.SecondThunderOrb = Overrides.LastThunderOrb = null;
        Overrides.FirstFire = Overrides.LastFire = null;
        Overrides.FirstCleave = Overrides.SecondCleave = null;
        Overrides.GazeInverted = null;
    }

    // `labels` starts with Auto, then the enum's values in order.
    private static T? Pick<T>(string label, string id, T? current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = current is { } picked ? Convert.ToInt32(picked) + 1 : 0;
        SettingsGrid.ItemWidth(120);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1) : current;
    }
}
