using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P1TheVault.DsrP1Constants;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

public static class DsrP1Actions
{
    public const float DownForTheCountLasts = 5.95f;
    public const float SlashVulnerabilityLasts = 3.96f;
    public const int HeavensblazeNeeds = 6;
    // UNVERIFIED: how few can share the cone; three take a third more each than the four it is meant for.
    public const int SlashConeNeeds = 3;

    private static readonly float CornerDash = P1Geometry.Wall * MathF.Sqrt(2f);
    private const float DashAcross = P1Geometry.Wall * 2f;

    private static EnemyAction Attack(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.54f },
    };

    public static readonly EnemyAction AdelphelAttack = Attack(P1ActionId.AdelphelAttack);
    public static readonly EnemyAction GrinnauxAttack = Attack(P1ActionId.GrinnauxAttack);

    public static readonly EnemyAction HoliestOfHoly = new(P1ActionId.HoliestOfHoly)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.81f },
    };

    // Only a tank's invulnerability lives through it, and shows for it.
    private static readonly IEnemyActionEffect Deadly = On(new ButTheInvulnerable(), Damage(Lethal));

    // UNVERIFIED: how much Heavy slows.
    private static readonly IEnemyActionEffect[] DimensionHit =
        [Deadly, DsrMistakes.DamageDown, ApplyStatus(P1StatusId.Heavy, 30f, atImpact: true, statusParam: 50)];

    // UNVERIFIED: when its omen comes up, taken from the same cast in P5, and its impact.
    public static readonly EnemyAction EmptyDimension = new(P1ActionId.EmptyDimension)
    {
        Cast = new() { OmenDelay = 4.0f, AnimationLock = 3.1f },
        Area = new() { Size = P1Geometry.DimensionRadius },
        Effects = DimensionHit,
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "outside Empty Dimension's safe centre; stand under Ser Grinnaux",
    };

    public static readonly EnemyAction FullDimension = new(P1ActionId.FullDimension)
    {
        Cast = new() { OmenDelay = 4.0f, AnimationLock = 3.1f },
        Effects = DimensionHit,
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "inside Full Dimension; stand clear of Ser Grinnaux",
    };

    // The charge stops at its target, so it runs over only those in between.
    public static readonly EnemyAction HolyShieldBash = new(P1ActionId.HolyShieldBash)
    {
        Cast = new() { AnimationLock = 1.6f },
        Area = new() { AdjustTargets = new UpToTheTarget() },
        Effects = [Damage(TankBuster.MinMit(P1Mitigation.HolyShieldBash)), ApplyStatus(P1StatusId.DownForTheCount, DownForTheCountLasts)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "Holy Shield Bash goes at whoever holds Ser Adelphel's tether; a tank takes it, under an invulnerability",
    };

    // UNVERIFIED: its half-angle; it has caught people up to about 22 degrees off its axis.
    public static readonly EnemyAction HolyShieldBashCone = new(P1ActionId.HolyShieldBashCone)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 8f, AdjustTargets = ExceptCastTarget },
        Effects = [Damage(TankBuster), ApplyStatus(P1StatusId.DownForTheCount, DownForTheCountLasts)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "beside whoever took Holy Shield Bash; keep clear of the tether's holder",
    };

    public static readonly EnemyAction HolyBladedanceHit = new(P1ActionId.HolyBladedanceHit)
    {
        Cast = new() { AnimationLock = 0.5f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "in Holy Bladedance's cone; it goes at the tank Holy Shield Bash floored",
    };

    public static readonly EnemyAction Heavensblaze = new(P1ActionId.Heavensblaze)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [Damage(split: Stack(HeavensblazeNeeds))],
        Timing = new() { ImpactDelay = 0.89f },
        DeathExplanation = "Heavensblaze is a stack for everyone but the floored tank",
    };

    private static readonly IEnemyActionEffect MagicVulnerability =
        ApplyStatus(StatusId.MagicVulnerabilityUp, SlashVulnerabilityLasts, amplitude: 3000);

    public static readonly EnemyAction HyperdimensionalSlashLine = new(P1ActionId.HyperdimensionalSlashLine)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(VulnerableTo(StatusId.MagicVulnerabilityUp)), MagicVulnerability],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "hit by two of Hyperdimensional Slash's lines or cones; everyone takes one from each set",
    };

    public static readonly EnemyAction HyperdimensionalSlashCone = new(P1ActionId.HyperdimensionalSlashCone)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = MathF.PI / 3f },
        Effects = [Damage(VulnerableTo(StatusId.MagicVulnerabilityUp), split: Stack(SlashConeNeeds)), MagicVulnerability],
        Timing = new() { ImpactDelay = 0.71f },
        DeathExplanation = "Hyperdimensional Slash's cone goes at one of the unmarked four, who share it",
    };

    public static readonly EnemyAction DimensionalTorsion = new(P1ActionId.DimensionalTorsion)
    {
        Effects = [Deadly, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.18f },
        DeathExplanation = "too close to an Aetherial Tear; it reaches 9y",
    };

    public static readonly EnemyAction PurgationOfTwoTears = new(P1ActionId.DimensionalPurgation)
    {
        Effects = [Deadly, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "two Aetherial Tears opened within 10y of each other; spread the lines wider",
    };

    public static readonly EnemyAction PurgationOfABrightsphere = new(P1ActionId.DimensionalPurgation)
    {
        Effects = [Damage(), DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "an Aetherial Tear within 9y of a wall's middle met one of Shining Blade's Brightspheres; keep the lines off the cardinals",
    };

    public static readonly EnemyAction FaithUnmoving = new(P1ActionId.FaithUnmoving)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), Knockback(KnockbackId.FaithUnmoving, knockbackDelay: 0.54f, ignoresKbi: false)],
        Timing = new() { ImpactDelay = 0.76f },
    };

    // A dash goes at a place, where its area then starts: it runs back the way he came.
    private static EnemyAction Dash(float length) => new(P1ActionId.ShiningBlade)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = length, Rotation = MathF.PI },
        Effects = [Deadly, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.36f },
        DeathExplanation = "in Ser Adelphel's way; he dashes to the next cardinal, across, on to the last one and back",
    };

    public static readonly EnemyAction ShiningBladeToTheNextWall = Dash(CornerDash);
    public static readonly EnemyAction ShiningBladeAcross = Dash(DashAcross);

    public static readonly EnemyAction BrightFlare = new(P1ActionId.BrightFlare)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Deadly, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.36f },
        DeathExplanation = "in a Brightsphere's burst; the diagonal between the first dash's wall and the one across from the start stays clear",
    };

    public static readonly EnemyAction Execution = new(P1ActionId.Execution)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects =
        [
            On(OnlyCastTarget, Damage(TankBuster.MinMit(P1Mitigation.Execution))),
            On(ExceptCastTarget, Damage(TankBuster), Knockback(KnockbackId.Twister)),
        ],
        Timing = new() { ImpactDelay = 0.84f },
        DeathExplanation = "Execution lands on Ser Adelphel's target, who takes it alone",
    };

    // UNVERIFIED: that its bar shows as an interruptible one.
    public static readonly EnemyAction HoliestHallowing = new(P1ActionId.HoliestHallowing)
    {
        Cast = new() { AnimationLock = 1.1f, Interruptible = true, FaceTarget = false },
    };

    // On its own it hurts; with Heavensflame right behind it, it kills.
    public static readonly EnemyAction HolyChain = new(P1ActionId.HolyChain)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = HavingStatus(StatusId.BurningChains) },
        Effects = [Damage(), DsrMistakes.DamageDown, ApplyStatus(P1StatusId.SearedByHolyChain, 1.5f)],
        Timing = new() { ImpactDelay = 0.87f },
        DeathExplanation = "Burning Chains held; the knockback has to carry you 36y from your partner",
    };

    public static readonly EnemyAction HeavensflameHit = DsrActions.HeavensflameHit with
    {
        Effects =
        [
            Damage(VulnerableTo(StatusId.FireResistanceDownII).VulnerableTo(P1StatusId.SearedByHolyChain)),
            ApplyStatus(StatusId.FireResistanceDownII, 2.96f, amplitude: 24),
        ],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "two Heavensflames overlapped, or one came on top of Holy Chain; each reaches 10y round its player",
    };

    // The spear crosses the arena to Haurchefant, who alone takes it.
    public static readonly EnemyAction SpearOfTheFury = new(P1ActionId.SpearOfTheFury)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [Damage(Lethal), OnNpcs(P1BNpcBaseId.Haurchefant, Damage())],
        Timing = new() { ImpactDelay = 0.7f },
        DeathExplanation = "in Ser Zephirin's Spear of the Fury line",
    };

    public static readonly EnemyAction Shockwave = new(P1ActionId.Shockwave)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.58f },
    };

    private sealed class ButTheInvulnerable : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => hits.Where(hit => !TankPresses.InvulnerabilityUp(hit)).ToList();
    }

    private sealed class UpToTheTarget : ITargetAdjustment
    {
        private const float Past = 0.5f;

        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            if (ctx.Target is not { } target) return hits;
            var from = Flat(ctx.Caster.Position);
            var reach = Vector2.Distance(from, Flat(target.Position)) + Past;
            return hits.Where(hit => hit == target || Vector2.Distance(from, Flat(hit.Position)) <= reach).ToList();
        }

        private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
    }
}
