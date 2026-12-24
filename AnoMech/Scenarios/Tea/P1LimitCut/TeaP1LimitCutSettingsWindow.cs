using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.P1LimitCut;

public sealed class TeaP1LimitCutSettingsWindow
{
    public TeaP1LimitCutStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static readonly string[] FirstBlasterLabels = ["Auto", "W-E", "NW-SE", "N-S", "NE-SW"];
    private static readonly string[] NumberLabels = ["Auto", "1", "2", "3", "4", "5", "6", "7", "8"];

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            Overrides.FirstBlasters = null;
            if (solo) Overrides.Number.Mine = null;
        }
        if (SettingsGrid.Begin("##tealimitcut"))
        {
            SettingsGrid.Row("First blasters:");
            var first = Overrides.FirstBlasters is { } axis ? (int)axis + 1 : 0;
            if (SettingsGrid.Pick("##tealcfirstblasters", ref first, FirstBlasterLabels))
                Overrides.FirstBlasters = first == 0 ? null : (TeaP1FirstBlasters)(first - 1);

            if (solo) DrawNumber();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) Overrides.Number.Clear();
        if (SettingsGrid.Begin("##tealimitcutplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##tealcseat", editingSeat);
            DrawNumber();
            SettingsGrid.ForcedRecapRow("Numbers set:", Overrides.Number);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawNumber()
    {
        SettingsGrid.Row(PerRole.SeatsActive ? "Number:" : "Your number:");
        var number = Overrides.Number.Effective(editingSeat) ?? 0;
        if (SettingsGrid.Pick("##tealcnumber", ref number, NumberLabels))
            Overrides.Number.Set(editingSeat, number == 0 ? null : number);
    }
}
