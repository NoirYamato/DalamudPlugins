using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Look;
using AnoMech.Multiplayer;
using AnoMech.Scenarios;
using Dalamud.Bindings.ImGui;
using static AnoMech.Look.Theme;

namespace AnoMech.Windows;

// Seats and host moderation for a multiplayer session, on the main window's page.
internal sealed class PartyCard(MultiplayerManager mp)
{
    private const string MenuId = "##mppeer";
    private const string ConfirmId = "##mpconfirm";

    private static readonly Vector4 Yellow = new(1f, 0.84f, 0.04f, 1f);

    // The player whose menu is open, and where it opened.
    private Guid menuOf;
    private Vector2 menuAt;
    private bool openMenu;
    // Kick or Ban picked from it, confirmed before it is done.
    private (Guid Peer, bool Ban)? pendingConfirm;
    private bool openConfirm;
    private bool showBanned;

    public void Draw()
    {
        Ui.Header($"Party  {mp.Session.Names.Count} of 8");
        Rows.Begin("party");
        DrawSeats();
        DrawUnseated();
        DrawBanned();
        // Locked once Started: the choreography only makes sense replayed from a fresh Start.
        Rows.Section("Testing");
        Rows.Row("Debug AI bot");
        var botControlled = mp.DebugBotControlled;
        if (mp.Session.Started) ImGui.BeginDisabled();
        if (Rows.Switch("debug-bot", ref botControlled)) mp.SetDebugBotControlled(botControlled);
        if (mp.Session.Started) ImGui.EndDisabled();
        Rows.Tip("Testing aid -- your seat is driven locally by the same AI a bot in that seat would use. Entirely client-side. Locked once the fight starts.");
        Rows.End();
#if DEBUG
        RelayUsageReadout.Draw(mp);
#endif
        DrawMenu();
        DrawConfirm();
    }

    private void DrawSeats()
    {
        var myMismatchVsHost = !mp.IsHost && mp.IsVersionMismatched(mp.Session.HostId);
        for (var i = 0; i < 8; i++)
        {
            var role = (PartyRole)i;
            var claimed = mp.Session.ClaimedBy.TryGetValue(role, out var peerId);
            var mine = claimed && peerId == mp.MyPeerId;
            Rows.Row(SettingsGrid.RoleLabel(role));
            if (!claimed) Rows.Note("Bot");
            else if (mine) Rows.State($"{mp.Session.NameOf(peerId)} (you)", Green);
            else ShowPeer(peerId);

            if (mine || !claimed)
            {
                var locked = mp.Session.Started || (!mine && myMismatchVsHost);
                if (locked) ImGui.BeginDisabled();
                if (Rows.Button($"{(mine ? "Release" : "Take")}##seat{i}"))
                {
                    if (mine) mp.ReleaseRole();
                    else mp.ClaimRole(role);
                }
                if (locked) ImGui.EndDisabled();
            }
            else if (mp.IsHost) MenuButton(peerId);
        }
    }

    // Names has everyone who said Hello, seated or not.
    private void DrawUnseated()
    {
        var unseated = mp.Session.Names.Keys
            .Where(id => id != mp.MyPeerId && !mp.Session.ClaimedBy.ContainsValue(id))
            .ToList();
        foreach (var id in unseated)
        {
            Rows.Row("No seat yet");
            ShowPeer(id);
            if (mp.IsHost) MenuButton(id);
        }
    }

    // A ban lasts the session.
    private void DrawBanned()
    {
        if (!mp.IsHost || mp.BannedPeers.Count == 0) return;
        Rows.Row($"Banned ({mp.BannedPeers.Count})");
        if (Rows.Button(showBanned ? "Hide##banned" : "Show##banned")) showBanned = !showBanned;
        if (!showBanned) return;
        foreach (var (id, name) in mp.BannedPeers.ToList())
        {
            Rows.Row(name);
            if (Rows.Button($"Unban##{id}")) mp.UnbanPeer(id);
        }
    }

    private void MenuButton(Guid peerId)
    {
        if (!Rows.Button($"##menu{peerId}", Weight.Glass, Icon.More)) return;
        menuOf = peerId;
        menuAt = ImGui.GetIO().MousePos;
        openMenu = true;
    }

