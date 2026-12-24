using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ass.Silkie;

public sealed class AssSilkieSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "First puffs", "First tethers", "Ewers", "Last tethers"];
    private static readonly string[] SideLabels = ["Auto", "East", "West"];
    private static readonly string[] TetheredLabels =
        ["Auto", "Sides, blue N and S", "Sides, blue E and W", "Corners, blue NW and SE", "Corners, blue NE and SW"];
    private static readonly string[] RowLabels = ["Auto", "BYGY / YYYB", "YBYY / YYBG", "YBYY / BYGY", "GYYB / YBYY"];
    private static readonly string[] ColumnLabels = ["Auto", "First", "Second", "Third", "Fourth"];

    private static readonly AssSuds[] PuffColours = [AssSuds.Blue, AssSuds.Yellow];
    private static readonly string[] PuffLabels = ["Blue", "Yellow"];
    private static readonly string[] SoapLabels = Array.ConvertAll(AssSilkieState.SoapGoesAt, role => SettingsGrid.RoleLabel(role, PartySeats.Light));
    private const string SoapTip = "Whom the line goes at; it never goes at the tank.";

    public AssSilkieStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The pull plays the whole fight. A later start puts Silkie in the middle, or in the north for the last tethers, with the bleed "
        + "she has left on the party by then.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AssSilkieParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##asssilkie"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##asssilkstart", Overrides.StartFrom, AssSilkieParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Rolls");
            Overrides.NorthPuff = SettingsGrid.Radios("North puff:", "##asssilknorth", Overrides.NorthPuff, PuffColours, PuffLabels,
                "The first Fresh Puff's north one.");
            Overrides.SouthWestPuff = SettingsGrid.Radios("South-west puff:", "##asssilksouthwest", Overrides.SouthWestPuff, PuffColours, PuffLabels,
                "The first Fresh Puff's south-western one; the south-eastern is the other colour.");
            Overrides.FirstSweep = SettingsGrid.Combo("First sweep:", "##asssilksweep1", Overrides.FirstSweep, SideLabels,
                "The side Squeaky Clean goes round by.");
            Overrides.FirstSoapOn = SettingsGrid.Radios("First soap on:", "##asssilksoap1", Overrides.FirstSoapOn, AssSilkieState.SoapGoesAt, SoapLabels, SoapTip);
            Overrides.TethersTail = SettingsGrid.Radios("Tethers tail:", "##asssilktail", Overrides.TethersTail, [AssSuds.Blue, AssSuds.Green],
                ["Blue", "Green"], "Silkie's own colour at the first tethers.");
            Overrides.TetheredPuffs = SettingsGrid.Combo("Tethered puffs:", "##asssilktethered", Overrides.TetheredPuffs, TetheredLabels,
                "Where the first four tethered puffs come; opposite ones share a colour.");
            Overrides.SecondSoap = SettingsGrid.Radios("Second soap:", "##asssilksoap", Overrides.SecondSoap, [AssSuds.Yellow, AssSuds.Green],
                ["Yellow", "Green"], "Yellow spreads after the line, green knocks back along it.");
            Overrides.SecondSoapOn = SettingsGrid.Radios("Second soap on:", "##asssilksoap2", Overrides.SecondSoapOn, AssSilkieState.SoapGoesAt,
                SoapLabels, SoapTip);
            Overrides.Rows = SettingsGrid.Combo("Puff rows:", "##asssilkrows", Overrides.Rows, RowLabels,
                "The eight puffs before the ewers, west to east, the north row first.");
            Overrides.DryColumn = SettingsGrid.Combo("Dry column:", "##asssilkcolumn", Overrides.DryColumn, ColumnLabels,
                "The column without an ewer, west to east.");
            Overrides.LastSweep = SettingsGrid.Combo("Last sweep:", "##asssilksweep2", Overrides.LastSweep, SideLabels,
                "The side Squeaky Clean goes round by at the last tethers.");
            SettingsGrid.Section("Yours");
            SettingsGrid.PlayerRadios("first puff:", "##asssilkpuff", Overrides.TetheredTo, PartyRole.MainTank, PuffColours, PuffLabels,
                "The colour of the puff tethered to you at the first tethers.");
            SettingsGrid.PlayerRadios("last puff:", "##asssilklast", Overrides.LastPuff, PartyRole.MainTank, Enum.GetValues<AssLastPuff>(),
                ["1", "2", "3", "4"], "Which of the four puffs in a line is tethered to you, counted from Silkie.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void Reset()
    {
        Overrides.NorthPuff = Overrides.SouthWestPuff = null;
        Overrides.FirstSweep = Overrides.LastSweep = null;
        Overrides.FirstSoapOn = Overrides.SecondSoapOn = null;
        Overrides.TethersTail = Overrides.SecondSoap = null;
        Overrides.TetheredPuffs = null;
        Overrides.Rows = null;
        Overrides.DryColumn = null;
        Overrides.TetheredTo.Mine = null;
        Overrides.LastPuff.Mine = null;
    }
}
