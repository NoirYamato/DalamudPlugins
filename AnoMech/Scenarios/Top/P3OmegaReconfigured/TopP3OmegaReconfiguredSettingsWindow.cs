using System;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Top.P3HelloWorld;
using AnoMech.Scenarios.Top.P3Intermission;
using AnoMech.Scenarios.Top.P3Monitors;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Top.P3OmegaReconfigured;

public sealed class TopP3OmegaReconfiguredSettingsWindow
{
    private static readonly string[] PartLabels = ["Intermission", "Hello World", "Monitors"];

    public TopP3OmegaReconfiguredStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "Intermission plays the whole phase, from the end of P2 through Hello World to the Monitors. Hello World starts with Omega in the middle on the main tank and the party spread round him; Monitors starts at his Critical Error, the party stacked west of him.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        TopP3OmegaReconfiguredParts.All, PartLabels, StartFromTip);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            Overrides.FirstArms = null;
            Overrides.DefamationColour = null;
            Overrides.Towers = null;
            Overrides.SameLayoutEverySet = null;
            Overrides.OmegaMonitor = null;
            if (solo)
            {
                Overrides.Debuff.Mine = null;
                Overrides.Kit.Mine = null;
                Overrides.Monitor.Mine = null;
                Overrides.Side.Mine = null;
            }
        }
        if (SettingsGrid.Begin("##p3omegareconfigured"))
        {
            DrawStartFrom();
            Overrides.Automarkers = AutomarkersRow.Draw(Overrides.Automarkers);
            SettingsGrid.Section("Intermission");
            DrawFirstArms();
            if (solo) DrawDebuff();
            SettingsGrid.Section("Hello World");
            DrawDefamationColour();
            DrawTowerSpots();
            DrawTowerLayout();
            if (solo) DrawKit();
            SettingsGrid.Section("Monitors");
            DrawOmegaMonitor();
            if (solo) DrawMonitorRows();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset())
        {
            Overrides.Debuff.Clear();
            Overrides.Kit.Clear();
            Overrides.Monitor.Clear();
            Overrides.Side.Clear();
        }
        if (SettingsGrid.Begin("##p3omegareconfiguredplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##p3orseat", editingSeat);
            DrawDebuff();
            DrawKit();
            DrawMonitorRows();
            SettingsGrid.ForcedRecapRow("Debuffs set:", Overrides.Debuff);
            SettingsGrid.ForcedRecapRow("Kits set:", Overrides.Kit);
            SettingsGrid.ForcedRecapRow("Monitors set:", Overrides.Monitor);
            SettingsGrid.ForcedRecapRow("Sides set:", Overrides.Side);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawStartFrom()
        => Overrides.StartFrom = StartFromSetting.Row("##p3orstart", Overrides.StartFrom, TopP3OmegaReconfiguredParts.All, PartLabels, StartFromTip);

    private void DrawFirstArms()
    {
        var v = Overrides.FirstArms;
        SettingsGrid.Row("First arms:");
        if (SettingsGrid.Option("Auto##p3orfirstarms", v == null)) Overrides.FirstArms = null;
        if (SettingsGrid.Option("North triangle##p3orfirstarms", v == FirstArms.NorthTriangle)) Overrides.FirstArms = FirstArms.NorthTriangle;
        if (SettingsGrid.Option("South triangle##p3orfirstarms", v == FirstArms.SouthTriangle)) Overrides.FirstArms = FirstArms.SouthTriangle;
    }

    private void DrawDebuff()
    {
        var v = Overrides.Debuff.Effective(editingSeat);
        SettingsGrid.PlayerRow("debuff:");
        if (SettingsGrid.Option("Auto##p3ordebuff", v == null)) Overrides.Debuff.Set(editingSeat, null);
        foreach (var debuff in Enum.GetValues<SniperDebuff>())
        {
            if (SettingsGrid.Option($"{debuff}##p3ordebuff", v == debuff)) Overrides.Debuff.Set(editingSeat, debuff);
        }
    }

    private void DrawDefamationColour()
    {
        var v = Overrides.DefamationColour;
        SettingsGrid.Row("Defamation rot:");
        if (SettingsGrid.Option("Auto##p3orrot", v == null)) Overrides.DefamationColour = null;
        foreach (var colour in Enum.GetValues<RotColour>())
        {
            if (SettingsGrid.Option($"{colour}##p3orrot", v == colour)) Overrides.DefamationColour = colour;
        }
    }

    private void DrawTowerSpots()
    {
        var v = Overrides.Towers;
        SettingsGrid.Row("Towers:");
        if (SettingsGrid.Option("Auto##p3ortowerspots", v == null)) Overrides.Towers = null;
        foreach (var spots in Enum.GetValues<TowerSpots>())
        {
            if (SettingsGrid.Option($"{spots}##p3ortowerspots", v == spots)) Overrides.Towers = spots;
        }
    }

    private void DrawTowerLayout()
    {
        var same = Overrides.SameLayoutEverySet == true;
        SettingsGrid.Row("Tower layout:");
        if (SettingsGrid.Option("Move every set##p3ortowers", !same)) Overrides.SameLayoutEverySet = null;
        if (SettingsGrid.Option("Same every set##p3ortowers", same)) Overrides.SameLayoutEverySet = true;
    }

    private void DrawKit()
    {
        var v = Overrides.Kit.Effective(editingSeat);
        SettingsGrid.PlayerRow("kit:");
        if (SettingsGrid.Option("Auto##p3orkit", v == null)) Overrides.Kit.Set(editingSeat, null);
        foreach (var kit in Enum.GetValues<HelloWorldKit>())
        {
            var name = TopP3HelloWorldStateOverrides.KitName(kit);
            if (SettingsGrid.Option($"{char.ToUpperInvariant(name[0])}{name[1..]}##p3orkit", v == kit)) Overrides.Kit.Set(editingSeat, kit);
        }
    }

    private void DrawOmegaMonitor()
    {
        var v = Overrides.OmegaMonitor;
        SettingsGrid.Row("Omega's monitor:");
        if (SettingsGrid.Option("Auto##p3oromegamon", v == null)) Overrides.OmegaMonitor = null;
        if (SettingsGrid.Option("West##p3oromegamon", v == OmegaMonitor.West)) Overrides.OmegaMonitor = OmegaMonitor.West;
        if (SettingsGrid.Option("East##p3oromegamon", v == OmegaMonitor.East)) Overrides.OmegaMonitor = OmegaMonitor.East;
    }

    private void DrawMonitorRows()
    {
        var m = Overrides.Monitor.Effective(editingSeat);
        SettingsGrid.PlayerRow("monitor:");
        if (SettingsGrid.Option("Auto##p3ormon", m == null)) Overrides.Monitor.Set(editingSeat, null);
        if (SettingsGrid.Option("Yes##p3ormon", m == true)) Overrides.Monitor.Set(editingSeat, true);
        if (SettingsGrid.Option("No##p3ormon", m == false)) Overrides.Monitor.Set(editingSeat, false);

        if (m == false) ImGui.BeginDisabled();
        var s = Overrides.Side.Effective(editingSeat);
        SettingsGrid.PlayerRow("monitor side:");
        if (SettingsGrid.Option("Auto##p3orside", s == null)) Overrides.Side.Set(editingSeat, null);
        if (SettingsGrid.Option("Left##p3orside", s == MonitorSide.Left)) Overrides.Side.Set(editingSeat, MonitorSide.Left);
        if (SettingsGrid.Option("Right##p3orside", s == MonitorSide.Right)) Overrides.Side.Set(editingSeat, MonitorSide.Right);
        if (m == false) ImGui.EndDisabled();
    }
}
