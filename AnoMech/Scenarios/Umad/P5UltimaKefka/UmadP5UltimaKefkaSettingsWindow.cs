using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using static AnoMech.Scenarios.Umad.UmadSettings;

namespace AnoMech.Scenarios.Umad.P5UltimaKefka;

public sealed class UmadP5UltimaKefkaSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Orchestra 1", "Celestriad", "Exaflares", "Orchestra 2", "Forsaken"];
    private static readonly string[] HolyLabels = ["Auto", "First Holy", "Second Holy"];
    private static readonly string[] DebuffLabels = ["Auto", "Fire", "Ice", "Lightning", "None"];
    private static readonly string[] ElementOrderLabels =
    [
        "Auto", "Fire, Ice, Lightning", "Fire, Lightning, Ice", "Ice, Fire, Lightning", "Ice, Lightning, Fire", "Lightning, Fire, Ice",
        "Lightning, Ice, Fire",
    ];
    private static readonly string[] ChoiceLabels = ["Aero (go in)", "Earth (go out)"];
    private static readonly string[] LineLabels = ["1/4, 2/5, 3/6", "1/4, 3/6, 2/5", "2/5, 1/4, 3/6", "2/5, 3/6, 1/4", "3/6, 1/4, 2/5", "3/6, 2/5, 1/4"];
    private static readonly string[] CornerLabels = ["Auto", "NE", "SE", "SW", "NW"];

    public UmadP5UltimaKefkaStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The pull plays the whole phase. Orchestra 1 starts after Flood, Celestriad after Orchestra 1's Fell Forces, Exaflares after "
        + "the second Ultima Repeater, Orchestra 2 after the exaflares, and Forsaken just before its cast.";

    public StartFromPick StartFromPick
        => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UmadP5UltimaKefkaParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (!SettingsGrid.Begin("##umadp5ultimakefka")) return;

        Overrides.StartFrom = StartFromSetting.Row("##umadp5start", Overrides.StartFrom, UmadP5UltimaKefkaParts.All, PartLabels, StartFromTip);
        SettingsGrid.FightOnlyNote();

        SettingsGrid.Section("Flood");
        Overrides.FloodSafeSide = Choose("Safe side:", "##umadp5flood", Overrides.FloodSafeSide, 0, ["N", "E", "S", "W"],
            "The side of Kefka that is safe for the first two waves.");
        Overrides.FloodTurnsClockwise = Either("Then:", "##umadp5turns", Overrides.FloodTurnsClockwise, "Clockwise", "Counter-clockwise",
            "Which way the safe side turns, a quarter after the second wave and one after the third.");

        SettingsGrid.Section("Maddening Orchestra");
        const string holy = "The first Holies fall on three healers and DPS at random. The second fall on the three closest to Kefka, which the bots "
            + "leave to you and two others. A tank gets neither.";
        Overrides.OwnFirstOrchestra = Pick("Your hit, first:", "##umadp5holy1", Overrides.OwnFirstOrchestra, HolyLabels, holy);
        Overrides.OwnSecondOrchestra = Pick("Your hit, second:", "##umadp5holy2", Overrides.OwnSecondOrchestra, HolyLabels, holy);

        SettingsGrid.Section("Celestriad");
        Overrides.OwnDebuff = Pick("Your debuff:", "##umadp5debuff", Overrides.OwnDebuff, DebuffLabels, "Two players get each element and two get none.");
        Overrides.DoubleOrder = Pick("Doubled element:", "##umadp5double", Overrides.DoubleOrder, ElementOrderLabels,
            "Which element lights two towers in each set, in order.");
        Overrides.SectorOrder = Pick("Sectors from NE:", "##umadp5sectors", Overrides.SectorOrder, ElementOrderLabels,
            "Where each element's three towers stand, clockwise from the north-east.");
        Overrides.FixedLitTowers = Either("Lit towers:", "##umadp5lit", Overrides.FixedLitTowers ? true : null, "Middle, and outer two",
            "Random", "Auto lights a random one of an element's three towers, or two of the doubled one's.") ?? false;
        Overrides.FirstChoice = (CatastrophicVariantOverride)(Choose("First Choice:", "##umadp5choice1", Picked((int)Overrides.FirstChoice), 1,
            ChoiceLabels, "Catastrophic Choice with the first set of towers.") ?? 0);
        Overrides.SecondChoice = (CatastrophicVariantOverride)(Choose("Second Choice:", "##umadp5choice2", Picked((int)Overrides.SecondChoice), 1,
            ChoiceLabels, "Catastrophic Choice with the third set of towers.") ?? 0);

        SettingsGrid.Section("Exaflares");
        Overrides.LeftOrder = (ExaFlareOrder)(Choose("Left order:", "##umadp5left", Picked((int)Overrides.LeftOrder), 1, LineLabels,
            "The lines from the north-west, numbered 1 to 6 from the left as you face them.") ?? 0);
        Overrides.RightOrder = (ExaFlareOrder)(Choose("Right order:", "##umadp5right", Picked((int)Overrides.RightOrder), 1, LineLabels,
            "The lines from the north-east, numbered 1 to 6 from the left as you face them.") ?? 0);

        SettingsGrid.Section("Forsaken");
        Overrides.FirstCornerIsSouthEast = Either("First corner:", "##umadp5corner1", Overrides.FirstCornerIsSouthEast, "SE", "SW",
            "The corner that opens with the middle of the floor.");
        Overrides.ThirdCorner = Pick("Third circles' corner:", "##umadp5corner3", Overrides.ThirdCorner, CornerLabels,
            "The corner that opens in the third round; the other two open in the second. Left to the run if it is the first one.");
        Overrides.ThirdEdgeIsClockwise = Either("Third circles' edge:", "##umadp5edge", Overrides.ThirdEdgeIsClockwise, "Clockwise of the party",
            "Counter-clockwise of it", "Which of the two edges beside the party opens with it.");
        SettingsGrid.End();
    }

    private static int? Picked(int option) => option == 0 ? null : option;

    private void Reset()
    {
        Overrides.FloodSafeSide = null;
        Overrides.FloodTurnsClockwise = null;
        Overrides.OwnFirstOrchestra = Overrides.OwnSecondOrchestra = null;
        Overrides.OwnDebuff = null;
        Overrides.DoubleOrder = Overrides.SectorOrder = null;
        Overrides.FixedLitTowers = false;
        Overrides.FirstChoice = Overrides.SecondChoice = CatastrophicVariantOverride.Random;
        Overrides.LeftOrder = Overrides.RightOrder = ExaFlareOrder.Random;
        Overrides.FirstCornerIsSouthEast = Overrides.ThirdEdgeIsClockwise = null;
        Overrides.ThirdCorner = null;
    }
}
