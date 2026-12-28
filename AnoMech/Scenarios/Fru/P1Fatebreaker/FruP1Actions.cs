using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P1Fatebreaker.FruP1Constants;

namespace AnoMech.Scenarios.Fru.P1Fatebreaker;

// Fatebreaker's and his images' actions. Damage delays are the logs' (the hit's flytext after its effect); animation
// locks are placeholders. UNVERIFIED: the cones' widths (the sheet has none) and Blastburn's push.
public static class FruP1Actions
{
    private static readonly VulnSpec VulnToMagic = VulnerableTo(StatusId.MagicVulnerabilityUp);
    private static readonly VulnSpec VulnToPhysical = VulnerableTo(StatusId.PhysicalVulnerabilityUp);

    // Each Cyclonic Break cone is a 22.5° wedge: the eight bait the gaps the next set fills. UNVERIFIED width.
    public const float CycloneHalfAngle = MathF.PI / 16f;
    // UNVERIFIED: Fall of Faith's cones.
    public const float SinblazeHalfAngle = MathF.PI / 6f;
    public const float BowShockHalfAngle = MathF.PI / 6f;
    // Blastburn throws everyone straight out from its line, unless they hold knockback off. UNVERIFIED: the distance,
    // taken from landings about 12 y out, and that an anti-knockback holds it.
    public const float BlastburnPush = 12f;
    public const float BlastburnPushSpeed = 20f;
    public const float FettersSeconds = 4f;
    // Whoever runs as the fetters go out runs on until they take hold. UNVERIFIED: when exactly that is.
    public const float FettersTakeHold = 0.6f;
    public const float BleedSeconds = 15f;
    public const float PowderMarkSeconds = 16f;

    public static readonly EnemyAction AutoAttack = new(P1ActionId.AutoAttack)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction CyclonicBreakFire = new(P1ActionId.CyclonicBreakFire) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction CyclonicBreakLightning = new(P1ActionId.CyclonicBreakLightning) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction ImageCyclonicBreakFire = new(P1ActionId.ImageCyclonicBreakFire) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction ImageCyclonicBreakLightning = new(P1ActionId.ImageCyclonicBreakLightning) { Cast = new() { AnimationLock = 2.1f } };

