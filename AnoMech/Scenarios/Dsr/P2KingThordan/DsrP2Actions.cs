using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

public static class DsrP2Actions
{
    public const int RageNeeds = 4;
    public const int SeverNeeds = 3;

    public static readonly EnemyAction AscalonsMercyConcealed = new(P2ActionId.AscalonsMercyConcealedHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 12f },
        Effects =
        [
            Damage(VulnerableTo(StatusId.BadlyHurt), TankBuster, DsrActions.Buster(P2Mitigation.AscalonsMercy)),
            DsrMistakes.DamageDown,
            On(DsrActions.Mortal, ApplyStatus(StatusId.BadlyHurt, 0.5f)),
        ],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.4f },
        DeathExplanation = "in Ascalon's Mercy Concealed; each cone goes where a player stood as the bar ended",
    };

    public static readonly EnemyAction SpiralThrust = new(P2ActionId.SpiralThrust)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [DsrActions.KillsTheMortal, DsrMistakes.DamageDown, DsrThrows.Throw(P2KnockbackId.SpiralThrust, StatusId.ThrownByASpiralThrust)],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 1.61f },
        DeathExplanation = "in a Spiral Thrust; one line through the middle stays clear of all three",
    };

    private static readonly VulnSpec Leapt = VulnerableTo(StatusId.PhysicalVulnerabilityUp).VulnerableTo(StatusId.MagicVulnerabilityUp);

    public static readonly EnemyAction SkywardLeap = new(P2ActionId.SkywardLeap)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects =
        [
            Damage(Leapt),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 6f, amplitude: 1000),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 3f, amplitude: 1000),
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
    public static readonly EnemyAction DimensionalCollapse = new(P2ActionId.DimensionalCollapsePool)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { AdjustTargets = new Within(P2Geometry.PoolEnds) },
        Effects = [Damage(), DsrMistakes.DamageDown, ApplyStatus(StatusId.Heavy, 30f, atImpact: true, statusParam: StatusId.HeavyParam)],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.62f },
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

    // On everyone, and only the tanks live through it.
    public static readonly EnemyAction EternalConviction = new(P2ActionId.EternalConviction)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(TankBuster), DsrMistakes.DamageDown, ApplyStatus(StatusId.Paralysis, 30f, atImpact: true, amplitude: DsrActions.ParalysisAmplitude)],
        Timing = new() { ImpactDelay = 0.36f },
        DeathExplanation = "a Conviction tower went unsoaked",
    };

    public static readonly EnemyAction EternalConvictionBetweenThePreys = EternalConviction with
    {
        DeathExplanation = $"{EternalConviction.DeathExplanation}; {PreysTooClose}",
    };

    // The charge runs over whoever is between the two, and what it does to its target falls with the tether's length.
    public static readonly EnemyAction HolyShieldBash = DsrActions.HolyShieldBash with
    {
        Effects =
        [
            Damage(TankBuster, DsrActions.Buster(P2Mitigation.HolyShieldBash)),
            DsrActions.Floored,
        ],
        DeathExplanation = "Holy Shield Bash goes at whoever holds the paladin's tether; a tank takes each",
    };

    public static readonly EnemyAction HolyShieldBashTooClose = HolyShieldBash with
    {
        Effects =
        [
            On(OnlyCastTarget, Damage(Lethal)),
            On(ExceptCastTarget, Damage(TankBuster), DsrActions.Floored),
        ],
        DeathExplanation = "Holy Shield Bash with its tether under 24y; run it across to the paladin's far side",
    };

    // One group's two hits are far enough apart for the first one's vulnerability to run out.
    public static readonly EnemyAction SacredSever = new(P2ActionId.SacredSever)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects =
        [
            Damage(VulnerableTo(StatusId.PhysicalVulnerabilityUp), split: Stack(SeverNeeds)),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 2f, atImpact: true, amplitude: 1000),
        ],
        Timing = new() { ImpactDelay = 0.71f },
        DeathExplanation = "Sacred Sever hits each sword's group in turn; four to a group and nobody in both",
    };

    // A charge goes at a place, where its area then starts: it runs back the way the paladin came.
    private static EnemyAction Blade(float length) => new(P2ActionId.ShiningBlade)
    {
        Cast = new() { AnimationLock = 1.6f },
        Area = new() { Size = length, Rotation = MathF.PI },
        Effects = [DsrActions.KillsTheMortal, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.36f },
        DeathExplanation = "in Shining Blade's way; both paladins charge out to north and south, then round the way they face",
    };

    public static readonly EnemyAction ShiningBladeOut =
        Blade(MathF.Sqrt(P2Geometry.Wall * P2Geometry.Wall + P2Geometry.BladesStartOut * P2Geometry.BladesStartOut));
    public static readonly EnemyAction ShiningBladeRound = Blade(2f * P2Geometry.Wall * MathF.Sin(Radians(P2Geometry.BladeTurns / 2f)));

    public static readonly EnemyAction BrightFlare = new(ActionId.BrightFlare)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(TankBuster), DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.36f },
        DeathExplanation = "in a Brightsphere's burst; step on to the spot the sphere in front has cleared",
    };

    public static readonly EnemyAction HeavensStakeCircle = new(P2ActionId.HeavensStakeCircle)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [DsrActions.KillsTheMortal, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.31f },
        DeathExplanation = "in one of Heavens' Stake's four corner circles; the cardinals stay clear",
    };

    public static readonly EnemyAction HeavensStakeDonut = new(P2ActionId.HeavensStakeDonut)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = P2Geometry.FireSafeWithin },
        Effects = [DsrActions.KillsTheMortal, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.62f },
        DeathExplanation = "in Heavens' Stake's outer ring; stay within 15y of the middle",
    };

    public static readonly EnemyAction HiemalStormHit = new(P2ActionId.HiemalStormHit)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(StatusId.IceResistanceDownII), split: Stack(2)),
            ApplyStatus(StatusId.IceResistanceDownII, 3f, amplitude: 72),
        ],
        Timing = new() { ImpactDelay = 0.34f },
        DeathExplanation = "Hiemal Storm is a stack of two on each cardinal",
    };

    public static readonly EnemyAction HolyCometLands = new(P2ActionId.HolyCometLands)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.76f },
    };

    // Every comet of a link bursts, on everyone: a tank lives through one of them.
    public static readonly EnemyAction HolyImpact = new(P2ActionId.HolyImpact)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            On(DsrActions.Mortal, Damage(VulnerableTo(StatusId.BadlyHurt), TankBuster), ApplyStatus(StatusId.BadlyHurt, 3f)),
            DsrMistakes.DamageDown,
        ],
        Timing = new() { ImpactDelay = 0.93f },
        DeathExplanation = "two Holy Comets landed within 5y of each other; keep running between drops",
    };

    public static readonly EnemyAction HolyImpactBetweenThePreys = HolyImpact with
    {
        DeathExplanation = $"{HolyImpact.DeathExplanation}; {PreysTooClose}",
    };

    private const string PreysTooClose =
        "the two with Prey began beside each other: one on the east or west changes places with the north or south of its group, clockwise first";

    public static readonly EnemyAction UltimateEnd = new(P2ActionId.UltimateEndHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.33f },
    };

    public static readonly EnemyAction BroadSwing = new(P2ActionId.BroadSwingHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 3f },
        Effects = [Damage(), DsrMistakes.DamageDown, DsrThrows.Throw(P2KnockbackId.BroadSwing, StatusId.ThrownByABroadSwing, ignoresKbi: false)],
        Timing = new() { ImpactDelay = 0.4f },
        DeathExplanation = "in a Broad Swing; wait behind him, then step to the side he swung first",
    };

    // Whoever is within `radius` of the area's middle, however small the sheet draws it.
    private sealed class Within(float radius) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => ctx.Party.Find.InsideCircle(ctx.Origin.Position, radius);
    }
}
