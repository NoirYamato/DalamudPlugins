using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Ass.ZelessGah.AssZelessGahConstants;

namespace AnoMech.Scenarios.Ass.ZelessGah;

public static class AssZelessGahActions
{
    public const float DamageDownLasts = 30f;
    public const float VulnerableAfterAStrike = 12f, VulnerableAfterABeacon = 5f, VulnerableAfterAWire = 8f, VulnerableAfterAWave = 2f;
    // UNVERIFIED: how long a laser and a wire stun.
    public const float StunnedByALaser = 4f, StunnedByAWire = 5f;

    // UNVERIFIED: the share of the hit a human tank has to take off with Require tank mitigation on.
    public const float FractureMitigation = 0.2f;

    // UNVERIFIED: how fast it throws.
    private const float StrikeThrowsAt = 25f;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;

    private static readonly VulnSpec OnTheVulnerable = VulnerableTo(StatusId.MagicVulnerabilityUp);

    // What goes at one player: a tank lives through it on its invulnerability, vulnerable or not.
    private static readonly VulnSpec OnTheVulnerableButATanksInvulnerability =
        TankPresses.InvulnerabilityStatuses.Aggregate(OnTheVulnerable, (spec, statusId) => spec.ProtectedBy(statusId));

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);

    // One is lived through, a second in the same moment or one with Magic Vulnerability Up on is not.
    private static readonly IEnemyActionEffect[] AMistake =
        [Damage(OnTheVulnerable.VulnerableTo(StatusId.JustStruck)), ApplyStatus(StatusId.JustStruck, 0.25f), DamageDown];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "Zeless Gah's swing goes at whoever he is on; the tank has to be up",
    };

    public static readonly EnemyAction ShowOfStrength = new(ActionId.ShowOfStrength)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + 1.0f },
    };

    public static readonly EnemyAction FiresteelFracture = new(ActionId.FiresteelFracture)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects = [Damage(TankBuster.MinMit(FractureMitigation))],
        Timing = new() { ImpactDelay = AfterTheBar + 0.8f },
        DeathExplanation = "Firesteel Fracture is a tank buster in a cone at the tank; the tank turns it away from the rest",
    };

    private const string StrikeRule = "Firesteel Strike jumps on two players and throws whoever else is within 10y into the fire past the wall";

    private static EnemyAction Strike(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.0f },
        Effects =
        [
            Damage(OnTheVulnerableButATanksInvulnerability),
            ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableAfterAStrike, atImpact: true),
            On(ExceptCastTarget, PushFromTarget((ctx, thrown) => IntoTheFire(ctx.Origin.Position.Flat(), thrown.Position.Flat()), StrikeThrowsAt)),
        ],
        Timing = new() { ImpactDelay = 1.3f },
        DeathExplanation = StrikeRule,
    };

    public static readonly EnemyAction FirstStrike = Strike(ActionId.FirstStrike);
    public static readonly EnemyAction SecondStrike = Strike(ActionId.SecondStrike);

    private const float PastTheWall = 0.5f;

    private static float? IntoTheFire(Vector2 strike, Vector2 thrown)
        => thrown.ToTheWall(thrown == strike ? Vector2.UnitY : Vector2.Normalize(thrown - strike), Geometry.EastWall, Geometry.SouthWall) + PastTheWall;

    // Whoever stands first takes the hit for those behind.
    private static EnemyAction Beacon(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.0f },
        Effects =
        [
            Damage(split: WildCharge(1, frontHit: new Hit(OnTheVulnerableButATanksInvulnerability, Normal))),
            On(new OnlyThose(hit => !hit.HasStatus(StatusId.MagicVulnerabilityUp)), ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableAfterABeacon, atImpact: true)),
        ],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "Blessed Beacon goes at the two he jumped on, who are vulnerable; someone else has to stand in front of each",
    };

    public static readonly EnemyAction FirstBeacon = Beacon(ActionId.FirstBeacon);
    public static readonly EnemyAction SecondBeacon = Beacon(ActionId.SecondBeacon);

    public static readonly EnemyAction Burn = new(ActionId.Burn)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a ball of fire bursts 12y round where its portal took it; read which way the arrows turn",
    };

    // The font's line runs both ways from where it stands.
    private static EnemyAction FontsLine(float turned) => new(ActionId.BlazingBenifice)
    {
        Area = new() { Rotation = turned },
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "an arcane font's line takes the whole row or column it stands before",
    };

    public static readonly EnemyAction BlazingBenifice = FontsLine(0f);
    public static readonly EnemyAction BlazingBenificeBehind = FontsLine(MathF.PI);

    private static EnemyAction Shadow(uint actionId) => new(actionId)
    {
        Area = new() { Size = MathF.PI / 12f },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.5f },
        DeathExplanation = "Cast Shadow fills six cones round him, then the six between them",
    };

    public static readonly EnemyAction FirstShadow = Shadow(ActionId.FirstShadow);
    public static readonly EnemyAction SecondShadow = Shadow(ActionId.SecondShadow);

    public static readonly EnemyAction InfernWave = new(ActionId.InfernWaveCone)
    {
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(OnTheVulnerable), ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableAfterAWave)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a rod shoots a cone at each of the two nearest to it; two on one player kill",
    };

    public static readonly EnemyAction CutAWire = new(ActionId.CutAWire)
    {
        Effects = [Damage(OnTheVulnerable), ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableAfterAWire)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a wire hits whoever cuts it; wait until your Magic Vulnerability Up is gone",
    };

    public static readonly EnemyAction WireFailure = new(ActionId.WireFailure)
    {
        Effects = [Damage(), ApplyStatus(StatusId.Stun, StunnedByAWire)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction BigBurst = new(ActionId.BigBurst)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Big Burst: cut the wires of your own number, in order, before your Flame runs out",
    };

    public static readonly EnemyAction TrespassersPyre = new(ActionId.TrespassersPyre)
    {
        Effects = [Damage(OnTheVulnerable), ApplyStatus(StatusId.Stun, StunnedByALaser)],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "touched a red laser",
    };

    public static readonly EnemyAction Brandfire = new(ActionId.Brandfire)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "Call of the Portal ran out; ride the floor portal that ends in your half's other row",
    };

    public static readonly EnemyAction PureFire = new(ActionId.PureFirePuddle)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.5f },
        DeathExplanation = "Pure Fire goes off 6y round where each player stood",
    };
}
