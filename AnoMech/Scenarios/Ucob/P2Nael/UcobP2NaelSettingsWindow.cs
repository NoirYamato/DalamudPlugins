using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Ucob.P2Nael;

public sealed class UcobP2NaelSettingsWindow
{
    private static readonly string[] QuoteLabels = ["Auto", "A", "B"];

    private static readonly (string Label, string Tooltip)[] QuoteRows =
    [
        ("Quote 1:", "A: Lunar Dynamo then Iron Chariot. B: Lunar Dynamo then Thermionic Beam."),
        ("Quote 2:", "A: Thermionic Beam then Iron Chariot. B: Thermionic Beam then Lunar Dynamo."),
        ("Quote 3:", "A: Raven Dive then Iron Chariot. B: Raven Dive then Lunar Dynamo."),
        ("Quote 4:", "A: Meteor Streams on everyone then Dalamud Dive. B: Dalamud Dive then Thermionic Beam."),
    ];

    public UcobP2NaelStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto"))
            for (var quote = 0; quote < UcobP2NaelState.Quotes; quote++) Overrides.QuoteSecondLine[quote] = null;

        if (!SettingsGrid.Begin("##ucobp2nael")) return;
        SettingsGrid.FightOnlyNote();
        for (var quote = 0; quote < UcobP2NaelState.Quotes; quote++)
        {
            var (label, tooltip) = QuoteRows[quote];
            SettingsGrid.Row(label);
            var index = Overrides.QuoteSecondLine[quote] switch { false => 1, true => 2, _ => 0 };
            SettingsGrid.ItemWidth(90);
            if (ImGui.Combo($"##ucobp2quote{quote}", ref index, QuoteLabels, QuoteLabels.Length))
                Overrides.QuoteSecondLine[quote] = index switch { 1 => false, 2 => true, _ => null };
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        }
        SettingsGrid.End();
    }
}
