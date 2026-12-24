using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Look;
using AnoMech.Scenarios;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using SessionStatus = AnoMech.Core.Game.SessionStatus;

namespace AnoMech.Windows;

// What is picked and how a start asks for it. Its look is in MainWindow.Layout.cs, MainWindow.Sidebar.cs and
// MainWindow.RunControls.cs.
internal partial class MainWindow : GlassWindow, IDisposable
{
    private readonly Plugin plugin;
    private readonly MultiplayerUi multiplayerUi;
    internal RunBarWindow RunBar { get; }
    internal IScenario? SelectedScenario => _selectedScenario;
    private IScenario? _selectedScenario;

    internal ScenarioSelection? Selection => _selectedScenario is { } scenario
        ? new ScenarioSelection(scenario, HasStartableStrat() ? _selectedStrat : null, _selectedWaymark, SelectedSeed,
            LightSelected ? LightRoleOverride : _roleOverride, _rotateSeats && !LightSelected)
        : null;

    private PartyRole? _roleOverride;
    private bool _soloMode;

    // Index into the selected scenario's AiStrats; reset to the first strat whenever the
    // selected scenario changes. -1 when a grouped scenario's selected region has no strats
    // (Start is then gated off).
    private int _selectedStrat;

    // Index into the selected zone's WaymarkPresets. Remembered per zone so switching between
    // scenarios in the same encounter keeps the chosen layout, apart for its phases that open on
    // another preset (IPhase.DefaultWaymarks).
    private int _selectedWaymark;
    private readonly Dictionary<(IZone, int), int> _waymarkMemory = new();

    private static (IZone, int) WaymarkKey(IScenario scenario) => (scenario.Phase.Zone, scenario.Phase.DefaultWaymarks);

    // Seed for the next Start: empty rolls a fresh one each time, a number replays it every time.
#if DEBUG
    private int? SelectedSeed => int.TryParse(_seedText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var seed) ? seed : null;
    private string _seedText = "";
#else
    private int? SelectedSeed => null;
#endif

    // The region/group label currently selected in the strat picker, for scenarios that
    // declare StratGroups. Null until a grouped scenario is drawn (then it snaps to the
    // first group); stays null for ungrouped scenarios. Filters AiStrats under the buttons.
    private string? _selectedStratGroup;

    // The last region picked per grouped scenario, restored on a switch back to it.
    private readonly Dictionary<IScenario, string> _stratGroupMemory = new();

    // Index 0 = Auto (null override), 1 = Rotate; indices 2..9 map to (PartyRole)(idx - 2).
    // Labels are the canonical raid role abbreviations: MT/OT tanks, H1/H2 healers
    // (H1 = regen), M1/M2 melee DPS, R1/R2 ranged DPS (R1 = phys).
    private static readonly string[] RoleLabels =
        ["Auto", "Rotate", "MT", "OT", "H1", "H2", "M1", "M2", "R1", "R2"];

#if DEBUG
    private readonly DebugMenu debugMenu;
#endif

