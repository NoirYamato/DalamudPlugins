using System;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using Dalamud.Game.Text;

namespace AnoMech.Core.Game;

// High-level orchestrator: owns the World, holds the scenario catalog, and routes UI calls to
// the current InstanceSession (the zone stay) and ScenarioSession (the run inside it).
public sealed partial class Game : IDisposable
{
    public EventScheduler Events { get; } = new();
    public SimWorld World { get; }  
    public ScenarioCatalog Catalog { get; } = ScenarioCatalog.Create();
    public float EventTimeScale { get; set; } = 1f;
    public bool GodMode { get; set; }
    
    public SimPlayer? Player => World.Party.Player;
    public IZone? Zone => instance?.Zone;
    public SessionMode? Mode => instance?.Mode;
    public IScenario? ActiveScenario => run?.Scenario;
    public bool Paused => run?.Paused ?? false;
    public bool UserPaused => run?.UserPaused ?? false;
    public bool IsHalted => Paused || UserPaused;
    public bool RunWasPaused => run?.WasPaused ?? false;

    // Null when the run can be paused now.
    public string? PauseRefusal =>
        run is null ? "No run to pause."
        : run.Mode != SessionMode.Local ? "Pause is not available in multiplayer."
        : Paused ? "The run froze after a death. Stop to reset it."
        : null;

    public SessionStatus Status => run?.Status ?? (instance is null ? SessionStatus.Offline : SessionStatus.InZone);
    // The current run, else the one that ended last, so its result outlives a Stop.
    public ScenarioSession? LastRun => run ?? endedRun;
    
    // bool: a local run, not a multiplayer one.
    public event Action<RunScenarioParams, bool>? RunStarted;
    public event Action<bool>? RunFinished;
    public event Action? RunFailed;
    public event Action<string>? MechanicFailed;
    // statusId names the status that killed, for a death no action dealt (DieOfStatus).
    public event Action<PartyRole, string, uint?, ushort?>? PartyMemberKilled;
    // Back in the inn: a Leave, or the native zone going away under the stay.
    public event Action? InstanceExited;

    private InstanceSession? instance;
    private ScenarioSession? run;
    private ScenarioSession? endedRun;

    public Game()
    {
        World = new SimWorld(Events);
    }


    // Resolves once the zone takes packets, so everything after it can talk to the zone directly; the
    // arena may still be loading (ArenaLoad). A zone not there after ZoneLoadTimeoutSeconds is left again.
    public void ZoneIn(IZone zone, SessionMode mode, Action<string?>? resolved = null)
        => Deferred(() => ZoneInNow(zone, mode), refusal =>
        {
            if (refusal != null) resolved?.Invoke(refusal);
            else AwaitZone(resolved);
        });

    private void AwaitZone(Action<string?>? resolved)
    {
        if (instance!.IsReady) resolved?.Invoke(null);
        else zoneLoad = (resolved, 0f);
    }

    public void StartScenario(RunScenarioParams p, Action<string?>? resolved = null)
        => Deferred(() => StartScenarioNow(p), resolved);

    private const float ZoneLoadTimeoutSeconds = 60f;
    private (Action<string?>? Resolved, float Waited)? zoneLoad;

    // Zones in first unless already staying in the run's zone in `mode`; a stay entered in another
    // mode refuses the run rather than playing it there. A fresh zone-in prepares the run once the
    // zone takes packets and starts it once the arena is up.
    public void EnterAndStart(RunScenarioParams p, SessionMode mode, Action<string?>? resolved = null)
        => Deferred(() => EnterAndStartNow(p, mode, resolved), refusal =>
        {
            if (refusal != null) resolved?.Invoke(refusal);
        });

    // The stage a run starts on, set before it: the phase applied and the party seated, so the
    // doppels are standing by the time the run talks to them. Resolves once the arena has loaded.
    public void PrepareRun(RunScenarioParams p, Action<string?>? resolved = null)
        => Deferred(() =>
        {
            if (instance is null || instance.Zone != p.Scenario.Phase.Zone) return $"not in {p.Scenario.Phase.Zone.PlaceName()}";
            if (zoneLoad is not null) return $"{p.Scenario.Phase.Zone.PlaceName()} is still loading";
            PrepareRunNow(p);
            return null;
        }, refusal =>
        {
            if (refusal != null) resolved?.Invoke(refusal);
            else AnswerOnceLoaded(resolved);
        });

