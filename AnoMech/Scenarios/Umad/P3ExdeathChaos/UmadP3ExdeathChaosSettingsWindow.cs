using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3LimitCut;
using Dalamud.Bindings.ImGui;
using static AnoMech.Scenarios.Umad.UmadSettings;

namespace AnoMech.Scenarios.Umad.P3ExdeathChaos;

public sealed class UmadP3ExdeathChaosSettingsWindow
{
    private static readonly string[] PartLabels = ["Pull", "Crystals", "Limit Cut", "Black Hole", "Stomp-a-Mole"];
    private static readonly string[] TankLabels = ["Auto", "MT", "OT"];
    private static readonly string[] CornerLabels = ["Auto", "NE", "SE", "SW", "NW"];
    private static readonly string[] ElementLabels = ["Auto", "Fire", "Water"];
    private static readonly string[] OwnElementLabels = ["Auto", "None", "Fire", "Water"];
    private static readonly string[] ImplosionLabels = ["Auto", "Front and back", "Sides"];
    private static readonly string[] WindLabels = ["Auto", "Headwind", "Tailwind"];
    private static readonly string[] SpotLabels = ["S", "SE", "E", "NE", "N", "NW", "W", "SW"];
    private static readonly string[] PlanLabels = ["Auto", "MT invulns both", "OT invulns both", "Share, MT first", "Share, OT first"];

    public UmadP3ExdeathChaosStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick
        => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UmadP3ExdeathChaosParts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto")) Reset();
        if (!SettingsGrid.Begin("##umadp3exdeathchaos")) return;

        Overrides.StartFrom = StartFromSetting.Row("##umadp3start", Overrides.StartFrom, UmadP3ExdeathChaosParts.All, PartLabels,
            "Pull plays the whole phase. Crystals starts just before Bowels of Agony, Limit Cut with your wind on you and the bosses at "
            + "the wind crystal, Black Hole just before the second Decisive Battle, and Stomp-a-Mole after the last black holes.");
        SettingsGrid.FightOnlyNote();

        SettingsGrid.Section("Crystals");
        Overrides.ExdeathTank = Pick("Exdeath's tank:", "##umadp3tank", Overrides.ExdeathTank, TankLabels,
            "Who has Exdeath until the second Decisive Battle, when the tanks trade. Auto is the MT, or the OT if only the MT plays a paladin.");
        Overrides.WindCrystal = Pick("Wind crystal:", "##umadp3wind", Overrides.WindCrystal, CornerLabels,
            "Which corner the wind crystal takes, the party's north until Limit Cut.");
        Overrides.FirstElement = Pick("First element:", "##umadp3first", Overrides.FirstElement, ElementLabels,
            "Which element runs out first, 19 s after Bowels of Agony; the other has 46 s.");
        Overrides.OwnElement = Pick("Your element:", "##umadp3own", Overrides.OwnElement, OwnElementLabels,
            "One support and one DPS get each element.");
        Overrides.Implosion = Pick("Implosion:", "##umadp3implosion", Overrides.Implosion, ImplosionLabels,
            "Which cones of Chaos's first Implosion go off first.");

        SettingsGrid.Section("Limit Cut");
        Overrides.FirstClone = Choose("First clone:", "##umadp3clone", Overrides.FirstClone, 0, SpotLabels,
            "Where the first Kefka clone appears.");
        Overrides.Clockwise = Choose("Clone order:", "##umadp3order", Overrides.Clockwise is { } clockwise ? clockwise ? 0 : 1 : null, 0,
            ["Clockwise", "Counter-clockwise"], "Which way round the clones appear; they charge the other way round.") is { } way ? way == 0 : null;
        Overrides.UmbraBait = (PartyRole?)Choose("Umbra Smash bait:", "##umadp3bait", (int?)Overrides.UmbraBait, 0, Seats(),
            "Who the bots send out for Chaos's jump. Auto is R1.");
        Overrides.OwnNumber = Choose("Your number:", "##umadp3number", Overrides.OwnNumber, 1, ["1", "2", "3", "4", "5", "6", "7", "8"],
            "Your Limit Cut number.");
        Overrides.OwnWind = Pick("Your wind:", "##umadp3ownwind", Overrides.OwnWind, WindLabels,
            "Which wind Bowels of Agony gives you.");
        Overrides.LimitCutThunder = Pick("Thunder III after it:", "##umadp3lcthunder", Overrides.LimitCutThunder, PlanLabels,
            "Who takes the two busters after the charges. Auto has Exdeath's tank take both under their invulnerability.");

        SettingsGrid.Section("Black Hole");
        Overrides.OwnLine = Choose("Your line:", "##umadp3line", Overrides.OwnLine, 1, ["First", "Second", "Third"],
            "Your place in line for the black holes' tethers.");
        Overrides.OwnAccretion = Choose("Your Accretion:", "##umadp3accretion", Overrides.OwnAccretion is { } has ? has ? 0 : 1 : null, 0,
            ["Yes", "No"], "One healer and one DPS get it, never one who is third in line, nor a tank.") is { } gets ? gets == 0 : null;
        Overrides.FirstBlackHoleThunder = Pick("First Thunder III:", "##umadp3thunder1", Overrides.FirstBlackHoleThunder, PlanLabels,
            "Who takes the two busters after the first black holes. Auto has Exdeath's tank of then take both under their invulnerability.");
        Overrides.SecondBlackHoleThunder = Pick("Second Thunder III:", "##umadp3thunder2", Overrides.SecondBlackHoleThunder, PlanLabels,
            "Who takes the two busters before the third black holes. Auto shares them, Exdeath's tank first.");
        SettingsGrid.End();
    }

    private void Reset()
    {
        Overrides.ExdeathTank = null;
        Overrides.WindCrystal = null;
        Overrides.FirstElement = null;
        Overrides.OwnElement = null;
        Overrides.Implosion = null;
        Overrides.FirstClone = Overrides.OwnNumber = Overrides.OwnLine = null;
        Overrides.Clockwise = Overrides.OwnAccretion = null;
        Overrides.UmbraBait = null;
        Overrides.OwnWind = null;
        Overrides.LimitCutThunder = Overrides.FirstBlackHoleThunder = Overrides.SecondBlackHoleThunder = null;
    }

    private static string[] Seats() => PerRole.All.Select(SettingsGrid.RoleLabel).ToArray();

    // `labels` name the values from `first` on.
    private static int? Choose(string label, string id, int? current, int first, string[] labels, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = current is { } picked ? Math.Clamp(picked - first + 1, 0, labels.Length) : 0;
        SettingsGrid.ItemWidth(120);
        string[] choices = ["Auto", .. labels];
        if (ImGui.Combo(id, ref index, choices, choices.Length)) current = index == 0 ? null : index - 1 + first;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return current;
    }
}
