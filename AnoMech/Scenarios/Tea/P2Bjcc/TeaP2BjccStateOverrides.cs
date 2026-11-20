namespace AnoMech.Scenarios.Tea.P2Bjcc;

// User-forced setup for TeaP2BjccState, bound by the scenario's settings UI.
public sealed class TeaP2BjccStateOverrides
{
    // Where the run starts; null plays from the first part built.
    public TeaP2BjccPart? StartFrom { get; set; }

    // Headless runs pin both ends, built or not. Internal, so settings sync and the summary skip it.
    internal (TeaP2BjccPart First, TeaP2BjccPart Last)? Parts { get; set; }

    public SettingsConflicts Validate() => new();
}
