using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Fru.P2Usurper.FruP2Constants;

namespace AnoMech.Scenarios.Fru.P2Usurper;

// The Usurper's, the frozen mirrors' and the crystals' actions that upstream's FruActions lacks. Damage delays are the
// logs' (the hit's flytext after its effect); animation locks are placeholders.
public static class FruP2Actions
{
    public const float SlapVulnerabilitySeconds = 15f;
    // Swelling Frost throws everyone 10 y out from the Usurper and freezes them where they land. UNVERIFIED: the
    // throw's speed.
    public const float SwellingFrostThrow = 10f;
    private const float SwellingFrostThrowSpeed = 20f;
    public const float DeepFreezeSeconds = 15.76f;
    // Sinbound Blizzard III's omen is a 20° fan.
    public const float SinboundBlizzardHalfAngle = MathF.PI / 18f;

    public static readonly EnemyAction AutoAttack = new(P2ActionId.AutoAttack)
    {
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.8f },
    };

    public static readonly EnemyAction QuadrupleSlap = new(P2ActionId.QuadrupleSlap)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(TankBuster), ApplyStatus(P2StatusId.SlapVulnerability, SlapVulnerabilitySeconds, delayToEffectResult: true)],
        Timing = new() { DamageDelay = 0.76f },
    };

    // Lethal on its vulnerability short of an invulnerability, or a provoke taking it.
    public static readonly EnemyAction QuadrupleSlapSecond = new(P2ActionId.QuadrupleSlapSecond)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(VulnerableTo(P2StatusId.SlapVulnerability, requiredMitigation: 1f), TankBuster)],
        Timing = new() { DamageDelay = 0.8f },
    };

    public static readonly EnemyAction HallowedRayCast = new(P2ActionId.HallowedRayCast) { Cast = new() { AnimationLock = 2.1f } };

    // A line stack the whole party shares, from her along her facing. UNVERIFIED: how many it needs (every clear has all
    // eight in it).
    public static readonly EnemyAction HallowedRay = new(P2ActionId.HallowedRay)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(split: Stack(7))],
        Timing = new() { DamageDelay = 1.03f },
    };

    public static readonly EnemyAction MirrorMirror = new(P2ActionId.MirrorMirror) { Cast = new() { AnimationLock = 2.1f } };

    // She swings again 2.9 s after Light Rampant goes off.
    public static readonly EnemyAction LightRampant = FruActions.LightRampant with
    {
        Cast = FruActions.LightRampant.Cast with { AnimationLock = 2.8f },
    };

    // Her own Scythe Kick in Mirror, Mirror: she swings again 0.57 s after it goes off.
    public static readonly EnemyAction UsurpersScytheKick = FruActions.ScytheKick with
    {
        Cast = FruActions.ScytheKick.Cast with { AnimationLock = 0.25f },
    };

    // The blue mirror's copy of the Usurper's kick goes off with hers; the red mirrors' after their own bars.
    public static readonly EnemyAction ReflectedScytheKick = new(P2ActionId.ReflectedScytheKick)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = 4f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 1.09f },
        DeathExplanation = "the blue mirror's Reflected Scythe Kick, safe only beside the mirror",
    };

    public static readonly EnemyAction ReflectedScytheKickCast = new(P2ActionId.ReflectedScytheKickCast)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = 4f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 1.09f },
        DeathExplanation = "a red mirror's Reflected Scythe Kick, safe only beside the mirror",
    };

    public static readonly EnemyAction AbsoluteZeroCast = new(P2ActionId.AbsoluteZeroCast) { Cast = new() { AnimationLock = 2.1f } };

    public static readonly EnemyAction AbsoluteZero = new(P2ActionId.AbsoluteZero)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.33f },
    };

    public static readonly EnemyAction SwellingFrost = new(P2ActionId.SwellingFrost)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Push(SwellingFrostThrow, SwellingFrostThrowSpeed, pushDelay: 0.17f),
            ApplyStatus(P2StatusId.DeepFreeze, DeepFreezeSeconds, delayToEffectResult: true),
        ],
        Timing = new() { DamageDelay = 0.67f },
    };

    public static readonly EnemyAction HiemalStormCrystal = new(P2ActionId.HiemalStormCrystal) { Cast = new() { AnimationLock = 1.1f } };

    // UNVERIFIED: what a hit does; nobody stands in one.
    public static readonly EnemyAction HiemalStorm = new(P2ActionId.HiemalStorm)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.62f },
        DeathExplanation = "Hiemal Storm, the circle a crystal of light drops where its nearest player stood",
    };

    public static readonly EnemyAction HiemalRay = new(P2ActionId.HiemalRay)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.4f },
    };

    public static readonly EnemyAction SinboundBlizzardCast = new(P2ActionId.SinboundBlizzardCast) { Cast = new() { AnimationLock = 1.1f } };

    // UNVERIFIED: what a hit does; nobody stands in one.
    public static readonly EnemyAction SinboundBlizzard = new(P2ActionId.SinboundBlizzard)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = SinboundBlizzardHalfAngle },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.62f },
        DeathExplanation = "Sinbound Blizzard III, the cone a crystal of darkness aims at its nearest player",
    };

    public static readonly EnemyAction EndlessIceAge = new(P2ActionId.EndlessIceAge) { Cast = new() { AnimationLock = 2.1f } };

    public static readonly EnemyAction Icecrusher = new(P2ActionId.Icecrusher) { Cast = new() { AnimationLock = 2.1f } };
}
