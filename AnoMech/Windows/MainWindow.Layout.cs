using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Look;
using AnoMech.Scenarios;
using Dalamud.Bindings.ImGui;
using static AnoMech.Look.Theme;

namespace AnoMech.Windows;

// The window's page: the duty's banner behind its name, its phases, the run's switches, the setup and the settings, with
// the run buttons on a bar that stays put under it.
internal partial class MainWindow
{
    private const float Radius = 20f;
    private const float HeroHeight = 218f;
    private const float Margin = 18f;
    private const float BarHeight = 56f;
    private const float Inset = 8f;

    private static readonly Vector2 DefaultSize = new(820f, 664f);
    private Vector2 LeastSize => new(float.Lerp(480f, 710f, _sidebarShown), 420f);

    internal bool ShowSettings { get; set; }
    private float _scrolled;

    protected override void DrawContent()
    {
        var from = ImGui.GetWindowPos();
        SeeCompactSpot(from);
        if (ShowingMultiplayerSetup)
        {
            multiplayerUi.DrawSetupScreen(() => _showMultiplayerSetup = false);
            DrawWindowButtons();
            return;
        }
        var size = ImGui.GetWindowSize();
        var sidebar = SidebarWidth();
        if (_selectedScenario is { } scenario)
        {
            DrawHero(scenario, from, size.X);
            DrawPage(scenario, sidebar, size);
            DrawBar(sidebar, size);
            DrawRunningTitle(scenario, sidebar, size);
        }
        DrawSidebar(sidebar, size);
        DrawWindowButtons();
    }

    private void DrawHero(IScenario scenario, Vector2 from, float width)
    {
        var lift = MathF.Min(_scrolled, Px(HeroHeight));
        if (lift >= Px(HeroHeight)) return;
        var to = from + new Vector2(width, Px(HeroHeight) - lift);
        if (DutyArt.Of(scenario.Phase.Zone.TerritoryId) is { } art)
            Paint.ArtFading(art, from, to, Px(Radius), new Vector2(0.5f, 0.42f), holds: 0.30f, alpha: 0.95f - 0.35f * lift / Px(HeroHeight));
        // Darkest behind the name, whatever the banner is there.
        float top = from.Y + Px(HeroHeight * 0.30f) - lift, name = from.Y + Px(HeroHeight - 100f) - lift, foot = from.Y + Px(HeroHeight) - lift;
        Paint.Scrim(new Vector2(from.X, MathF.Max(top, from.Y + Px(Radius))), new Vector2(from.X + width, MathF.Max(name, from.Y + Px(Radius))), 0f, 0.50f);
        Paint.Scrim(new Vector2(from.X, MathF.Max(name, from.Y + Px(Radius))), new Vector2(from.X + width, MathF.Max(foot, from.Y + Px(Radius))), 0.50f, 0f);
    }

    private const float TitleHeight = ControlHeight + 14f;
    private float TitleShown => Math.Clamp((_scrolled - Px(HeroHeight - 110f)) / Px(40f), 0f, 1f);

    // Once the name has scrolled away, a bar of its own keeps it, and the page from running under the window's buttons.
    private void DrawRunningTitle(IScenario scenario, float left, Vector2 window)
    {
        var shown = TitleShown;
        if (shown <= 0f) return;
        ImGui.SetCursorPos(new Vector2(left + Px(Inset), Px(Inset)));
        using var bare = new StyleScope().Var(ImGuiStyleVar.WindowPadding, Vector2.Zero).Var(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * shown);
        ImGui.BeginChild("running-title", new Vector2(window.X - left - Px(Inset) * 2f, Px(TitleHeight)), false,
            ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollWithMouse);
        var min = ImGui.GetWindowPos();
        var max = min + ImGui.GetWindowSize();
        Paint.Frost(min, max, Px(TitleHeight / 2f), new Vector4(0.13f, 0.13f, 0.14f, 0.50f), shown);
        Paint.TextOnLine(Fonts.Strong, min.X + Px(float.Lerp(48f, 18f, _sidebarShown)), (min.Y + max.Y) / 2f, scenario.DisplayName(), Text, max.X - min.X - Px(150f));
        ImGui.EndChild();
    }

