using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

public sealed class TopP3HelloWorldSettingsWindow
{
    public TopP3HelloWorldStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            ResetFight();
            if (solo) Overrides.Kit.Mine = null;
        }
        if (SettingsGrid.Begin("##p3helloworld"))
        {
            DrawDefamationColour();
            DrawTowerSpots();
            DrawTowerLayout();
            if (solo) DrawKit();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) Overrides.Kit.Clear();
        if (SettingsGrid.Begin("##p3helloworldplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##p3helloworldseat", editingSeat);
            DrawKit();
            SettingsGrid.ForcedRecapRow("Kits set:", Overrides.Kit);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ResetFight()
    {
        Overrides.DefamationColour = null;
        Overrides.Towers = null;
        Overrides.SameLayoutEverySet = null;
    }

    private void DrawDefamationColour()
    {
        var v = Overrides.DefamationColour;
        SettingsGrid.Row("Defamation rot:");
        if (SettingsGrid.Option("Auto##defamationrot", v == null)) Overrides.DefamationColour = null;
        foreach (var colour in Enum.GetValues<RotColour>())
        {
            if (SettingsGrid.Option($"{colour}##defamationrot", v == colour)) Overrides.DefamationColour = colour;
        }
    }

    private void DrawTowerSpots()
    {
        var v = Overrides.Towers;
        SettingsGrid.Row("Towers:");
        if (SettingsGrid.Option("Auto##towerspots", v == null)) Overrides.Towers = null;
        foreach (var spots in Enum.GetValues<TowerSpots>())
        {
            if (SettingsGrid.Option($"{spots}##towerspots", v == spots)) Overrides.Towers = spots;
        }
    }

    private void DrawTowerLayout()
    {
        var same = Overrides.SameLayoutEverySet == true;
        SettingsGrid.Row("Tower layout:");
        if (SettingsGrid.Option("Move every set##towers", !same)) Overrides.SameLayoutEverySet = null;
        if (SettingsGrid.Option("Same every set##towers", same)) Overrides.SameLayoutEverySet = true;
    }

    private void DrawKit()
    {
        var v = Overrides.Kit.Effective(editingSeat);
        SettingsGrid.PlayerRow("kit:");
        if (SettingsGrid.Option("Auto##kit", v == null)) Overrides.Kit.Set(editingSeat, null);
        foreach (var kit in Enum.GetValues<HelloWorldKit>())
        {
            var label = char.ToUpperInvariant(TopP3HelloWorldStateOverrides.KitName(kit)[0]) + TopP3HelloWorldStateOverrides.KitName(kit)[1..];
            if (SettingsGrid.Option($"{label}##kit", v == kit)) Overrides.Kit.Set(editingSeat, kit);
        }
    }
}
