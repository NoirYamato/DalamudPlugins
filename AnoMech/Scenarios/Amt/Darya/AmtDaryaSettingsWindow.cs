using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amt.Darya;

public sealed class AmtDaryaSettingsWindow
{
    private static readonly string[] PartLabels =
        ["The pull", "Alluring Order", "Ceaseless Current", "Sunken Treasure", "Aqua Spear", "Echoed Reprise", "Sea Shackles"];
    private static readonly string[] WallLabels = ["Auto", "North", "East", "South", "West"];
    private static readonly string[] CornerLabels = ["Auto", "North-west", "North-east", "South-east", "South-west"];
    private static readonly string[] FreeCornerLabels =
        ["Auto", "Both north", "Both east", "Both south", "Both west", "North-west, south-east", "North-east, south-west"];
    private static readonly string[] LaneLabels = ["Outer", "Inner", "Middle"];
    private static readonly string[] ArrowLabels = ["Forward", "Back", "Left", "Right"];
    private static readonly string[] YesNo = ["Yes", "No"];

    private static readonly AmtDaryaArrow[] Arrows = Enum.GetValues<AmtDaryaArrow>();
    private static readonly AmtDaryaMark[] Marks = Enum.GetValues<AmtDaryaMark>();
    private static readonly AmtDaryaLanes[] Lanes = Enum.GetValues<AmtDaryaLanes>();

    public AmtDaryaStateOverrides Overrides { get; } = new();

    private const string StartFromTip = "The pull plays the whole fight. A later start puts her in the middle just before that mechanic; at Echoed "
        + "Reprise it lays the deadly tiles out and shows once more the order to remember.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AmtDaryaParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##amtdarya"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##amtdaryastart", Overrides.StartFrom, AmtDaryaParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Rolls");
            Overrides.FirstWave = SettingsGrid.Radios("First wave:", "##amtdaryawave", Overrides.FirstWave, Enum.GetValues<AmtDaryaWaveKind>(), ["Lanes", "Cones"],
                "The first Echoed Serenade: what the first of the four animals does.");
            Overrides.FreeCorners = SettingsGrid.Combo("Free corners:", "##amtdaryafree", Overrides.FreeCorners, FreeCornerLabels,
                "Swimming in the Air: the two corners with no puddle.");
            Overrides.WallsStartAt = SettingsGrid.Combo("Walls from:", "##amtdaryawalls", Overrides.WallsStartAt, CornerLabels,
                "Ceaseless Current: the corner the two walls of water start from.");
            Overrides.WallsCones = SettingsGrid.Radios("First cones:", "##amtdaryacones", Overrides.WallsCones, Enum.GetValues<AmtDaryaAxis>(),
                ["North, south", "East, west"], "Ceaseless Current: which two cones of Surging Current go first.");
            Overrides.CrackedBubble = SettingsGrid.Combo("Cracked bubble:", "##amtdaryacracked", Overrides.CrackedBubble, WallLabels,
                "The first Sunken Treasure: the bubble that bursts first.");
            Overrides.SecondCallsLanes = SettingsGrid.Radios("Serenade's first lanes:", "##amtdaryalanes2", Overrides.SecondCallsLanes, Lanes, LaneLabels,
                "The Echoed Serenade among Aqua Spear's tiles: the lanes that go first. Outer, inner and middle always follow one another.");
            Overrides.ThirdCallsLanes = SettingsGrid.Radios("Reprise's first lanes:", "##amtdaryalanes3", Overrides.ThirdCallsLanes, Lanes, LaneLabels,
                "Echoed Reprise: the lanes that go first. The animals keep the Serenade's order, on other lanes.");
            Overrides.FirstBubbles = SettingsGrid.Combo("First bubbles:", "##amtdaryabubbles", Overrides.FirstBubbles, WallLabels,
                "The second Sunken Treasure: the side whose two bubbles burst first.");
            SettingsGrid.Section("Yours");
            SettingsGrid.PlayerRadios("first arrow:", "##amtdaryaarrow1", Overrides.FirstArrow, PartyRole.MainTank, Arrows, ArrowLabels,
                "The first Alluring Order: the way you march from where you look.");
            SettingsGrid.PlayerRadios("first Tidalspout:", "##amtdaryamark1", Overrides.FirstMark, PartyRole.MainTank, Marks, YesNo,
                "The first Alluring Order: whether you carry one of the two stacks.");
            SettingsGrid.PlayerRadios("second arrow:", "##amtdaryaarrow2", Overrides.SecondArrow, PartyRole.MainTank, Arrows, ArrowLabels,
                "The second Alluring Order: the way you march from where you look.");
            SettingsGrid.PlayerRadios("second Tidalspout:", "##amtdaryamark2", Overrides.SecondMark, PartyRole.MainTank, Marks, YesNo,
                "The second Alluring Order: whether you carry one of the two stacks.");
            SettingsGrid.PlayerRadios("shackles:", "##amtdaryashackle", Overrides.Shackle, PartyRole.MainTank, Enum.GetValues<AmtDaryaShackle>(),
                ["Near Shore", "Far Shore"], "Sea Shackles: Near Shore's two have to stay apart, Far Shore's two together.");
            SettingsGrid.PlayerRadios("last Hydrobullet:", "##amtdaryamark3", Overrides.LastMark, PartyRole.MainTank, Marks, YesNo,
                "Sea Shackles: whether you are one of the two who take a Hydrobullet.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void Reset()
    {
        Overrides.FirstWave = null;
        Overrides.FreeCorners = null;
        Overrides.WallsStartAt = null;
        Overrides.WallsCones = null;
        Overrides.CrackedBubble = Overrides.FirstBubbles = null;
        Overrides.SecondCallsLanes = Overrides.ThirdCallsLanes = null;
        Overrides.FirstArrow.Mine = Overrides.SecondArrow.Mine = null;
        Overrides.FirstMark.Mine = Overrides.SecondMark.Mine = Overrides.LastMark.Mine = null;
        Overrides.Shackle.Mine = null;
    }
}
