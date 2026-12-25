using System;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Implementations;
using AnoMech.Multiplayer;
using AnoMech.Scenarios;

namespace AnoMech;

// The user's Start / Reset / Leave (main window, /ano), routed to the local Game or, for a
// multiplayer peer, to the host.
internal sealed partial class RunController
{
    private readonly Game game;
    private readonly MultiplayerManager multiplayer;

    // Solo Start only: a restart inside a loaded zone never settles, and the multiplayer host
    // holds its own.
    private readonly SettleWait startWait = new();
    private const double RoomChangePatience = 5;

    public RunController(Game game, MultiplayerManager multiplayer)
    {
        this.game = game;
        this.multiplayer = multiplayer;
    }

    public string? StartWaitingOn => startWait.WaitingOn;

    public void Tick() => startWait.Tick();

    public string? StartRefusal(ScenarioSelection? selection, bool solo, bool checkSettings = true)
    {
        if ((Plugin.AnoMechPresence.Refusal ?? Plugin.InstallSource.Refusal) is { } barred) return barred;
        if (selection is not { Scenario: var scenario }) return "No scenario selected.";
        if (solo && !scenario.SupportsSolo) return $"{scenario.Name} does not support Solo mode.";
        // Starting here bypasses MultiplayerManager: a host would run the fight without a
        // StartMessage, a peer would start a second independent simulation.
        if (scenario.SupportsMultiplayer && multiplayer.IsConnected)
            return "In a multiplayer session -- only the host's Start button runs it.";
        // ScenarioSession refuses these too, but only after zoning in and seating the party.
        if (checkSettings && scenario.SettingsConflicts is [var conflict, ..]) return conflict;
        if (startWait.WaitingOn is { } waiting) return $"Waiting for {waiting} to settle before starting...";
        // A settle only delays the start; Start waits it out.
        if (ZoneControl.StartBlockedReason(out var settling) is { } blocked && settling == null)
            return $"Cannot start: {blocked}.";
        if (!solo && selection.Strat is null) return "No strat available for this region yet.";
        return null;
    }

    public void Start(ScenarioSelection? selection, bool solo)
    {
        if (StartRefusal(selection, solo) is { } refusal)
        {
            Plugin.Log.Warning(refusal);
            return;
        }
        var party = PartyFor(selection!.RoleOverride, selection.RotateSeats, solo);
        var p = new RunScenarioParams(selection.Scenario, party, solo ? null : selection.Strat, selection.Waymark, selection.Seed);
        EnterAndStart(p);
    }

    private void EnterAndStart(RunScenarioParams p, Action<string?>? resolved = null)
    {
        if (LeavesARoomFor(p.Scenario))
        {
            DiagnosticLog.Info($"[RunController] Leaving {game.Zone!.PlaceName()} for {p.Scenario.Phase.Zone.PlaceName()}.");
            // The stay is given up by then, so a jump in the inn doesn't lose the start, and what does is said.
            game.Leave(() => startWait.Hold("the previous room",
                () => game.EnterAndStart(p, SessionMode.Local, resolved ?? (why => SayRefused("Start", why))), RoomChangePatience));
            return;
        }
        ZoneControl.EndSpeedBuffs();
        if (ZoneControl.StartBlockedReason(out var settling) != null && settling != null)
        {
            DiagnosticLog.Info($"[RunController] Start waiting for {settling} to settle.");
            startWait.Hold(settling, () => game.EnterAndStart(p, SessionMode.Local, resolved));
            return;
        }
        game.EnterAndStart(p, SessionMode.Local, resolved);
    }

    private static void SayRefused(string what, string? why)
    {
        if (why != null) Game.Print($"{what} refused: {why}.");
    }

    // `scenario` plays in another boss room of the dungeon this stay is in. Each room is a stay of its own, so a start there
    // goes out to the inn and in again.
    public bool LeavesARoomFor(IScenario scenario)
        => game.Zone is { } zone && zone != scenario.Phase.Zone && zone.Name == scenario.Phase.Zone.Name;

    public void Reset()
    {
        startWait.Cancel();
        if (!multiplayer.RequestReset())
            game.Reset();
    }

    public void Leave()
    {
        startWait.Cancel();
        if (!game.World.Map.IsInInstance) return;
        if (!multiplayer.RequestLeaveInstance())
            game.Leave();
    }

    // A session's run plays on the host for everyone, so nobody pauses it alone.
    public string? PauseRefusal => multiplayer.InSession ? "Pause is not available in multiplayer." : game.PauseRefusal;

    public void Pause()
    {
        if (multiplayer.InSession) Game.Print(PauseRefusal!);
        else game.Pause();
    }

    public void Resume() => game.Resume();

    public void TogglePause()
    {
        if (multiplayer.InSession && !game.UserPaused) Game.Print(PauseRefusal!);
        else game.TogglePause();
    }
}