    // The settings and close buttons, over everything else.
    private void DrawWindowButtons()
    {
        var closes = !Plugin.Game.World.Map.IsInInstance;
        var button = Px(ControlHeight);
        ImGui.SetCursorPos(new Vector2(ImGui.GetWindowSize().X - Px(Inset + 7f) - button * (closes ? 2 : 1) - (closes ? Px(Gap) : 0f), Px(Inset + 7f)));
        using var chrome = new StyleScope().Var(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (ImGui.BeginChild("window-buttons", new Vector2(button * 2 + Px(Gap), button), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground))
        {
            if (Ui.Round("settings", Icon.Settings)) plugin.ToggleConfigUi();
            Ui.Tooltip("Settings");
            if (closes)
            {
                ImGui.SameLine();
                if (Ui.Round("close", Icon.Close)) IsOpen = false;
                Ui.Tooltip("Close");
            }
        }
        ImGui.EndChild();
    }

    private void DrawPage(IScenario scenario, float left, Vector2 window)
    {
        ImGui.SetCursorPos(new Vector2(left, 0f));
        using (new StyleScope().Var(ImGuiStyleVar.WindowPadding, Px(Margin, 0f)))
            ImGui.BeginChild("page", new Vector2(window.X - left, window.Y - Px(Inset + BarHeight / 2f)), false,
                ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollbar);
        _scrolled = ImGui.GetScrollY();
        // Cut under the running title, as it is under the bar.
        var top = ImGui.GetWindowPos() + new Vector2(0f, Px(Inset + TitleHeight / 2f) * TitleShown);
        ImGui.PushClipRect(top, ImGui.GetWindowPos() + ImGui.GetWindowSize(), true);
        DrawTitle(scenario);
        DrawPhases(scenario);
        Ui.Gap(14f);
        DrawWarnings();
        if (InSession)
        {
            multiplayerUi.DrawSession(Selection);
            Ui.Gap(14f);
        }
        DrawSwitches();
        Ui.Gap(16f);
        DrawSetup(scenario);
        Ui.Gap(16f);
        DrawSettings(scenario);
#if DEBUG
        Ui.Gap(16f);
        DrawDebug();
#endif
        ImGui.Dummy(new Vector2(1f, Px(BarHeight / 2f + 14f)));
        Ui.ScrollThumb(top: 58f, bottom: BarHeight / 2f + Inset);
        ImGui.PopClipRect();
        ImGui.EndChild();
    }

    private void DrawTitle(IScenario scenario)
    {
        var from = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        DrawPills(scenario, from + new Vector2(Px(Inset + 7f + ControlHeight + Gap - Margin) * (1f - _sidebarShown), Px(Inset + 7f)));
        var phase = scenario.Phase;
        var caption = phase.Name.Length > 0 && phase.Name != scenario.Name ? $"{phase.Zone.Name}  ·  {phase.Name}" : phase.Zone.Name;
        Paint.TextOnLine(Fonts.StrongCaption, from.X, from.Y + Px(HeroHeight - 100f), caption, Text, width);
        Paint.TextOnLine(Fonts.Title, from.X - 1f, from.Y + Px(HeroHeight - 74f), scenario.Name, new Vector4(1f), width);
        ImGui.Dummy(new Vector2(1f, Px(HeroHeight - 46f)));
        ImGui.SetCursorScreenPos(from + new Vector2(0f, Px(HeroHeight - 46f)));
    }

    // What went wrong in the last run, a line each.
    private static string Issues() => string.Join('\n', Plugin.Game.LastRun?.Issues.Select(issue => $"{issue.Time:F1} s   {issue.Description}") ?? []);

    // How the run stands, once there is one, with what went wrong in it, and the clean runs in a row.
    private void DrawPills(IScenario scenario, Vector2 at)
    {
        if (RunStatus(scenario) is var (label, color) && label.Length > 0)
        {
            var width = Ui.Pill(at, label, color, ControlHeight);
            if (Issues() is { Length: > 0 } issues)
            {
                ImGui.SetCursorScreenPos(at);
                ImGui.InvisibleButton("status", new Vector2(width, Px(ControlHeight)));
                Ui.Tooltip(issues);
            }
            at.X += width + Px(Gap);
        }
        if (Plugin.Practice.Streak is > 0 and var streak)
        {
            var width = Ui.Pill(at, $"{streak} in a row", Orange, ControlHeight, Icon.Streak);
            ImGui.SetCursorScreenPos(at);
            ImGui.InvisibleButton("streak", new Vector2(width, Px(ControlHeight)));
            Ui.Tooltip("Clean runs of this scenario in a row.");
        }
    }

    // The duty's phases, or a dungeon's bosses.
    private void DrawPhases(IScenario scenario)
    {
        var catalog = Plugin.Game.Catalog;
        var scenarios = catalog.ScenariosOf(catalog.DutyOf(scenario));
        ImGui.Dummy(new Vector2(1f, Px(6f)));
        if (scenarios.Count < 2) return;
        var labels = scenarios.Select(PhaseLabel).ToList();
        var current = scenarios.ToList().IndexOf(scenario);
        var width = ImGui.GetContentRegionAvail().X;
        var refusals = scenarios.Select(PickRefusal).ToList();
        int? picked = null;
        var hovered = -1;
        if (Ui.SegmentWidths(labels, width) is { } widths) picked = Ui.Segments("phases", labels, current, Stretch(widths, width), out hovered, 32f, refusals);
        else
        {
            if (IsGuest) ImGui.BeginDisabled();
            if (Ui.Pick("phases", ref current, scenarios.Select(s => s.DisplayName()).ToList(), tips: refusals, refusals: refusals)) picked = current;
            if (IsGuest) ImGui.EndDisabled();
            if (IsGuest) Ui.Tooltip(PickRefusal(scenario)!);
        }
        if (hovered >= 0) Ui.Tooltip(refusals[hovered] ?? scenarios[hovered].Name);
        if (picked is { } index && refusals[index] is null && scenarios[index] != scenario) SelectScenario(scenarios[index]);
    }

    // Segments stretched to share the whole width.
    private static float[] Stretch(float[] widths, float width)
    {
        var spare = width - Px(4f) - widths.Sum();
        var each = MathF.Floor(spare / widths.Length);
        var stretched = widths.Select(segment => segment + each).ToArray();
        stretched[^1] += spare - each * widths.Length;
        return stretched;
    }

    private static string PhaseLabel(IScenario scenario)
        => scenario.Phase.Zone.Room ?? (scenario.Phase.Name is "" or { Length: > 6 } ? scenario.Name : scenario.Phase.Name);

    // Why a scenario can't be picked now.
    private string? PickRefusal(IScenario scenario)
        => IsGuest ? "The host picks the scenario."
            : InSession && !scenario.SupportsMultiplayer ? "This scenario doesn't support multiplayer."
            : null;

    private static void DrawWarnings()
    {
        Warn(Plugin.AnoMechPresence.Refusal, Red);
        Warn(Plugin.InstallSource.Refusal, Red);
        if (!Natives.Zone.IsInInn() && !Plugin.Game.World.Map.IsInInstance)
        {
            Ui.Banner("Scenarios start from an inn room. Go to one to start.", Blue, Icon.Info);
            Ui.Gap(14f);
        }
    }

    private static void Warn(string? refusal, Vector4 color)
    {
        if (refusal is null) return;
        Ui.Banner(refusal, color);
        Ui.Gap(14f);
    }

    private void DrawSetup(IScenario scenario)
    {
        // A session's Start from is the host's, among its settings.
        StartFromSetting.ShownWithTheSetup = !InSession && scenario is IStartsFromAPart;
        var presets = scenario.Phase.Zone.WaymarkPresets;
        var groups = StratGroups(scenario);
        // In a session the seat is the party's, so there can be nothing left to set up.
        if (InSession && groups.Count == 0 && scenario.AiStrats.Count < 2 && presets.Count < 2) return;
        Ui.Header("Setup");
        Rows.Begin("setup");
        if (!InSession)
        {
            DrawStartFromRow(scenario);
            DrawRoleRow();
        }
        DrawStrategyRows(scenario, groups);
        DrawWaymarkRow(scenario);
        Rows.End();
    }

    private static void DrawStartFromRow(IScenario scenario)
    {
        if (scenario is not IStartsFromAPart { StartFrom: var pick }) return;
        Rows.Row("Start from");
        var index = pick.Index;
        if (Rows.Pick("start-from", ref index, pick.Labels)) pick.Index = index;
        Rows.Tip($"Where the next run starts, to play on to the end.\n\n{pick.Tip}");
    }

    // Only the host's region and strat run in a session.
    private void DrawStrategyRows(IScenario scenario, IReadOnlyList<string> groups)
    {
        const string guests = "Only the host's selection is used in multiplayer.";
        var strats = scenario.AiStrats;
        if (groups.Count == 0 && strats.Count < 2) return;
        if (IsGuest) ImGui.BeginDisabled();
        if (groups.Count > 1)
        {
            Rows.Row("Region");
            foreach (var group in groups)
            {
                if (!Rows.Option(group, _selectedStratGroup == group)) continue;
                _selectedStratGroup = group;
                _stratGroupMemory[scenario] = group;
                ReconcileStrat();
            }
            if (IsGuest) Rows.Tip(guests);
        }
        Rows.Row("Strategy");
        var offered = groups.Count > 0 ? RegionStrats(strats) : Enumerable.Range(0, strats.Count).ToList();
        var index = offered.IndexOf(_selectedStrat);
        if (offered.Count == 0) Rows.Note("None for this region yet");
        else if (offered.Count == 1) Rows.Note(strats[offered[0]].Name);
        else if (Rows.Pick("strategy", ref index, offered.Select(strat => strats[strat].Name).ToList())) _selectedStrat = offered[index];
        if (IsGuest) Rows.Tip(guests);
        if (IsGuest) ImGui.EndDisabled();
    }

    // Changing the preset in a loaded zone moves the markers at once.
    private void DrawWaymarkRow(IScenario scenario)
    {
        var presets = scenario.Phase.Zone.WaymarkPresets;
        if (presets.Count < 2) return;
        if (_selectedWaymark < 0 || _selectedWaymark >= presets.Count) _selectedWaymark = 0;
        Rows.Row("Waymarks");
        if (!Rows.Pick("waymarks", ref _selectedWaymark, presets.Select(preset => preset.Name.Replace(" Waymarks", "")).ToList())) return;
        _waymarkMemory[WaymarkKey(scenario)] = _selectedWaymark;
        if (Plugin.Game.World.Map.IsInInstance && Plugin.Game.Zone == scenario.Phase.Zone)
            Plugin.Game.World.PlaceWaymarks(presets[_selectedWaymark].Markers);
    }

    private void DrawSettings(IScenario scenario)
    {
        var changed = ChangedSettings(scenario);
        ShowSettings = Ui.Disclosure("Fight settings", changed == 0 ? "Default" : $"{changed} changed", ShowSettings);
        if (!ShowSettings) return;
        Ui.Gap(12f);
        ImGui.PushID("settings");
        if (InSession) multiplayerUi.DrawScenarioSettings(scenario);
        else
        {
            scenario.DrawSettings();
            scenario.DrawMultiplayerSettings();
        }
        ImGui.PopID();
    }

    // The settings that aren't as a fresh install has them, but one the setup shows.
    private static int ChangedSettings(IScenario scenario)
    {
        if (scenario.SettingsOverrides is not { } overrides) return 0;
        var now = Environment.TickCount64;
        if (_counted.Scenario == scenario && now < _counted.Until) return _counted.Count;
        var count = 0;
        try
        {
            if (Activator.CreateInstance(overrides.GetType()) is { } fresh
                && ScenarioSettingsSync.Serialize(fresh) is { } defaults && ScenarioSettingsSync.Serialize(overrides) is { } current
                && JsonNode.Parse(defaults) is JsonObject were && JsonNode.Parse(current) is JsonObject are)
                count = are.Count(value => !(value.Key == "StartFrom" && StartFromSetting.ShownWithTheSetup) && !JsonNode.DeepEquals(value.Value, were[value.Key]));
        }
        catch (MissingMethodException) { }
        _counted = (scenario, count, now + 200);
        return count;
    }

    private static (IScenario? Scenario, int Count, long Until) _counted;

#if DEBUG
    private bool _showDebug;

    private void DrawDebug()
    {
        _showDebug = Ui.Disclosure("Debug", "", _showDebug);
        if (!_showDebug) return;
        Ui.Gap(12f);
        DrawDebugRows();
        ImGui.BeginDisabled(InSession);
        ImGui.BeginGroup();
        debugMenu.DrawSpeedControl();
        ImGui.EndGroup();
        ImGui.EndDisabled();
        if (InSession) Ui.Tooltip(MpDisabledReason);
        debugMenu.DrawDebugContent();
    }

    private void DrawDebugRows()
    {
        Rows.Begin("debug-run");
        // The world keeps its last run's Rng until the next start reseeds it.
        var last = Plugin.Game.World.Rng.Seed.ToString(CultureInfo.InvariantCulture);
        Rows.Row("Seed", "Empty rolls a fresh one each start");
        Rows.Custom(Px(130f), width => Ui.Field("##run-seed", "Random", ref _seedText, 16, width, ImGuiInputTextFlags.CharsDecimal));
        Rows.Row("Last seed");
        Rows.Note(last);
        if (Rows.Button("Reuse")) _seedText = last;
        if (Rows.Button("Copy")) ImGui.SetClipboardText(last);
        DrawBotControlsPlayer();
        Rows.End();
        Ui.Gap(12f);
    }

    // In a session MultiplayerManager owns DebugBotControl.Enabled per run, so route through its sticky toggle (as the
    // party's own switch does); solo nothing else writes the flag.
    private void DrawBotControlsPlayer()
    {
        var mp = Plugin.Multiplayer;
        var enabled = InSession ? mp.DebugBotControlled : DebugBotControl.Enabled;
        Rows.Row("Bot controls player");
        if (InSession && mp.Session.Started) ImGui.BeginDisabled();
        if (Rows.Switch("bot-controls-player", ref enabled))
        {
            if (InSession) mp.SetDebugBotControlled(enabled);
            else DebugBotControl.Enabled = enabled;
        }
        if (InSession && mp.Session.Started) ImGui.EndDisabled();
        Rows.Tip(InSession
            ? "Your seat is driven by the strat's AI. Locked once the fight starts."
            : "Your character is driven by the strat's AI, like a bot in your role.");
    }
#endif
}
