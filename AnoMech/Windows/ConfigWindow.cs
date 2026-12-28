using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Look;
using AnoMech.Multiplayer;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using static AnoMech.Look.Theme;

namespace AnoMech.Windows;

internal sealed class ConfigWindow : GlassWindow, IDisposable
{
    private const float HeaderHeight = 58f;

    private readonly Plugin plugin;
    private readonly Configuration configuration;
    private string customRelayUrl;
    private string relayPassword;
    private bool askedForLocations;

    public ConfigWindow(Plugin plugin) : base($"{Plugin.DisplayName} Settings###NoirMechSettings", 20f, Vector2.Zero)
    {
        this.plugin = plugin;
        Size = new Vector2(480f, 640f);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(440f, 320f), MaximumSize = new Vector2(620f, 1200f) };

        configuration = Plugin.Config;
        customRelayUrl = configuration.RelayServerUrl;
        relayPassword = configuration.TokenForRelay(configuration.ActiveRelayUrl());
    }

    public void Dispose() { }

    protected override void DrawContent()
    {
        var size = ImGui.GetWindowSize();
        var from = ImGui.GetWindowPos();
        Paint.TextOnLine(Fonts.Title, from.X + Px(18f), from.Y + Px(28f), "Settings", new Vector4(1f));
        ImGui.SetCursorPos(new Vector2(size.X - Px(14f + ControlHeight), Px(14f)));
        if (Ui.Round("close", Icon.Close)) IsOpen = false;
        Ui.Tooltip("Close");

        ImGui.SetCursorPos(new Vector2(0f, Px(HeaderHeight)));
        using (new StyleScope().Var(ImGuiStyleVar.WindowPadding, Px(18f, 0f)))
            ImGui.BeginChild("settings", new Vector2(size.X, size.Y - Px(HeaderHeight)), false,
                ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollbar);
        DrawRuns();
        DrawActions();
        DrawServer();
        DrawDiagnostics();
        ImGui.Dummy(new Vector2(1f, Px(14f)));
        Ui.ScrollThumb(bottom: 14f);
        var scrolled = ImGui.GetScrollY() > 0f;
        ImGui.EndChild();
        if (scrolled) Paint.Line(from + new Vector2(0f, Px(HeaderHeight)), from + new Vector2(size.X, Px(HeaderHeight)), Hairline);
    }

    // A switch's row: `set` keeps the new value, which is then saved.
    private void Setting(string label, string about, bool on, Action<bool> set)
    {
        Rows.Row(label);
        if (Rows.Switch(label, ref on))
        {
            set(on);
            configuration.Save();
        }
        Rows.Tip(about);
    }

    private void DrawRuns()
    {
        Ui.Header("Runs");
        Rows.Begin("runs");
        Setting("Open when entering an inn", $"Bring up the {Plugin.DisplayName} window as you enter an inn room.",
            configuration.OpenSimMenuOnInn, on => configuration.OpenSimMenuOnInn = on);
        Setting("Shrink to the run bar during runs",
            "While a run stands, only its buttons show, on a bar where you last left it. Stop or Leave brings the whole window back.",
            configuration.AutoCollapseWhileRunning, on =>
            {
                configuration.AutoCollapseWhileRunning = on;
                plugin.RunBarSettingChanged();
            });
        Setting("Fight music", "Play the fight's own music during a run.", !configuration.SuppressBgm, on => configuration.SuppressBgm = !on);
        Setting("Turn off auto-restart after a failed run", "On: a failed run turns auto-restart off.\nOff: auto-restart stays on and restarts after a failed run too.",
            configuration.AutoDisableAutoRestart, on => Plugin.Practice.AutoDisableAutoRestart = configuration.AutoDisableAutoRestart = on);
        Setting("Bots play their rotation",
            "The bots face the boss and use their job's actions on it between mechanics. It is only for show: nothing takes damage. Not in multiplayer.",
            configuration.BotRotations, on => configuration.BotRotations = on);
        Setting("Success and failure marks", "Show the game's own mark over a mechanic that went right or wrong, in place of the failure banner.",
            configuration.EnableMechanicResultMarks, on => configuration.EnableMechanicResultMarks = on);
        Rows.End();
        Ui.Gap(16f);
    }

    private void DrawActions()
    {
        Ui.Header("Your actions");
        Rows.Begin("actions");
        Setting("Resolve your own actions", "Your actions take effect in the sim: mitigation, statuses, cooldowns, limit breaks.", configuration.EnableUserActions, on =>
        {
            configuration.EnableUserActions = on;
            if (on) Natives.UserActions.Enable();
            else Natives.UserActions.Disable();
        });
        if (configuration.EnableUserActions)
        {
            Setting("Require tank mitigation", "Some tankbusters (depending on scenario support) will check your mitigation.",
                configuration.EnableTankMitigation, on => configuration.EnableTankMitigation = on);
            Rows.Row("Slidecast window");
            if (Rows.Step("slidecast", $"{configuration.CastInterruptThreshold:0.00} s") is { } step)
            {
                configuration.CastInterruptThreshold = MathF.Round(Math.Clamp(configuration.CastInterruptThreshold + step * 0.05f, 0f, 5f), 2);
                configuration.Save();
            }
            Rows.Tip("How long before a cast ends you can move without interrupting it.");
        }
        Rows.End();
        Ui.Gap(16f);
    }

    private void DrawDiagnostics()
    {
        Ui.Header("Diagnostics");
        Rows.Begin("diagnostics");
        Rows.Row("Logs folder");
        if (Rows.Button("Open", Weight.Glass, Icon.Folder)) Plugin.LogManager.OpenLogsFolder();
        Setting("Event logging", "Write every run's events to a file in the logs folder.", configuration.EnableEventLogging, on =>
        {
            configuration.EnableEventLogging = on;
            if (on) Plugin.LogManager.Open();
            else Plugin.LogManager.Close();
        });
#if DEBUG
        Setting("Safe mode (debug)",
            "On: you're cut off from server traffic while in the sim zone, and won't see players joining or leaving the party, ready checks, or duty pops.\n"
            + "Off: server packets reach the engine, so you'll see them. It's easier to break the sim zone this way. You still can't send anything to the server while in the instance.",
            configuration.SafeMode, on => configuration.SafeMode = on);
#endif
        Rows.End();
    }

    private void DrawServer()
    {
        var activeUrl = configuration.ActiveRelayUrl();
        var valid = MultiplayerUi.IsPlausibleRelayUrl(activeUrl);
        // Only a server the player typed in, or asked about, is contacted from here: opening Settings
        // mustn't contact the default server for someone who never uses multiplayer. The Multiplayer
        // screen asks.
        var ask = configuration.UseCustomRelay || (askedForLocations && !RelayGroups.Known);
        (RelayServerStatus.Reachability State, bool RequiresPassword)? status =
            !valid ? null : ask ? RelayServerStatus.Of(activeUrl) : RelayServerStatus.Known(activeUrl);

        Ui.Header("Multiplayer server");
        Rows.Begin("server");
        Rows.Row("Server");
        if (status is { } known) MultiplayerUi.ServerStatus(known.State);
        if (Rows.Option("Default", !configuration.UseCustomRelay)) UseCustomRelay(false);
        if (Rows.Option("Custom", configuration.UseCustomRelay)) UseCustomRelay(true);
        if (configuration.UseCustomRelay)
        {
            Rows.Row("Address");
            Rows.Custom(Px(240f), width =>
            {
                if (!Ui.Field("##relayUrl", "relay.example.com:7890", ref customRelayUrl, 256, width)) return;
                configuration.RelayServerUrl = customRelayUrl;
                configuration.Save();
                // Shows the password saved for this server, if any. Hidden rather than cleared while
                // the address points elsewhere, so a typo doesn't lose it.
                relayPassword = configuration.TokenForRelay(customRelayUrl);
            });
        }
        DrawLocations(configuration.UseCustomRelay ? null : DefaultRelay.Location);
        if (status?.RequiresPassword ?? false) DrawPassword();
        DrawHostOn();
        if (configuration.UseCustomRelay)
        {
            Rows.Row("Run your own server");
            if (Rows.Button("How to", Weight.Glass, Icon.External)) Dalamud.Utility.Util.OpenLink(MultiplayerUi.RelayReadmeUrl);
            Rows.Tip(MultiplayerUi.RelayReadmeUrl);
        }
        Rows.End();
        if (configuration.UseCustomRelay && !valid && !string.IsNullOrWhiteSpace(customRelayUrl))
        {
            Ui.Gap(8f);
            Ui.Banner("Doesn't look like a valid server address.", Red);
        }
        if (Plugin.Multiplayer.InSession) Rows.Note("Changes apply the next time you host or join.");
        Ui.Gap(16f);
    }

    // A default server may run in several locations, which only its list says: until that's
    // fetched, naming the one built in would read as the only one. Pings come from the
    // Multiplayer screen; Settings never measures them.
    private void DrawLocations(string? builtIn)
    {
        if (!RelayGroups.Known)
        {
            if (builtIn == null) return;
            Rows.Row("Locations");
            if (Rows.Button("See available")) askedForLocations = true;
            Rows.Tip("Asks the default server which locations it has.");
            return;
        }
        if (RelayGroups.Current is { Members.Length: > 1 }) return;
        if ((RelayGroups.Current?.Members[0].Location ?? builtIn) is not { } location) return;
        Rows.Row("Location");
        Rows.Note(location);
    }

    // The group's locations, one of which hosts.
    private void DrawHostOn()
    {
        if (RelayGroups.Current is not { Members.Length: > 1 } group) return;
        var index = Array.FindIndex(group.Members, m => RelayGroups.SameServer(m.Url, configuration.HostRelayUrl)) + 1;
        Rows.Row("Host on");
        if (Rows.Pick("hostOn", ref index, ["Closest (automatic)", .. group.Members.Select(m => $"{m.Location}{MultiplayerUi.PingSuffix(m.Url)}")]))
        {
            configuration.HostRelayUrl = index == 0 ? "" : group.Members[index - 1].Url;
            configuration.Save();
        }
        Rows.Tip("Where sessions you host run. Players who join are connected there automatically.");
    }

    private void UseCustomRelay(bool custom)
    {
        configuration.UseCustomRelay = custom;
        configuration.Save();
        relayPassword = configuration.TokenForRelay(configuration.ActiveRelayUrl());
    }

    private void DrawPassword()
    {
        Rows.Row("Password");
        Rows.Custom(Px(240f), width =>
        {
            if (!Ui.Field("##relayToken", "Server password", ref relayPassword, 128, width, ImGuiInputTextFlags.Password)) return;
            configuration.RelayAccessToken = relayPassword;
            configuration.RelayTokenOrigin = Configuration.OriginOf(configuration.ActiveRelayUrl());
            configuration.Save();
        });
    }
}
