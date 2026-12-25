using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

public static class TfvActions
{
    public const float DamageDownLasts = 30f;
    public const float BoundByTheBounds = 3f;
    public const float CondemnedFor = 2f;
    // The fight reads a flame's five seconds as the next one goes off, a hit here as its bar ends, 0.3 s before.
    public const float FireResistanceDownByACross = 1.96f, FireResistanceDownByAFlame = 4.7f;
    public const float VulnerableAfterAFlame = 60f;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);

    // Only a tank lives through one, and not through a second in the same moment.
    private static readonly IEnemyActionEffect[] KillsAllButATank =
        [Damage(VulnerableTo(StatusId.JustStruck), TankBuster), ApplyStatus(StatusId.JustStruck, 0.25f), DamageDown];

    private static readonly VulnSpec ThroughAnInvulnerability = VulnSpec.None with { Protections = TankPresses.InvulnerabilityStatuses };

    // UNVERIFIED: the delay between most areas that never caught anybody and what they do.
    private const float Unseen = 0.5f;

    public const float SpinelashMitigation = 0.4f, LashingsMitigation = 0.2f;

    private static EnemyAction Swing(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + 0.18f },
    };

    public static readonly EnemyAction GriefsSwing = Swing(ActionId.GriefsSwingHit);
    public static readonly EnemyAction EatersSwing = Swing(ActionId.EatersSwingHit);

    // -- Scourging Blaze --

    private const string BlazeRule = "Scourging Blaze runs out both ways from every crystal, the first six one way and the second six the other; one spot by a wall is safe";

    public static readonly EnemyAction BlazeFirst = new(ActionId.BlazeFirst)
    {
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = AfterTheBar + Unseen },
        DeathExplanation = BlazeRule,
    };

    public static readonly EnemyAction BlazeRest = new(ActionId.BlazeRest)
    {
        Cast = new() { AnimationLock = 0.2f },
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = Unseen },
        DeathExplanation = BlazeRule,
    };

    // -- Bounds of Sin --

    public static readonly EnemyAction BoundsPull = new(ActionId.BoundsPull)
    {
        Effects = [Damage(), ApplyStatus(StatusId.Bind, BoundByTheBounds)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.71f },
    };

    public static readonly EnemyAction BoundsIcicle = new(ActionId.BoundsIcicle)
    {
        Effects = [Damage(VulnerableTo(StatusId.JustStruck)), ApplyStatus(StatusId.JustStruck, 0.25f)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.18f },
        DeathExplanation = "an icicle of Bounds of Sin lands 3y round itself on the ring; leave through the last gap, or stay in the middle",
    };

    public static readonly EnemyAction BoundsCircle = new(ActionId.BoundsCircle)
    {
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = Unseen },
        DeathExplanation = "the walls' arrows pointed inward: the middle goes off 8y round, so be out through the last gap",
    };

    public static readonly EnemyAction BoundsDonut = new(ActionId.BoundsDonut)
    {
        Area = new() { Size = 8f },
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = Unseen },
        DeathExplanation = "the walls' arrows pointed outward: only the 8y in the middle are safe",
    };

    // -- Blade of First Light, Ball of Fire, Chains of Condemnation --

    private static EnemyAction Blade(uint actionId) => new(actionId)
    {
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = AfterTheBar + 0.17f },
        DeathExplanation = "Blade of First Light takes both sides when Devoured Eater holds two swords, and the middle when it holds one",
    };

    public static readonly EnemyAction BladeShort = Blade(ActionId.BladeShortHit);
    public static readonly EnemyAction BladeLong = Blade(ActionId.BladeLongHit);

    public static readonly EnemyAction FirePuddle = new(ActionId.FirePuddle)
    {
        Effects =
        [
            Damage(VulnerableTo(StatusId.JustStruck), TankBuster), ApplyStatus(StatusId.JustStruck, 0.25f),
            ApplyStatus(StatusId.Suppuration, 60f),
        ],
        Timing = new() { ImpactDelay = AfterTheBar + 0.17f },
        DeathExplanation = "Ball of Fire goes off 6y round where each player stood",
    };

    private static EnemyAction Condemnation(uint actionId) => new(actionId)
    {
        Effects = [Damage(), ApplyStatus(StatusId.ChainsOfCondemnation, CondemnedFor, atImpact: true)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.24f },
    };

    public static readonly EnemyAction CondemnationShort = Condemnation(ActionId.ChainsShortHit);
    public static readonly EnemyAction CondemnationLong = Condemnation(ActionId.ChainsLongHit);

    // -- Towers and rings --

    // UNVERIFIED: that a tower left empty or stood in without Light Vengeance does no more than this to the party.
    public static readonly EnemyAction AbyssalSun = new(ActionId.AbyssalSun)
    {
        Effects = [Damage(), ApplyStatus(StatusId.TowerBleeding, 12f, atImpact: true)],
        Timing = new() { ImpactDelay = 0.62f },
    };

    // UNVERIFIED: which two of the four explosions there are belong to rings that no other touches, and that they kill.
    private static EnemyAction RingFails(uint actionId) => new(actionId)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.7f },
        DeathExplanation = "a light ring has to touch a dark one as they go off",
    };

    public static readonly EnemyAction LightRingFails = RingFails(ActionId.LightRingFails);
    public static readonly EnemyAction DarkRingFails = RingFails(ActionId.DarkRingFails);

    // -- Searing Chains --

    public static readonly EnemyAction SearingCross = new(ActionId.SearingCross)
    {
        Cast = new() { AnimationLock = 0.2f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(StatusId.FireResistanceDown)),
            ApplyStatus(StatusId.FireResistanceDown, FireResistanceDownByACross),
            ApplyStatus(StatusId.Burns, 9f, atImpact: true),
        ],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "a cross goes out from each player after the chains break; two of them on one player kill",
    };

    public static readonly EnemyAction BurningChains = new(ActionId.BurningChains)
    {
        Area = new() { CastTypeOverride = CastType.SingleTarget },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "the chains were not broken; run apart from whom you are chained to",
    };

    // -- Spinelash --

    public static readonly EnemyAction Spinelash = new(ActionId.SpinelashHit)
    {
        // UNVERIFIED: what fewer than four in it cost the tank; on its own it lives only through an invulnerability.
        Effects = [Damage(ThroughAnInvulnerability, split: WildCharge(1, min: 2, frontHit: TankBuster.MinMit(SpinelashMitigation)))],
        Timing = new() { ImpactDelay = AfterTheBar + 0.23f },
        DeathExplanation = "Spinelash hits whoever is in front hardest; the tank stands before the others in the line, or takes it alone under an invulnerability",
    };

    public static readonly EnemyAction MinionsSwing = new(ActionId.MinionsSwing)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.53f },
    };

    public static readonly EnemyAction BloodyClaw = new(ActionId.BloodyClaw)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.49f },
    };

    // -- Shackles, Hellish Earth, Manifold Lashings --

    private static EnemyAction Penitence(uint actionId, string rule) => new(actionId)
    {
        Area = new() { AdjustTargets = Targets.ExceptOriginator },
        Effects = [Damage(VulnerableTo(StatusId.JustStruck)), ApplyStatus(StatusId.JustStruck, 0.25f), DamageDown],
        Timing = new() { ImpactDelay = Unseen },
        DeathExplanation = rule,
    };

    public static readonly EnemyAction PenitenceOfHealing = Penitence(ActionId.PenitenceHealing,
        "under Shackled Healing every heal goes off 21y round the healer; heal out of everybody's reach");
    public static readonly EnemyAction PenitenceOfAbilities = Penitence(ActionId.PenitenceAbilities,
        "under Shackled Abilities every ability goes off 8y round whoever uses it; use them out of everybody's reach");

    private static EnemyAction HellishEarth(uint actionId, float delay, bool taken) => new(actionId)
    {
        Area = new() { AdjustTargets = new WhoIs(taken) },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + delay },
    };

    public static readonly EnemyAction HellishEarthPulls = HellishEarth(ActionId.HellishEarthPulls, 0.22f, taken: false);
    public static readonly EnemyAction HellishEarthTakes = HellishEarth(ActionId.HellishEarthTakes, 0.18f, taken: true);

    // The one it takes, or all others, wherever they stand: the action's own range is nothing.
    private sealed class WhoIs(bool taken) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> inRange) =>
            [.. PartySeats.Light.Roles.Select(ctx.Party.Living).OfType<SimCharacter>().Where(member => member.IsDesignated(Designations.TakenByTheGaol) == taken)];
    }

    public static readonly EnemyAction HellishTorment = new(ActionId.HellishTorment)
    {
        Effects = [Damage(), DamageDown],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "an arcane font was still up; everyone brings down the ones on their own side",
    };

    public static readonly EnemyAction LeavesTheGaol = new(ActionId.LeavesTheGaol)
    {
        Area = new() { CastTypeOverride = CastType.SingleTarget },
        Effects = [Instakill()],
        Timing = new() { ImpactDelay = 0.3f },
        DeathExplanation = "walked through the gaol's wall before every arcane font was down",
    };

    public static readonly EnemyAction Eruption = new(ActionId.Eruption)
    {
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = AfterTheBar + 0.62f },
        DeathExplanation = "Eruption goes off 6y round where you stood, three times in a row",
    };

    private const string LashingsRule = "Manifold Lashings hit the tower in the gaol's middle three times, and only a tank lives through them";

    private static EnemyAction Lash(uint actionId, float afterTheBar) => new(actionId)
    {
        Effects = [Damage(TankBuster.MinMit(LashingsMitigation)), ApplyStatus(StatusId.Poison, 12f, atImpact: true, statusParam: 1)],
        Timing = new() { ImpactDelay = afterTheBar + 0.18f },
        DeathExplanation = LashingsRule,
    };

    public static readonly EnemyAction LashingsFirst = Lash(ActionId.LashingsFirst, AfterTheBar);
    public static readonly EnemyAction LashingsRest = Lash(ActionId.LashingsRest, 0f);

    // UNVERIFIED: that it kills; no clear leaves the tower empty.
    public static readonly EnemyAction LashingsFail = new(ActionId.LashingsFail)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.7f },
        DeathExplanation = "nobody stood in Manifold Lashings' tower",
    };

    public static readonly EnemyAction LashingsTail = new(ActionId.LashingsTail)
    {
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = AfterTheBar + Unseen },
        DeathExplanation = "after the third lash the tail sweeps across the floor; step to the side his raised tail isn't on",
    };

    // -- Unholy Darkness --

    private static EnemyAction Unholy(uint actionId, float delay) => new(actionId)
    {
        Effects = [Damage(), ApplyStatus(StatusId.UnholyBleeding, 15f, atImpact: true)],
        Timing = new() { ImpactDelay = AfterTheBar + delay },
    };

    public static readonly EnemyAction UnholyDarkness = Unholy(ActionId.UnholyDarknessHit, 1f);
    public static readonly EnemyAction LastUnholyDarkness = Unholy(ActionId.LastUnholyDarknessHit, 0.99f);

    // -- Crime and Punishment --

    public static readonly EnemyAction SinExplosion = new(ActionId.SinExplosion)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.65f },
    };

    // UNVERIFIED: that it kills everyone; no clear has one.
    public static readonly EnemyAction SinBigBurst = new(ActionId.SinBigBurst)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.66f },
        DeathExplanation = "Sin Bearer reached 16 stacks with nobody within 4y who could take it",
    };

    // -- Drain Aether --

    private static EnemyAction Drain(uint actionId, ushort safeWith, string rule) => new(actionId)
    {
        Area = new() { AdjustTargets = new OnlyThose(hit => !hit.HasStatus(safeWith) && !hit.HasStatus(StatusId.SinBearer)) },
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = AfterTheBar + Unseen },
        DeathExplanation = rule,
    };

    private const string GriefDrains = "Eminent Grief's Drain Aether spares Light Vengeance only", EaterDrains = "Devoured Eater's Drain Aether spares Dark Vengeance only";

    public static readonly EnemyAction DrainGriefFirst = Drain(ActionId.DrainGriefFirst, StatusId.LightVengeance, GriefDrains);
    public static readonly EnemyAction DrainGriefSecond = Drain(ActionId.DrainGriefSecond, StatusId.LightVengeance, GriefDrains);
    public static readonly EnemyAction DrainEaterFirst = Drain(ActionId.DrainEaterFirstHit, StatusId.DarkVengeance, EaterDrains);
    public static readonly EnemyAction DrainEaterSecond = Drain(ActionId.DrainEaterSecondHit, StatusId.DarkVengeance, EaterDrains);

    // -- Fevered Flame --

    // UNVERIFIED: that nobody lives through a second one, or one from a Flameborn that reached its owner.
    public static readonly EnemyAction SelfDestruct = new(ActionId.SelfDestruct)
    {
        Cast = new() { FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(StatusId.FireResistanceDown)),
            ApplyStatus(StatusId.FireResistanceDown, FireResistanceDownByAFlame),
        ],
        Timing = new() { ImpactDelay = AfterTheBar + 1.23f },
        DeathExplanation = "a Flameborn burst while Fire Resistance Down from the one before was still up; leave 5s between them",
    };

    public static readonly EnemyAction FlameTouch = new(ActionId.FlameTouch)
    {
        Area = new() { CastTypeOverride = CastType.SingleTarget },
        Effects = [Damage(), ApplyStatus(StatusId.VulnerabilityUp, VulnerableAfterAFlame, atImpact: true)],
        Timing = new() { ImpactDelay = 0.18f },
        DeathExplanation = "touched the ring round a Flameborn; keep ahead of the one tethered to you and out of the others'",
    };
}
