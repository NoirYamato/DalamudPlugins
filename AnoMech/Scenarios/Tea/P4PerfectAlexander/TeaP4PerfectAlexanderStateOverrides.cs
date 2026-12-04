namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

// User-forced rolls and setup for TeaP4PerfectAlexanderState, bound by the scenario's settings UI; null leaves a roll
// random.
public sealed class TeaP4PerfectAlexanderStateOverrides
{
    // Headless runs pin these, a later start or an earlier end among them, which no setting offers: a player's run plays
    // the whole fight. Internal, so settings sync, the summary and a kept setup skip them.
    internal (TeaP4PerfectAlexanderPart First, TeaP4PerfectAlexanderPart Last)? Parts { get; set; }
    internal bool PlayerPressesItsOwnActions { get; set; }

    public SettingsConflicts Validate() => new();
}
