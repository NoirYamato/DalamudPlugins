using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

// A scenario whose whole timeline is the test's own, for pieces no catalog scenario plays on their own. `tick` runs as a
// scenario's Tick does, once a frame after the sim; `overrides` stands in for a scenario's settings and `conflicts` for
// what it reports against them; `listener` hears the sim's events as a scenario's own hooks do.
internal class TimelineScenario(IPhase phase, Action<SimWorld> timeline, Action? tick = null, object? overrides = null,
    Func<IReadOnlyList<string>>? conflicts = null, IWorldEventListener? listener = null) : IScenario
{
    public string Name => "Timeline";
    public IPhase Phase => phase;
    public IReadOnlyList<IScenarioAi> AiStrats => [];
    public object? SettingsOverrides => overrides;
    public IReadOnlyList<string> SettingsConflicts => conflicts?.Invoke() ?? [];

    public void Run(SimWorld world, int? selectedAi) => timeline(world);

    public void Tick(float delta, float elapsed) => tick?.Invoke();

    public void OnActionResolved(ActionResolved resolved) => listener?.OnActionResolved(resolved);
    public void OnStatusAdded(StatusAdded added) => listener?.OnStatusAdded(added);
    public void OnStatusLost(StatusLost lost) => listener?.OnStatusLost(lost);
    public void OnTetherEnded(TetherEnded ended) => listener?.OnTetherEnded(ended);
}

// One that offers Start from, as a whole phase does: `startFrom` reads and sets the test's own pick.
internal sealed class TimelineScenarioInParts(IPhase phase, Action<SimWorld> timeline, object? overrides, StartFromPick startFrom)
    : TimelineScenario(phase, timeline, overrides: overrides), IStartsFromAPart
{
    public StartFromPick StartFrom => startFrom;
}
