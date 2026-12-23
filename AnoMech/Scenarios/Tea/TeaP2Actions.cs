using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea;

// Death reasons describe the fight, never a strat's spots. No health is played: J Kick, Whirlwind and Photon are
// harmless, and TeaP2BruteJusticeAndCruiseChaser decides whom the stacks, Drainage, the mines, the Enumerations, the
// sludge, the ice, the floods, a Plasma Shield left standing, Propeller Wind, Gavel, Double Rocket Punch and Super
// Jump's landing kill; their actions only show the hits. Each boss's bar holds him for its Cast.AnimationLock after it
// goes out, and one cast at nobody turns him nowhere as it ends.
public static class TeaP2Actions
{
    // The bosses' swings, which only show. They hold their facing, and their walk takes no lock from them.
    public static readonly EnemyAction BruteJusticeAutoAttack = new(P2ActionId.BruteJusticeAutoAttack)
    {
        Cast = new() { FaceTarget = false, AnimationLock = 0f },
    };

    public static readonly EnemyAction CruiseChaserAutoAttack = new(P2ActionId.CruiseChaserAutoAttack)
    {
        Cast = new() { FaceTarget = false, AnimationLock = 0f },
    };

    public const string CaughtInAChakramsLane =
        "Caught in a chakram's lane: each Steam Chakram cuts a line 6 y wide across the arena, laid through one player's spot as the chakram appears";

    public const string CaughtInAHawkBlaster =
        "Caught in a Hawk Blaster: one is left under every player as Optical Sight ends, 10 y round, and goes off 5 s later";

    public const string CaughtInSpinCrusher =
        "Caught in Spin Crusher: Cruise Chaser cleaves a wide cone 10 y deep where he faced as its bar began";

    public const string CaughtInTheRay =
        "Caught in Apocalyptic Ray: Brute Justice fires it five times from where he landed, a wide cone 25.5 y deep whose direction is set as it starts";

    public const string CaughtInAnEarthMissile =
        "Caught in Earth Missile: Missile Command drops one on each of the two players farthest from Brute Justice as it is cast";

    public const string CaughtInHiddenMinefield =
        "Caught in Hidden Minefield: a circle on each of the two players farthest from Brute Justice as it is cast, which leaves an unseen mine where it lands";

    public const string CaughtInTheIceMissile =
        "Caught in the Ice Missile: it lands round the tank with the ice marker, and only that tank may be in it";

