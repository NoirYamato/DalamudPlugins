using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Implementations;
using AnoMech.Look;
using AnoMech.Multiplayer;
using AnoMech.Network;
using AnoMech.Scenarios;
using Dalamud.Bindings.ImGui;
using Dalamud.Utility;
using static AnoMech.Look.Theme;

namespace AnoMech.Windows;

// The multiplayer parts of the main window: the setup screen it switches to, the session's cards on the page, and what its
// Start button and settings do in one.
internal sealed class MultiplayerUi
{
    // Hidden until EmbeddedRelay is backed by a real server.
    private static bool ShowEmbeddedServer => false;
    private const string LockedWhileRunning = "Locked while the fight is running -- changes apply to the next start.";

    private readonly Plugin plugin;
    private readonly MultiplayerManager mp;
    private readonly PartyCard party;
    private string joinCode = "";
    private bool codeEntered;
    private string? embeddedError;
    // Shown until the code is edited.
    private (string Code, string Message)? codeError;

    private string Code => joinCode.Trim().ToUpperInvariant();
    private string? ShownCodeError => codeError is { } error && error.Code == Code ? error.Message : null;

    internal MultiplayerUi(Plugin plugin)
    {
        this.plugin = plugin;
        mp = Plugin.Multiplayer;
        party = new PartyCard(mp);
    }

    // ObjectTable.LocalPlayer is main-thread-only, so the name is read at Host/Join time.
    private void UseCharacterName()
    {
        if (Plugin.ObjectTable.LocalPlayer?.Name.TextValue is { Length: > 0 } name)
            mp.DisplayName = name;
    }

    // ---- Setup screen ---------------------------------------------------------------------

    internal void DrawSetupScreen(Action back)
    {
        var size = ImGui.GetWindowSize();
        using (new StyleScope().Var(ImGuiStyleVar.WindowPadding, Px(28f, 0f)))
            ImGui.BeginChild("multiplayer", size, false, ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground);
        ImGui.SetCursorPosY(Px(12f));
        if (Ui.Button("Back", Weight.Glass, Icon.Left)) back();
        Ui.Gap(10f);
        var at = ImGui.GetCursorScreenPos();
        Paint.Text(Fonts.Title, at, "Multiplayer", new Vector4(1f));
        ImGui.Dummy(new Vector2(1f, Px(40f)));
        Ui.Paragraph("Host a session and share its code, or join one.", Secondary, Fonts.Body, 0f);
        Ui.Gap(14f);

        var mistyped = ShownCodeError is not null;
        if (mp.ConnectionError is { } err && !mistyped)
        {
            Ui.Banner($"Connection failed: {err}", Red);
            Ui.Gap(14f);
        }
        else if (mp.SessionEndReason is { } endReason && !mistyped)
        {
            Ui.Banner(endReason, Orange);
            Ui.Gap(14f);
        }

        if (ShowEmbeddedServer) DrawEmbedded();
        var serverProblem = DrawServer();
        Ui.Gap(16f);
        DrawHostAndJoin(serverProblem);
        ImGui.EndChild();
    }

    private void DrawEmbedded()
    {
        Rows.Begin("embedded");
        Rows.Row("Server on this PC", "Run the server here and host a session on it");
        if (Rows.Button("Run"))
        {
            UseCharacterName();
            embeddedError = mp.HostEmbeddedSession(Plugin.Config.EmbeddedRelayPort);
        }
        Rows.End();
        if (embeddedError != null) Ui.Banner(embeddedError, Red);
        Ui.Gap(16f);
    }

