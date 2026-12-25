using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

public sealed class TopP4BlueScreenSettingsWindow
{
    private static readonly PartyRole[] Melee = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];

    public TopP4BlueScreenStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            for (var set = 0; set < TopP4BlueScreenState.Sets; set++)
                Overrides.SetOneLightPartyInSet(set, null);
            Overrides.LimitBreakSeat = null;
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##p4bluescreen"))
        {
            for (var set = 0; set < TopP4BlueScreenState.Sets; set++)
            {
                if (solo) DrawMarker(set);
                DrawOneLightParty(set);
            }
            Overrides.LimitBreakSeat = SettingsGrid.Seat("Melee limit break:", "##p4limitbreak", Overrides.LimitBreakSeat, Melee,
                "The melee who presses limit break 3 on Omega once he is back from his reboot. Auto: M1.");
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) ResetPerPlayer();
        if (SettingsGrid.Begin("##p4bluescreenplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##p4bluescreenseat", editingSeat);
            DrawPlayerRows();
            for (var set = 0; set < TopP4BlueScreenState.Sets; set++)
                SettingsGrid.ForcedRecapRow($"Set {set + 1} markers set:", Overrides.MarkerInSet(set));
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        for (var set = 0; set < TopP4BlueScreenState.Sets; set++)
            DrawMarker(set);
    }

    private void ResetPerPlayer()
    {
        for (var set = 0; set < TopP4BlueScreenState.Sets; set++)
            Overrides.MarkerInSet(set).Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        for (var set = 0; set < TopP4BlueScreenState.Sets; set++)
            Overrides.MarkerInSet(set).Mine = null;
    }

    private void DrawMarker(int set)
    {
        var marker = Overrides.MarkerInSet(set);
        var m = marker.Effective(editingSeat);
        var id = $"##p4marker{set}";
        SettingsGrid.PlayerRow($"marker in set {set + 1}:");
        if (SettingsGrid.Option($"Auto{id}", m == null))  marker.Set(editingSeat, null);
        if (SettingsGrid.Option($"Yes{id}",  m == true))  marker.Set(editingSeat, true);
        if (SettingsGrid.Option($"No{id}",   m == false)) marker.Set(editingSeat, false);
    }

    private void DrawOneLightParty(int set)
    {
        var v = Overrides.OneLightPartyInSet(set);
        var id = $"##p4lightparty{set}";
        SettingsGrid.Row($"Set {set + 1} markers in one light party:");
        if (SettingsGrid.Option($"Auto{id}", v == null))  Overrides.SetOneLightPartyInSet(set, null);
        if (SettingsGrid.Option($"Yes{id}",  v == true))  Overrides.SetOneLightPartyInSet(set, true);
        if (SettingsGrid.Option($"No{id}",   v == false)) Overrides.SetOneLightPartyInSet(set, false);
    }
}
