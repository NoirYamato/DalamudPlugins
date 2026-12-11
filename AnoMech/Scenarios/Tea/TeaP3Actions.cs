using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

// The rows P3 casts, each with its cast time and range from the Action sheet. They only show: what they bring about is
// decided by the pieces, and a death reason states the fight's rule, never a strat's spot.
public static class TeaP3Actions
{
    // Only shown, but under "Require healing", which takes its HP.
    public static readonly EnemyAction AutoAttack = new(P3ActionId.AutoAttack) { Cast = new() { FaceTarget = false }, Effects = [HpOnlyEffect.Instance] };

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

    // Inception's own bars and visuals, which hit nobody.
    public static readonly EnemyAction CruiseChasersInception = new(P3ActionId.CruiseChasersInception) { Cast = new() { AnimationLock = 3.1f } };
    public static readonly EnemyAction JudgmentCrystal = new(P3ActionId.JudgmentCrystal) { Cast = new() { AnimationLock = 3.1f } };
    public static readonly EnemyAction UndyingAffection = new(P3ActionId.UndyingAffection) { Cast = new() { AnimationLock = 3.1f } };
    // Its animation hides him until he shows for Sacrament.
    public static readonly EnemyAction Inception = new(P3ActionId.Inception) { Cast = new() { AnimationLock = 4.1f } };
    public static readonly EnemyAction TrueHeartsShatter = new(P3ActionId.TrueHeartsShatter) { Cast = new() { AnimationLock = 1.1f } };
    public static readonly EnemyAction TrueHeartsGift = new(P3ActionId.TrueHeartsGift) { Cast = new() { AnimationLock = 1.1f } };
    public static readonly EnemyAction SuperJump = new(P3ActionId.SuperJump);

    // Wormhole's bars and visuals, which hit nobody; every hit of Wormhole is upstream's TeaActions'.
    public static readonly EnemyAction WormholeFormation = new(P3ActionId.WormholeFormation) { Cast = new() { AnimationLock = 3.1f } };
    public static readonly EnemyAction LimitCut = new(P3ActionId.LimitCut) { Cast = new() { AnimationLock = 3.1f } };
    public static readonly EnemyAction LinkUp = new(P3ActionId.LinkUp) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction VoidOfRepentance = new(P3ActionId.VoidOfRepentance) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction WormholeSuperJump = new(P3ActionId.SuperJump) { Cast = new() { AnimationLock = 0.2f } };
    public static readonly EnemyAction ApocalypticRay = new(P3ActionId.ApocalypticRay) { Cast = new() { AnimationLock = 7.1f } };
    public static readonly EnemyAction MissileCommand = new(P3ActionId.MissileCommand) { Cast = new() { AnimationLock = 3.1f } };

    // Divine Judgment's raidwides hurt nobody, since no health is played; the enrages' bars never run out, each cut by its
    // caster's fall; the last blow's damage kills nobody, naming everyone, and TeaP3DivineJudgment decides.
    public static readonly EnemyAction MegaHoly = new(P3ActionId.MegaHoly)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 1.19f },
    };

    public static readonly EnemyAction SummonAlexander = new(P3ActionId.SummonAlexander) { Cast = new() { AnimationLock = 4.1f } };

    public static readonly EnemyAction JStorm = new(P3ActionId.JStorm)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 1.16f },
    };

    public static readonly EnemyAction JWave = new(P3ActionId.JWave)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction EternalDarkness = new(P3ActionId.EternalDarkness) { Cast = new() { AnimationLock = 3.1f } };
    public static readonly EnemyAction DivineJudgment = new(P3ActionId.DivineJudgment) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction DivineJudgmentSuccess = new(P3ActionId.DivineJudgmentSuccess) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction DivineJudgmentCountdown = new(P3ActionId.DivineJudgmentCountdown) { Cast = new() { AnimationLock = 13.4f } };

    public static readonly EnemyAction DivineJudgmentsLastBlow = new(P3ActionId.DivineJudgmentsLastBlow)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = P3Duration.LastBlowDeathShowsAfter },
    };

    // Each damage kills nobody, naming each player its area takes in; the Inception pieces decide.
    public static readonly EnemyAction JudgmentCrystalDrop = new(P3ActionId.JudgmentCrystalDrop) { Cast = new() { AnimationLock = 2.1f }, Effects = [Damage()] };
    public static readonly EnemyAction Aetheroplasm = new(P3ActionId.Aetheroplasm) { Cast = new() { AnimationLock = 1.3f }, Effects = [Damage()] };
    public static readonly EnemyAction ElectromagneticBurst = new(P3ActionId.ElectromagneticBurst) { Cast = new() { AnimationLock = 1.1f }, Effects = [Damage()] };
    public static readonly EnemyAction Burst = new(P3ActionId.Burst) { Cast = new() { AnimationLock = 1.1f }, Effects = [Damage()] };
    public static readonly EnemyAction Tetrashatter = new(P3ActionId.Tetrashatter) { Cast = new() { AnimationLock = 2.1f }, Effects = [Damage()] };
    public static readonly EnemyAction TetrashatterSetOff = new(P3ActionId.TetrashatterSetOff) { Cast = new() { AnimationLock = 2.1f }, Effects = [Damage()] };
    public static readonly EnemyAction Sacrament = new(P3ActionId.Sacrament) { Cast = new() { AnimationLock = 2.1f }, Effects = [Damage()] };

    // A ground-target row: cast at a location, it takes no target and never adds his hitbox.
    public static readonly EnemyAction SuperJumpLanding = new(P3ActionId.SuperJumpLanding)
    {
        Effects = [Damage()],
        Timing = new() { DamageDelay = P3Duration.SuperJumpDeathShowsAfter },
    };
}
