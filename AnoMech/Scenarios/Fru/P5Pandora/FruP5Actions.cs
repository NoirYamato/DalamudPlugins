using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Scenarios.Fru.P5Pandora.FruP5Constants;

namespace AnoMech.Scenarios.Fru.P5Pandora;

// The phase's actions that upstream's FruActions lacks. Damage delays are the logs' (the hit's flytext after its
// effect); animation locks are placeholders.
public static class FruP5Actions
{
    // It hits everyone; whether they live is the tank limit break 3's to decide, so the scenario judges it as it lands.
    public static readonly EnemyAction PandorasBox = new(P5ActionId.PandorasBox)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 2.31f },
    };

    // Her own bar; its end fills the limit break gauge. The enrage itself (P5ActionId.ParadiseLostEnrage) is a helper's
    // 21.5 s bar no one sees, judged by the scenario as it ends.
    public static readonly EnemyAction ParadiseLost = new(P5ActionId.ParadiseLost)
    {
        Cast = new() { AnimationLock = 2.1f },
    };
}
