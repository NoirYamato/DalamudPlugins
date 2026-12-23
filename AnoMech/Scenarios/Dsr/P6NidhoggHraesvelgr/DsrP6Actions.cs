using System;
using System.Collections.Generic;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

// Nidhogg and Hraesvelgr's own actions. Wroth Flames' are DsrActions', but for Flame Blast and Entangled Pyre, which
// cost a Damage Down here as in the fight.
public static class DsrP6Actions
{
    private const float VulnerabilityLasts = 2.96f;
    private const float BreathVulnerabilityLasts = 10f;

    private static readonly VulnSpec Invulnerable = new() { Protections = TankPresses.InvulnerabilityStatuses };

    public static readonly EnemyAction NidhoggSwing = new(P6ActionId.NidhoggSwing)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.80f },
    };

    public static readonly EnemyAction HraesvelgrSwing = NidhoggSwing with { ActionId = P6ActionId.HraesvelgrSwing };

    public static readonly EnemyAction FlameBreath = new(P6ActionId.FlameBreath)
    {
        Area = new() { Size = 5f * MathF.PI / 180f },
        Effects =
        [
            // UNVERIFIED: that a second one kills outright.
            Damage(VulnerableTo(StatusId.FireResistanceDownII)),
            ApplyStatus(StatusId.FireResistanceDownII, VulnerabilityLasts),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, BreathVulnerabilityLasts, atImpact: true, amplitude: 10),
        ],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "caught in two Flame Breaths",
    };

    public static readonly EnemyAction IceBreath = FlameBreath with
    {
        ActionId = P6ActionId.IceBreath,
        Effects =
        [
            Damage(VulnerableTo(P6StatusId.IceResistanceDownII)),
            ApplyStatus(P6StatusId.IceResistanceDownII, VulnerabilityLasts),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, BreathVulnerabilityLasts, atImpact: true, amplitude: 10),
        ],
        DeathExplanation = "caught in two Ice Breaths",
    };

    private const string TetherTooShort = "a breath's tether was far too short; stretch it past 23y, until its arrows go";

    public static readonly EnemyAction FlameBreathUpClose = FlameBreath with { Effects = [Damage(Lethal)], DeathExplanation = TetherTooShort };
    public static readonly EnemyAction IceBreathUpClose = IceBreath with { Effects = [Damage(Lethal)], DeathExplanation = TetherTooShort };

    // UNVERIFIED: the impact delay and that it kills; nobody was ever caught by it.
    public static readonly EnemyAction SwirlingBlizzard = new(P6ActionId.SwirlingBlizzard)
    {
        Area = new() { Size = 20f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.9f },
        DeathExplanation = "in Swirling Blizzard; only the inner 20y are safe",
    };

    // UNVERIFIED: that one tank alone in it dies.
    public static readonly EnemyAction DarkOrb = new(P6ActionId.DarkOrb)
    {
        Effects = [Damage(Invulnerable, TankBuster, Stack(2, new Hit(Invulnerable, Lethal)))],
        Timing = new() { ImpactDelay = 0.40f },
        DeathExplanation = "both mouths glow: the two tanks share both orbs, away from the party",
    };

    public static readonly EnemyAction HolyOrb = DarkOrb with { ActionId = P6ActionId.HolyOrb };

    public static readonly EnemyAction DarkBreath = new(P6ActionId.DarkBreath)
    {
        Area = new() { Size = 15f * MathF.PI / 180f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.67f },
        DeathExplanation = "straight in front of the dragon whose mouth glows",
    };

    public static readonly EnemyAction HolyBreath = DarkBreath with { ActionId = P6ActionId.HolyBreath };

    public static readonly EnemyAction StaggeringBreathOfNidhogg = new(P6ActionId.StaggeringBreath)
    {
        Effects = [Damage(Invulnerable, TankBuster.MinMit(P6Mitigation.StaggeringBreath))],
        Timing = new() { ImpactDelay = 0.40f },
        DeathExplanation = "Staggering Breath comes from Nidhogg when only Hraesvelgr's mouth glows; his tank takes it 15y from everyone",
    };

    public static readonly EnemyAction StaggeringBreathOfHraesvelgr = StaggeringBreathOfNidhogg with
    {
        DeathExplanation = "Staggering Breath comes from Hraesvelgr when only Nidhogg's mouth glows; his tank takes it 15y from everyone",
    };

    // UNVERIFIED: what anyone else in it gets; as on a pass.
    public static readonly EnemyAction MortalVow = new(P6ActionId.MortalVow)
    {
        Cast = new() { FaceTarget = false },
        Effects =
        [
            Damage(),
            On(OnlyCastTarget, ApplyStatus(StatusId.MortalVow, 33.96f, statusParam: StatusId.MortalVowParam, amplitude: DamageOverTimeAmplitude)),
            On(ExceptCastTarget, ApplyStatus(StatusId.Suppuration, 120f)),
        ],
        Timing = new() { ImpactDelay = 0.89f },
    };

    // Three live through one, two don't. A player in both dies to the second.
    public static readonly EnemyAction HraesvelgrAkhAfahHit = new(P6ActionId.HraesvelgrAkhAfahHit)
    {
        Cast = new() { FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(StatusId.MagicVulnerabilityUp), split: Stack(3)),
            ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerabilityLasts),
        ],
        Timing = new() { ImpactDelay = 1.28f },
        DeathExplanation = "Akh Afah: a light party on each healer, and nobody in both",
    };

    public static readonly EnemyAction NidhoggAkhAfahHit = HraesvelgrAkhAfahHit with { ActionId = P6ActionId.NidhoggAkhAfahHit };

    // UNVERIFIED: the impact delay and that it kills; nobody was ever caught by either.
    public static readonly EnemyAction LeftWingHit = new(P6ActionId.LeftWingHit)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "in the half of the floor under Hraesvelgr's raised wing",
    };

    public static readonly EnemyAction RightWingHit = LeftWingHit with { ActionId = P6ActionId.RightWingHit };

    // UNVERIFIED: that two at once kill a tank.
    public static readonly EnemyAction HallowedPlume = new(P6ActionId.HallowedPlume)
    {
        Effects =
        [
            Damage(Invulnerable.VulnerableTo(P6StatusId.CaughtByAPlume), TankBuster.MinMit(P6Mitigation.Plume)),
            ApplyStatus(P6StatusId.CaughtByAPlume, 0.5f),
        ],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "Hallowed Plumes go to the tanks, 10y apart and from the party: nearest Hraesvelgr with his head down, farthest with it up",
    };

    // UNVERIFIED: that it kills; nobody was ever caught by this one.
    public static readonly EnemyAction NidhoggCauterize = new(P6ActionId.NidhoggCauterize)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.19f },
        DeathExplanation = "in Nidhogg's Cauterize; its lane runs from where he lands",
    };

    private const string NoOppositeDebuff = "Freezing goes under Nidhogg's Cauterize and Boiling under Hraesvelgr's, each behind a tank";

    // The front body of each lane has no use for a debuff; anyone behind it without the other element dies. The dive
    // cleanses that one, and leaves whoever lacks it burning, or frostbitten.
    public static readonly EnemyAction NidhoggLastCauterize = LastCauterize(P6ActionId.NidhoggCauterize, P6StatusId.DeepFreeze, StatusId.Burns);
    public static readonly EnemyAction HraesvelgrLastCauterize = LastCauterize(ActionId.HraesvelgrCauterize, P6StatusId.Pyretic, P6StatusId.Frostbite);

    private static EnemyAction LastCauterize(uint actionId, ushort cleansed, ushort leaves) => new(actionId)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects =
        [
            On(Front(1), Damage(Invulnerable, TankBuster.MinMit(P6Mitigation.FrontOfADive))),
            On(BehindFront(1), On(NotHavingStatus(cleansed), Damage(Lethal)), On(HavingStatus(cleansed), Damage())),
            On(NotHavingStatus(cleansed), ApplyStatus(leaves, 27f, atImpact: true, amplitude: DamageOverTimeAmplitude)),
            RemoveStatus(cleansed, atImpact: true),
        ],
        Timing = new() { ImpactDelay = 1.14f },
        DeathExplanation = NoOppositeDebuff,
    };

    public static readonly EnemyAction TouchdownOfNidhogg = new(P6ActionId.TouchdownHit)
    {
        Effects = [Damage(split: Falloff(P6Geometry.TouchdownKillsWithin))],
        Timing = new() { ImpactDelay = 0.31f },
        DeathExplanation = "too near a Touchdown; wait for both at the north wall",
    };

    public static readonly EnemyAction TouchdownOfHraesvelgr = TouchdownOfNidhogg with { DeathExplanation = "too near Hraesvelgr's Touchdown; wait for both at the north wall" };

    private const string OathWasBroken = "one of Hraesvelgr's hits killed someone, which broke his oath; they hit six times as hard from then on";

    // A hit of his once the oath is broken. A tank lives through his swing and his Touchdown, everyone else through the
    // Touchdown behind a tank limit break. UNVERIFIED: every other hit; nobody was seen taking one.
    public static EnemyAction Forsworn(EnemyAction hit) => hit.ActionId switch
    {
        P6ActionId.HraesvelgrSwing => hit,
        P6ActionId.TouchdownHit => hit with
        {
            Effects = [Damage(new() { Protections = P6StatusId.TankLimitBreaks }, TankBuster)],
            DeathExplanation = OathWasBroken,
        },
        _ => hit with
        {
            Effects = [Damage(new() { Protections = [.. TankPresses.InvulnerabilityStatuses, .. P6StatusId.TankLimitBreak3s] }, Lethal)],
            DeathExplanation = OathWasBroken,
        },
    };

    public static readonly EnemyAction FlameBlast = DsrActions.FlameBlast with
    {
        Effects = [Damage(), DsrMistakes.DamageDown, DefeatCaster()],
    };

    // UNVERIFIED: that it costs everyone a Damage Down and no more, but the two its flames had just burnt.
    public static readonly EnemyAction EntangledPyre = DsrActions.EntangledPyre with
    {
        Effects = [Damage(VulnerableTo(StatusId.FireResistanceDownII)), DsrMistakes.DamageDown],
    };

    // His own hits, whose kills break Hraesvelgr's oath.
    public static readonly IReadOnlyList<EnemyAction> Hraesvelgrs =
    [
        HraesvelgrSwing, IceBreath, IceBreathUpClose, SwirlingBlizzard, HolyOrb, HolyBreath, StaggeringBreathOfHraesvelgr, HraesvelgrAkhAfahHit,
        LeftWingHit, RightWingHit, HallowedPlume, DsrActions.HraesvelgrCauterize, HraesvelgrLastCauterize, TouchdownOfHraesvelgr,
    ];
}
