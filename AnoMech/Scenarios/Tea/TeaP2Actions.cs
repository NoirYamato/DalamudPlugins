using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea;

// Death reasons describe the fight, never a strat's spots. No health is played: Photon is harmless, and
// TeaP2BruteJusticeAndCruiseChaser decides whom Double Rocket Punch and Super Jump's landing kill; their actions only
// show the hits.
public static class TeaP2Actions
{
    public const string CaughtInTheRay =
        "Caught in Apocalyptic Ray: Brute Justice fires it five times from where he landed, a wide cone 25.5 y deep whose direction is set as it starts";

    // The bar only, cast at nobody so that its end turns him nowhere.
    public static readonly EnemyAction Photon = new(P2ActionId.Photon) { Cast = new() { AnimationLock = P2Duration.CruiseChaserHolds } };

    // UNVERIFIED: in the fight it leaves its target at 1 HP, which is health and not played.
    public static readonly EnemyAction PhotonHit = new(P2ActionId.PhotonHit) { Effects = [Damage()] };

    public static readonly EnemyAction DoubleRocketPunch = new(P2ActionId.DoubleRocketPunch)
    {
        Cast = new() { AnimationLock = P2Duration.BruteJusticeHolds },
        Effects = [Damage()],
        Timing = new() { DamageDelay = P2Duration.DoubleRocketPunchDamageDelay },
    };

    public static readonly EnemyAction SuperJump = new(P2ActionId.SuperJump);

    // A ground-target row: cast at a location, it takes no target and never adds his hitbox. Its damage shows as P3's
    // Wormhole shows the same hit's.
    public static readonly EnemyAction SuperJumpLanding = new(P2ActionId.SuperJumpLanding)
    {
        Effects = [Damage()],
        Timing = new() { DamageDelay = TeaActions.SuperJumpHit.Timing.DamageDelay },
    };

    public static readonly EnemyAction ApocalypticRayStart = new(P2ActionId.ApocalypticRayStart);

    // Each hit from a helper standing on Brute Justice, so it reaches the sheet's 25 y and the helper's hitbox: cast by
    // him from his own spot it would reach 30.4 y. Each kills whoever it catches then, short of a tank's invulnerability,
    // its damage showing as P3's Wormhole shows the same hit's.
    public static readonly EnemyAction ApocalypticRay = new(P2ActionId.ApocalypticRay)
    {
        Area = new() { Size = P2Geometry.ApocalypticRayHalfAngle },
        Effects = [Damage(Lethal, split: new TeaParty.SparesTheInvulnerable())],
        Timing = new() { DamageDelay = TeaActions.ApocalypticRayHit.Timing.DamageDelay },
        DeathExplanation = CaughtInTheRay,
    };
}
