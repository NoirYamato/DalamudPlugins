using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Ucob.P2Nael;

public sealed class UcobP2NaelSettingsWindow
{
    private static readonly string[] PartLabels = ["Heavensfall", "First quote", "Second quote", "Third quote", "Divebombs"];
    private static readonly string[] QuoteLabels = ["Auto", "A", "B"];
    private static readonly string[] SpotLabels = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
    private static readonly string[] ThunderLabels = ["Auto", "First", "Second", "Third", "Fourth"];
    private static readonly string[] DoomLabels =
        ["Auto", "1st round, 6 s", "1st round, 10 s", "2nd round, 6 s", "2nd round, 10 s", "2nd round, 16 s", "3rd round, 6 s", "3rd round, 10 s", "3rd round, 16 s"];
    private static readonly string[] FireLabels = ["Auto", "First", "Second", "Third", "Fourth", "None"];
    private static readonly string[] DiveMarkerLabels = ["Auto", "First", "Second", "Third", "None"];

    private static readonly (string Label, string Tooltip)[] QuoteRows =
    [
        ("Quote 1:", "A: Lunar Dynamo then Iron Chariot. B: Lunar Dynamo then Thermionic Beam."),
        ("Quote 2:", "A: Thermionic Beam then Iron Chariot. B: Thermionic Beam then Lunar Dynamo."),
        ("Quote 3:", "A: Raven Dive then Iron Chariot. B: Raven Dive then Lunar Dynamo."),
        ("Quote 4:", "A: Meteor Streams on everyone then Dalamud Dive. B: Dalamud Dive then Thermionic Beam."),
    ];

    public UcobP2NaelStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UcobP2NaelParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own rows sit in this panel beside the shared ones.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            for (var quote = 0; quote < UcobP2NaelState.Quotes; quote++) Overrides.SetQuote(quote, null);
            Overrides.Dragons = UcobP2RimSpots.Random;
            if (solo) ClearMine();
        }

        if (SettingsGrid.Begin("##ucobp2nael"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##ucobp2start", Overrides.StartFrom, UcobP2NaelParts.All, PartLabels,
                "Heavensfall plays the whole phase. A later start puts Nael, her dragons, the party and their Fire and Ice where the phase so far leaves them.");
            SettingsGrid.FightOnlyNote();
            SettingsGrid.Section("Rolls");
            for (var quote = 0; quote < UcobP2NaelState.Quotes; quote++)
            {
                var (label, tooltip) = QuoteRows[quote];
                SettingsGrid.Row(label);
                var index = Overrides.Quote(quote) is { } line ? (int)line + 1 : 0;
                SettingsGrid.ItemWidth(90);
                if (ImGui.Combo($"##ucobp2quote{quote}", ref index, QuoteLabels, QuoteLabels.Length))
                    Overrides.SetQuote(quote, index == 0 ? null : (UcobP2QuoteLine)(index - 1));
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
            }
            DrawDragons();
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.Thunder.Clear();
            Overrides.Doom.Clear();
            Overrides.Fire.Clear();
            Overrides.DiveMarker.Clear();
        }
        if (SettingsGrid.Begin("##ucobp2naelplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##ucobp2seat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Thunders set:", Overrides.Thunder);
            SettingsGrid.ForcedRecapRow("Dooms set:", Overrides.Doom);
            SettingsGrid.ForcedRecapRow("Fires set:", Overrides.Fire);
            SettingsGrid.ForcedRecapRow("Markers set:", Overrides.DiveMarker);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ClearMine()
    {
        Overrides.Thunder.Mine = null;
        Overrides.Doom.Mine = null;
        Overrides.Fire.Mine = null;
        Overrides.DiveMarker.Mine = null;
    }

    // Five rim spots for the five dragons, clockwise from north; none ticked leaves the pattern to the run.
    private void DrawDragons()
    {
        SettingsGrid.Row("Dragons:");
        for (var spot = 0; spot < UcobP2NaelState.RimSpots; spot++)
        {
            if (spot > 0) ImGui.SameLine();
            var flag = (UcobP2RimSpots)(1 << spot);
            var ticked = Overrides.Dragons.HasFlag(flag);
            if (ImGui.Checkbox($"{SpotLabels[spot]}##ucobp2dragon{spot}", ref ticked))
                Overrides.Dragons = ticked ? Overrides.Dragons | flag : Overrides.Dragons & ~flag;
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip("The rim spots the five dragons fly to: tick five, or none for a random pattern. Which dragon takes which spot stays random.");
        }
    }

    private string Your => PerRole.SeatsActive ? "" : "Your ";

    private void DrawPlayerRows()
    {
        PerSeat($"{Your}Thunder:", "##ucobp2thunder", Overrides.Thunder, ThunderLabels, 140,
            "Which of the four Thunder pairs this seat is in.");
        PerSeat($"{Your}Doom:", "##ucobp2doom", Overrides.Doom, DoomLabels, 160,
            "Which round's Doom this seat takes, and its timer.");
        PerSeat($"{Your}Fire:", "##ucobp2fire", Overrides.Fire, FireLabels, 140,
            "Which of the four Fires marks this seat, or none.");
        PerSeat($"{Your}dive marker:", "##ucobp2divemarker", Overrides.DiveMarker, DiveMarkerLabels, 140,
            "Which divebomb marker this seat takes, or none. A tank she holds as it is dealt is passed over.");
    }

    private void PerSeat<T>(string label, string id, PerRoleSetting<T> setting, string[] labels, float width, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = setting.Effective(editingSeat) is { } forced ? Convert.ToInt32(forced) + 1 : 0;
        SettingsGrid.ItemWidth(width);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (changed) setting.Set(editingSeat, index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1));
    }
}
