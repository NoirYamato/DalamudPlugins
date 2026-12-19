using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5RunDynamis;

// What a run of the whole phase shares between its parts and its strat. Each part rolls its own state from a fork of its
// own (its scenario's State), so this holds no roll.
public sealed class TopP5RunDynamisState(TopP5RunDynamisParts parts)
{
    public TopP5RunDynamisParts Parts { get; } = parts;

    // Where the run starts (Start from), and when that is on the phase's clock.
    public TopP5RunDynamisPart StartsWith => Parts.First;
    public float StartsAt => TopP5RunDynamisParts.FightClock(StartsWith);

    // The run's one Omega, which the strat provokes; the scenario sets it.
    internal SimEnemy? Omega { get; set; }
}