    private void DrawHostAndJoin(string? serverProblem)
    {
        var relayUrl = Plugin.Config.ActiveRelayUrl();
        var group = RelayGroups.Current;
        Ui.Header("Session");
        Rows.Begin("session");
        Rows.Row("Host", "You pick the scenario and start the runs");
        if (serverProblem != null) ImGui.BeginDisabled();
        if (Rows.Button("Host a session", Weight.Prominent))
        {
            UseCharacterName();
            embeddedError = null;
            codeError = null;
            mp.HostSession(group is null
                ? [relayUrl]
                : RelayGroups.HostOrder(group, Plugin.Config.HostRelayUrl, RelayPings.Of).Select(m => RelayGroups.DialUrl(group, m, relayUrl)).ToList());
        }
        if (serverProblem != null) Rows.Tip(serverProblem);
        if (serverProblem != null) ImGui.EndDisabled();

        // The code only matters for joining: a hosted session gets one from the server.
        var code = Code;
        var codeProblem = code.Length == 0 ? "Type the session code first."
            : RelayWire.IsValidCode(code) ? null
            : code.Length != RelayWire.CodeLength ? $"A session code is {RelayWire.CodeLength} characters."
            : "Session codes never contain 0, O, 1 or I. Check it for typos.";
        Rows.Row("Join", "With the code the host gives you");
        if (serverProblem != null) ImGui.BeginDisabled();
        Rows.Custom(Px(130f), width => codeEntered |= Ui.Field("##joincode", "Session code", ref joinCode, 16, width,
            ImGuiInputTextFlags.CharsUppercase | ImGuiInputTextFlags.EnterReturnsTrue));
        if (codeProblem != null && serverProblem == null) ImGui.BeginDisabled();
        var join = Rows.Button("Join") || codeEntered;
        codeEntered = false;
        if ((serverProblem ?? codeProblem) is { } joinBlocked) Rows.Tip(joinBlocked);
        if (codeProblem != null || serverProblem != null) ImGui.EndDisabled();
        Rows.End();

        if (join && serverProblem == null)
        {
            // The server has listed every member of its group, so a code naming none of them is mistyped.
            var problem = codeProblem ?? (group is not null && RelayGroups.Confirmed && group.Member(RelayWire.CodeServer(code)) is null
                ? $"No server has a session {code}. Check the code for typos."
                : null);
            codeError = problem is null ? null : (code, problem);
            if (problem is null)
            {
                UseCharacterName();
                embeddedError = null;
                mp.JoinSession(RelayGroups.JoinUrl(group, code, relayUrl), code);
            }
        }
        if (ShownCodeError is { } problemWithIt) SettingsGrid.Problem(problemWithIt);
    }

    internal const string RelayReadmeUrl = "https://github.com/anomek/AnoMech/blob/master/AnoMech.Relay.Host/README.md";

    internal static void DrawLink(string label, string url)
    {
        if (Ui.Button(label, Weight.Plain)) Util.OpenLink(url);
        Ui.Tooltip(url);
    }

    // The server Host and Join use, as picked in Settings. Returns why it can't be used yet.
    private string? DrawServer()
    {
        var config = Plugin.Config;
        var url = config.ActiveRelayUrl();
        var valid = IsPlausibleRelayUrl(url);
        var (state, needsPassword) = valid ? RelayServerStatus.Of(url) : default;
        var group = valid ? RelayGroups.Current : null;
        if (group is not null) RelayPings.Measure(url, group);

        Ui.Header("Server");
        Rows.Begin("server");
        Rows.Row(!valid ? "No address set" : config.UseCustomRelay ? url : "Default server",
            group is not null ? HostTarget(group) : config.UseCustomRelay ? "Custom server" : DefaultRelay.Location,
            group is null ? null : "Sessions you host run on this server. Players who join are connected to it automatically.\nPick a different server in Settings.");
        if (valid) ServerStatus(state);
        if (Rows.Button("Change…")) plugin.OpenSettings();
        Rows.End();

        if (!valid) return "Enter your server's address in Settings first.";
        if (!needsPassword || config.TokenForRelay(url).Length != 0) return null;
        const string passwordMissing = "This server needs a password. Enter it in Settings.";
        Ui.Gap(8f);
        Ui.Banner(passwordMissing, Orange);
        return passwordMissing;
    }

