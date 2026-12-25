using System;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amt.Swordmaster;

public sealed class AmtSwordmasterSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Echoes", "Lava", "Third Quartering", "Plummets", "Large swords"];
    private static readonly string[] MarkLabels = ["1", "2", "Prey", "None"];
    private static readonly string[] TaskLabels = ["Line", "Tether"];
    private static readonly string[] AxisLabels = ["North and south", "East and west"];
    private static readonly string[] CornerLabels = ["North, west", "North, east", "South, west", "South, east"];
    private static readonly string[] AnyCornerLabels = ["Auto", "North-west", "North-east", "South-west", "South-east"];
    private static readonly string[] SideLabels = ["East", "West", "South", "North"];
    private static readonly string[] AnySideLabels = ["Auto", .. SideLabels];
    private static readonly string[] BondLabels = ["With the healer", "With the melee", "With the ranged"];

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly string[] SeatLabels = [.. Seats.Select(role => SettingsGrid.RoleLabel(role, PartySeats.Light))];
    private static readonly AmtSide[] Sides = Enum.GetValues<AmtSide>();
    private static readonly AmtAxis[] Axes = Enum.GetValues<AmtAxis>();

    public AmtSwordmasterStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The pull plays the whole fight. A later start goes straight to the first echoes, to the lava as it is about to rise, to the third Malefic Quartering "
        + "over the lava with Silent Heat still in the cubbies, to the rocks as the lava is about to sink, or to the last Malefic Quartering with two rocks up.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AmtSwordmasterParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##amtsword"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##amtswordstart", Overrides.StartFrom, AmtSwordmasterParts.All, PartLabels, StartFromTip);

            SettingsGrid.Section("Near and Far from Heaven");
            Overrides.FirstHeavenIsNear = Near("First:", "##amtswordnear1", Overrides.FirstHeavenIsNear);
            Overrides.FirstHeavenIsShared = Shared("First jump:", "##amtswordjump1", Overrides.FirstHeavenIsShared);
            Marks("first mark:", "##amtswordmark1", Overrides.FirstMarks);
            Overrides.SecondHeavenIsNear = Near("Second:", "##amtswordnear2", Overrides.SecondHeavenIsNear);
            Overrides.SecondHeavenIsShared = Shared("Second jump:", "##amtswordjump2", Overrides.SecondHeavenIsShared);
            Marks("second mark:", "##amtswordmark2", Overrides.SecondMarks);
            Overrides.ThirdHeavenIsNear = Near("Third:", "##amtswordnear3", Overrides.ThirdHeavenIsNear);
            Overrides.ThirdHeavenIsShared = Shared("Third jump:", "##amtswordjump3", Overrides.ThirdHeavenIsShared);
            Marks("third mark:", "##amtswordmark3", Overrides.ThirdMarks);

            SettingsGrid.Section("First Malefic Quartering");
            SettingsGrid.PlayerRadios("open side:", "##amtswordhole1", Overrides.FirstHole, PartyRole.MainTank, Sides, SideLabels,
                "Two of you have one side open and two the one across from it.");
            SettingsGrid.PlayerRadios("task:", "##amtswordtask1", Overrides.FirstTask, PartyRole.MainTank, Enum.GetValues<AmtFirstTask>(), TaskLabels,
                "One of each two has a line and a tether, and the other takes the tether off it.");

            SettingsGrid.Section("Echoes and wounds");
            Overrides.FirstEcho = SettingsGrid.Radios("First echo:", "##amtswordecho", Overrides.FirstEcho, Enum.GetValues<AmtEcho>(), ["Orbit", "Eight"],
                "Orbit is a ring round each Echoing Hush, Eight a star of eight arms. The second time is always Eight.");
            Overrides.LastWounds = SettingsGrid.Combo("Last wounds:", "##amtswordwounds", Overrides.LastWounds, AnySideLabels,
                "The side the last three Waiting Wounds go off on. The first three run across the middle and the next lie on the other side.");

            SettingsGrid.Section("Maw of the Wolf");
            Overrides.FirstMawAt = Maw("First at:", "##amtswordmaw1", Overrides.FirstMawAt);
            Overrides.SecondMawAt = Maw("Second at:", "##amtswordmaw2", Overrides.SecondMawAt);

            SettingsGrid.Section("Second Malefic Quartering");
            SettingsGrid.PlayerRadios("open sides:", "##amtswordhole2", Overrides.SecondHoles, PartyRole.MainTank, Axes, AxisLabels, "Two of you have each two sides.");
            SettingsGrid.PlayerRadios("line from:", "##amtswordline2", Overrides.SecondLine, PartyRole.MainTank, Sides, SideLabels, "One line comes from each wall.");
            Overrides.SecondCones = Cones("##amtswordcones2", Overrides.SecondCones);

            SettingsGrid.Section("Third Malefic Quartering");
            SettingsGrid.PlayerRadios("open sides:", "##amtswordhole3", Overrides.ThirdHoles, PartyRole.MainTank, Enum.GetValues<AmtCorner>(), CornerLabels,
                "Each of you has two sides next to each other open, no two the same.");
            SettingsGrid.PlayerRadios("side left open:", "##amtswordkept", Overrides.KeptHole, PartyRole.MainTank, Sides, SideLabels,
                "The one of the two that Malefic Portent leaves.");
            Overrides.ThirdCones = Cones("##amtswordcones3", Overrides.ThirdCones);

            SettingsGrid.Section("Rocks and bonds");
            Overrides.PlummetAt = SettingsGrid.Combo("Largest rock:", "##amtswordplummet", Overrides.PlummetAt, AnyCornerLabels,
                "The corner it falls in. The one across from it is safe.");
            Overrides.RocksRunNorthWestToSouthEast = SettingsGrid.Either("Two rocks:", "##amtswordrocks", Overrides.RocksRunNorthWestToSouthEast,
                "North-west, south-east", "North-east, south-west", "Where the two rocks that stay come down.");
            Overrides.Bonds = SettingsGrid.Radios("Tank bound:", "##amtswordbonds", Overrides.Bonds, Enum.GetValues<AmtBonds>(), BondLabels,
                "Whom Steelsbreath Bonds binds the tank to. The other two are bound to each other.");

            SettingsGrid.Section("Last Malefic Quartering");
            SettingsGrid.PlayerRadios("open side:", "##amtswordhole4", Overrides.LastHole, PartyRole.MainTank, Sides, SideLabels, "Each of you has one side open, no two the same.");
            Overrides.LastCones = Cones("##amtswordcones4", Overrides.LastCones);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private static bool? Near(string label, string id, bool? now) => SettingsGrid.Either(label, id, now, "Near", "Far",
        "Near sends the circle first and the ring after it, Far the ring first.");

    private static bool? Shared(string label, string id, bool? now) => SettingsGrid.Either(label, id, now, "Two swords", "One sword",
        "Two swords over his head and two of you share his jump, one and the Prey takes it alone.");

    private static void Marks(string label, string id, PerRoleSetting<AmtMark> setting) => SettingsGrid.PlayerRadios(label, id, setting, PartyRole.MainTank,
        Enum.GetValues<AmtMark>(), MarkLabels, "The number over your head, or the Prey he jumps on.");

    private static PartyRole? Maw(string label, string id, PartyRole? now) => SettingsGrid.Radios(label, id, now, Seats, SeatLabels,
        "Whom he turns to as its bar begins. He bites everywhere in front of him.");

    private static AmtAxis? Cones(string id, AmtAxis? now) => SettingsGrid.Radios("First cones:", id, now, Axes, AxisLabels, "The way his first two cones go. The next two go the other way.");

    private void Reset()
    {
        Overrides.FirstHeavenIsNear = Overrides.SecondHeavenIsNear = Overrides.ThirdHeavenIsNear = null;
        Overrides.FirstHeavenIsShared = Overrides.SecondHeavenIsShared = Overrides.ThirdHeavenIsShared = null;
        Overrides.FirstMarks.Mine = Overrides.SecondMarks.Mine = Overrides.ThirdMarks.Mine = null;
        Overrides.FirstHole.Mine = Overrides.SecondLine.Mine = Overrides.KeptHole.Mine = Overrides.LastHole.Mine = null;
        Overrides.FirstTask.Mine = null;
        Overrides.FirstEcho = null;
        Overrides.LastWounds = null;
        Overrides.FirstMawAt = Overrides.SecondMawAt = null;
        Overrides.SecondHoles.Mine = null;
        Overrides.SecondCones = Overrides.ThirdCones = Overrides.LastCones = null;
        Overrides.ThirdHoles.Mine = null;
        Overrides.PlummetAt = null;
        Overrides.RocksRunNorthWestToSouthEast = null;
        Overrides.Bonds = null;
    }
}
