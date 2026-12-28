using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Scenarios.Fru.P5Pandora.FruP5Constants;

namespace AnoMech.Scenarios.Fru.P5Pandora;

// The phase's actions that upstream's FruActions lacks, and the wing cleaves at the game's width. Damage delays are the
// logs' (the hit's flytext after its effect); animation locks are placeholders.
public static class FruP5Actions
{
    // It hits everyone; whether they live is the tank limit break 3's to decide, so the scenario judges it as it lands.
    public static readonly EnemyAction PandorasBox = new(P5ActionId.PandorasBox)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 2.31f },
    };

    // Her own bar; its end fills the limit break gauge. The enrage itself (P5ActionId.ParadiseLostEnrage) is a helper's
    // 21.5 s bar no one sees, judged by the scenario as it ends.
    public static readonly EnemyAction ParadiseLost = new(P5ActionId.ParadiseLost)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    // The whole half under the wing, and 45° past the tank on the other side; she keeps facing the tank.
    public static readonly EnemyAction WingsCleaveLight = FruActions.WingsCleaveLight with
    {
        Cast = FruActions.WingsCleaveLight.Cast with { Rotation = 3f * MathF.PI / 8f },
        Area = new() { Size = 5f * MathF.PI / 8f },
    };

    public static readonly EnemyAction WingsCleaveDark = FruActions.WingsCleaveDark with
    {
        Cast = FruActions.WingsCleaveDark.Cast with { Rotation = -3f * MathF.PI / 8f },
        Area = new() { Size = 5f * MathF.PI / 8f },
    };
}