    // Where a session hosted now would run.
    private static string HostTarget(RelayGroupInfo group)
    {
        var chosen = Plugin.Config.HostRelayUrl;
        var target = RelayGroups.HostOrder(group, chosen, RelayPings.Of)[0];
        return RelayGroups.SameServer(target.Url, chosen) ? $"{target.Location}{PingSuffix(target.Url)} (picked in Settings)"
            : RelayPings.Of(target.Url) is not null ? $"Closest: {target.Location}{PingSuffix(target.Url)}"
            : RelayPings.Measuring ? "Finding the closest server…"
            : target.Location;
    }

    internal static string PingSuffix(string url) => RelayPings.Of(url) is { } ms ? $" · {ms:F0} ms" : "";

    // In the open row.
    internal static void ServerStatus(RelayServerStatus.Reachability state)
    {
        switch (state)
        {
            case RelayServerStatus.Reachability.Online:
                Rows.State("Online", Green);
                break;
            case RelayServerStatus.Reachability.Unreachable:
                Rows.State("Can't reach", Red);
                Rows.Tip("No answer from this server. Check the address, or try again later.");
                break;
            default:
                Rows.State("Checking…", Tertiary);
                break;
        }
    }

    // Fails fast on a blank/garbled field, not reachability. A bare "host:port" parses as an
    // absolute URI on its own (scheme "host"), so "://" is checked first.
    internal static bool IsPlausibleRelayUrl(string url)
    {
        var trimmed = url.Trim();
        if (trimmed.Length == 0) return false;
        if (trimmed.Contains("://", StringComparison.Ordinal))
            return Uri.TryCreate(trimmed, UriKind.Absolute, out var explicitUri)
                && explicitUri.Scheme is "ws" or "wss" or "http" or "https";
        return Uri.TryCreate($"ws://{trimmed}", UriKind.Absolute, out var probe) && !string.IsNullOrEmpty(probe.Host);
    }

    // ---- The session on the page ----------------------------------------------------------

    internal void DrawSession(ScenarioSelection? selection)
    {
        DrawSessionMessages(selection);
        Ui.Header("Session");
        Rows.Begin("session");
        var joining = !mp.IsHost && !mp.EverHeardFromHost;
        if (mp.IsHostConnecting || joining)
        {
            Rows.Row(mp.IsHostConnecting ? "Starting session…" : $"Joining {mp.SessionCode}", joining && !mp.IsHostConnecting ? JoinProgress() : null);
            if (Rows.Button("Cancel")) LeaveSession();
            Rows.End();
            return;
        }

        Rows.Row(mp.IsHost ? "Hosting" : $"Joined {mp.SessionCode}", mp.IsHost ? null : $"Host: {mp.Session.NameOf(mp.Session.HostId)}");
        var (color, words, about) = Connection();
        Rows.State(words, color);
        Rows.Tip(about);
        if (Rows.Button("Disconnect", Weight.Destructive))
        {
            LeaveSession();
            Rows.End();
            return;
        }
        Rows.Tip(mp.IsHost
            ? "End the session for everyone and go back to solo play."
            : "Leave the session and go back to solo play. Mid-fight this ends the run for everyone.");
        if (mp.IsHost && mp.SessionCode is { } code)
        {
            Rows.Row("Session code");
            Rows.Note(code);
            if (Rows.Button("Copy", Weight.Glass, Icon.Copy)) ImGui.SetClipboardText(code);
            Rows.Tip(Plugin.Config.UseCustomRelay
                ? "Copy the session code. Others join with it and your server's address."
                : "Copy the session code. Anyone on the default server can join with it.");
        }
        if (mp.Embedded.IsRunning)
        {
            Rows.Row("Server on this PC", "It stops when you leave");
            Rows.State($"Port {mp.Embedded.Port}", Green);
        }
        Rows.End();
        Ui.Gap(16f);
        party.Draw();
    }

