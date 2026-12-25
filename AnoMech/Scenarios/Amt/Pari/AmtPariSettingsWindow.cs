using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amt.Pari;

public sealed class AmtPariSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Wheel of Fireflight", "Four Long Nights", "Pari's Curse", "Spurning Flames", "Doubling", "Charméd Flight"];
    private static readonly string[] ArmLabels = ["Right", "Left"];
    private static readonly string[] HalfLabels = ["Front", "Rear"];
    private static readonly string[] SideLabels = ["West", "East"];
    private static readonly string[] ShareLabels = ["Spread", "Stack"];
    private static readonly string[] WheelShareLabels = ["Spread", "Pairs"];
    private static readonly string[] CornerLabels = ["Auto", "North-west", "North-east", "South-west", "South-east"];
    private static readonly string[] ChangeLabels = ["Second cut", "Third cut", "Fourth cut"];
    private static readonly string[] BaitsLabels = ["Auto", "Near, near, far, far", "Near, far, far, near", "Far, near, near, far", "Far, far, near, near"];
    private static readonly string[] BurningLabels = ["Both spreads", "Stack and one spread"];
    private static readonly string[] CurseLabels = ["Stack", "Nothing", "Spread", "Spread, dry"];
    private static readonly string[] StainsLabels = ["Auto", "North, then east", "North, then west", "South, then east", "South, then west"];
    private static readonly string[] ChainedLabels = ["Tank and healer", "Tank and melee", "Tank and ranged"];
    private static readonly string[] DoublesLabels =
    [
        "Auto", "North and south, right", "North and south, left", "East and west, right", "East and west, left",
        "North and east", "East and south", "South and west", "West and north",
    ];
    private static readonly string[] FlameLabels = ["Marked", "Unmarked"];

    private static readonly AmtArm[] Arms = Enum.GetValues<AmtArm>();
    private static readonly AmtHalf[] Halves = Enum.GetValues<AmtHalf>();
    private static readonly AmtShare[] Shares = Enum.GetValues<AmtShare>();
    private static readonly AmtChange[] Changes = Enum.GetValues<AmtChange>();

    public AmtPariStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The pull plays the whole fight. A later start puts her in the middle just before that mechanic.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AmtPariParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##amtpari"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##amtparistart", Overrides.StartFrom, AmtPariParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Fireflight");
            Overrides.FireflightArm = SettingsGrid.Radios("Glowing arm:", "##amtparifirearm", Overrides.FireflightArm, Arms, ArmLabels,
                "The side of her that burns, on all three carpet rides.");
            Overrides.FireflightSide = SettingsGrid.Radios("Second ride:", "##amtparifireside", Overrides.FireflightSide, Enum.GetValues<AmtSide>(), SideLabels,
                "The wall she turns to from the south. The third ride goes straight across.");
            Overrides.FireflightShare = SettingsGrid.Radios("Ends in:", "##amtparifireshare", Overrides.FireflightShare, Shares, ShareLabels,
                "Four circles or one stack, after Sun Circlet.");
            SettingsGrid.Section("Wheel of Fireflight");
            Overrides.WheelArm = SettingsGrid.Radios("Clones' arm:", "##amtpariwheelarm", Overrides.WheelArm, Arms, ArmLabels, "The arm all four clones raise.");
            Overrides.WheelCorner = SettingsGrid.Combo("Clear corner:", "##amtpariwheelcorner", Overrides.WheelCorner, CornerLabels, "The one corner none of the four cuts reaches.");
            Overrides.WheelShare = SettingsGrid.Radios("Kindling:", "##amtpariwheelshare", Overrides.WheelShare, Shares, WheelShareLabels, "Four circles or two stacks of two.");
            SettingsGrid.Section("Four Long Nights");
            Overrides.NightsArm = SettingsGrid.Radios("Glowing arm:", "##amtparinightarm", Overrides.NightsArm, Arms, ArmLabels, "The arm she cuts with four times.");
            Overrides.NightsFirst = SettingsGrid.Radios("First cut:", "##amtparinightfirst", Overrides.NightsFirst, Halves, HalfLabels, "The half of the floor it covers, as she faces north.");
            Overrides.NightsChange = SettingsGrid.Radios("Changes at the:", "##amtparinightchange", Overrides.NightsChange, Changes, ChangeLabels,
                "The four cuts change once from front to rear, or the other way.");
            Overrides.NightsBaits = SettingsGrid.Combo("Baits:", "##amtparibaits", Overrides.NightsBaits, BaitsLabels, "Whether each bait goes at the nearest to her or the farthest.");
            SettingsGrid.Section("Pari's Curse");
            Overrides.Burning = SettingsGrid.Radios("Burning:", "##amtpariburning", Overrides.Burning, Enum.GetValues<AmtBurning>(), BurningLabels,
                "Who carries the Curse of Immolation, which only the hidden ice puts out.");
            SettingsGrid.PlayerRadios("curse:", "##amtparicurse", Overrides.Curses, PartyRole.MainTank, Enum.GetValues<AmtCurse>(), CurseLabels,
                "Two have to spread, one has the stack and the last goes with it. The dry one doesn't burn when the stack does.");
            Overrides.CurseClone = SettingsGrid.Radios("Clone's arm:", "##amtparicurseclone", Overrides.CurseClone, Arms, ArmLabels,
                "The clone in the north-east burns the north-west half with its right arm, the south-east half with its left.");
            SettingsGrid.Section("Spurning Flames");
            Overrides.Stains = SettingsGrid.Combo("Way round:", "##amtparistains", Overrides.Stains, StainsLabels, "The wall whose middle the first stains leave clear, and the next.");
            Overrides.Chained = SettingsGrid.Radios("Same letter:", "##amtparichained", Overrides.Chained, Enum.GetValues<AmtChained>(), ChainedLabels,
                "The two who get the same letter are chained together, and so are the other two.");
            SettingsGrid.Section("Doubling");
            Overrides.Doubles = SettingsGrid.Combo("First clones:", "##amtparidoubles", Overrides.Doubles, DoublesLabels,
                "The two that move first and their arms. Of two next to each other the first clockwise raises its right arm.");
            SettingsGrid.Section("Charméd Flight");
            SettingsGrid.PlayerRadios("Kindled Flame:", "##amtpariflames", Overrides.Flames, PartyRole.MainTank, Enum.GetValues<AmtFlame>(), FlameLabels,
                "Two of the four are marked, and each needs one of the others.");
            Overrides.CharmedArm = SettingsGrid.Radios("Glowing arm:", "##amtparicharmedarm", Overrides.CharmedArm, Arms, ArmLabels, "The arm she cuts with four times.");
            Overrides.CharmedFirst = SettingsGrid.Radios("First cut:", "##amtparicharmedfirst", Overrides.CharmedFirst, Halves, HalfLabels, "The half of the floor it covers, as she faces north.");
            Overrides.CharmedChange = SettingsGrid.Radios("Changes at the:", "##amtparicharmedchange", Overrides.CharmedChange, Changes, ChangeLabels,
                "The four cuts change once from front to rear, or the other way.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void Reset()
    {
        Overrides.FireflightArm = Overrides.WheelArm = Overrides.NightsArm = Overrides.CharmedArm = Overrides.CurseClone = null;
        Overrides.FireflightSide = null;
        Overrides.FireflightShare = Overrides.WheelShare = null;
        Overrides.WheelCorner = null;
        Overrides.NightsFirst = Overrides.CharmedFirst = null;
        Overrides.NightsChange = Overrides.CharmedChange = null;
        Overrides.NightsBaits = null;
        Overrides.Burning = null;
        Overrides.Curses.Mine = null;
        Overrides.Stains = null;
        Overrides.Chained = null;
        Overrides.Doubles = null;
        Overrides.Flames.Mine = null;
    }
}
