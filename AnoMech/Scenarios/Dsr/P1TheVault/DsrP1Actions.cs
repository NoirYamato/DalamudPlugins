using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P1TheVault.DsrP1Constants;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

public static class DsrP1Actions
{
    public const float SlashVulnerabilityLasts = 3.96f;
    public const int HeavensblazeNeeds = 6;
    // Meant for four; three take a third more each and can live through it.
    public const int SlashConeNeeds = 3;

    private static readonly float CornerDash = P1Geometry.Wall * MathF.Sqrt(2f);
    private const float DashAcross = P1Geometry.Wall * 2f;

    private static EnemyAction Attack(uint actionId, string whose) => new(actionId)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.54f },
        DeathExplanation = DsrActions.SwingPastTheTanks(whose),
    };

    public static readonly EnemyAction AdelphelAttack = Attack(P1ActionId.AdelphelAttack, "Ser Adelphel's");
    public static readonly EnemyAction GrinnauxAttack = Attack(P1ActionId.GrinnauxAttack, "Ser Grinnaux's");

    public static readonly EnemyAction HoliestOfHoly = new(P1ActionId.HoliestOfHoly)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.11f },
    };

    // UNVERIFIED: when its omen comes up.
    public static readonly EnemyAction FullDimension = new(P1ActionId.FullDimension)
    {
        Cast = new() { OmenDelay = 4.0f, AnimationLock = 3.1f },
        Effects = DsrActions.DimensionHit,
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 1.16f },
        DeathExplanation = "inside Full Dimension; stand clear of Ser Grinnaux",
    };

    public static readonly EnemyAction HolyShieldBash = DsrActions.HolyShieldBash with
    {
        Effects = [Damage(TankBuster, DsrActions.Buster(P1Mitigation.HolyShieldBash)), DsrActions.Floored],
        DeathExplanation = "Holy Shield Bash goes at whoever holds Ser Adelphel's tether; a tank takes it, under an invulnerability",
    };

    public static readonly EnemyAction Heavensblaze = new(P1ActionId.Heavensblaze)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [Damage(split: Stack(HeavensblazeNeeds))],
        Timing = new() { ImpactDelay = 1.19f },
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
        Effects = [DsrActions.KillsTheMortal, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.18f },
        DeathExplanation = "too close to an Aetherial Tear; it reaches 9y",
    };

    public static readonly EnemyAction PurgationOfTwoTears = new(P1ActionId.DimensionalPurgation)
    {
        Effects = [DsrActions.KillsTheMortal, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "two Aetherial Tears opened within 10y of each other; spread the lines wider",
    };

    public static readonly EnemyAction PurgationOfABrightsphere = new(P1ActionId.DimensionalPurgation)
    {
        Effects = [Damage(), DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "an Aetherial Tear within 9y of a wall's middle met one of Shining Blade's Brightspheres; keep the lines off the cardinals",
    };

    // A dash goes at a place, where its area then starts: it runs back the way he came.
    private static EnemyAction Dash(float length) => new(P1ActionId.ShiningBlade)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = length, Rotation = MathF.PI },
        Effects = [DsrActions.KillsTheMortal, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.36f },
        DeathExplanation = "in Ser Adelphel's way; he dashes to the next cardinal, across, on to the last one and back",
    };

    public static readonly EnemyAction ShiningBladeToTheNextWall = Dash(CornerDash);
    public static readonly EnemyAction ShiningBladeAcross = Dash(DashAcross);

    public static readonly EnemyAction BrightFlare = new(ActionId.BrightFlare)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [DsrActions.KillsTheMortal, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.66f },
        DeathExplanation = "in a Brightsphere's burst; the diagonal between the first dash's wall and the one across from the start stays clear",
    };

    public static readonly EnemyAction Execution = new(P1ActionId.Execution)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects =
        [
            On(OnlyCastTarget, Damage(TankBuster, DsrActions.Buster(P1Mitigation.Execution))),
            On(ExceptCastTarget, Damage(TankBuster), DsrThrows.Throw(KnockbackId.Twister, StatusId.ThrownByExecution)),
        ],
        Timing = new() { ImpactDelay = 0.84f },
        DeathExplanation = "Execution lands on Ser Adelphel's target, who takes it alone",
    };

    // UNVERIFIED: that its bar shows as an interruptible one.
    public static readonly EnemyAction HoliestHallowing = new(P1ActionId.HoliestHallowing)
    {
        Cast = new() { AnimationLock = 1.1f, Interruptible = true, FaceTarget = false },
    };
}
