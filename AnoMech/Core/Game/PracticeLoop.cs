using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;

namespace AnoMech.Core.Game;

// Solo practice affordances that span runs: the clean-run streak and auto-restart.
public sealed class PracticeLoop
{
    private readonly Game game;
    private RunScenarioParams? lastRun;
    private IScenario? lastScenario;

    public bool AutoRestart { get; set; }
    // Off: a failed run restarts like a clean one instead of turning AutoRestart off.
    public bool AutoDisableAutoRestart { get; set; } = true;
    public int Streak { get; private set; }
    public RollReplay Rolls { get; }

    public PracticeLoop(Game game)
    {
        this.game = game;
        Rolls = new RollReplay(game);
        game.RunStarted += OnRunStarted;
        game.RunFinished += OnRunFinished;
        game.RunFailed += OnRunFailed;
        game.PartyMemberKilled += OnPartyMemberKilled;
        game.MechanicFailed += _ => EndStreak();
    }

    private void OnRunStarted(RunScenarioParams p, bool local)
    {
        // Restarting the same scenario is the normal way to extend a streak.
        if (p.Scenario != lastScenario)
            Streak = 0;
        lastScenario = p.Scenario;
        // A host rerunning on its own would desync the session.
        lastRun = Rolls.Started(p, local);
    }

    private void OnRunFinished(bool clean)
    {
        // A run paused to think it through proves less than one played straight, and a replayed roll was seen before.
        if (clean && !game.RunWasPaused && !Rolls.Replaying) Streak++;
        if (Rolls.Drill) Rolls.RestartAfter(clean);
        else RestartIfStillOn();
    }

    // Drill plays a failed run's roll again itself.
    private void OnRunFailed()
    {
        if (!Rolls.Drill) RestartIfStillOn();
    }

    private void RestartIfStillOn()
    {
        if (AutoRestart && lastRun is { } p)
            game.StartScenario(p);
    }

    private void OnPartyMemberKilled(PartyRole role, string cause, uint? actionId, ushort? statusId) => EndStreak();

    private void EndStreak()
    {
        Streak = 0;
        if (AutoDisableAutoRestart) AutoRestart = false;
    }
}
