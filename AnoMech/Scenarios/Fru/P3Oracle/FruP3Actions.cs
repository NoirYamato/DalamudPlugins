using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P3Oracle.FruP3Constants;

namespace AnoMech.Scenarios.Fru.P3Oracle;

// The Oracle's actions that upstream's FruActions lacks, and Shockwave Pulsar with the logs' damage delay. Damage
// delays are the logs' (the hit's flytext after its effect); animation locks are placeholders.
public static class FruP3Actions
{
    // Black Halo's omen is a quarter-turn fan.
    public const float BlackHaloHalfAngle = MathF.PI / 4f;

    public static readonly EnemyAction AutoAttack = new(P3ActionId.AutoAttack)
    {
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.8f },
    };

    public static readonly EnemyAction Junction = new(P3ActionId.Junction)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.53f },
    };

    // Takes everyone down to 1 HP, which the sim doesn't play: only its bar shows.
    public static readonly EnemyAction HellsJudgment = new(P3ActionId.HellsJudgment)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    public static readonly EnemyAction ShockwavePulsar = new(ActionId.ShockwavePulsar)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.8f },
    };

    // At her target and shared: both tanks may stand in it, anyone else dies to it.
    public static readonly EnemyAction BlackHalo = new(P3ActionId.BlackHalo)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = BlackHaloHalfAngle },
        Effects = [Damage(TankBuster)],
        Timing = new() { DamageDelay = 0.76f },
    };

    public static readonly EnemyAction MemorysEndCast = new(P3ActionId.MemorysEndCast)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    // What lands when the party has her low enough by the bar's end, as every clear does.
    public static readonly EnemyAction MemorysEnd = new(P3ActionId.MemorysEnd)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.18f },
    };
}
