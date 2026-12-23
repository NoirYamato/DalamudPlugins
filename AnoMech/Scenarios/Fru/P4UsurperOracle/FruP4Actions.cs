using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Scenarios.Fru.P4UsurperOracle.FruP4Constants;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

// The phase's actions that upstream's FruActions lacks. Damage delays are the logs' (the hit's flytext after its
// effect); animation locks are placeholders.
public static class FruP4Actions
{
    public static readonly EnemyAction UsurperAutoAttack = new(P4ActionId.UsurperAutoAttack)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction WyrmAutoAttack = new(P4ActionId.WyrmAutoAttack)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction Materialization = new(P4ActionId.Materialization)
    {
        Cast = new() { AnimationLock = 1.1f },
    };

    public static readonly EnemyAction MornAfahCast = new(P4ActionId.MornAfahCast)
    {
        Cast = new() { AnimationLock = 1.1f },
    };

    public static readonly EnemyAction OracleMornAfahCast = new(P4ActionId.OracleMornAfahCast)
    {
        Cast = new() { AnimationLock = 1.1f },
    };

    // The jump hits 0.30 s after it starts, not upstream's 0.88 s.
    public static readonly EnemyAction SpiritTaker = FruActions.SpiritTaker with { Timing = new() { ImpactDelay = 0.30f } };

    // A stack on the Usurper's target that the whole party shares. UNVERIFIED: how many it needs (every clear has all
    // eight in it).
    public static readonly EnemyAction MornAfah = new(P4ActionId.MornAfah)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(8))],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "Morn Afah is shared by the whole party",
    };
}
