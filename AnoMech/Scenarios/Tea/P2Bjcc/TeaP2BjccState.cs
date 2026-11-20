using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

// One run's setup. The parts built so far roll nothing: Photon goes to the tank seats, the punch to Brute Justice's
// target, Super Jump to the farthest player and the ray at his target, all read as the fight plays. A part that rolls
// draws its rolls here in the fight's order, each whether or not it is forced.
public sealed class TeaP2BjccState
{
    public TeaP2BjccParts Parts { get; }

    // What the strat asks of the human's seat, from the seats' jobs.
    public TeaP2BjccPlan Plan { get; }

    // The run's bosses and presses, which the strat reads and puts a later start's state in place through; the
    // scenario sets them.
    internal TeaP2BruteJusticeAndCruiseChaser? Fight { get; init; }
    internal TeaP1Presses? Presses { get; init; }

    public TeaP2BjccState(Rng rng, SimParty party, TeaP2BjccStateOverrides overrides)
    {
        Parts = TeaP2BjccParts.From(overrides);
        Plan = TeaP2BjccPlan.For(party);
    }
}
