using AnoMech.Scenarios.Umad.P4KefkaSays;
using Dalamud.Bindings.ImGui;
using static AnoMech.Scenarios.Umad.UmadSettings;

namespace AnoMech.Scenarios.Umad.P4KefkaSaysPhase;

public sealed class UmadP4KefkaSaysPhaseSettingsWindow
{
    private static readonly string[] PartLabels = ["Pull", "Flood of Naught"];
    private static readonly string[] CrossesLabels =
    [
        "Auto", "Short bomb and shriek, lightning", "Short bomb and shriek, water", "Long bomb, lightning", "Long bomb, water",
        "Lightning, long bomb and shriek", "Lightning, short bomb", "Water, long bomb and shriek", "Water, short bomb",
    ];
    private static readonly string[] FloodLabels =
        ["Auto", "White Wound, Beyond Death", "White Wound, Allagan Field", "Black Wound, Beyond Death", "Black Wound, Allagan Field"];
    private static readonly string[] SpotLabels = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    public UmadP4KefkaSaysPhaseStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick
        => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UmadP4KefkaSaysPhaseParts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto")) Reset();
        if (!SettingsGrid.Begin("##umadp4kefkasays")) return;

        Overrides.StartFrom = StartFromSetting.Row("##umadp4start", Overrides.StartFrom, UmadP4KefkaSaysPhaseParts.All, PartLabels,
            "Pull plays the whole phase. Flood of Naught starts as the third Grand Cross gives its debuffs, with the others already "
            + "on you and the party's calls in chat.");
        SettingsGrid.FightOnlyNote();
        Overrides.Automarkers = AutomarkersRow.Draw(Overrides.Automarkers);
        DrawPartyCalls();

        SettingsGrid.Section("Grand Cross");
        Overrides.ExdeathCast1Real = RealOrFake("First Grand Cross:", "##umadp4ex1", Overrides.ExdeathCast1Real);
        DrawSecondCross();
        Overrides.ExdeathCast3Real = RealOrFake("Third Grand Cross:", "##umadp4ex3", Overrides.ExdeathCast3Real);
        Overrides.FirstCrossShort = Either("First elements:", "##umadp4short", Overrides.FirstCrossShort, "First Grand Cross's", "Second Grand Cross's",
            "Whose lightning and water run out first.");
        Overrides.OwnCrosses = Pick("Your debuffs:", "##umadp4own", Overrides.OwnCrosses, CrossesLabels,
            "What the first two Grand Crosses give you, in order.");

        SettingsGrid.Section("Chaos");
        Overrides.InfernoFirst = Either("First cast:", "##umadp4chaos", Overrides.InfernoFirst, "Inferno", "Tsunami",
            "Inferno's fire always runs out first, whichever he casts first.");
        Overrides.ChaosCast1Real = RealOrFake("First cast is:", "##umadp4chaos1", Overrides.ChaosCast1Real);
        Overrides.ChaosCast2Real = RealOrFake("Second cast is:", "##umadp4chaos2", Overrides.ChaosCast2Real);

        SettingsGrid.Section("Flood of Naught");
        Overrides.OwnFlood = Pick("Your debuffs:", "##umadp4flood", Overrides.OwnFlood, FloodLabels, "What the third Grand Cross gives you.");
        Overrides.ExdeathCast4Real = RealOrFake("Flood of Naught:", "##umadp4ex4", Overrides.ExdeathCast4Real);
        Overrides.FloodSpot = Choose("Neo Exdeath:", "##umadp4spot", Overrides.FloodSpot, 0, SpotLabels, "Where he comes to cast it.");
        Overrides.WhiteOnTheLeft = Either("White light:", "##umadp4side", Overrides.WhiteOnTheLeft, "Left", "Right",
            "Where White Antilight truly falls as you look at him; a fake Flood shows it on the other side.");

        SettingsGrid.Section("Mana Charge");
        Overrides.ThunderReal = RealOrFake("Thrumming Thunder III:", "##umadp4thunder", Overrides.ThunderReal);
        Overrides.BlizzardReal = RealOrFake("Blizzard III Blowout:", "##umadp4ice", Overrides.BlizzardReal);
        Overrides.ReleaseKeepsThunder = RealOrFake("Release, thunder:", "##umadp4keepthunder", Overrides.ReleaseKeepsThunder);
        Overrides.ReleaseKeepsBlizzard = RealOrFake("Release, ice:", "##umadp4keepice", Overrides.ReleaseKeepsBlizzard);
        SettingsGrid.End();
    }

    private static bool? RealOrFake(string label, string id, bool? current)
        => Either(label, id, current, "Real", "Fake", "Whether it does what it says.");

    private void DrawSecondCross()
    {
        var picked = Choose("Second Grand Cross:", "##umadp4ex2", Overrides.ExdeathCast2 == ExdeathCast2Mode.Auto ? null : (int)Overrides.ExdeathCast2, 1,
            ["Real", "Fake", "Opposite to the first"], "Whether it does what it says.");
        Overrides.ExdeathCast2 = (ExdeathCast2Mode)(picked ?? 0);
    }

    private void DrawPartyCalls()
    {
        SettingsGrid.Row("Party calls:");
        if (ImGui.RadioButton("On##umadp4calls", Overrides.PartyCalls)) Overrides.PartyCalls = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Off##umadp4calls", !Overrides.PartyCalls)) Overrides.PartyCalls = false;
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("The LPDU macros in chat: the gazes, the fire and water, the lightning and ice, and your own bomb. A later start always shows them.");
    }

    private void Reset()
    {
        Overrides.ExdeathCast1Real = Overrides.ExdeathCast3Real = Overrides.ExdeathCast4Real = null;
        Overrides.ExdeathCast2 = ExdeathCast2Mode.Auto;
        Overrides.ChaosCast1Real = Overrides.ChaosCast2Real = Overrides.InfernoFirst = Overrides.FirstCrossShort = null;
        Overrides.OwnCrosses = null;
        Overrides.OwnFlood = null;
        Overrides.FloodSpot = null;
        Overrides.WhiteOnTheLeft = null;
        Overrides.ThunderReal = Overrides.BlizzardReal = Overrides.ReleaseKeepsThunder = Overrides.ReleaseKeepsBlizzard = null;
    }
}
