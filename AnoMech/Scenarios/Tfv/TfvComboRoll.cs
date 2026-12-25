namespace AnoMech.Scenarios.Tfv;

// Blade of First Light with Ball of Fire or Chains of Condemnation: one of the two on the short bar and one on the long.
public readonly record struct TfvComboRoll(TfvBlade Blade, TfvGriefsPart Adds)
{
    public bool BladeFirst => Blade is TfvBlade.MiddleFirst or TfvBlade.SidesFirst;

    public bool HitsTheMiddle => Blade is TfvBlade.MiddleFirst or TfvBlade.MiddleSecond;
}