    private void ShowPeer(Guid peerId)
    {
        // The host doesn't ping itself, so its row tracks time since its last broadcast.
        var isHostRow = peerId == mp.Session.HostId;
        var stale = isHostRow ? mp.IsHostStale : mp.IsPeerStale(peerId);
        var (color, about) = isHostRow ? HostStatus(stale, mp.SecondsSinceHostMessage) : Status(mp.GetPeerStatus(peerId), stale);
        var name = mp.Session.NameOf(peerId) + (isHostRow ? " (host)" : "");
        if (mp.IsVersionMismatched(peerId))
        {
            var theirs = mp.Session.Builds.GetValueOrDefault(peerId);
            Rows.State($"{name}: other build", Orange);
            Rows.Tip($"Different plugin build than yours -- everyone needs to match before starting.\nYours: {PluginBuildInfo.Version} ({PluginBuildInfo.ShortChecksum})\nTheirs: {theirs?.Version ?? "?"} ({theirs?.ShortChecksum ?? "?"})\n{about}");
            return;
        }
        Rows.State(name, color);
        Rows.Tip(about);
    }

    // Time since last broadcast, not latency, so no "fair" band.
    private static (Vector4 Color, string About) HostStatus(bool stale, float secondsSince) => stale
        ? (Red, $"No message from the host in {secondsSince:F0}s -- likely disconnected.")
        : (Green, $"Host -- last message {secondsSince:F0}s ago.");

    // Grey for "no number yet", so the dot never reads as a suspicious 0ms.
    private static (Vector4 Color, string About) Status(PeerStatusEntry? status, bool stale)
    {
        var (color, about) = stale ? (Red, "No message received in a while -- likely disconnected.")
            : status is not { } s ? (Tertiary, "Connected -- waiting for a status update...")
            : s.LatencyMs is not { } ms ? (Tertiary, "Connected -- measuring ping...")
            : (ms < 100f ? Green : ms <= 300f ? Yellow : Red, $"Ping: {ms:F0}ms ({(ms < 100f ? "good" : ms <= 300f ? "fair" : "poor")})");
        if (status is { } shown) about += $"\nLast message: {shown.SecondsSinceLastSeen:F0}s ago";
        return (color, about);
    }

    // Seats to move the player to, while no fight runs, then what else the host can do about them.
    private void DrawMenu()
    {
        if (openMenu) ImGui.OpenPopup(MenuId);
        openMenu = false;
        if (!ImGui.IsPopupOpen(MenuId)) return;
        var peer = menuOf;
        var seats = Enumerable.Range(0, 8).Select(i => (PartyRole)i).ToList();
        var seat = seats.FindIndex(role => mp.Session.ClaimedBy.TryGetValue(role, out var holder) && holder == peer);
        var items = new List<(string Label, Action Do)>();
        if (!mp.Session.Started)
        {
            foreach (var role in seats)
            {
                var held = mp.Session.ClaimedBy.TryGetValue(role, out var holder) && holder != peer ? $" ({mp.Session.NameOf(holder)})" : "";
                items.Add(($"Move to {SettingsGrid.RoleLabel(role)}{held}", () => mp.AssignRole(peer, role)));
            }
            if (seat >= 0) items.Add(("Unseat", () => mp.UnassignRole(peer)));
        }
        items.Add(("Kick…", () => (pendingConfirm, openConfirm) = ((peer, false), true)));
        items.Add(("Ban…", () => (pendingConfirm, openConfirm) = ((peer, true), true)));
        if (Ui.Menu(MenuId, items.Select(item => item.Label).ToList(), mp.Session.Started ? -1 : seat, menuAt, Px(170f)) is { } picked) items[picked].Do();
    }

    private void DrawConfirm()
    {
        if (openConfirm) ImGui.OpenPopup(ConfirmId);
        openConfirm = false;
        ImGui.SetNextWindowPos(ImGui.GetMainViewport().GetCenter(), ImGuiCond.Appearing, new Vector2(0.5f));
        using var style = new StyleScope().Var(ImGuiStyleVar.WindowPadding, Px(20f, 18f));
        if (!ImGui.BeginPopup(ConfirmId)) return;
        if (pendingConfirm is not { } confirm)
        {
            ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
            return;
        }
        var who = mp.Session.NameOf(confirm.Peer);
        using (Fonts.Strong.Push()) ImGui.TextUnformatted(confirm.Ban ? $"Ban {who}?" : $"Kick {who}?");
        ImGui.TextDisabled(confirm.Ban
            ? "They stay out of this session until you unban them."
            : "They can come back with the session code. Mid-fight it ends the run.");
        Ui.Gap(8f);
        if (Ui.Button("Cancel", Weight.Glass, null, Px(130f), 34f)) (pendingConfirm, _) = (null, Close());
        ImGui.SameLine();
        if (Ui.Button(confirm.Ban ? "Ban" : "Kick", Weight.Destructive, null, Px(130f), 34f))
        {
            if (confirm.Ban) mp.BanPeer(confirm.Peer);
            else mp.KickPeer(confirm.Peer);
            (pendingConfirm, _) = (null, Close());
        }
        ImGui.EndPopup();
    }

    private static bool Close()
    {
        ImGui.CloseCurrentPopup();
        return true;
    }
}
