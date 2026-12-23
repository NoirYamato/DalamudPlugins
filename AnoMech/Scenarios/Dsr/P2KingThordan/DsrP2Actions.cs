using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P1TheVault;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

public static class DsrP2Actions
{
    // UNVERIFIED: the fewest The Dragon's Rage and a Sacred Sever can be shared by.
    public const int RageNeeds = 4;
    public const int SeverNeeds = 3;

    public const float StunLasts = 6f;
    public const float SlashingResistanceDownLasts = 15f;

    // Shared by the actions whose impact has never been seen on anyone. Elsewhere a hit with a bar lands as long after its
    // ActionEffect as one without.
    private const float UnverifiedImpact = 0.6f;

    // Only a tank's invulnerability lives through it.
    private static readonly IEnemyActionEffect Deadly = On(new ButTheInvulnerable(), Damage(Lethal));

    // UNVERIFIED: its cone, 30 degrees either side.
    public static readonly EnemyAction Attack = new(P2ActionId.Attack)
    {
        Area = new() { Size = MathF.PI / 6f },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "in front of King Thordan; his attacks sweep a cone at his target",
    };

    public static readonly EnemyAction AscalonsMercyConcealed = new(P2ActionId.AscalonsMercyConcealedHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 12f },
        Effects = [Damage(TankBuster), DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.4f },
        DeathExplanation = "in Ascalon's Mercy Concealed; each cone goes where a player stood as the bar ended",
    };

    // UNVERIFIED: its cone, 30 degrees either side.
    public static readonly EnemyAction AscalonsMight = new(P2ActionId.AscalonsMight)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 6f },
        Effects = [Damage(TankBuster.MinMit(P2Mitigation.AscalonsMight))],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "in Ascalon's Might, a cone at King Thordan's target",
    };

    public static readonly EnemyAction AscalonsMightOnASlashedTank = AscalonsMight with
    {
        Effects = [Damage(VulnerableTo(P2StatusId.SlashingResistanceDown), TankBuster.MinMit(P2Mitigation.AscalonsMight))],
        DeathExplanation = "Ascalon's Might on whoever took Heavenly Heel; the other tank takes King Thordan back before it",
    };

    // UNVERIFIED: its impact.
    public static readonly EnemyAction SpiralThrust = new(P2ActionId.SpiralThrust)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Deadly, DsrMistakes.DamageDown, Knockback(P2KnockbackId.SpiralThrust)],
        Timing = new() { ImpactDelay = UnverifiedImpact },
        DeathExplanation = "in a Spiral Thrust; one line through the middle stays clear of all three",
    };

    // What every Heavy Impact ring costs: no death, but six seconds on the floor and the damage. UNVERIFIED: its impact.
    private static readonly IEnemyActionEffect[] RingHit =
        [Damage(), ApplyStatus(P2StatusId.Stun, StunLasts), DsrMistakes.DamageDown];

    private const string RingExplanation = "caught by a Heavy Impact ring; let each one pass and step in behind it";

    public static readonly EnemyAction HeavyImpactFirstRing = new(P2ActionId.HeavyImpactFirstRing)
    {
        Cast = new() { AnimationLock = 1.9f },
        Effects = RingHit,
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.4f },
        DeathExplanation = RingExplanation,
    };

    public static readonly IReadOnlyList<EnemyAction> HeavyImpactRings =
    [
        .. P2ActionId.HeavyImpactRings.Select((id, i) => new EnemyAction(id)
        {
            Cast = new() { AnimationLock = 1.9f },
            Area = new() { Size = P2Geometry.RingWidth * (i + 1) },
            Effects = RingHit,
            Timing = new() { ImpactDelay = 0.4f },
            DeathExplanation = RingExplanation,
        }),
    ];

    public static readonly EnemyAction LightningStormHit = DsrActions.LightningStormHit with { Timing = new() { ImpactDelay = 0.22f } };

    private static readonly VulnSpec Leapt = VulnerableTo(StatusId.PhysicalVulnerabilityUp).VulnerableTo(StatusId.MagicVulnerabilityUp);

    // The amplitudes are UNVERIFIED.
    public static readonly EnemyAction SkywardLeap = new(P2ActionId.SkywardLeap)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects =
        [
            Damage(Leapt),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 6f, amplitude: 3000),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 3f, amplitude: 3000),
        ],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "caught by a second Skyward Leap; each reaches 24y round its player",
    };

    public static readonly EnemyAction DragonsRage = new(P2ActionId.DragonsRageHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Leapt, split: Stack(RageNeeds))],
        Timing = new() { ImpactDelay = 0.58f },
        DeathExplanation = "The Dragon's Rage is a stack for the unmarked three and both tanks, and nobody a Skyward Leap hit",
    };

    // The pool grows while its bar runs, so it hits at what it has grown to and not at the size it started with.
    // UNVERIFIED: its impact and how much Heavy slows.
    public static readonly EnemyAction DimensionalCollapse = new(P2ActionId.DimensionalCollapsePool)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { AdjustTargets = new Within(P2Geometry.PoolEnds) },
        Effects = [Damage(), DsrMistakes.DamageDown, ApplyStatus(P2StatusId.Heavy, 30f, atImpact: true, statusParam: 50)],
        Timing = new() { ImpactDelay = UnverifiedImpact },
        DeathExplanation = "in a Dimensional Collapse pool, which grows to 9y",
    };

    private static EnemyAction Tower(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.22f },
    };

    public static readonly EnemyAction ConvictionTower = Tower(P2ActionId.ConvictionTower);
    public static readonly EnemyAction FirstConvictionTower = Tower(P2ActionId.FirstConvictionTower);
    public static readonly EnemyAction SecondConvictionTower = Tower(P2ActionId.SecondConvictionTower);

    // UNVERIFIED: its impact.
    public static readonly EnemyAction EternalConviction = new(P2ActionId.EternalConviction)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), DsrMistakes.DamageDown, ApplyStatus(P2StatusId.Paralysis, 30f, atImpact: true)],
        Timing = new() { ImpactDelay = UnverifiedImpact },
        DeathExplanation = "a Conviction tower went unsoaked",
    };

    // The charge runs over whoever is between the two, and what it does to its target falls with the tether's length.
    public static readonly EnemyAction HolyShieldBash = DsrP1Actions.HolyShieldBash with
    {
        Effects =
        [
            Damage(TankBuster.MinMit(P2Mitigation.HolyShieldBash)),
            ApplyStatus(P2StatusId.DownForTheCount, StunLasts),
        ],
        DeathExplanation = "Holy Shield Bash goes at whoever holds the paladin's tether; a tank takes each",
    };

    public static readonly EnemyAction HolyShieldBashTooClose = HolyShieldBash with
    {
        Effects =
        [
            On(OnlyCastTarget, Damage(Lethal)),
            On(ExceptCastTarget, Damage(TankBuster), ApplyStatus(P2StatusId.DownForTheCount, StunLasts)),
        ],
        DeathExplanation = "Holy Shield Bash with its tether under 24y; run it across to the paladin's far side",
    };

    public static readonly EnemyAction HolyBladedanceHit = DsrP1Actions.HolyBladedanceHit with
    {
        Timing = new() { ImpactDelay = 0.18f },
        DeathExplanation = "in Holy Bladedance's cone; it goes at the tank Holy Shield Bash floored",
    };

    public static readonly EnemyAction AncientQuaga = new(P2ActionId.AncientQuaga)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 1.34f },
    };

    public static readonly EnemyAction HeavenlyHeel = new(P2ActionId.HeavenlyHeel)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects =
        [
            Damage(TankBuster.MinMit(P2Mitigation.HeavenlyHeel)),
            ApplyStatus(P2StatusId.SlashingResistanceDown, SlashingResistanceDownLasts, atImpact: true),
        ],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.89f },
        DeathExplanation = "Heavenly Heel lands on King Thordan's target, a tank",
    };

    private static EnemyAction Gazed(uint actionId, float impactDelay, string from) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Gaze(lookAway: true, Damage(), ApplyStatus(P2StatusId.Hysteria, 7f), DsrMistakes.DamageDown)],
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = $"looked at {from}; turn away from both gazes at once",
    };

    public static readonly EnemyAction DragonsGaze = Gazed(P2ActionId.DragonsGazeHit, 0.45f, "King Thordan");
    public static readonly EnemyAction DragonsGlory = Gazed(P2ActionId.DragonsGlory, 1.29f, "the eye");

    // One group's two hits are far enough apart for the first one's vulnerability to run out.
    public static readonly EnemyAction SacredSever = new(P2ActionId.SacredSever)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects =
        [
            Damage(VulnerableTo(StatusId.PhysicalVulnerabilityUp), split: Stack(SeverNeeds)),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 2f, amplitude: 3000),
        ],
        Timing = new() { ImpactDelay = 0.71f },
        DeathExplanation = "Sacred Sever hits each sword's group in turn; four to a group and nobody in both",
    };

    // A charge goes at a place, where its area then starts: it runs back the way the paladin came. UNVERIFIED: its impact.
    private static EnemyAction Blade(float length) => new(P2ActionId.ShiningBlade)
    {
        Cast = new() { AnimationLock = 0.8f },
        Area = new() { Size = length, Rotation = MathF.PI },
        Effects = [Deadly, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.36f },
        DeathExplanation = "in Shining Blade's way; both paladins charge out to north and south, then round the way they face",
    };

    public static readonly EnemyAction ShiningBladeOut =
        Blade(MathF.Sqrt(P2Geometry.Wall * P2Geometry.Wall + P2Geometry.BladesStartOut * P2Geometry.BladesStartOut));
    public static readonly EnemyAction ShiningBladeRound = Blade(2f * P2Geometry.Wall * MathF.Sin(Radians(P2Geometry.BladeTurns / 2f)));

    public static readonly EnemyAction BrightFlare = new(P2ActionId.BrightFlare)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(TankBuster), DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.36f },
        DeathExplanation = "in a Brightsphere's burst; step on to the spot the sphere in front has cleared",
    };

    // UNVERIFIED: both impacts.
    public static readonly EnemyAction HeavensStakeCircle = new(P2ActionId.HeavensStakeCircle)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Deadly, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = UnverifiedImpact },
        DeathExplanation = "in one of Heavens' Stake's four corner circles; the cardinals stay clear",
    };

    public static readonly EnemyAction HeavensStakeDonut = new(P2ActionId.HeavensStakeDonut)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = P2Geometry.FireSafeWithin },
        Effects = [Deadly, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = UnverifiedImpact },
        DeathExplanation = "in Heavens' Stake's outer ring; stay within 15y of the middle",
    };

    // The amplitude is UNVERIFIED.
    public static readonly EnemyAction HiemalStormHit = new(P2ActionId.HiemalStormHit)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(P2StatusId.IceResistanceDownII), split: Stack(2)),
            ApplyStatus(P2StatusId.IceResistanceDownII, 3f, amplitude: 24),
        ],
        Timing = new() { ImpactDelay = 0.34f },
        DeathExplanation = "Hiemal Storm is a stack of two on each cardinal",
    };

    public static readonly EnemyAction HolyCometLands = new(P2ActionId.HolyCometLands)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.76f },
    };

    // UNVERIFIED: its impact.
    public static readonly EnemyAction HolyImpact = new(P2ActionId.HolyImpact)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(TankBuster), DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = UnverifiedImpact },
        DeathExplanation = "two Holy Comets landed within 5y of each other; keep running between drops",
    };

    public static readonly EnemyAction FaithUnmoving = DsrP1Actions.FaithUnmoving with
    {
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.76f },
    };

    public static readonly EnemyAction UltimateEnd = new(P2ActionId.UltimateEndHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.33f },
    };

    public static readonly EnemyAction BroadSwing = new(P2ActionId.BroadSwingHit)
    {
        Cast = new() { AnimationLock = 0.6f },
        Area = new() { Size = MathF.PI / 3f },
        Effects = [Damage(), DsrMistakes.DamageDown, Knockback(P2KnockbackId.BroadSwing)],
        Timing = new() { ImpactDelay = 0.4f },
        DeathExplanation = "in a Broad Swing; wait behind him, then step to the side he swung first",
    };

    private sealed class ButTheInvulnerable : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => hits.Where(hit => !TankPresses.InvulnerabilityUp(hit)).ToList();
    }

    // Whoever is within `radius` of the area's middle, however small the sheet draws it.
    private sealed class Within(float radius) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => ctx.Party.Find.InsideCircle(ctx.Origin.Position, radius);
    }
}
