using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

public sealed class UcobP3BahamutPrimeSettingsWindow
{
    private static readonly string[] PartLabels =
        ["Seventh Umbral Era", "Quickmarch", "Blackfire", "Fellruin", "Heavensfall", "Tenstrike", "Grand Octet"];
    private static readonly string[] CompassLabels = ["Auto", "N", "NE", "E", "SE", "S", "SW", "W", "NW"];
    private static readonly string[] QuoteLabels = ["Auto", "Raven Dive, then Dynamo", "Dynamo, then Raven Dive"];
    private static readonly string[] MarkLabels = ["Auto", "Yes", "No"];
    private static readonly string[] TurnLabels = ["Auto", "Clockwise", "Counter-clockwise"];
    private static readonly string[] OnOffLabels = ["Auto", "On", "Off"];
    private static readonly string[] OctetDiveLabels =
        ["Auto", "Nael's", "1st dragon's", "2nd dragon's", "3rd dragon's", "4th dragon's", "5th dragon's", "Bahamut's", "Twintania's"];

    public UcobP3BahamutPrimeStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UcobP3BahamutPrimeParts.All, PartLabels);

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
            Overrides.HeavensfallNaelSpot = null;
            Overrides.HeavensfallTurn = null;
            Overrides.OctetBahamutSpot = null;
            Overrides.OctetTankLimitBreak3 = null;
            if (solo)
            {
                foreach (var setting in PlayerSettings) setting.Mine = null;
                Overrides.OctetDive.Mine = null;
            }
        }

        if (SettingsGrid.Begin("##ucobp3bahamut"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##ucobp3start", Overrides.StartFrom, UcobP3BahamutPrimeParts.All, PartLabels,
                "Seventh Umbral Era plays the whole phase. A later start begins 2 s before that trio's bar, Bahamut Prime in the middle (after Fellruin, where it left him) on the tank that holds him then, the party beside him.");
            SettingsGrid.FightOnlyNote();
            SettingsGrid.Section("Rolls");
            Overrides.QuickmarchSpot = CompassRow("Quickmarch, his spot:", "##ucobp3qmspot", Overrides.QuickmarchSpot,
                "The rim spot Bahamut lines up on for Quickmarch's dives, Nael on his left and Twintania on his right.");
            Overrides.BlackfireNaelSpot = CompassRow("Blackfire, Nael's spot:", "##ucobp3bfnael", Overrides.BlackfireNaelSpot,
                "The rim spot Nael takes for Blackfire. Twintania stands 90 degrees clockwise of her and Bahamut opposite the two.");
            Overrides.FellruinQuote = QuoteRow(Overrides.FellruinQuote);
            Overrides.HeavensfallNaelSpot = CompassRow("Heavensfall, Nael's spot:", "##ucobp3hfnael", Overrides.HeavensfallNaelSpot,
                "The rim spot Nael takes for Heavensfall. Bahamut and Twintania take the spots either side of her, in either order, and the first Thermionic Burst pair is square to her.");
            Overrides.HeavensfallTurn = TurnRow(Overrides.HeavensfallTurn);
            Overrides.OctetBahamutSpot = CompassRow("Grand Octet, his spot:", "##ucobp3gobahamut", Overrides.OctetBahamutSpot,
                "The rim spot Bahamut takes for Grand Octet. The dragons dive in order going round from him.");
            Overrides.OctetTankLimitBreak3 = OnOffRow("Grand Octet, tank limit break 3:", "##ucobp3golb3", Overrides.OctetTankLimitBreak3,
                "Whether the main tank presses limit break 3 for Grand Octet's Megaflare stack, as the strat calls for. Off, nobody presses it and the stack is shared without it.");
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            foreach (var setting in PlayerSettings) setting.Clear();
            Overrides.OctetDive.Clear();
        }
        if (SettingsGrid.Begin("##ucobp3bahamutplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##ucobp3seat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Quickmarch Megaflare:", Overrides.QuickmarchMegaflare);
            SettingsGrid.ForcedRecapRow("Quickmarch tether:", Overrides.QuickmarchTether);
            SettingsGrid.ForcedRecapRow("Blackfire dive:", Overrides.BlackfireDive);
            SettingsGrid.ForcedRecapRow("Blackfire Megaflare:", Overrides.BlackfireMegaflare);
            SettingsGrid.ForcedRecapRow("Fellruin tether:", Overrides.FellruinTether);
            SettingsGrid.ForcedRecapRow("Heavensfall dive:", Overrides.HeavensfallDive);
            SettingsGrid.ForcedRecapRow("Tenstrike hatch:", Overrides.TenstrikeHatch);
            SettingsGrid.ForcedRecapRow("Tenstrike first shakers:", Overrides.TenstrikeShaker);
            SettingsGrid.ForcedRecapRow("Grand Octet dive:", Overrides.OctetDive);
            SettingsGrid.ForcedRecapRow("Grand Octet Megaflare:", Overrides.OctetMegaflare);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private PerRoleSetting<UcobP3Mark>[] PlayerSettings =>
    [
        Overrides.QuickmarchMegaflare, Overrides.QuickmarchTether, Overrides.BlackfireDive, Overrides.BlackfireMegaflare,
        Overrides.FellruinTether, Overrides.HeavensfallDive, Overrides.TenstrikeHatch, Overrides.TenstrikeShaker, Overrides.OctetMegaflare,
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

    private static UcobP3Turn? TurnRow(UcobP3Turn? turn)
    {
        SettingsGrid.Row("Heavensfall, cones turn:");
        var index = turn is { } picked ? (int)picked + 1 : 0;
        SettingsGrid.ItemWidth(150);
        var changed = ImGui.Combo("##ucobp3hfturn", ref index, TurnLabels, TurnLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Which way each Thermionic Burst pair turns from the last, seen from above with north up.");
        return changed ? index == 0 ? null : (UcobP3Turn)(index - 1) : turn;
    }

    private static bool? OnOffRow(string label, string id, bool? on, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = on is { } picked ? picked ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(80);
        var changed = ImGui.Combo(id, ref index, OnOffLabels, OnOffLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? index == 0 ? null : index == 1 : on;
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
        MarkRow($"{Your}Heavensfall dive:", "##ucobp3hfdive", Overrides.HeavensfallDive,
            "Whether one of Heavensfall's two dive markers, Bahamut's or Twintania's, goes on this seat.");
        MarkRow($"{Your}Tenstrike hatch:", "##ucobp3tshatch", Overrides.TenstrikeHatch,
            "Whether one of Tenstrike's three hatch markers goes on this seat.");
        MarkRow($"{Your}Tenstrike first shakers:", "##ucobp3tsshaker", Overrides.TenstrikeShaker,
            "Whether this seat takes one of Tenstrike's first four Earth Shakers; the other four take the second set.");
        OctetDiveRow();
        MarkRow($"{Your}Grand Octet Megaflare:", "##ucobp3gomega", Overrides.OctetMegaflare,
            "Whether Grand Octet's Megaflare marks this seat. It marks one tank, one healer and two DPS.");
    }

    private void OctetDiveRow()
    {
        SettingsGrid.Row($"{Your}Grand Octet dive:");
        var index = Overrides.OctetDive.Effective(editingSeat) is { } forced ? (int)forced + 1 : 0;
        SettingsGrid.ItemWidth(130);
        var changed = ImGui.Combo("##ucobp3godive", ref index, OctetDiveLabels, OctetDiveLabels.Length);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Which of Grand Octet's eight dive markers this seat takes. Every player takes one: Nael's, each dragon's in the order they dive, Bahamut's, then Twintania's.");
        if (changed) Overrides.OctetDive.Set(editingSeat, index == 0 ? null : (UcobP3OctetDive)(index - 1));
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