    private void PrepareRunNow(RunScenarioParams p)
    {
        instance?.ApplyPhase(p.Scenario.Phase);
        var player = Natives.BattleCharas.LocalPlayer;
        if (!player.Exists) return;
        var seats = p.Scenario.Phase.Zone.Seats;
        World.SeatParty(p.Party.Roster(player.ClassJob, seats), seats, p.Party.LooksSeed);
    }

    public void Reset() => Plugin.Framework.Run(() =>
    {
        if (ActiveScenario is not null)
            instance?.ReturnPlayerIfOutsideArena();
        EndRun();
    });

    public void Leave(Action? left = null)
    {
        // Leaving always finalizes its own log segment.
        DiagnosticLog.RotateNow();
        Plugin.Framework.Run(() =>
        {
            LeaveNow();
            left?.Invoke();
        });
    }

    // Framework thread only.
    public void LeaveNow()
    {
        EndRun();
        ExitInstance();
    }

    public void Pause() => Plugin.Framework.Run(() => SetUserPaused(true));
    public void Resume() => Plugin.Framework.Run(() => SetUserPaused(false));
    public void TogglePause() => Plugin.Framework.Run(() => SetUserPaused(!UserPaused));

    private void SetUserPaused(bool paused)
    {
        if (paused == UserPaused) return;
        if (paused && PauseRefusal is { } refusal)
        {
            Print(refusal);
            return;
        }
        run!.SetUserPaused(paused);
        Print(paused ? $"Paused at {run.Elapsed:0.0}s" : "Resumed");
    }

    internal static void Print(string text)
        => Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[{Plugin.DisplayName}] {text}" });


    // Null once in the zone, else why not.
    private string? ZoneInNow(IZone zone, SessionMode mode)
    {
        if (instance is not null)
        {
            Plugin.Log.Warning($"Game: refusing to enter {zone.PlaceName()} -- already in {instance.Zone.PlaceName()}.");
            return $"already in {instance.Zone.PlaceName()}";
        }
        instance = InstanceSession.Enter(World, zone, mode, out var refusal);
        if (refusal is not null) Plugin.Log.Warning($"InstanceSession: not entering {zone.PlaceName()} -- {refusal}.");
        return refusal;
    }

    // Null once the run is up, else why it was refused.
    private string? StartScenarioNow(RunScenarioParams p)
    {
        if (instance is null)
        {
            Plugin.Log.Warning($"Game: refusing to start {p.Scenario.Name} -- not in a zone.");
            return "not in a zone";
        }
        if (zoneLoad is not null) return $"{instance.Zone.PlaceName()} is still loading";
        if (ScenarioSession.Create(World, instance, p, out var refusal) is not { } next) return refusal;

        EndRun();
        run = next;
        run.Finished += OnRunFinished;
        run.FailureSettled += OnRunFailed;
        run.MechanicFailed += OnMechanicFailed;
        run.Start();
        RunStarted?.Invoke(p, instance.Mode == SessionMode.Local);
        return null;
    }
    
    private void EndRun()
    {
        firstStart = null;
        if (run is { } ending)
        {
            // The party outlives the run, so nothing of the halt may stay on it.
            ReleaseHolds();
            run = null;
            endedRun = ending;
            ending.Finished -= OnRunFinished;
            ending.FailureSettled -= OnRunFailed;
            ending.MechanicFailed -= OnMechanicFailed;
            ending.End();
        }
    }

    private void ExitInstance()
    {
        if (instance is null) return;
        instance.Exit();
        instance = null;
        InstanceExited?.Invoke();
        if (zoneLoad is { } load)
        {
            zoneLoad = null;
            load.Resolved?.Invoke("left the zone before it finished loading");
        }
        AnswerStage("left the zone before it finished loading");
    }

    private void TickZoneLoad(float deltaSeconds)
    {
        if (zoneLoad is not { } load || instance is null) return;
        if (instance.IsReady)
        {
            zoneLoad = null;
            Plugin.Log.Information($"Game: {instance.Zone.PlaceName()} finished loading after {load.Waited:F1}s.");
            load.Resolved?.Invoke(null);
            return;
        }
        if (load.Waited + deltaSeconds < ZoneLoadTimeoutSeconds)
        {
            zoneLoad = (load.Resolved, load.Waited + deltaSeconds);
            return;
        }
        zoneLoad = null;
        Plugin.Log.Warning($"Game: {instance.Zone.PlaceName()} didn't finish loading within {ZoneLoadTimeoutSeconds:F0}s; leaving.");
        if (firstStart is null && Mode == SessionMode.Local) Print($"{instance.Zone.PlaceName()} didn't finish loading, so you are back in the inn.");
        RefuseFirstStart("the zone didn't finish loading");
        LeaveNow();
        load.Resolved?.Invoke("the zone didn't finish loading");
    }
    
