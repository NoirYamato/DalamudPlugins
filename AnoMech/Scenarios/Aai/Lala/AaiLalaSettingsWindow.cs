using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Lala;

public sealed class AaiLalaSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Analysis", "Planar Tactics", "Spatial Tactics", "Symmetric Surge", "Second Analysis"];
    private static readonly string[] SideLabels = ["Front", "Right", "Back", "Left"];
    private static readonly string[] TurnLabels = ["Clockwise", "Counter-clockwise"];
    private static readonly string[] CornerLabels = ["Auto", "North-west", "North-east", "South-east", "South-west"];
    private static readonly string[] WallLabels = ["Auto", "North", "East", "South", "West"];

    private static readonly AaiLalaSide[] Sides = Enum.GetValues<AaiLalaSide>();
    private static readonly AaiLalaTurn[] Turns = Enum.GetValues<AaiLalaTurn>();

    public AaiLalaStateOverrides Overrides { get; } = new();

    private const string StartFromTip = "The pull plays the whole fight. A later start puts her in the middle just before that mechanic.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AaiLalaParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##aailala"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##aailalastart", Overrides.StartFrom, AaiLalaParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Rolls");
            Overrides.MineGap = SettingsGrid.Combo("Free corner:", "##aailalagap", Overrides.MineGap, CornerLabels,
                "Planar Tactics: the inner corner with no mine.");
            Overrides.OrbAt = SettingsGrid.Combo("Orb:", "##aailalaorb", Overrides.OrbAt, WallLabels, "Spatial Tactics: the wall the orb is by.");
            Overrides.BrightCorner = SettingsGrid.Combo("Bright corner:", "##aailalabright", Overrides.BrightCorner, CornerLabels,
                "Symmetric Surge: the corner whose bright arrow starts it.");
            Overrides.GolemRows = SettingsGrid.Radios("Golems:", "##aailalagolems", Overrides.GolemRows, Enum.GetValues<AaiLalaGolemRows>(),
                ["Rows 1 and 3", "Rows 2 and 4"], "Symmetric Surge: the rows of the free tiles the golems burn, counted from the bright corner.");
            SettingsGrid.Section("Yours");
            SettingsGrid.PlayerRadios("first Unseen:", "##aailalaside1", Overrides.FirstUnseen, PartyRole.MainTank, Sides, SideLabels,
                "First Analysis: the side to turn to the orbs.");
            SettingsGrid.PlayerRadios("first turn:", "##aailalaturn1", Overrides.FirstTurn, PartyRole.MainTank, Turns, TurnLabels,
                "First Analysis: the way your sign turns that side before Targeted Light.");
            SettingsGrid.PlayerRadios("mines:", "##aailalamines", Overrides.Mines, PartyRole.MainTank, Enum.GetValues<AaiLalaMines>(), ["1", "2", "3"],
                "Planar Tactics: how many mines you set off.");
            SettingsGrid.PlayerRadios("stack marker:", "##aailalamark", Overrides.MineMarkers, PartyRole.MainTank, Enum.GetValues<AaiLalaMarker>(), ["Yes", "No"],
                "Planar Tactics: whether you carry one of the two stacks.");
            SettingsGrid.PlayerRadios("march turn:", "##aailalamarch", Overrides.MarchTurn, PartyRole.MainTank, Turns, TurnLabels,
                "Planar Tactics: the way your sign turns the march.");
            SettingsGrid.PlayerRadios("hits:", "##aailalahits", Overrides.Hits, PartyRole.MainTank, Enum.GetValues<AaiLalaHits>(), ["1", "2", "3", "4"],
                "Spatial Tactics: how many hits you take.");
            SettingsGrid.PlayerRadios("last Unseen:", "##aailalaside2", Overrides.LastUnseen, PartyRole.MainTank, Sides, SideLabels,
                "The same side at the second Analysis.");
            SettingsGrid.PlayerRadios("last turn:", "##aailalaturn2", Overrides.LastTurn, PartyRole.MainTank, Turns, TurnLabels,
                "The same turn at the second Analysis.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void Reset()
    {
        Overrides.MineGap = Overrides.BrightCorner = null;
        Overrides.OrbAt = null;
        Overrides.GolemRows = null;
        Overrides.FirstUnseen.Mine = Overrides.LastUnseen.Mine = null;
        Overrides.FirstTurn.Mine = Overrides.MarchTurn.Mine = Overrides.LastTurn.Mine = null;
        Overrides.Mines.Mine = null;
        Overrides.MineMarkers.Mine = null;
        Overrides.Hits.Mine = null;
    }
}
