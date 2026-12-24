using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ucob.P4TwintaniaNael;

public sealed class UcobP4TwintaniaNaelSettingsWindow
{
    private static readonly string[] PartLabels = ["Bahamut Prime's favour", "Second round"];
    private static readonly string[] QuoteLabels =
        ["Auto", "Chariot, Beam, Dive", "Chariot, Dive, Beam", "Dynamo, Dive, Beam", "Dynamo, Chariot, Dive"];
    private static readonly string[] HatchLabels = ["Auto", "Hatch", "No hatch"];

    public UcobP4TwintaniaNaelStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "Bahamut Prime's favour plays the whole phase. The second round starts just before the tanks swap, both on their tanks with the first round's Death Sentence and Ravensbeak on them.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UcobP4TwintaniaNaelParts.All, PartLabels, StartFromTip);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own rows sit in this panel beside the shared ones.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            Overrides.Quote1 = null;
            Overrides.Quote2 = null;
            if (solo)
            {
                Overrides.Hatch1.Mine = null;
                Overrides.Hatch2.Mine = null;
            }
        }

        if (SettingsGrid.Begin("##ucobp4twinnael"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##ucobp4start", Overrides.StartFrom, UcobP4TwintaniaNaelParts.All, PartLabels, StartFromTip);
            SettingsGrid.FightOnlyNote();
            SettingsGrid.Section("Rolls");
            Overrides.Quote1 = QuoteRow("Quote 1:", "##ucobp4quote1", Overrides.Quote1,
                "Nael's first quote and the three moves it names.");
            Overrides.Quote2 = QuoteRow("Quote 2:", "##ucobp4quote2", Overrides.Quote2,
                "Her second quote, which always opens with the move the first didn't: Iron Chariot after a Lunar Dynamo quote, Lunar Dynamo after an Iron Chariot one.");
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset())
        {
            Overrides.Hatch1.Clear();
            Overrides.Hatch2.Clear();
        }
        if (SettingsGrid.Begin("##ucobp4twinnaelplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##ucobp4seat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("1st Generate set:", Overrides.Hatch1);
            SettingsGrid.ForcedRecapRow("2nd Generate set:", Overrides.Hatch2);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private static UcobP4Quote? QuoteRow(string label, string id, UcobP4Quote? quote, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = quote is { } picked ? (int)picked + 1 : 0;
        var changed = SettingsGrid.Pick(id, ref index, QuoteLabels);
        SettingsGrid.Tip(tooltip);
        return changed ? index == 0 ? null : (UcobP4Quote)(index - 1) : quote;
    }

    private string Your => PerRole.SeatsActive ? "" : "Your ";

    private void DrawPlayerRows()
    {
        HatchRow($"{Your}hatch, 1st Generate:", "##ucobp4hatch1", Overrides.Hatch1);
        HatchRow($"{Your}hatch, 2nd Generate:", "##ucobp4hatch2", Overrides.Hatch2);
    }

    private void HatchRow(string label, string id, PerRoleSetting<UcobP4Hatch> setting)
    {
        SettingsGrid.Row(label);
        var index = setting.Effective(editingSeat) is { } forced ? (int)forced + 1 : 0;
        var changed = SettingsGrid.Pick(id, ref index, HatchLabels);
        SettingsGrid.Tip("Whether Generate marks this seat for a hatch. It marks three of the four DPS: a tank or healer is never marked.");
        if (changed) setting.Set(editingSeat, index == 0 ? null : (UcobP4Hatch)(index - 1));
    }
}