    // Where the join is, and how long until it gives up.
    private string JoinProgress()
    {
        var step = mp.IsReconnecting ? "Can't reach the server, retrying"
            : mp.IsWaitingForHost ? "Waiting for the host to answer"
            : "Connecting to the server";
        return $"{step} ({mp.JoinElapsedSeconds:F0} of {MultiplayerManager.JoinDeadlineSeconds:F0} s)";
    }

    private (Vector4 Color, string Words, string About) Connection()
    {
        var (color, words, about) = mp.IsConnected
            ? (mp.IsEncrypted ? Green : Orange, "Connected",
                (RelayGroups.LocationOf(mp.RelayUrl) is { } location ? $"Connected to the server in {location}" : "Connected to the server")
                + (mp.IsEncrypted ? " (encrypted)."
                    : mp.FellBackToUnencrypted ? " -- NOT encrypted, this server doesn't support wss://."
                    : " -- NOT encrypted.")
                + (mp.SupportsCompression ? "" : "\nThis server doesn't support compression."))
            : mp.IsReconnecting ? (Orange, "Reconnecting", $"Reconnecting to the server... (attempt {mp.ReconnectAttempt})")
            : (Red, "Not connected", "Not connected to the server.");
        if (!mp.IsConnected && mp.ConnectionError is { } err) about += $"\nLast error: {err}";
        return (color, words, about);
    }

    internal void LeaveSession()
    {
        mp.LeaveSession();
        // Leave() assumes a zone was entered.
        if (Plugin.Game.World.Map.IsInInstance) Plugin.Game.Leave();
    }

    // ---- Start ----------------------------------------------------------------------------

    // The bar's first button in a session: what it says, why it can't be pressed, and what it does.
    internal (string Label, string? Refusal, Action Press) StartButton(ScenarioSelection? selection)
        => mp.IsHost
            ? (mp.StartWaitingOn != null || mp.IsStartCheckPending ? "Waiting to start…" : "Start", StartBlockedReason(selection), () => mp.StartScenario(selection))
            : ("Waiting for host", "The host starts the runs.", () => { });

    // Warnings and errors, above the session's cards.
    private void DrawSessionMessages(ScenarioSelection? selection)
    {
        if (mp.IsHostConnecting) return;
        if (!mp.IsHost && !mp.EverHeardFromHost)
        {
            if (mp.ConnectionError is { } joinError) Say($"Last attempt: {joinError}", Orange);
            return;
        }

        if (!mp.IsConnected)
        {
            Say(mp.IsReconnecting
                    ? $"Reconnecting to the server... (attempt {mp.ReconnectAttempt})"
                    : "Not connected to the server.",
                mp.IsReconnecting ? Orange : Red, mp.ConnectionError is { } err ? $"Last error: {err}" : null);
        }

        // Shown with both checksums rather than as a silently rejected Claim.
        if (!mp.IsHost && mp.IsVersionMismatched(mp.Session.HostId))
        {
            var hostBuild = mp.Session.Builds.GetValueOrDefault(mp.Session.HostId);
            Say($"Different {Plugin.DisplayName} build than the host -- update before taking a seat.", Orange,
                $"Yours: {PluginBuildInfo.Version} ({PluginBuildInfo.ShortChecksum})\nHost: {hostBuild?.Version ?? "?"} ({hostBuild?.ShortChecksum ?? "?"})");
        }

        if (mp.IsHost)
        {
            if (mp.IsStartCheckPending) Say("Checking everyone's ready...", Blue);
            else if (mp.StartWaitingOn is { } waitingOn) Say($"Waiting for {waitingOn} to settle...", Blue);
            else if (mp.StartCheckFailureReason is { } startFail) Say(startFail, Red);
            else if (mp.IsConnected && StartBlockedReason(selection) is { } blocked && !mp.Session.Started) Say(blocked, Orange);
            else if (OwnStartRefusal() is { } own) Say(own, Orange);
            else if (mp.RunEndReason is { } runEnd) Say($"Last run ended: {runEnd}", Orange);
        }
        else if (OwnStartRefusal() is { } own) Say(own, Orange);
        else if (mp.RunEndReason is { } runEnd) Say($"Last run ended: {runEnd}", Orange);
    }

