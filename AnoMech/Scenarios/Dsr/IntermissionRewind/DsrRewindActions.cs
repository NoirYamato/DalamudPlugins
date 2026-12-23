using AnoMech.Core.EnemyActions;
using static AnoMech.Scenarios.Dsr.IntermissionRewind.DsrRewindConstants;

namespace AnoMech.Scenarios.Dsr.IntermissionRewind;

public static class DsrRewindActions
{
    // Haurchefant's end if the spear still stands as it lands, which a set time for its fall never lets it.
    public static readonly EnemyAction Pierce = new(RewindActionId.Pierce) { Cast = new() { AnimationLock = 2.1f } };

    public static readonly EnemyAction HaurchefantIsFreed = new(RewindActionId.HaurchefantIsFreed) { Cast = new() { AnimationLock = 0.6f } };
}
