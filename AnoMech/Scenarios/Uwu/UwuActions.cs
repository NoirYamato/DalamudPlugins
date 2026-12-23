using System;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu;

public static class UwuActions
{

    private static readonly AreaSpec SparesGaoled = new() { AdjustTargets = NotHavingStatus(StatusId.Fetters) };

    // TODO: find proper delay and knockbackId; a push until the row is known
    private static readonly IEnemyActionEffect LandslideKnockback = Push(distance: 30, speed: 50, pushDelay: 0.7f);

    // -- Shared --
    public static readonly EnemyAction FeatherRain = new(ActionId.FeatherRain)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.72f },
    };

    public static readonly EnemyAction EruptionPuddle = new(ActionId.EruptionPuddle)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
    };

    // Titan's own row, on top of the front helper line: it lists whoever is in it but never hurts them.
    public static readonly EnemyAction LandslideTitanNormal = new(ActionId.LandslideTitanNormal)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled,
    };

    public static readonly EnemyAction LandslideLine = Landslide(ActionId.LandslideLine, 2.1f);
    public static readonly EnemyAction LandslideAwaken = Landslide(ActionId.LandslideAwaken, 1.1f);
    public static readonly EnemyAction LandslideLineUltima = Landslide(ActionId.LandslideLineUltima, 1.1f);

    private static EnemyAction Landslide(uint actionId, float animationLock) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Area = SparesGaoled,
        Effects = [Damage(), LandslideKnockback],
        Timing = new() { ImpactDelay = 1.19f },
    };

    // -- Ultima --
    public static readonly EnemyAction UltimaAttack = new(ActionId.UltimaAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.16f },
    };

    public static readonly EnemyAction ViscousAetheroplasmUltima = new(ActionId.ViscousAetheroplasmUltima) 
    {
       Cast = new() { AnimationLock = 2.1f },
       Effects = [Damage(), ApplyStatus(StatusId.ViscousAetheroplasm, 10, atImpact: true)], 
       Timing = new() { ImpactDelay = 1.1f },
    };
    
    public static readonly EnemyAction ViscousAetheroplasm = new(ActionId.ViscousAetheroplasmEffect)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [
            Damage(VulnerableTo(StatusId.ViscousVuln), split: Distribution.Stack(8, understacked: TankBuster.MinMit(1f))),
            ApplyStatus(StatusId.ViscousVuln, 1f),
        ],
        Timing = new() { ImpactDelay = 0.6f },
    };
        
    public static readonly EnemyAction CeruleumVent = new(ActionId.CeruleumVent)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.81f },
    };

    public static readonly EnemyAction RadiantPlumePuddle = new(ActionId.RadiantPlumePuddle)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
    };

    public static readonly EnemyAction HomingLasers = new(ActionId.HomingLasers)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 2.92f },
    };

    // TODO: real tank-purge damage
    public static readonly EnemyAction TankPurge = new(ActionId.TankPurge)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(VulnerableTo(StatusId.AetheroplasmVuln))],
        Timing = new() { ImpactDelay = 1.12f },
    };

    public static readonly EnemyAction Aetheroplasm = new(ActionId.Aetheroplasm)
    {
        Cast = new() { AnimationLock = 1.3f },
        Effects = [Damage(), ApplyStatus(StatusId.AetheroplasmVuln, 1f, atImpact: true), DefeatCaster()],
        Timing = new() { ImpactDelay = 0.31f },
    };

    public static readonly EnemyAction LightPillarCircle = new(ActionId.LightPillarCircle)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
    };

    public static readonly EnemyAction AetherochemicalLaserCenter = AetherochemicalLaser(ActionId.AetherochemicalLaserCenter, 0f);
    public static readonly EnemyAction AetherochemicalLaserRight = AetherochemicalLaser(ActionId.AetherochemicalLaserRight, -45f);
    public static readonly EnemyAction AetherochemicalLaserLeft = AetherochemicalLaser(ActionId.AetherochemicalLaserLeft, 45f);

    public static EnemyAction AetherochemicalLaserById(uint actionId) => actionId switch
    {
        ActionId.AetherochemicalLaserRight => AetherochemicalLaserRight,
        ActionId.AetherochemicalLaserLeft => AetherochemicalLaserLeft,
        _ => AetherochemicalLaserCenter,
    };

    private static EnemyAction AetherochemicalLaser(uint actionId, float rotationDegrees) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, Rotation = float.DegreesToRadians(rotationDegrees) },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.8f }, // TODO: verify with replay
    };

    // -- Garuda --
    // UNVERIFIED: when its damage shows.
    public static readonly EnemyAction GarudaAutoAttack = new(ActionId.GarudaAutoAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // UNVERIFIED: Slipstream's and Downburst's widths (90 degrees), and the damage delays of P1's own attacks.
    private const float GarudaCleaveHalfAngle = MathF.PI / 4f;

    public static readonly EnemyAction Slipstream = new(ActionId.Slipstream)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = GarudaCleaveHalfAngle },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction Downburst = new(ActionId.Downburst)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = GarudaCleaveHalfAngle },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // Woken, it is shared by everyone under it.
    public static readonly EnemyAction DownburstWoken = Downburst with { Effects = [Damage(split: Distribution.Stack(2))] };

    // Shaped as the sisters' song; its first hit takes the brunt.
    public static readonly EnemyAction MistralSongGaruda = new(ActionId.MistralSongBoss)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { CastTypeOverride = CastType.Cone2 },
        Effects = [
            Damage(split: Distribution.WildCharge(front: 1, frontHit: new Hit(VulnerableTo(StatusId.MistralSongVuln), TankBuster))),
            On(Front(1), ApplyStatus(StatusId.MistralSongVuln, 1f)),
        ],
        Timing = new() { ImpactDelay = 0.4f },
    };

    public static readonly EnemyAction Cyclone = new(ActionId.Cyclone)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), ApplyStatus(StatusId.ThermalLow, 0f)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // The Spiny Plume's as it dies, with no bar.
    public static readonly EnemyAction Gigastorm = new(ActionId.Gigastorm)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction Friction = new(ActionId.Friction)
    {
        // Her next swing can come 0.9 s after it.
        Cast = new() { AnimationLock = 0.6f },
        Effects = [Damage(), ApplyStatus(StatusId.ThermalLow, 0f)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction AerialBlast = Raidwide(ActionId.AerialBlast, 2.1f, damage: 0.6f);

    public static readonly EnemyAction WickedWheelAwaken = new(ActionId.WickedWheelAwaken)
    {
        // Her next swing waits 2.1 s after it.
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.31f }, // TODO: verify with replay
    };

    // The donut's inner radius is Wicked Wheel's reach.
    public static readonly EnemyAction WickedTornado = new(ActionId.WickedTornado)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = 8.7f }, 
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction WickedWheel = new(ActionId.WickedWheel)
    {
        Cast = new() { AnimationLock = 2.8f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.37f }, // TODO: verify with replay
    };

    public static readonly EnemyAction MistralShriek = Raidwide(ActionId.MistralShriek, 2.3f, damage: 1.23f);

    // The sheet only has the circle; the eye is safe.
    public static readonly EnemyAction EyeOfTheStorm = new(ActionId.EyeOfTheStorm)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled with { CastTypeOverride = CastType.Donut, Size = 12f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.65f },
    };

    public static readonly EnemyAction MistralSong = new(ActionId.MistralSong)
    {
        Cast = new() { AnimationLock = 1.8f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.79f },
    };
    public static readonly EnemyAction MistralSongSuparnaChirada = new(ActionId.MistralSongSuparnaChirada)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { CastTypeOverride = CastType.Cone2 },
        Effects = [
            Damage(split: Distribution.WildCharge(front: 1, frontHit: new Hit(VulnerableTo(StatusId.MistralSongVuln), TankBuster))),
            On(Front(1), ApplyStatus(StatusId.MistralSongVuln, 1f)),
        ],
        Timing = new() { ImpactDelay = 0.4f },
    };
    public static readonly EnemyAction GreatWhirlwind = new(ActionId.GreatWhirlwind)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f }, // TODO: verify with replay
    };
    public static readonly EnemyAction Mesohigh = new(ActionId.Mesohigh)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [
            Damage(ProtectedBy(StatusId.ThermalLow), Lethal),
            RemoveStatus(StatusId.ThermalLow, atImpact: true, inActionEffect: false),
            ApplyStatus(StatusId.ThermalHigh, 3f, atImpact: true),
        ],
        Timing = new() { ImpactDelay = 0.99f },
    };

    public static EnemyAction SuperCyclone(int thermalLowStacks) => thermalLowStacks switch
    {
        1 => SuperCyclone1,
        2 => SuperCyclone2,
        _ => SuperCyclone3,
    };

    private static readonly IEnemyActionEffect SuperCycloneRazorPlumeKnockback =
        OnNpcs(BNpcBaseId.RazorPlume, Knockback(KnockbackId.SuperCyclone, knockbackDelay: 0.6f));

    private static readonly EnemyAction SuperCyclone1 = new(ActionId.SuperCyclone1)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), SuperCycloneRazorPlumeKnockback],
        Timing = new() { ImpactDelay = 0.5f },
    };

    private static readonly EnemyAction SuperCyclone2 = new(ActionId.SuperCyclone2)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [
            Damage(VulnerableTo(StatusId.SuperCycloneVuln)),
            ApplyStatus(StatusId.SuperCycloneVuln, 2f),
            SuperCycloneRazorPlumeKnockback,
        ],
        Timing = new() { ImpactDelay = 0.5f }, 
    };

    private static readonly EnemyAction SuperCyclone3 = new(ActionId.SuperCyclone3)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal), SuperCycloneRazorPlumeKnockback],
        Timing = new() { ImpactDelay = 0.5f }, 
    };

    public static readonly EnemyAction Featherlance = new(ActionId.Featherlance)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal), DefeatCaster()],
        Timing = new() { ImpactDelay = 0.63f },
    };

    // -- Ifrit --
    // UNVERIFIED: Incinerate's width (90 degrees), and the damage delays of P2's own attacks but Incinerate's.
    private const float IncinerateHalfAngle = MathF.PI / 4f;

    public static readonly EnemyAction Incinerate = new(ActionId.Incinerate)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = IncinerateHalfAngle },
        Effects = [Damage(TankBuster), ApplyStatus(StatusId.FireResistanceDownII, 5f, atImpact: true)],
        Timing = new() { ImpactDelay = 1.47f },
    };

    public static readonly EnemyAction IfritAutoAttack = new(ActionId.IfritAutoAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // He calls the nails in; it hits nobody.
    public static readonly EnemyAction InfernalNailSummon = new(ActionId.InfernalNailSummon)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [],
    };

    public static readonly EnemyAction Hellfire = Raidwide(ActionId.Hellfire, 2.1f, damage: 0.6f);

    // The party is taken to be shielded, as the strat has it, so nobody is thrown.
    public static readonly EnemyAction VulcanBurst = Raidwide(ActionId.VulcanBurst, 1.1f, damage: 0.6f);

    // A nail's, as it dies.
    public static readonly EnemyAction InfernalSurge = new(ActionId.InfernalSurge)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), ApplyStatus(StatusId.VulnerabilityUp, 1f), DefeatCaster()],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // His own bar as the puddles start; it hits nobody.
    public static readonly EnemyAction EruptionIfrit = new(ActionId.EruptionIfrit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [],
    };

    public static readonly EnemyAction InfernoHowl = new(ActionId.InfernoHowl)
    {
        // His next swing can come 1.3 s after it.
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), ApplyStatus(StatusId.SearingWind, 30f, atImpact: true, amplitude: DamageOverTimeAmplitude)],
        Timing = new() { ImpactDelay = 1.2f },
    };

    // Before he is woken in his own phase. UNVERIFIED: that once woken there it runs the full 30 s.
    public static readonly EnemyAction InfernoHowlUnwoken = InfernoHowl with
    {
        Effects = [Damage(), ApplyStatus(StatusId.SearingWind, 18f, atImpact: true, amplitude: DamageOverTimeAmplitude)],
    };

    public static readonly EnemyAction SearingWind = new(ActionId.SearingWind)
    {
        Cast = new() { AnimationLock = 0.6f },
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = ExceptOriginator },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.31f },
    };

    public static readonly EnemyAction CrimsonCyclone = new(ActionId.CrimsonCyclone)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.67f },
    };

    public static readonly EnemyAction InfernalFetters = new(ActionId.InfernalFetters)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.30f },
    };

    public static readonly EnemyAction CrimsonCycloneAwaken = new(ActionId.CrimsonCycloneAwaken)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.66f },
        DeathExplanation = "Awaken",
    };

    public static readonly EnemyAction FlamingCrush = new(ActionId.FlamingCrush)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [
            Damage(split: Distribution.Stack(6)), 
            ApplyStatus(StatusId.AccursedFlame, 3f, inActionEffect: false)
        ],
        Timing = new() { ImpactDelay = 0.93f },
    };

    // -- Titan --
    // UNVERIFIED: both busters' widths (90 degrees) and the damage delays of P3's own attacks.
    private const float TitanBusterHalfAngle = MathF.PI / 4f;

    // His landing in the middle kills all but those right on the wall (19.4 y). The user's logs (203 hits): 15.3 to
    // 16.8 y out took 19,000 to 42,000 and died, 17.0 to 17.5 y about 10,000 to 14,000, 18 y and beyond about 4,000.
    // A tank's HP and mitigation carry it a little closer, which the sim doesn't model.
    public const float LandingLethalWithin = 17f;

    public static readonly EnemyAction GeocrushLanding = new(ActionId.GeocrushLanding)
    {
        Cast = new() { AnimationLock = 2.4f },
        Effects = [Damage(split: Distribution.Falloff(lethalWithin: LandingLethalWithin))],
        Timing = new() { ImpactDelay = 0.74f },
    };

    public static readonly EnemyAction EarthenFury = Raidwide(ActionId.EarthenFury, 2.1f, damage: 0.6f);

    public static readonly EnemyAction RockBuster = TitanBuster(ActionId.RockBuster);
    public static readonly EnemyAction MountainBuster = TitanBuster(ActionId.MountainBuster);

    private static EnemyAction TitanBuster(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 0.6f },
        Area = new() { Size = TitanBusterHalfAngle },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // His own bar as the puddles start; it hits nobody.
    public static readonly EnemyAction WeightOfTheLandTitan = new(ActionId.WeightOfTheLandTitan)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [],
    };

    // His bar under the lines once woken, over the second set too.
    public static readonly EnemyAction LandslideTitanWoken = new(ActionId.LandslideTitan) { Cast = new() { AnimationLock = 4.85f }, Area = SparesGaoled };

    public static readonly EnemyAction TitanAutoAttack = new(ActionId.TitanAutoAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.78f },
    };

    public static readonly EnemyAction Tumult = Raidwide(ActionId.Tumult, 1.1f, damage: 0.9f);
    // P3's: his swing comes 1.03 s after the last of a set.
    public static readonly EnemyAction TumultTitan = Raidwide(ActionId.Tumult, 1.0f, damage: 0.9f);

    public static readonly EnemyAction Upheaval = new(ActionId.Upheaval)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), Knockback(KnockbackId.Upheaval, knockbackDelay: 0.383f), ApplyStatus(StatusId.Stun, 2f)],
        Timing = new() { ImpactDelay = 0.77f },
    };

    // A jump kills near where he lands, 14 y out on a cardinal. The user's logs (305 hits): 19.6 to 21.5 y from him took
    // 19,000 to 79,000 and died, 23.4 to 24 y about 8,000 to 11,000, 24.5 y and beyond 2,000 to 6,000; nobody stood
    // between 21.5 and 23.4. The landing's curve set 5.2 y further out puts the edge at 22. A tank's HP and mitigation
    // carry it closer, which the sim doesn't model.
    public const float JumpLethalWithin = 22f;

    public static readonly EnemyAction GeocrushJump = new(ActionId.GeocrushJump)
    {
        Cast = new() { AnimationLock = 2.4f },
        Effects = [Damage(split: Distribution.Falloff(lethalWithin: JumpLethalWithin))],
        Timing = new() { ImpactDelay = 0.74f },
    };

    public static readonly EnemyAction WeightOfTheLand = new(ActionId.WeightOfTheLand)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    private static readonly IEnemyActionEffect DamageGaols = OnNpcs(BNpcBaseId.GraniteGaol, Damage());

    // The gaol dies by its own Freefire.
    public static readonly EnemyAction Freefire = new(ActionId.Freefire)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal), DamageGaols, DefeatCaster()],
        Timing = new() { ImpactDelay = 0.62f },
    };

    // A gaol left unbroken: the whole arena dies, its prisoner too.
    // UNVERIFIED: the animation lock, and GraniteImpactShort's damage delay; no clear replay lets one go off.
    public static readonly EnemyAction GraniteImpactShort = GaolExplodes(ActionId.GraniteImpactShort, impactDelay: 1f);
    public static readonly EnemyAction GraniteImpactLong = GaolExplodes(ActionId.GraniteImpactLong, impactDelay: 0.70f);

    private static EnemyAction GaolExplodes(uint actionId, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = impactDelay },
    };

    // UNVERIFIED: Titan's lock, at most 0.94 s (his next swing).
    public static readonly EnemyAction RockThrow = new(ActionId.RockThrow)
    {
        Cast = new() { AnimationLock = 0.9f },
    };

    public static readonly EnemyAction RockThrowHelper = new(ActionId.RockThrowHelper)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    public static readonly EnemyAction Bury = new(ActionId.Bury)
    {
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.67f },
    };

    public static readonly EnemyAction Burst = new(ActionId.Burst)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal), DamageGaols],
        Timing = new() { ImpactDelay = 0.60f },
    };

    // -- Beyond Limits --
    public static readonly EnemyAction SelfDetonate = new(ActionId.SelfDetonate)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal), DefeatCaster()],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "the caster's limit break 3 must kill all six bits before their bars end",
    };

    public static readonly EnemyAction DarkIV = new(ActionId.DarkIV)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "the melee limit break 3 from Titan's light must bring Lahabrea down before Dark IV ends",
    };

    // -- Aetheric Boom --
    // UNVERIFIED: the push's distance and speed. The user's two pulls that reach it show players 6 to 10 y further out
    // 1 to 2 s after it, most already running back in.
    public static readonly EnemyAction AethericBoom = new(ActionId.AethericBoom)
    {
        // His first swing comes 1.87 s after it at the soonest.
        Cast = new() { AnimationLock = 1.85f },
        Effects = [Damage(), Push(distance: 10, speed: 20, pushDelay: 0.3f)],
        Timing = new() { ImpactDelay = 0.28f },
    };

    public static readonly EnemyAction UltimaplasmBurst = new(ActionId.UltimaplasmBurst)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.3f },
    };

    public static readonly EnemyAction ViscousAetheroplasmRoulette = new(ActionId.ViscousAetheroplasmRoulette)
    {
        Cast = new() { AnimationLock = 1.1f },
    };

        private static EnemyAction Raidwide(uint actionId, float animationLock, float damage) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = damage },
    };
}
