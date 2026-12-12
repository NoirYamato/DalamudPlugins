using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

public sealed class UcobP3BahamutPrimeSettingsWindow
{
    private static readonly string[] CompassLabels = ["Auto", "N", "NE", "E", "SE", "S", "SW", "W", "NW"];
    private static readonly string[] QuoteLabels = ["Auto", "Raven Dive, then Dynamo", "Dynamo, then Raven Dive"];
    private static readonly string[] MarkLabels = ["Auto", "Yes", "No"];

    public UcobP3BahamutPrimeStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own rows sit in this panel beside the shared ones.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.QuickmarchSpot = null;
            Overrides.BlackfireNaelSpot = null;
            Overrides.FellruinQuote = null;
            if (solo)
                foreach (var setting in PlayerSettings) setting.Mine = null;
        }

        if (SettingsGrid.Begin("##ucobp3bahamut"))
        {
            SettingsGrid.FightOnlyNote();
            SettingsGrid.Section("Rolls");
            Overrides.QuickmarchSpot = CompassRow("Quickmarch, his spot:", "##ucobp3qmspot", Overrides.QuickmarchSpot,
                "The rim spot Bahamut lines up on for Quickmarch's dives, Nael on his left and Twintania on his right.");
            Overrides.BlackfireNaelSpot = CompassRow("Blackfire, Nael's spot:", "##ucobp3bfnael", Overrides.BlackfireNaelSpot,
                "The rim spot Nael takes for Blackfire. Twintania stands 90 degrees clockwise of her and Bahamut opposite the two.");
            Overrides.FellruinQuote = QuoteRow(Overrides.FellruinQuote);
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
            foreach (var setting in PlayerSettings) setting.Clear();
        if (SettingsGrid.Begin("##ucobp3bahamutplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##ucobp3seat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Quickmarch Megaflare:", Overrides.QuickmarchMegaflare);
            SettingsGrid.ForcedRecapRow("Quickmarch tether:", Overrides.QuickmarchTether);
            SettingsGrid.ForcedRecapRow("Blackfire dive:", Overrides.BlackfireDive);
            SettingsGrid.ForcedRecapRow("Blackfire Megaflare:", Overrides.BlackfireMegaflare);
            SettingsGrid.ForcedRecapRow("Fellruin tether:", Overrides.FellruinTether);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private PerRoleSetting<UcobP3Mark>[] PlayerSettings =>
    [
        Overrides.QuickmarchMegaflare, Overrides.QuickmarchTether, Overrides.BlackfireDive, Overrides.BlackfireMegaflare,
        Overrides.FellruinTether,
    ];

    private static UcobP3Compass? CompassRow(string label, string id, UcobP3Compass? spot, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = spot is { } picked ? (int)picked + 1 : 0;
        SettingsGrid.ItemWidth(80);
        var changed = ImGui.Combo(id, ref index, CompassLabels, CompassLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? index == 0 ? null : (UcobP3Compass)(index - 1) : spot;
    }

    private static UcobP3FellruinQuote? QuoteRow(UcobP3FellruinQuote? quote)
    {
        SettingsGrid.Row("Fellruin, Nael's quote:");
        var index = quote is { } picked ? (int)picked + 1 : 0;
        SettingsGrid.ItemWidth(190);
        var changed = ImGui.Combo("##ucobp3felquote", ref index, QuoteLabels, QuoteLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("The order Nael's Fellruin quote names Raven Dive and Lunar Dynamo in.");
        return changed ? index == 0 ? null : (UcobP3FellruinQuote)(index - 1) : quote;
    }

    private string Your => PerRole.SeatsActive ? "" : "Your ";

    private void DrawPlayerRows()
    {
        MarkRow($"{Your}Quickmarch Megaflare:", "##ucobp3qmmega", Overrides.QuickmarchMegaflare,
            "Whether Quickmarch's Megaflare marks this seat. It marks three of the four DPS: a tank or healer is never marked.");
        MarkRow($"{Your}Quickmarch tether:", "##ucobp3qmtether", Overrides.QuickmarchTether,
            "Whether one of Quickmarch's two Tempest Wing tethers starts on this seat.");
        MarkRow($"{Your}Blackfire dive:", "##ucobp3bfdive", Overrides.BlackfireDive,
            "Whether Bahamut's Megaflare Dive marker in Blackfire goes on this seat.");
        MarkRow($"{Your}Blackfire Megaflare:", "##ucobp3bfmega", Overrides.BlackfireMegaflare,
            "Whether Blackfire's Megaflare marks this seat. It marks one tank, one healer and two DPS; the other four take the towers.");
        MarkRow($"{Your}Fellruin tether:", "##ucobp3feltether", Overrides.FellruinTether,
            "Whether one of Fellruin's two Tempest Wing tethers starts on this seat.");
    }

    private void MarkRow(string label, string id, PerRoleSetting<UcobP3Mark> setting, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = setting.Effective(editingSeat) is { } forced ? (int)forced + 1 : 0;
        SettingsGrid.ItemWidth(80);
        var changed = ImGui.Combo(id, ref index, MarkLabels, MarkLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (changed) setting.Set(editingSeat, index == 0 ? null : (UcobP3Mark)(index - 1));
    }
}
