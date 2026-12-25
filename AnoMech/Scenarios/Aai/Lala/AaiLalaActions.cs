using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Aai.Lala.AaiLalaConstants;

namespace AnoMech.Scenarios.Aai.Lala;

public static class AaiLalaActions
{
    public const float DamageDownLasts = 30f;
    private const float VulnerableAfterAStack = 1f, VulnerableAfterPowerfulLight = 2f;

    // The share of the hit a human tank has to take off with Require tank mitigation on: what is over its health in Savage.
    public const float StrikeMitigation = 0.25f;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;

    // UNVERIFIED: that a magic hit with it on always kills.
    private static readonly VulnSpec OnTheVulnerable = VulnerableTo(StatusId.MagicVulnerabilityUp);

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);

    // One is lived through, a second in the same moment or one with Magic Vulnerability Up on is not. UNVERIFIED for all but
    // Radiance and Targeted Light: that a mine going down, a golem's line and a circle left behind are.
    private static readonly IEnemyActionEffect[] AMistake =
        [Damage(OnTheVulnerable.VulnerableTo(StatusId.JustStruck)), ApplyStatus(StatusId.JustStruck, 0.25f), DamageDown];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Lala's swing goes at whoever she is on; the tank has to be up",
    };

    public static readonly EnemyAction InfernoTheorem = new(ActionId.InfernoTheorem)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + 1.05f },
    };

    public static readonly EnemyAction StrategicStrike = new(ActionId.StrategicStrike)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(TankBuster.MinMit(StrikeMitigation))],
        Timing = new() { ImpactDelay = AfterTheBar + 0.61f },
        DeathExplanation = "Strategic Strike is a tank buster",
    };

    // Three quarters of the floor, turned from the one its bar and her sign leave.
    public static readonly EnemyAction ArcaneBlight = new(ActionId.BlightCone)
    {
        Area = new() { Size = MathF.PI * 0.75f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "Arcane Blight; her sign turns it from the side her bar leaves, five with the arrow and three against it",
    };

    // -- The tiles --

    // Its helper stands on the tile's middle.
    private static EnemyAction OnATile(uint actionId, float impactDelay, IReadOnlyList<IEnemyActionEffect> effects, string? why = null) => new(actionId)
    {
        Area = new() { CastTypeOverride = CastType.Rectangle, StartsBehind = Geometry.HalfATile },
        Effects = effects,
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = why,
    };

    private const string PulsesRule = "Bright Pulse runs along the tiles the way its arrow points";

    public static readonly EnemyAction FirstPulse = OnATile(ActionId.FirstPulse, AfterTheBar + 0.6f, [Damage(Lethal)], PulsesRule);
    public static readonly EnemyAction NextPulse = OnATile(ActionId.NextPulse, 0.6f, [Damage(Lethal)], PulsesRule);

    // Its helper stands on the tile's north edge: the client draws its omen forward.
    public static readonly EnemyAction ArcaneMine = new(ActionId.ArcaneMine)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "Arcane Mine; wait out on the outer tiles till the mines are down",
    };

    public static readonly EnemyAction ArcaneCombustion = OnATile(ActionId.ArcaneCombustion, 0.6f, [Damage()]);

    public static readonly EnemyAction PowerfulLight = OnATile(ActionId.PowerfulLight, 0.18f,
        [Damage(OnTheVulnerable), ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableAfterPowerfulLight)],
        "Powerful Light burns the tile under each player; two on one tile kill");

    private static EnemyAction MassiveExplosion(uint actionId, string why) => new(actionId)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = why,
    };

    public static readonly EnemyAction MassiveExplosionAlpha = MassiveExplosion(ActionId.MassiveExplosion,
        "Massive Explosion: each player sets off as many mines as Subtractive Suppressor Alpha has stacks, and nobody goes down with one left");

    // UNVERIFIED: that this is what a stack of Beta left over brings, and that it wipes the party.
    public static readonly EnemyAction MassiveExplosionBeta = MassiveExplosion(ActionId.MassiveExplosionBeta,
        "Massive Explosion: each player takes as many hits as Subtractive Suppressor Beta has stacks");

    // -- The orbs and the cubes --

    // The side its Unseen names is the only one that takes a hit unharmed, 45 degrees either way of it.
    private sealed class TheSeen : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits) =>
            hits.Where(hit => !AaiLalaSides.HidesFrom(hit, ctx.Caster.Position)).ToList();
    }

    private const string UnseenRule = "turn the side that is Unseen to it";

    public static readonly EnemyAction Radiance = new(ActionId.Radiance)
    {
        Effects = [Damage(), On(new TheSeen(), AMistake)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = $"Radiance comes out of the orb a pulse reaches; {UnseenRule}",
    };

    public static readonly EnemyAction TargetedLight = new(ActionId.TargetedLight)
    {
        Effects = [Damage(), On(new TheSeen(), AMistake)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = $"Targeted Light comes out of the middle; {UnseenRule}, turned by your sign",
    };

    public static readonly EnemyAction SpatialRadiance = new(ActionId.SpatialRadiance)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction InfernoDivide = new(ActionId.InfernoDivide)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // -- Symmetric Surge --

    // UNVERIFIED: that a stack kills whoever takes it alone.
    public static readonly EnemyAction SymmetricSurge = new(ActionId.SymmetricSurge)
    {
        Effects = [Damage(OnTheVulnerable, split: Stack(2)), ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableAfterAStack)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Symmetric Surge is a stack of two; two of them on one player kill",
    };

    public static readonly EnemyAction AeroII = new(ActionId.AeroII)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "Aero II; each golem burns its own row of tiles",
    };

    public static readonly EnemyAction ExplosiveTheorem = new(ActionId.ExplosiveTheorem)
    {
        Effects = [Damage(OnTheVulnerable), ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableAfterAStack)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "Explosive Theorem goes 8y round each player; two of them on one player kill",
    };

    public static readonly EnemyAction TelluricTheorem = new(ActionId.TelluricTheorem)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "Telluric Theorem goes off where each player stood",
    };
}