    // <Version> from AnoMech.csproj flows into the assembly's.
    private static readonly string VersionText = Assembly.GetExecutingAssembly().GetName().Version is { } v
        ? $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}"
        : "";

    public MainWindow(Plugin plugin)
        : base("NoirMech###NoirMechWindow", Radius, System.Numerics.Vector2.Zero)
    {
        Size = DefaultSize;
        SizeCondition = ImGuiCond.FirstUseEver;

        this.plugin = plugin;
        RunBar = new RunBarWindow(this);
        multiplayerUi = new MultiplayerUi(plugin);
        SettingsGrid.YourSeat = YourSeat;
        IsOpen = false;
        RestoreSetup();
        RestoreSelectedScenario();
#if DEBUG
        debugMenu = new DebugMenu(plugin);
#endif
    }

    public void Dispose()
    {
        KeepSetupOnUnload();
#if DEBUG
        debugMenu.Dispose();
#endif
    }

    private bool _wasInInstance;
    private bool _wasScenarioActive;

    // In a session the run counts from the start handshake, before Game has one.
    private bool RunActive => Plugin.Multiplayer.SessionCode != null ? Plugin.Multiplayer.IsRunning : Plugin.Game.Status >= SessionStatus.Running;

    private bool InSession => Plugin.Multiplayer.InSession;
    private bool IsGuest => Plugin.Multiplayer.SessionCode != null && !Plugin.Multiplayer.IsHost;

    // The whole window becomes the multiplayer setup screen until a session starts.
    private bool _showMultiplayerSetup;
    internal bool ShowingMultiplayerSetup => _showMultiplayerSetup && !InSession;
    private bool _wasInSession;

    internal void OpenMultiplayer()
    {
        IsOpen = true;
        if (!InSession) _showMultiplayerSetup = true;
    }

    // A session that ended on someone else's terms reopens the setup screen, where its reason
    // is shown; leaving on our own returns to the scenario view.
    private void TrackSessionEnd()
    {
        var inSession = InSession;
        if (inSession) _showMultiplayerSetup = false;
        else if (_wasInSession && Plugin.Multiplayer.SessionEndReason != null) _showMultiplayerSetup = true;
        _wasInSession = inSession;
    }

    // A guest runs whatever the host picked, so its window shows that scenario.
    private void FollowHostScenario()
    {
        if (!IsGuest || Plugin.Multiplayer.TryResolveScenario() is not { } hostScenario) return;
        if (_selectedScenario != hostScenario) SelectScenario(hostScenario, persist: false);
    }

    // In an instance the window stays: the way back to the inn is on it, or on the run bar in its place.
    public override void PreOpenCheck()
    {
        TrackSessionEnd();
        FollowHostScenario();
        var scenarioActive = RunActive;
        TrackCompact(scenarioActive, scenarioActive && !_wasScenarioActive);

        var inInstance = Plugin.Game.World.Map.IsInInstance;
        if (inInstance)
        {
            IsOpen = true;
            if (!_wasInInstance) ShowSidebar = false;
        }
        RespectCloseHotkey = !inInstance;

        _wasScenarioActive = scenarioActive;
        _wasInInstance = inInstance;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = LeastSize, MaximumSize = new(float.MaxValue) };
        ReconcileSetup();
        RememberSetup();
    }

    public override bool DrawConditions() => !Compact || ShowingMultiplayerSetup;

    private void RestoreSelectedScenario()
    {
        foreach (var scenario in Plugin.Game.Catalog.Scenarios)
        {
            if (!string.Equals(
                    scenario.FullName(),
                    Plugin.Config.LastSelectedScenario,
                    StringComparison.Ordinal))
                continue;
            SelectScenario(scenario, persist: false);
            return;
        }
        SelectScenario(Plugin.Game.Catalog.Scenarios[0], persist: false);
    }

    // Select a scenario and reset its per-scenario UI state (strat, waymark, remembered region).
    internal void SelectScenario(IScenario scenario, bool persist = true)
    {
        RememberSetup(checkSettingsNow: true);
        if (_selectedScenario is { } previousScenario)
            _waymarkMemory[WaymarkKey(previousScenario)] = _selectedWaymark;

        _selectedScenario = scenario;
        _lastOfDuty[scenario.Phase.Zone.Name] = scenario;
        _soloMode = false;
        _selectedStrat = 0;
        _selectedWaymark = _waymarkMemory.GetValueOrDefault(WaymarkKey(scenario), scenario.Phase.DefaultWaymarks);
        if (_selectedWaymark < 0 || _selectedWaymark >= scenario.Phase.Zone.WaymarkPresets.Count)
            _selectedWaymark = 0;
        // Restore the last region picked for this scenario; ReconcileStrat snaps null to its first region.
        _selectedStratGroup = _stratGroupMemory.GetValueOrDefault(scenario);
        ReconcileStrat();
        RestoreStratPick(scenario);

        if (persist)
        {
            Plugin.Config.LastSelectedScenario = scenario.FullName();
            Plugin.Config.Save();
        }
    }

    private const string MpDisabledReason = "Disabled in a multiplayer session.";

    // Distinct, ordered region labels from the strats' IScenarioAi.Group; empty = ungrouped.
    private static IReadOnlyList<string> StratGroups(IScenario scenario)
    {
        var groups = new List<string>();
        foreach (var ai in scenario.AiStrats)
            if (ai.Group is { } g && !groups.Contains(g)) groups.Add(g);
        return groups;
    }

    // In a session the role comes from the party's seats, only the host's region and strat run, and a host rerunning on
    // its own would desync everyone; each is reset, not just disabled, so a stale pick can't apply.
    private void ReconcileSetup()
    {
        if (InSession)
        {
            (_roleOverride, _rotateSeats) = (null, false);
            Plugin.Game.GodMode = false;
            Plugin.Practice.AutoRestart = false;
            Plugin.Practice.Rolls.Drill = false;
#if DEBUG
            Plugin.Game.EventTimeScale = 1f;
#endif
        }
        if (IsGuest)
        {
            _selectedStrat = 0;
            _selectedStratGroup = null;
        }
        ReconcileStrat();
    }

    // _selectedStrat stays an absolute index into AiStrats (what RunScenario consumes): for a
    // grouped scenario, a strat of the selected region (its first when the pick isn't in it, -1
    // when it has none); otherwise in range.
    private void ReconcileStrat()
    {
        if (_selectedScenario is not { } scenario) return;
        var strats = scenario.AiStrats;
        var groups = StratGroups(scenario);
        if (groups.Count == 0)
        {
            if (strats.Count > 1) _selectedStrat = Math.Clamp(_selectedStrat, 0, strats.Count - 1);
            return;
        }
        if (!GroupsContain(groups, _selectedStratGroup)) _selectedStratGroup = groups[0];
        var inRegion = RegionStrats(strats);
        if (inRegion.Count == 0) _selectedStrat = -1;
        else if (!inRegion.Contains(_selectedStrat)) _selectedStrat = inRegion[0];
    }

    private List<int> RegionStrats(IReadOnlyList<IScenarioAi> strats)
    {
        var inRegion = new List<int>();
        for (var i = 0; i < strats.Count; i++)
            if (strats[i].Group == _selectedStratGroup) inRegion.Add(i);
        return inRegion;
    }

    // Grouped scenarios need a real strat in the active region.
    private bool HasStartableStrat()
    {
        if (_selectedScenario is not { } scenario) return false;
        if (StratGroups(scenario).Count == 0) return true;
        var strats = scenario.AiStrats;
        return _selectedStrat >= 0 && _selectedStrat < strats.Count
            && strats[_selectedStrat].Group == _selectedStratGroup;
    }

    private static bool GroupsContain(IReadOnlyList<string> groups, string? group)
    {
        if (group is null) return false;
        for (var i = 0; i < groups.Count; i++)
            if (groups[i] == group) return true;
        return false;
    }
}
