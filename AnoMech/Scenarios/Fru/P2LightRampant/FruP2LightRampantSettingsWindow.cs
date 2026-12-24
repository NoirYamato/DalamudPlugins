using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P2LightRampant;

public sealed class FruP2LightRampantSettingsWindow
{
    public FruP2LightRampantStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own pick sits in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset()) ResetAll();
        if (SettingsGrid.Begin("##frup2lightrampant"))
        {
            if (solo) DrawDuty();
            DrawOrbs();
            DrawBanish();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) Overrides.Duty.Clear();
        if (SettingsGrid.Begin("##frup2lightrampantplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##lrseat", editingSeat);
            DrawDuty();
            SettingsGrid.ForcedRecapRow("Duties set:", Overrides.Duty);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    // Solo's own pick only: a host's seat assignments are kept apart.
    private void ResetAll()
    {
        Overrides.NorthOrbsFirst = null;
        Overrides.Pairs = null;
        Overrides.Duty.Mine = null;
    }

    private void DrawDuty()
    {
        var v = Overrides.Duty.Effective(editingSeat);
        SettingsGrid.PlayerRow("duty:");
        if (SettingsGrid.Option("Auto##lrduty", v == null)) Overrides.Duty.Set(editingSeat, null);
        if (SettingsGrid.Option("Tether##lrduty", v == LightRampantDuty.Tether)) Overrides.Duty.Set(editingSeat, LightRampantDuty.Tether);
        if (SettingsGrid.Option("Bait##lrduty", v == LightRampantDuty.Bait)) Overrides.Duty.Set(editingSeat, LightRampantDuty.Bait);
    }

    private void DrawOrbs()
    {
        var v = Overrides.NorthOrbsFirst;
        SettingsGrid.Row("First orbs:");
        if (SettingsGrid.Option("Auto##lrorbs", v == null)) Overrides.NorthOrbsFirst = null;
        if (SettingsGrid.Option("North##lrorbs", v == true)) Overrides.NorthOrbsFirst = true;
        if (SettingsGrid.Option("South##lrorbs", v == false)) Overrides.NorthOrbsFirst = false;
    }

    private void DrawBanish()
    {
        var v = Overrides.Pairs;
        SettingsGrid.Row("Banish III:");
        if (SettingsGrid.Option("Auto##lrbanish", v == null)) Overrides.Pairs = null;
        if (SettingsGrid.Option("Pairs##lrbanish", v == true)) Overrides.Pairs = true;
        if (SettingsGrid.Option("Spread##lrbanish", v == false)) Overrides.Pairs = false;
    }
}
