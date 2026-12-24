using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ass.ZelessGah;

public sealed class AssZelessGahSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "First brand", "Second brand", "Third brand", "Fourth brand", "Fifth brand"];
    private static readonly string[] ArrowLabels = ["Orange", "Blue"];
    private static readonly string[] SideBallLabels = ["Auto", "Both to the middle", "South one to the wall", "North one to the wall"];
    private static readonly string[] StrikeLabels = ["First", "Second", "No"];
    private static readonly string[] NumberLabels = ["1", "2", "3", "4"];
    private static readonly string[] PortalLabels = ["Outer north", "Inner north", "Inner south", "Outer south"];

    private static readonly AssArrows[] Arrows = Enum.GetValues<AssArrows>();
    private static readonly AssStrike[] Strikes = Enum.GetValues<AssStrike>();
    private static readonly AssNumber[] Numbers = Enum.GetValues<AssNumber>();

    public AssZelessGahStateOverrides Overrides { get; } = new();

    private const string StartFromTip = "The pull plays the whole fight. A later start puts him in the middle just before that Infern Brand.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AssZelessGahParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##asszeless"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##asszelstart", Overrides.StartFrom, AssZelessGahParts.All, PartLabels, StartFromTip);
            LastWiresRow();
            SettingsGrid.Section("Rolls");
            Overrides.SouthArrows = SettingsGrid.Radios("South arrows:", "##asszelsouth", Overrides.SouthArrows, Arrows, ArrowLabels,
                "First brand: how the southern half's upright portal turns.");
            Overrides.NorthArrows = SettingsGrid.Radios("North arrows:", "##asszelnorth", Overrides.NorthArrows, Arrows, ArrowLabels,
                "First brand: how the northern half's upright portal turns.");
            Overrides.SideBalls = SettingsGrid.Combo("Side balls:", "##asszelside", Overrides.SideBalls, SideBallLabels,
                "First brand: where the balls on the two sideways portals go.");
            Overrides.FirstFonts = SettingsGrid.Radios("First fonts:", "##asszelfonts", Overrides.FirstFonts, Enum.GetValues<AssFontSide>(),
                ["North", "West"], "Second brand: the wall the first arcane fonts come at. North means orange wires first.");
            Overrides.FirstRods = SettingsGrid.Radios("First rods:", "##asszelrods", Overrides.FirstRods, Enum.GetValues<AssRodPair>(),
                ["Inner", "Outer"], "Third brand: the pair that goes off first.");
            Overrides.MiddleFont = SettingsGrid.Radios("Middle portal:", "##asszelmiddle", Overrides.MiddleFont, Enum.GetValues<AssMiddleFont>(),
                ["Sideways", "Upright"], "Fourth brand: how the middle font's portal lies. Sideways means the middle column burns.");
            SettingsGrid.Section("Yours");
            SettingsGrid.PlayerRadios("first strike:", "##asszelstrike1", Overrides.FirstStrikes, PartyRole.MainTank, Strikes, StrikeLabels,
                "First brand: whether Firesteel Strike jumps on you.");
            SettingsGrid.PlayerRadios("first wires:", "##asszelnumber1", Overrides.FirstNumbers, PartyRole.MainTank, Numbers, NumberLabels,
                "Second brand: your number.");
            SettingsGrid.PlayerRadios("own portal:", "##asszelportal", Overrides.OwnPortals, PartyRole.MainTank, Enum.GetValues<AssOwnPortal>(), PortalLabels,
                "Third brand: the row your portal has you start on.");
            SettingsGrid.PlayerRadios("last strike:", "##asszelstrike2", Overrides.LastStrikes, PartyRole.MainTank, Strikes, StrikeLabels,
                "Fourth brand: whether Firesteel Strike jumps on you.");
            SettingsGrid.PlayerRadios("last wires:", "##asszelnumber2", Overrides.LastNumbers, PartyRole.MainTank, Numbers, NumberLabels,
                "Fifth brand: your number.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void LastWiresRow()
    {
        SettingsGrid.Row("Last wires:");
        SettingsGrid.Tip("Fifth brand: party finder stands in the corners and he falls before the wires matter. "
            + "The other way cuts all eight wires, up to his enrage.");
        if (SettingsGrid.Option("He falls first##asszelwires", Overrides.LastWires != AssLastWires.Played)) Overrides.LastWires = null;
        if (SettingsGrid.Option("Cut every wire##asszelwires", Overrides.LastWires == AssLastWires.Played)) Overrides.LastWires = AssLastWires.Played;
    }

    private void Reset()
    {
        Overrides.LastWires = null;
        Overrides.SouthArrows = Overrides.NorthArrows = null;
        Overrides.SideBalls = null;
        Overrides.FirstFonts = null;
        Overrides.FirstRods = null;
        Overrides.MiddleFont = null;
        Overrides.FirstStrikes.Mine = Overrides.LastStrikes.Mine = null;
        Overrides.FirstNumbers.Mine = Overrides.LastNumbers.Mine = null;
        Overrides.OwnPortals.Mine = null;
    }
}
