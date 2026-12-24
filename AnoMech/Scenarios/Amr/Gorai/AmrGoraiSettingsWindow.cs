using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Gorai;

public sealed class AmrGoraiSettingsWindow
{
    private static readonly string[] PartLabels =
        ["The pull", "Thundercall", "Rousing Reincarnation", "Cloud to Ground", "Fighting Spirits", "Malformed Reincarnation", "Last seal"];
    private static readonly string[] BalladLabels = ["Red", "Blue"];
    private static readonly string[] SparkLabels = ["Yes", "No"];
    private static readonly string[] CornerLabels = ["Auto", "North-west", "North-east", "South-west", "South-east"];
    private static readonly string[] SideLabels = ["Auto", "North", "East", "South", "West"];
    private static readonly string[] FirstHandLabels = ["Orange 1, blue 3", "Blue 1, orange 3", "Orange 2, blue 4", "Blue 2, orange 4"];
    private static readonly string[] LastHandLabels = ["2 orange, 1 blue", "3 orange", "3 blue", "2 blue, 1 orange"];
    private static readonly string[] NumberLabels = ["1", "2", "3", "4"];

    private static readonly AmrBallad[] Ballads = Enum.GetValues<AmrBallad>();
    private static readonly AmrSpark[] Sparks = Enum.GetValues<AmrSpark>();

    public AmrGoraiStateOverrides Overrides { get; } = new();

    private const string StartFromTip = "The pull plays the whole fight. A later start puts him in the middle just before that mechanic, "
        + "with the Burns the party still has.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AmrGoraiParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##amrgorai"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##amrgorstart", Overrides.StartFrom, AmrGoraiParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Rolls");
            Overrides.FirstBallad = SettingsGrid.Radios("First ballad:", "##amrgorballad1", Overrides.FirstBallad, Ballads, BalladLabels,
                "Red: the rocks grow and the flames burn wide. Blue: the rocks burn a ring and the flames split in two.");
            Overrides.LoneBall = SettingsGrid.Combo("Healer's ball:", "##amrgorball", Overrides.LoneBall, CornerLabels,
                "Thundercall: the corner whose ball of levin has none beside it.");
            Overrides.Lanes = SettingsGrid.Radios("Cloud to Ground:", "##amrgorlanes", Overrides.Lanes, Enum.GetValues<AmrLanes>(),
                ["West and east", "North and south"], "The walls the four long lanes come from.");
            Overrides.FirstToGoOff = SettingsGrid.Radios("First sparks:", "##amrgorsparks", Overrides.FirstToGoOff, Enum.GetValues<AmrFirstSparks>(),
                ["Spreads", "Stacks"], "Cloud to Ground: which of the seal's two debuffs goes off first.");
            Overrides.OrangeHalf = SettingsGrid.Combo("Orange half:", "##amrgorhalf", Overrides.OrangeHalf, SideLabels,
                "Malformed Reincarnation: the half of the room with the orange towers.");
            Overrides.LastHandsMix = SettingsGrid.Radios("Last hands:", "##amrgormix", Overrides.LastHandsMix, Enum.GetValues<AmrHandsMix>(),
                ["Full mixed", "Half mixed"], "Malformed Reincarnation: everyone has both colours, or only two of you do.");
            Overrides.LastBallad = SettingsGrid.Radios("Last ballad:", "##amrgorballad2", Overrides.LastBallad, Ballads, BalladLabels,
                "The last seal's, always of the other colour than the first.");
            SettingsGrid.Section("Yours");
            SettingsGrid.PlayerRadios("first stack:", "##amrgorstack1", Overrides.FirstSparks, PartyRole.MainTank, Sparks, SparkLabels,
                "First seal: whether you carry one of the two stacks.");
            SettingsGrid.PlayerRadios("first hands:", "##amrgorhands1", Overrides.FirstHands, PartyRole.MainTank, Enum.GetValues<AmrFirstHand>(), FirstHandLabels,
                "Rousing Reincarnation: the two towers you soak.");
            SettingsGrid.PlayerRadios("second stack:", "##amrgorstack2", Overrides.LaterSparks, PartyRole.MainTank, Sparks, SparkLabels,
                "Cloud to Ground: whether you carry one of the two stacks.");
            SettingsGrid.PlayerRadios("number:", "##amrgornumber", Overrides.Numbers, PartyRole.MainTank, Enum.GetValues<AmrNumber>(), NumberLabels,
                "Fighting Spirits: your number.");
            SettingsGrid.PlayerRadios("last hands:", "##amrgorhands2", Overrides.LastHands, PartyRole.MainTank, Enum.GetValues<AmrLastHand>(), LastHandLabels,
                "Malformed Reincarnation: the three towers you soak.");
            SettingsGrid.PlayerRadios("last stack:", "##amrgorstack3", Overrides.LastSparks, PartyRole.MainTank, Sparks, SparkLabels,
                "Last seal: whether you carry one of the two stacks.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void Reset()
    {
        Overrides.FirstBallad = Overrides.LastBallad = null;
        Overrides.LoneBall = null;
        Overrides.Lanes = null;
        Overrides.FirstToGoOff = null;
        Overrides.OrangeHalf = null;
        Overrides.LastHandsMix = null;
        Overrides.FirstSparks.Mine = Overrides.LaterSparks.Mine = Overrides.LastSparks.Mine = null;
        Overrides.FirstHands.Mine = null;
        Overrides.Numbers.Mine = null;
        Overrides.LastHands.Mine = null;
    }
}