    public static readonly EnemyAction JKick = new(P2ActionId.JKick)
    {
        Cast = new() { AnimationLock = P2Duration.JKickHolds },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = TeaActions.JKick.Timing.ImpactDelay },
    };

    public static readonly EnemyAction Whirlwind = new(P2ActionId.Whirlwind)
    {
        Cast = new() { AnimationLock = P2Duration.CruiseChaserHolds },
        Effects = [Damage()],
    };

    public static readonly EnemyAction JudgmentNisi = new(P2ActionId.JudgmentNisi) { Cast = new() { AnimationLock = P2Duration.BruteJusticeHolds } };

    public static readonly EnemyAction LinkUp = new(P2ActionId.LinkUp) { Cast = new() { AnimationLock = P2Duration.BruteJusticeHolds } };

    // Each chakram casts it on itself, so it runs along the chakram's facing, 3 y either side of its centre line and the
    // sheet's 70 y past the chakram's own hitbox: across the arena from the ring. A hit kills, short of a tank's
    // invulnerability (UNVERIFIED: nobody under one was seen in a lane), and throws a human it leaves alive straight away
    // from the chakram, short of its anti-knockback.
    public static EnemyAction EyeOfTheChakram(TeaPresses presses) => new(P2ActionId.EyeOfTheChakram)
    {
        Effects =
        [
            Damage(Lethal, split: new TeaParty.SparesTheInvulnerable()),
            Push(TeaParty.Thrown(presses, P2Rules.ChakramKnockback), P2Rules.ChakramKnockbackSpeed, pushDelay: CastSpec.ActionEffectOffset),
        ],
        Timing = new() { ImpactDelay = P2Duration.ChakramDamageDelay },
        DeathExplanation = CaughtInAChakramsLane,
    };

    public static readonly EnemyAction OpticalSight = new(P2ActionId.OpticalSight)
    {
        Cast = new() { AnimationLock = P2Duration.CruiseChaserHoldsThroughOpticalSight },
    };

    // At a location, from a helper: it kills whoever it hits, short of a tank's invulnerability (UNVERIFIED: nobody under
    // one was seen in a blast).
    public static readonly EnemyAction HawkBlaster = new(P2ActionId.HawkBlaster)
    {
        Cast = new() { AnimationLock = P2Duration.HawkBlasterAnimationLock },
        Effects = [Damage(Lethal, split: new TeaParty.SparesTheInvulnerable())],
        Timing = new() { ImpactDelay = P2Duration.HawkBlasterDamageDelay },
        DeathExplanation = CaughtInAHawkBlaster,
    };

    // Cruise Chaser casts it on himself, so the cone reaches the sheet's 5 y past his own hitbox along the facing he has
    // as its bar begins. A tank buster: a non-tank seat in it dies and a tank seat lives, asked for no cooldown, thrown
    // straight away from him short of its own anti-knockback. UNVERIFIED: that a non-tank in it dies.
    public static EnemyAction SpinCrusher(TeaPresses presses) => new(P2ActionId.SpinCrusher)
    {
        Cast = new() { AnimationLock = P2Duration.CruiseChaserHolds },
        Area = new() { Size = P2Geometry.SpinCrusherHalfAngle },
        Effects =
        [
            Damage(TankBuster),
            Push(TeaParty.Thrown(presses, P2Rules.SpinCrusherKnockback), P2Rules.SpinCrusherKnockbackSpeed, pushDelay: CastSpec.ActionEffectOffset),
        ],
        Timing = new() { ImpactDelay = P2Duration.CruiseChaserDamageDelay },
        DeathExplanation = CaughtInSpinCrusher,
    };

    // The stacks and the Punishings round their carriers, from helpers, and a tornado's Drainage at the player it
    // tethered.
    public static readonly EnemyAction CrashingWave = new(P2ActionId.CrashingWave) { Effects = [Damage()] };

    public static readonly EnemyAction CrashingThunder = new(P2ActionId.CrashingThunder) { Effects = [Damage()] };

    public static readonly EnemyAction PunishingWave = new(P2ActionId.PunishingWave) { Effects = [Damage()] };

    public static readonly EnemyAction PunishingThunder = new(P2ActionId.PunishingThunder) { Effects = [Damage()] };

    public static readonly EnemyAction Drainage = new(P2ActionId.Drainage) { Effects = [Damage()] };

    // The bar only, cast at nobody so that its end turns him nowhere.
    public static readonly EnemyAction Photon = new(P2ActionId.Photon) { Cast = new() { AnimationLock = P2Duration.CruiseChaserHolds } };

    // In the fight it leaves its target at exactly 1 HP, which is health and not played.
    public static readonly EnemyAction PhotonHit = new(P2ActionId.PhotonHit) { Effects = [Damage()] };

    public static readonly EnemyAction DoubleRocketPunch = new(P2ActionId.DoubleRocketPunch)
    {
        Cast = new() { AnimationLock = P2Duration.BruteJusticeHolds },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = P2Duration.DoubleRocketPunchDamageDelay },
    };

    public static readonly EnemyAction SuperJump = new(P2ActionId.SuperJump);

    // A ground-target row: cast at a location, it takes no target and never adds his hitbox. Its damage shows as P3's
    // Wormhole shows the same hit's.
    public static readonly EnemyAction SuperJumpLanding = new(P2ActionId.SuperJumpLanding)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = TeaActions.SuperJumpHit.Timing.ImpactDelay },
    };

    public static readonly EnemyAction ApocalypticRay = new(P2ActionId.ApocalypticRay);

    // Each hit from a helper standing on Brute Justice, so it reaches the sheet's 25 y and the helper's hitbox: cast by
    // him from his own spot it would reach 30.4 y. Each kills whoever it catches then, short of a tank's invulnerability,
    // its damage showing as P3's Wormhole shows the same hit's.
    public static readonly EnemyAction ApocalypticRayHit = new(P2ActionId.ApocalypticRayHit)
    {
        Area = new() { Size = P2Geometry.ApocalypticRayHalfAngle },
        Effects = [Damage(Lethal, split: new TeaParty.SparesTheInvulnerable())],
        Timing = new() { ImpactDelay = TeaActions.ApocalypticRayHit.Timing.ImpactDelay },
        DeathExplanation = CaughtInTheRay,
    };

    // -- Missile Command --

    // The bar only, cast at nobody so that its end turns him nowhere.
    public static readonly EnemyAction MissileCommand = new(P2ActionId.MissileCommand) { Cast = new() { AnimationLock = P2Duration.BruteJusticeHoldsAfterMissileCommand } };

    // Each from a helper on the spot it was cast at, decided as its bar ends: it kills whoever stands in it then, short
    // of a tank's invulnerability.
    public static readonly EnemyAction EarthMissile = new(P2ActionId.EarthMissile)
    {
        Effects = [Damage(Lethal, split: new TeaParty.SparesTheInvulnerable())],
        Timing = new() { ImpactDelay = P2Duration.EarthMissileDamageDelay },
        DeathExplanation = CaughtInAnEarthMissile,
    };

    public static readonly EnemyAction HiddenMinefield = new(P2ActionId.HiddenMinefield)
    {
        Effects = [Damage(Lethal, split: new TeaParty.SparesTheInvulnerable())],
        Timing = new() { ImpactDelay = P2Duration.EarthMissileDamageDelay },
        DeathExplanation = CaughtInHiddenMinefield,
    };

    // Cast at the tank with the ice marker, round where it stands as it lands: its tank takes a plain hit, and whoever else
    // it catches dies, short of a tank's invulnerability. UNVERIFIED: that a second player in it dies.
    public static readonly EnemyAction IceMissile = new(P2ActionId.EarthMissileIce)
    {
        Effects = [On(OnlyCastTarget, Damage()), On(ExceptCastTarget, Damage(Lethal, split: new TeaParty.SparesTheInvulnerable()))],
        Timing = new() { ImpactDelay = P2Duration.IceMissileDamageDelay },
        DeathExplanation = CaughtInTheIceMissile,
    };

    // A right count does nothing, so no hit is shown on anyone; the piece kills a wrong one. Upstream's lock for the same
    // row.
    public static readonly EnemyAction Enumeration = new(P2ActionId.Enumeration) { Cast = new() { AnimationLock = TeaActions.Enumeration.Cast.AnimationLock } };

    // The piece decides whom these kill: a mine set off, a mine left, and a tornado left standing.
    public static readonly EnemyAction HiddenMine = new(P2ActionId.HiddenMine) { Effects = [Damage()] };

    public static readonly EnemyAction HiddenMineShrapnel = new(P2ActionId.Shrapnel) { Effects = [Damage()] };

    public static readonly EnemyAction SevereContamination = new(P2ActionId.SevereContamination) { Effects = [Damage()] };

    // -- The Verdict part --
    // The piece decides the Final Judgments, the shield, Propeller Wind and Gavel; the actions show the bars and the hits.

    // Brute Justice's bars, each cast at nobody so that its end turns him nowhere. UNVERIFIED for Flarethrower's and
    // Gavel's: his other bars' hold.
    public static readonly EnemyAction Verdict = new(P2ActionId.Verdict) { Cast = new() { AnimationLock = P2Duration.BruteJusticeHolds } };

    public static readonly EnemyAction Flarethrower = new(P2ActionId.Flarethrower) { Cast = new() { AnimationLock = P2Duration.BruteJusticeHolds } };

    // Cast on himself, so it is laid from his spot along the facing TeaBossCone turns him to, the sheet's 100 y with no
    // hitbox added. It hurts nobody and leaves Fire Resistance Down II on whoever it covers. Its ActionEffect sets his
    // hold anew, whatever the bar before it left. UNVERIFIED: his hold after it.
    public static readonly EnemyAction FlarethrowerCone = new(P2ActionId.FlarethrowerCone)
    {
        Cast = new() { AnimationLock = P2Duration.BruteJusticeHolds },
        Area = new() { Size = P2Geometry.FlarethrowerHalfAngle },
        Effects = [Damage(), ApplyStatus(P2StatusId.FireResistanceDownII, P2Duration.FireResistanceDown)],
    };

    // A raidwide that hurts nobody.
    public static readonly EnemyAction Gavel = new(P2ActionId.Gavel)
    {
        Cast = new() { AnimationLock = P2Duration.BruteJusticeHolds },
        Effects = [Damage()],
    };

    // Cruise Chaser's bars, cast at nobody.
    public static readonly EnemyAction LimitCut = new(P2ActionId.LimitCut) { Cast = new() { AnimationLock = P2Duration.CruiseChaserHoldsAfterLimitCut } };

    // With no effect, so that it shows no hit on anyone: the piece kills whom he sees.
    public static readonly EnemyAction PropellerWind = new(P2ActionId.PropellerWind) { Cast = new() { AnimationLock = P2Duration.CruiseChaserHolds } };
}
