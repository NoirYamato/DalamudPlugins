using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Umad.UmadActions;
using static AnoMech.Scenarios.Umad.UmadConstants;
using static AnoMech.Scenarios.Umad.UmadP1Constants;

namespace AnoMech.Scenarios.Umad;

// Dancing Mad P1's actions before Tele-trouncing, whose own are in UmadActions.
public static class UmadP1Actions
{
    public static readonly EnemyAction RevoltingRuin = Ruin(P1ActionId.RevoltingRuinIII, 1.1f);
    public static readonly EnemyAction RevoltingRuinSecond = Ruin(P1ActionId.RevoltingRuinIIISecond, 0.8f);

    private static EnemyAction Ruin(uint actionId, float damageDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = P1Geometry.RuinHalfAngle },
        Effects = [Damage(MagicVulns, TankBuster.MinMit(P1Mitigation.Ruin))],
        Timing = new() { DamageDelay = damageDelay },
    };

    public static readonly EnemyAction Hyperdrive = new(P1ActionId.Hyperdrive)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, TankBuster.MinMit(P1Mitigation.Hyperdrive))],
        Timing = new() { DamageDelay = 0.8f },
    };

    public static readonly EnemyAction LightOfJudgment = new(P1ActionId.LightOfJudgment)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 1.1f },
    };

    // UNVERIFIED: whether knockback immunity holds it; nobody in the logs tries.
    public static readonly EnemyAction PulseWave = new(P1ActionId.PulseWave)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Push(P1Geometry.PulseWaveThrow, P1Geometry.PulseWaveSpeed, pushDelay: 0.5f)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction WaveCannon = new(P1ActionId.WaveCannon)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns), ApplyStatus(StatusId.MagicVulnerabilityUp, P1Duration.WaveCannonVulnerability)],
        Timing = new() { DamageDelay = 0.63f },
        DeathExplanation = "one Wave Cannon line each",
    };

    public static readonly EnemyAction Explosion = new(P1ActionId.Explosion)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 0.7f },
    };

    public static readonly EnemyAction UnmitigatedExplosion = Wipe(P1ActionId.UnmitigatedExplosion,
        "a Wave Cannon tower nobody took");

    // UNVERIFIED: how few may share one; the whole party shares all four.
    public static readonly EnemyAction Gravitas = new(P1ActionId.Gravitas)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns, split: Stack(2))],
        Timing = new() { DamageDelay = 0.63f },
    };

    public static readonly EnemyAction Vitrophyre = new(P1ActionId.Vitrophyre)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicVulns)],
        Timing = new() { DamageDelay = 0.63f },
    };

    public static readonly EnemyAction GravitationalWave = HalfCleave(P1ActionId.GravitationalWave);
    public static readonly EnemyAction IntemperateWill = HalfCleave(P1ActionId.IntemperateWill);

    private static EnemyAction HalfCleave(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 2f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.63f },
        DeathExplanation = "the half of the arena the statue's orb was over",
    };

    public static readonly EnemyAction GravityIII = new(P1ActionId.GravityIII)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.53f },
    };

    public static readonly EnemyAction GravitationalExplosionEarly = Wipe(P1ActionId.GravitationalExplosionEarly,
        "a Gravitas puddle set off before it could be taken");

    public static readonly EnemyAction GravitationalExplosionLate = Wipe(P1ActionId.GravitationalExplosionLate,
        "a Gravitas puddle nobody took");

    private static EnemyAction Wipe(uint actionId, string why) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.63f },
        DeathExplanation = why,
    };
}
