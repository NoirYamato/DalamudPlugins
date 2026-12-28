using System;

namespace AnoMech.Core.Game;

// A stay's first start: it waits for the zone-in and then for the arena. The latest Start is the one that waits, and a Stop
// or a Leave calls it off (EndRun).
public sealed partial class Game
{
    private sealed record FirstStart(RunScenarioParams Params, Action<string?>? Resolved);

    private FirstStart? firstStart;
    // PrepareRun's answer, held until the arena has loaded; a newer PrepareRun's takes its place.
    private Action<string?>? stageSet;

    public bool StartPending => firstStart is not null;

    // PrepareRun has set its stage and only its arena is still loading.
    public bool StageAwaitsArena => stageSet is not null;

    // Null once the run is up or waits for its arena; `resolved` hears of a run that waited as it starts.
    private string? EnterAndStartNow(RunScenarioParams p, SessionMode mode, Action<string?>? resolved)
    {
        var zone = p.Scenario.Phase.Zone;
        if (Zone != zone || Mode != mode)
        {
            if (ZoneInNow(zone, mode) is { } refusal) return refusal;
            firstStart = new FirstStart(p, resolved);
            AwaitZone(refused => SetFirstStage(p, refused));
            return null;
        }
        if (instance!.Arena.IsUp)
        {
            if (StartScenarioNow(p) is { } refusal) return refusal;
            resolved?.Invoke(null);
            return null;
        }
        firstStart = new FirstStart(p, resolved);
        if (zoneLoad is null) PrepareRunNow(p);
        return null;
    }

    // The party is seated though its start was called off: the stay goes on, and the next start is played at once.
    private void SetFirstStage(RunScenarioParams entered, string? refusal)
    {
        if (refusal is null) PrepareRunNow(firstStart?.Params ?? entered);
    }

    private void RefuseFirstStart(string refusal)
    {
        var refused = firstStart;
        firstStart = null;
        refused?.Resolved?.Invoke(refusal);
    }

    private void AnswerOnceLoaded(Action<string?>? resolved)
    {
        if (instance!.Arena.IsLoaded) resolved?.Invoke(null);
        else stageSet = resolved;
    }

    private void AnswerStage(string? refusal)
    {
        var answer = stageSet;
        stageSet = null;
        answer?.Invoke(refusal);
    }

    private void TickArenaLoad()
    {
        if (instance is null) return;
        if (stageSet is not null && instance.Arena.IsLoaded) AnswerStage(null);
        if (firstStart is not { } start || instance is not { Arena.IsUp: true }) return;
        firstStart = null;
        StartScenario(start.Params, start.Resolved);
    }
}
