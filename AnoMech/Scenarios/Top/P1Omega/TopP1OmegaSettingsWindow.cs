using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P1Omega;

public sealed class TopP1OmegaSettingsWindow
{
    private static readonly string[] PartLabels = ["Program Loop", "Pantokrator", "Wave Cannon"];
    private static readonly string[] NumberLabels = ["Auto", "1", "2", "3", "4"];
    private static readonly string[] RotationLabels = ["Auto", "Clockwise", "Counterclockwise"];

    public TopP1OmegaStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "Program Loop plays the whole phase. Pantokrator starts as its bar is about to show, Omega on the main tank and the party on the clock; Wave Cannon starts after its last line, the party spread.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, TopP1OmegaParts.All, PartLabels, StartFromTip);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own rows sit in this panel beside the shared ones.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            Overrides.FlameThrowerRotation = null;
            if (solo)
            {
                Overrides.ProgramLoopNumber.Mine = null;
                Overrides.PantokratorNumber.Mine = null;
            }
        }

        if (SettingsGrid.Begin("##topp1omega"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##topp1start", Overrides.StartFrom, TopP1OmegaParts.All, PartLabels, StartFromTip);
            SettingsGrid.FightOnlyNote();
            SettingsGrid.Section("Rolls");
            Overrides.FlameThrowerRotation = RotationRow(Overrides.FlameThrowerRotation);
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset())
        {
            Overrides.ProgramLoopNumber.Clear();
            Overrides.PantokratorNumber.Clear();
        }
        if (SettingsGrid.Begin("##topp1omegaplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##topp1seat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Program Loop:", Overrides.ProgramLoopNumber);
            SettingsGrid.ForcedRecapRow("Pantokrator:", Overrides.PantokratorNumber);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private static TopP1Rotation? RotationRow(TopP1Rotation? rotation)
    {
        SettingsGrid.Row("Flame Thrower:");
        var index = rotation is { } picked ? (int)picked + 1 : 0;
        var changed = SettingsGrid.Pick("##topp1flames", ref index, RotationLabels);
        SettingsGrid.Tip("Which way Pantokrator's flames turn after the first pair: each pair goes off 30 degrees on from the last.");
        return changed ? index == 0 ? null : (TopP1Rotation)(index - 1) : rotation;
    }

    private string Your => PerRole.SeatsActive ? "" : "Your ";

    private void DrawPlayerRows()
    {
        NumberRow($"{Your}Program Loop number:", "##topp1loop", Overrides.ProgramLoopNumber,
            "Program Loop's number: two players carry each, and number n soaks the n-th towers and takes the tethers two rounds on.");
        NumberRow($"{Your}Pantokrator number:", "##topp1panto", Overrides.PantokratorNumber,
            "Pantokrator's number: two players carry each, and number n takes its missile in the n-th set and its beam two sets on.");
    }

    private void NumberRow(string label, string id, PerRoleSetting<TopP1Number> setting, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = setting.Effective(editingSeat) is { } forced ? (int)forced + 1 : 0;
        var changed = SettingsGrid.Pick(id, ref index, NumberLabels);
        SettingsGrid.Tip(tooltip);
        if (changed) setting.Set(editingSeat, index == 0 ? null : (TopP1Number)(index - 1));
    }
}
