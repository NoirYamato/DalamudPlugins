namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

// User-forced rolls for DsrP7ExaflaresEdgeState; null leaves a field randomized.
public sealed class DsrP7ExaflaresEdgeStateOverrides
{
    public bool? FlamesOfAscalon { get; set; }

    // The exaflare neither of the others reaches.
    public DsrP7Corner? SafeCorner { get; set; }

    // Tests walk every layout with it.
    internal int? LayoutPin { get; set; }
}
