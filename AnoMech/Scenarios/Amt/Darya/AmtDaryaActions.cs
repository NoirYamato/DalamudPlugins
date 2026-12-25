using System;
using System.Collections.Generic;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

public static class AmtDaryaActions
{
    public const float DamageDownLasts = 30f;
    private const float VulnerableFor = 2f;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;

    private static readonly VulnSpec OnTheVulnerable = VulnerableTo(StatusId.MagicVulnerabilityUp);

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);

    // One is lived through, a second in the same moment is not, nor is one with any of what `vulnerable` names on.
    private static IEnemyActionEffect[] LivedThroughOnce(VulnSpec vulnerable, Severity? severity = null) =>
        [Damage(vulnerable.VulnerableTo(StatusId.JustStruck), severity), ApplyStatus(StatusId.JustStruck, 0.25f), DamageDown];

    private static readonly IEnemyActionEffect[] AMistake = LivedThroughOnce(OnTheVulnerable);

    private static IEnemyActionEffect[] LeavesThemVulnerable(float afterItsBar = 0f, Distribution? split = null) =>
        [Damage(OnTheVulnerable, split: split), ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableFor + afterItsBar)];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.94f },
        DeathExplanation = "Darya's swing goes at whoever she is on; the tank has to be up",
    };

    public static readonly EnemyAction PiercingPlunge = new(ActionId.PiercingPlunge)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + 0.85f },
    };

    public static readonly EnemyAction AlluringOrder = new(ActionId.AlluringOrder)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + 1.24f },
    };

    // -- The animals --

    private static EnemyAction OutOfAnAnimal(uint actionId, string why, float? size = null) => new(actionId)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = size },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.8f },
        DeathExplanation = why,
    };

    private const string LanesRule = "the lanes in front of each animal go off in the order she showed";

    public static readonly EnemyAction HorsesLane = OutOfAnAnimal(ActionId.HorsesLane, LanesRule);
    public static readonly EnemyAction TurtlesLane = OutOfAnAnimal(ActionId.TurtlesLane, LanesRule);
    public static readonly EnemyAction CrabsLane = OutOfAnAnimal(ActionId.CrabsLane, LanesRule);

    public static readonly EnemyAction BombsCone = OutOfAnAnimal(ActionId.BombsCone, "a bomb goes off 20y in front of it", MathF.PI / 2f);
    public static readonly EnemyAction ChickensCone = OutOfAnAnimal(ActionId.ChickensCone, "a chicken's cone goes right across the room, 30 degrees either way", MathF.PI / 6f);

    public static readonly EnemyAction Hydrobullet = new(ActionId.Hydrobullet)
    {
        Effects = LeavesThemVulnerable(AfterTheBar),
        Timing = new() { ImpactDelay = AfterTheBar + 0.62f },
        DeathExplanation = "Hydrobullet goes 15y round each player; two of them on one player kill",
    };

    public static readonly EnemyAction SurgingCurrent = new(ActionId.SurgingCurrent)
    {
        Area = new() { Size = MathF.PI / 4f },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.49f },
        DeathExplanation = "Surging Current; two quarters across from each other, and then the other two",
    };

    // Cross Current has left everyone but a tank too little to live through it.
    public static readonly EnemyAction SurgingCurrentAfterACross = SurgingCurrent with { Effects = LivedThroughOnce(OnTheVulnerable, TankBuster) };

    // -- Swimming in the Air and the marches --

    public static readonly EnemyAction Hydrofall = new(ActionId.Hydrofall)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.62f },
        DeathExplanation = "Hydrofall goes 12y round each puddle; only the two corners with none are free",
    };

    public static readonly EnemyAction Tidalspout = new(ActionId.Tidalspout)
    {
        // A tank lives through it alone too, and with too many.
        Effects = LeavesThemVulnerable(split: Exactly(2, wrongCount: TankBuster)),
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "Tidalspout takes exactly two, no fewer and no more; two of them on one player kill",
    };

    // -- Ceaseless Current --

    private const string WallsRule = "Ceaseless Current; two walls of water go over the room, one row and one column at a time";

    // Its helper stands on its row's back edge: the client draws its omen forward.
    public static readonly EnemyAction FirstWall = new(ActionId.FirstWall)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.49f },
        DeathExplanation = WallsRule,
    };

    public static readonly EnemyAction NextWall = OnATile(ActionId.NextWall, 0.49f, AMistake, WallsRule);

    public static readonly EnemyAction CrossCurrent = new(ActionId.CrossCurrent)
    {
        Effects = LeavesThemVulnerable(),
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "Cross Current goes along the row and the column of each player's tile; two of them on one player kill",
    };

    // Its helper stands on the middle of its tile, or of a whole row of them.
    private static EnemyAction OnATile(uint actionId, float impactDelay, IReadOnlyList<IEnemyActionEffect> effects, string why) => new(actionId)
    {
        Area = new() { CastTypeOverride = CastType.Rectangle, StartsBehind = Geometry.HalfATile },
        Effects = effects,
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = why,
    };

    // -- Sunken Treasure --

    public static readonly EnemyAction BubbleBursts = new(ActionId.BubbleBursts)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.18f },
        DeathExplanation = "a bubble bursts 18y round itself, the cracked one first",
    };

    public static readonly EnemyAction RingBursts = new(ActionId.RingBursts)
    {
        Area = new() { Size = Geometry.RingsHole },
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.18f },
        DeathExplanation = "a ring bursts 20y round itself and spares only its inside",
    };

    // -- Aqua Spear --

    public static readonly EnemyAction AquaSpear = OnATile(ActionId.AquaSpear, 0.49f, LeavesThemVulnerable(),
        "Aqua Spear hits the tile under each player; two of them on one player kill");

    public static readonly EnemyAction AquaBall = new(ActionId.AquaBall)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.65f },
        DeathExplanation = "Aqua Ball goes off where each player stood, three times over",
    };

    // -- Sea Shackles --

    public static readonly EnemyAction Explosion = new(ActionId.Explosion)
    {
        // Magic Vulnerability Up does nothing to it.
        Effects = LivedThroughOnce(VulnSpec.None),
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "Sea Shackles hurt; Near Shore's two have to stand 10y apart, Far Shore's two within 5y",
    };

    public static readonly EnemyAction LastHydrobullet = new(ActionId.LastHydrobullet)
    {
        Effects = LeavesThemVulnerable(),
        Timing = new() { ImpactDelay = 0.65f },
        DeathExplanation = "Hydrobullet goes 15y round each of the two marked; both on one player kill",
    };
}