    public static readonly EnemyAction CyclonicBreakProtean = new(P1ActionId.CyclonicBreakProtean)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = CycloneHalfAngle },
        Effects = [Damage(VulnToPhysical), ApplyStatus(StatusId.PhysicalVulnerabilityUp, 2f)],
        Timing = new() { ImpactDelay = 0.62f },
    };

    // A cone after the bait is a failed dodge.
    public static readonly EnemyAction CyclonicBreakFollowUp = new(P1ActionId.CyclonicBreakFollowUp)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = CycloneHalfAngle },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "a Cyclonic Break cone after the first",
    };

    public static readonly EnemyAction SinsmokePairs = new(P1ActionId.SinsmokePairs)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(VulnToMagic, split: Stack(2)), ApplyStatus(StatusId.MagicVulnerabilityUp, 2f)],
        Timing = new() { ImpactDelay = 0.67f },
    };

    public static readonly EnemyAction SinsmiteSpread = new(P1ActionId.SinsmiteSpread)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(VulnToMagic), ApplyStatus(StatusId.MagicVulnerabilityUp, 2f)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction PowderMarkTrail = new(P1ActionId.PowderMarkTrail)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Damage(VulnToPhysical, TankBuster),
            ApplyStatus(P1StatusId.PowderMarkTrail, PowderMarkSeconds),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 14f, atImpact: true),
        ],
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction BurnMark = new(P1ActionId.BurnMark)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "Burn Mark, the Powder Mark Trail tank's and the one nearest it",
    };

    public static readonly EnemyAction UtopianSkyFire = new(P1ActionId.UtopianSkyFire) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction UtopianSkyLightning = new(P1ActionId.UtopianSkyLightning) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction BlastingZoneBar = new(P1ActionId.BlastingZoneBar) { Cast = new() { AnimationLock = 0.1f } };

    public static readonly EnemyAction BlastingZone = new(P1ActionId.BlastingZone)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Blasting Zone, an image that raised its sword",
    };

    public static readonly EnemyAction SinboundFireIII = new(P1ActionId.SinboundFireIII)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(VulnToMagic, split: Stack(4)), ApplyStatus(StatusId.MagicVulnerabilityUp, 2f)],
        Timing = new() { ImpactDelay = 0.71f },
    };

    public static readonly EnemyAction SinboundThunderIII = new(P1ActionId.SinboundThunderIII)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(VulnToMagic), ApplyStatus(StatusId.MagicVulnerabilityUp, 2f)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction TurnOfTheHeavensFire = new(P1ActionId.TurnOfTheHeavensFire) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction TurnOfTheHeavensLightning = new(P1ActionId.TurnOfTheHeavensLightning) { Cast = new() { AnimationLock = 2.1f } };

    public static readonly EnemyAction BurntStrikeFire = new(P1ActionId.BurntStrikeFire)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction BurntStrikeLightning = BurntStrikeFire with { ActionId = P1ActionId.BurntStrikeLightning };
    public static readonly EnemyAction BurntStrikeFireCentre = BurntStrikeFire with { ActionId = P1ActionId.BurntStrikeFireCentre };
    public static readonly EnemyAction BurntStrikeLightningCentre = BurntStrikeFire with { ActionId = P1ActionId.BurntStrikeLightningCentre };

    public static readonly EnemyAction Blastburn = new(P1ActionId.Blastburn)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(), PushAwayFromLine(BlastburnPush, BlastburnPushSpeed, ignoresKbi: false)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction BlastburnCentre = Blastburn with { ActionId = P1ActionId.BlastburnCentre };

    public static readonly EnemyAction Burnout = new(P1ActionId.Burnout)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Burnout, the wide line after a lightning Burnt Strike",
    };

    public static readonly EnemyAction BurnoutCentre = Burnout with { ActionId = P1ActionId.BurnoutCentre };

    public static readonly EnemyAction BrightfireSmall = new(P1ActionId.BrightfireSmall)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a halo's Brightfire",
    };

    public static readonly EnemyAction BrightfireLarge = BrightfireSmall with { ActionId = P1ActionId.BrightfireLarge };

    public static readonly EnemyAction BoundOfFaith = new(P1ActionId.BoundOfFaith) { Cast = new() { AnimationLock = 2.1f } };

    public static readonly EnemyAction FloatingFetters = new(P1ActionId.FloatingFetters)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [ApplyStatus(P1StatusId.FloatingFetters, FettersSeconds, statusParam: P1StatusId.FloatingFettersLift)],
        Timing = new() { ImpactDelay = FettersTakeHold },
    };

    public static readonly EnemyAction SolemnChargeBoundOfFaith = new(P1ActionId.SolemnChargeBoundOfFaith) { Cast = new() { AnimationLock = 1.1f } };
    public static readonly EnemyAction SolemnChargeFire = new(P1ActionId.SolemnChargeFire) { Cast = new() { AnimationLock = 1.1f } };
    public static readonly EnemyAction SolemnChargeLightning = new(P1ActionId.SolemnChargeLightning) { Cast = new() { AnimationLock = 1.1f } };

    public static readonly EnemyAction SinsmokeBoundOfFaith = new(P1ActionId.SinsmokeBoundOfFaith)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(VulnToMagic, split: Stack(4)), ApplyStatus(StatusId.MagicVulnerabilityUp, 2f)],
        Timing = new() { ImpactDelay = 0.61f },
    };

    public static readonly EnemyAction BurnishedGlory = new(P1ActionId.BurnishedGlory)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), ApplyStatus(P1StatusId.BurnishedGloryBleed, BleedSeconds, atImpact: true)],
        Timing = new() { ImpactDelay = 0.94f },
    };

    public static readonly EnemyAction FallOfFaithFire = new(P1ActionId.FallOfFaithFire) { Cast = new() { AnimationLock = 2.1f } };
    public static readonly EnemyAction FallOfFaithLightning = new(P1ActionId.FallOfFaithLightning) { Cast = new() { AnimationLock = 2.1f } };

    // Behind the prey, away from the middle: the prey and the three with it.
    public static readonly EnemyAction Sinblaze = new(P1ActionId.Sinblaze)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = SinblazeHalfAngle },
        Effects = [Damage(VulnToMagic, split: Stack(4)), ApplyStatus(StatusId.MagicVulnerabilityUp, 2f)],
        Timing = new() { ImpactDelay = 0.71f },
    };

    public static readonly EnemyAction SinsmiteFallOfFaith = new(P1ActionId.SinsmiteFallOfFaith)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.54f },
    };

    // One cone from the prey at each of the three nearest it, sparing the prey; a cone that catches two kills both.
    public static readonly EnemyAction BowShock = new(P1ActionId.BowShock)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = BowShockHalfAngle, AdjustTargets = ExceptOriginator },
        Effects = [Damage(VulnToPhysical, split: Exactly(1)), ApplyStatus(StatusId.PhysicalVulnerabilityUp, 2f)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static EnemyAction Tower(int needs, bool fire) => (needs, fire) switch
    {
        (1, true) => TowerSingleFire,
        (2, true) => TowerTwoFire,
        (3, true) => TowerThreeFire,
        (4, true) => TowerFourFire,
        (1, false) => TowerSingleLightning,
        (2, false) => TowerTwoLightning,
        (3, false) => TowerThreeLightning,
        _ => TowerFourLightning,
    };

    // How many a tower takes; null for any other action.
    public static int? TowerNeeds(EnemyAction action) => action.ActionId switch
    {
        P1ActionId.TowerSingleFire or P1ActionId.TowerSingleLightning => 1,
        P1ActionId.TowerTwoFire or P1ActionId.TowerTwoLightning => 2,
        P1ActionId.TowerThreeFire or P1ActionId.TowerThreeLightning => 3,
        P1ActionId.TowerFourFire or P1ActionId.TowerFourLightning => 4,
        _ => null,
    };

    public static bool IsFireTower(EnemyAction action) => action.ActionId is P1ActionId.TowerSingleFire or P1ActionId.TowerTwoFire
        or P1ActionId.TowerThreeFire or P1ActionId.TowerFourFire;

    private static EnemyAction TowerOf(uint actionId, int needs) => new(actionId)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(split: Stack(needs))],
        Timing = new() { ImpactDelay = 0.67f },
        DeathExplanation = $"a tower that needed {needs}",
    };

    private static readonly EnemyAction TowerSingleFire = TowerOf(P1ActionId.TowerSingleFire, 1);
    private static readonly EnemyAction TowerTwoFire = TowerOf(P1ActionId.TowerTwoFire, 2);
    private static readonly EnemyAction TowerThreeFire = TowerOf(P1ActionId.TowerThreeFire, 3);
    private static readonly EnemyAction TowerFourFire = TowerOf(P1ActionId.TowerFourFire, 4);
    private static readonly EnemyAction TowerSingleLightning = TowerOf(P1ActionId.TowerSingleLightning, 1);
    private static readonly EnemyAction TowerTwoLightning = TowerOf(P1ActionId.TowerTwoLightning, 2);
    private static readonly EnemyAction TowerThreeLightning = TowerOf(P1ActionId.TowerThreeLightning, 3);
    private static readonly EnemyAction TowerFourLightning = TowerOf(P1ActionId.TowerFourLightning, 4);

    public static readonly EnemyAction UnmitigatedExplosionFire = new(P1ActionId.UnmitigatedExplosionFire)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.7f },
        DeathExplanation = "Unmitigated Explosion: a tower went off short of players",
    };

    public static readonly EnemyAction UnmitigatedExplosionLightning = UnmitigatedExplosionFire with { ActionId = P1ActionId.UnmitigatedExplosionLightning };

    public static readonly EnemyAction FatebreakerReposition = new(P1ActionId.Reposition) { Cast = new() { AnimationLock = 1.1f, FaceTarget = false } };
}