    public void Tick(float deltaSeconds)
    {
        // The native zone can go away under a live stay.
        if (instance is { IsLoaded: false })
        {
            Plugin.Log.Warning($"Game: {instance.Zone.PlaceName()} is no longer loaded; ending the stay.");
            EndRun();
            ExitInstance();
        }
        instance?.Tick(deltaSeconds);
        TickZoneLoad(deltaSeconds);
        TickArenaLoad();
        // Nothing kills during a pause: a fall is only caught.
        if (instance?.CatchFall() == true && run is not null && !UserPaused)
            World.Party.Player?.Die(SimCharacterDeathExtensions.Environment, "Fell off the arena");
        SyncHolds();
        if (IsHalted)
        {
            // Unscaled: the client advances what the holds stop at its own pace.
            if (holding) World.HoldHalted(deltaSeconds);
            return;
        }
        Events.Tick(deltaSeconds * EventTimeScale);
        World.Tick(deltaSeconds * EventTimeScale);
        run?.Tick(deltaSeconds * EventTimeScale);
    }

    // Only a solo run holds what the client keeps advancing on its own while halted; a
    // multiplayer freeze stops the sim and nothing else.
    private bool holding;

    private void SyncHolds()
    {
        var hold = IsHalted && run?.Mode == SessionMode.Local;
        if (hold == holding) return;
        holding = hold;
        if (hold) World.BeginHalt(lockPlayer: UserPaused);
        else World.EndHalt();
    }

    private void ReleaseHolds()
    {
        if (!holding) return;
        holding = false;
        World.EndHalt();
    }

    // Reports the death even in godmode, so the user learns what would have killed them; only the
    // actual kill is skipped. Returns false if nothing died (already dead or godmode), so callers
    // gate their own on-death logic on it.
    public bool Kill(ISimPartyMember target, string cause, uint? actionId = null, ushort? statusId = null)
    {
        if (target == null) return false;
        if (target.Dead) return false;

        DiagnosticLog.Warn(
            $"[Game] Kill: {target.Role} died at ({(target as IPositioned)?.Position.X:F1},{(target as IPositioned)?.Position.Z:F1}) -- {cause}");
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[{Plugin.DisplayName}] {DescribeName(target)} died: {cause}" });
        run?.OnDeathReported(DescribeName(target), cause);

        if (GodMode)
        {
            // TODO: don't kill player but indicate damage was fatal
            return false;
        }
        target.OnKilled(byEnvironment: actionId == SimCharacterDeathExtensions.Environment);
        PartyMemberKilled?.Invoke(target.Role, cause, actionId, statusId);
        run?.OnKilled();
        return true;
    }


    // Synchronous: Plugin.Dispose runs on the framework thread during unload, and a
    // Framework.Run wrapper would never fire.
    public void Dispose()
    {
        ReleaseHolds();
        run = null;
        Events.Clear();
        instance?.Dispose();
        instance = null;
        World.Dispose();
    }
    
    private void OnRunFinished(bool clean) => RunFinished?.Invoke(clean);
    private void OnRunFailed() => RunFailed?.Invoke();
    private void OnMechanicFailed(string reason) => MechanicFailed?.Invoke(reason);
    

    private static string DescribeName(ISimPartyMember target) => target switch
    {
        SimPlayer => "You",
        SimPartyNpc pm => pm.DisplayName,
        SimNetworkPuppet pm => pm.DisplayName,
        _ => "Character",
    };
    
    // `resolved` runs in the same deferred callback, with why it was refused, or null once done;
    // an exception counts as a refusal.
    private static void Deferred(Func<string?> action, Action<string?>? resolved)
    {
        Plugin.Framework.Run(() =>
        {
            string? refusal;
            try
            {
                refusal = action();
            }
            catch (Exception e)
            {
                resolved?.Invoke($"the scenario threw {e.GetType().Name} while loading");
                throw;
            }
            resolved?.Invoke(refusal);
        });
    }
}

// A null Seed draws a fresh one on every start
// A null SelectedAi runs no strat: solo, or a peer
public sealed record RunScenarioParams(IScenario Scenario, IPartyProvider Party, int? SelectedAi, int SelectedWaymark, int? Seed = null);