    private static void Say(string message, Vector4 color, string? more = null)
    {
        Ui.Banner(more is null ? message : $"{message}\n{more}", color, color == Blue ? Icon.Info : Icon.Warning);
        Ui.Gap(10f);
    }

    // What keeps this client out of a run, shown before anyone presses Start; a settle passes by itself.
    private string? OwnStartRefusal()
        => mp.IsConnected && !mp.Session.Started && ZoneControl.StartBlockedReason(out var settling) is { } blocked && settling == null
            ? $"You can't start a run yet: {blocked}."
            : null;

    private string? StartBlockedReason(ScenarioSelection? selection)
    {
        if (!mp.IsConnected) return "Not connected to the server.";
        if (selection is not { Scenario: { SupportsMultiplayer: true } scenario })
            return "Select a multiplayer-supported scenario.";
        if (selection.Strat is null) return "No strat available for the selected scenario/region.";
        var conflicts = scenario.SettingsConflicts;
        if (conflicts.Count > 0)
            return $"The fight can't produce these settings together:\n{string.Join("\n", conflicts)}";
        if (mp.Session.ClaimedBy.Values.Any(mp.IsVersionMismatched))
            return "A player is on a different plugin build -- everyone needs to match.";
        if (mp.MyClaimedRole == null) return "Take a seat in the Party card first.";
        // A connected person without a seat would be left behind at Start.
        var seated = mp.Session.ClaimedBy.Values.ToHashSet();
        if (mp.Session.Names.Keys.FirstOrDefault(id => !seated.Contains(id)) is var unseated && unseated != Guid.Empty)
            return $"{mp.Session.NameOf(unseated)} hasn't taken a seat.";
        return null;
    }

    // ---- Scenario settings ----------------------------------------------------------------

    // The host edits the scenario as in solo play; everyone else sees what the host forced.
    // Speed is deliberately absent: a session always runs at 1x.
    internal void DrawScenarioSettings(IScenario scenario)
    {
        if (!mp.IsHost)
        {
            var lines = mp.Session.ScenarioSettings;
            Rows.Begin("host-settings");
            foreach (var line in lines)
            {
                var parts = line.Split(": ", 2);
                Rows.Row(parts[0]);
                if (parts.Length > 1) Rows.Note(parts[1]);
            }
            Rows.End();
            Rows.Note(lines.Count == 0 ? "Set by the host: everything random." : "Set by the host.");
            return;
        }
        if (!scenario.SupportsMultiplayer)
        {
            Rows.Note("This scenario doesn't support multiplayer.");
            return;
        }
        if (mp.Session.Started) Rows.Note(LockedWhileRunning);
        if (mp.Session.Started) ImGui.BeginDisabled();
        scenario.DrawSettings();
        if (mp.Session.Started) ImGui.EndDisabled();
        DrawPerPlayerSettings(scenario, mp.Session.Started);
        scenario.DrawMultiplayerSettings();
    }

    // The mechanic a given player carries (a number, an Accretion, a tether) is a different
    // question from the fight-wide rolls, so it has a card of its own.
    private static void DrawPerPlayerSettings(IScenario scenario, bool locked)
    {
        if (!scenario.HasPerPlayerSettings) return;
        Ui.Gap(16f);
        Ui.Header("Mechanics per player");
        if (locked) ImGui.BeginDisabled();
        ImGui.PushID("per-player");
        scenario.DrawPerPlayerSettings();
        ImGui.PopID();
        if (locked) ImGui.EndDisabled();
        Rows.Note(PerRole.SeatsActive
            ? "Pick a seat, then what that player gets. Anyone left on Auto gets the fight's own roll."
            : "Yours only. Anything left on Auto gets the fight's own roll.");
    }
}
