using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P3Intermission;

public sealed class TopP3IntermissionSettingsWindow
{
    public TopP3IntermissionStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            Overrides.FirstArms = null;
            if (solo) Overrides.Debuff.Mine = null;
        }
        if (SettingsGrid.Begin("##p3intermission"))
        {
            DrawFirstArms();
            Overrides.Automarkers = AutomarkersRow.Draw(Overrides.Automarkers);
            if (solo) DrawDebuff();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) Overrides.Debuff.Clear();
        if (SettingsGrid.Begin("##p3intermissionplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##p3intermissionseat", editingSeat);
            DrawDebuff();
            SettingsGrid.ForcedRecapRow("Debuffs set:", Overrides.Debuff);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawFirstArms()
    {
        var v = Overrides.FirstArms;
        SettingsGrid.Row("First arms:");
        if (SettingsGrid.Option("Auto##firstarms", v == null)) Overrides.FirstArms = null;
        if (SettingsGrid.Option("North triangle##firstarms", v == FirstArms.NorthTriangle)) Overrides.FirstArms = FirstArms.NorthTriangle;
        if (SettingsGrid.Option("South triangle##firstarms", v == FirstArms.SouthTriangle)) Overrides.FirstArms = FirstArms.SouthTriangle;
    }

    private void DrawDebuff()
    {
        var v = Overrides.Debuff.Effective(editingSeat);
        SettingsGrid.PlayerRow("debuff:");
        if (SettingsGrid.Option("Auto##sniperdebuff", v == null)) Overrides.Debuff.Set(editingSeat, null);
        foreach (var debuff in Enum.GetValues<SniperDebuff>())
        {
            if (SettingsGrid.Option($"{debuff}##sniperdebuff", v == debuff)) Overrides.Debuff.Set(editingSeat, debuff);
        }
    }
}
