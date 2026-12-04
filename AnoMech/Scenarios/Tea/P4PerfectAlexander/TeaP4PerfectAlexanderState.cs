using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

// One run's setup. Each part's rolls are drawn here in the fight's order, each whether or not it is forced, so forcing
// one leaves the others as the seed had them, and from a fork of the run's stream of the part's own, drawn whatever part
// the run starts at: a draw added to the run's stream, or to another part's fork, would shift every later draw of a
// seed. The prisons roll nothing.
public sealed class TeaP4PerfectAlexanderState
{
    private const string TheFinalWordsRolls = "tea-p4-final-word";
    private const string AlphasRolls = "tea-p4-alpha";
    private const string BetasRolls = "tea-p4-beta";
    private const string TheJudgmentsRolls = "tea-p4-judgment";

    public TeaP4PerfectAlexanderParts Parts { get; }

    // Headless runs that press the player's own actions themselves, while the debug driver still walks it.
    internal bool PlayerPressesItsOwnActions { get; }

    // The run's Perfect Alexander, which the strat reads and puts a later start's state in place through; the scenario
    // sets it.
    internal TeaP4PerfectAlexander? Fight { get; init; }

    public TeaP4PerfectAlexanderState(Rng rng, SimParty party, TeaP4PerfectAlexanderStateOverrides overrides)
    {
        Parts = TeaP4PerfectAlexanderParts.From(overrides);
        PlayerPressesItsOwnActions = overrides.PlayerPressesItsOwnActions;

        _ = rng.Fork(TheFinalWordsRolls);
        _ = rng.Fork(AlphasRolls);
        _ = rng.Fork(BetasRolls);
        _ = rng.Fork(TheJudgmentsRolls);
    }
}
