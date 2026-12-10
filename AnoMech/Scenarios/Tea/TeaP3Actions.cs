using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

// The rows P3 casts, each with its cast time and range from the Action sheet. They only show: what they bring about is
// decided by the pieces, and a death reason states the fight's rule, never a strat's spot.
public static class TeaP3Actions
{
    // Only shown: no health is played.
    public static readonly EnemyAction AutoAttack = new(P3ActionId.AutoAttack) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction TemporalStasis = new(P3ActionId.TemporalStasis) { Cast = new() { AnimationLock = 5.1f } };

    // Each boss's cone is cast on itself, so it is laid from its spot along the facing TeaBossCone turns it to. Its damage
    // kills nobody, naming each player it takes in; TeaP3Stasis decides.
    public static readonly EnemyAction AlphaSword = new(P3ActionId.AlphaSword)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = P3Geometry.AlphaSwordHalfAngle },
        Effects = [Damage()],
    };

    public static readonly EnemyAction Flarethrower = new(P3ActionId.Flarethrower)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = P3Geometry.FlarethrowerHalfAngle },
        Effects = [Damage()],
    };

    // Its damage kills nobody, naming each player it takes in; TeaP3Busters decides.
    public static readonly EnemyAction ChasteningHeat = new(P3ActionId.ChasteningHeat)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
    };

    public static readonly EnemyAction DivineSpear = new(P3ActionId.DivineSpear)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = P3Geometry.DivineSpearHalfAngle },
        Effects = [Damage()],
    };

    public static readonly EnemyAction InceptionFormation = new(P3ActionId.InceptionFormation) { Cast = new() { AnimationLock = 3.1f } };
}
