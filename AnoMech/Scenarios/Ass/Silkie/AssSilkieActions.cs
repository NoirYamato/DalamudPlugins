using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Ass.Silkie.AssSilkieConstants;

namespace AnoMech.Scenarios.Ass.Silkie;

public static class AssSilkieActions
{
    public const float DamageDownLasts = 30f;
    public const float BleedingLasts = 12f;
    public const float ForkedLightningLasts = 3f;
    public const float DeepFreezeLasts = 6f;

    public const float SoapLandsAfter = 0.85f;
    // UNVERIFIED: how fast it throws, and from when.
    public const float GreenSoapThrows = 15f, GreenSoapThrowsAt = 25f, GreenSoapThrowsAfter = 0.65f;

    // UNVERIFIED: the share of the hit a human tank has to take off with Require tank mitigation on.
    public const float BeaterMitigation = 0.2f;
    // UNVERIFIED: that it takes all four.
    private const int SoapNeeds = 4;
    private const uint DustBlusterThrows = 77;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);

    // One is lived through, a second in the same moment is not.
    private static readonly IEnemyActionEffect[] AMistake =
        [Damage(VulnerableTo(StatusId.JustStruck)), ApplyStatus(StatusId.JustStruck, 0.25f), DamageDown];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "Silkie's swing goes at whoever she is on; the tank has to be up",
    };

    public static readonly EnemyAction CarpetBeater = new(ActionId.CarpetBeater)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects = [Damage(TankBuster.MinMit(BeaterMitigation))],
        Timing = new() { ImpactDelay = AfterTheBar + 1.0f },
        DeathExplanation = "Carpet Beater is a tank buster",
    };

    public static readonly EnemyAction TotalWash = new(ActionId.TotalWash)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), ApplyStatus(StatusId.Bleeding, BleedingLasts, atImpact: true)],
        Timing = new() { ImpactDelay = AfterTheBar + 1.2f },
    };

    public static readonly EnemyAction DustBluster = new(ActionId.DustBluster)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), Knockback(DustBlusterThrows, ignoresKbi: false)],
        Timing = new() { ImpactDelay = AfterTheBar + 1.1f },
    };

    // UNVERIFIED: that a player one of the three has hit does not live through the next.
    private const float SweptFor = 4f;

    private static EnemyAction Sweep(uint actionId, float wide, float impactDelay) => new(actionId)
    {
        Area = new() { Size = wide / 2f },
        Effects = [Damage(VulnerableTo(StatusId.JustStruck)), ApplyStatus(StatusId.JustStruck, SweptFor), DamageDown],
        Timing = new() { ImpactDelay = AfterTheBar + impactDelay },
        DeathExplanation = "Squeaky Clean sweeps the quarter ahead of her twice, then goes on round the side it is named for until all but three eighths are wet",
    };

    // UNVERIFIED: how wide the first two are.
    public static readonly EnemyAction FirstSweep = Sweep(ActionId.FirstSweep, MathF.PI / 2f, 0.6f);
    public static readonly EnemyAction SecondSweep = Sweep(ActionId.SecondSweep, MathF.PI / 2f, 0.6f);
    public static readonly EnemyAction LastSweepEast = Sweep(ActionId.LastSweepEast, MathF.PI * 1.25f, 0.45f);
    public static readonly EnemyAction LastSweepWest = Sweep(ActionId.LastSweepWest, MathF.PI * 1.25f, 0.45f);

    private const string CrossRule = "a blue duster is a cross 10y wide from wall to wall";
    private const string DonutRule = "a green duster is safe only within 5y of what it comes from";
    private const string ConesRule = "a yellow duster is four cones on the diagonals of what it comes from; stand straight ahead, behind or beside it";

    private static EnemyAction Duster(uint actionId, string rule, float size = 0f, float impactDelay = 0.55f) => new(actionId)
    {
        Area = new() { Size = size },
        Effects = AMistake,
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = rule,
    };

    private const float ConeIsWide = MathF.PI / 4f;
    private const float WithABar = AfterTheBar + 0.55f;

    public static readonly EnemyAction SoapsUpCone = Duster(ActionId.SoapsUpCone, ConesRule, ConeIsWide / 2f, WithABar);

    // What each colour does once a soap has run its course, and with a bar at Soaping Spree. A yellow one is a cone of the four.
    public static readonly IReadOnlyDictionary<AssSuds, EnemyAction> Soaped = new Dictionary<AssSuds, EnemyAction>
    {
        [AssSuds.Green] = Duster(ActionId.SoapedDonut, DonutRule, Geometry.DonutReaches),
        [AssSuds.Blue] = Duster(ActionId.SoapedCross, CrossRule),
        [AssSuds.Yellow] = Duster(ActionId.SoapedCone, ConesRule, ConeIsWide / 2f),
    };

    public static readonly IReadOnlyDictionary<AssSuds, EnemyAction> Spree = new Dictionary<AssSuds, EnemyAction>
    {
        [AssSuds.Green] = Duster(ActionId.SpreeDonut, DonutRule, Geometry.DonutReaches, WithABar),
        [AssSuds.Blue] = Duster(ActionId.SpreeCross, CrossRule, impactDelay: WithABar),
        [AssSuds.Yellow] = Duster(ActionId.SpreeCone, ConesRule, ConeIsWide / 2f, WithABar),
    };

    // From where a duster of `colour` goes off when it comes from `there`: once, or once a cone.
    public static IEnumerable<Placement> Places(AssSuds colour, Placement there) => colour == AssSuds.Yellow
        ? Enumerable.Range(0, 4).Select(quarter => there with { Rotation = there.Rotation + MathF.PI / 4f + quarter * MathF.PI / 2f })
        : [there];

    private static EnemyAction Soap(uint actionId, IEnemyActionEffect then) => new(actionId)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { AdjustTargets = new UpToTheTarget() },
        Effects = [Damage(split: Stack(SoapNeeds)), then],
        Timing = new() { ImpactDelay = SoapLandsAfter },
        DeathExplanation = "Slippery Soap goes at the marked player; all four share the line, the marked one at its far end",
    };

    public static readonly IReadOnlyDictionary<AssSuds, EnemyAction> SlipperySoap = new Dictionary<AssSuds, EnemyAction>
    {
        [AssSuds.Green] = Soap(ActionId.SlipperySoapGreen, Push(GreenSoapThrows, GreenSoapThrowsAt, GreenSoapThrowsAfter, ignoresKbi: false)),
        [AssSuds.Blue] = Soap(ActionId.SlipperySoapBlue, new FreezesTheStill()),
        [AssSuds.Yellow] = Soap(ActionId.SlipperySoapYellow, ApplyStatus(StatusId.ForkedLightning, ForkedLightningLasts, atImpact: true)),
    };

    public static readonly EnemyAction SoapsudStatic = new(ActionId.SoapsudStatic)
    {
        Effects = [On(ExceptCastTarget, Damage(), DamageDown)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Soapsud Static goes 5y round each player a yellow soap hit; spread",
    };

    public static readonly EnemyAction BrimOver = new(ActionId.BrimOver)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.5f },
        DeathExplanation = "under an ewer as it brimmed over",
    };

    public static readonly EnemyAction Rinse = new(ActionId.Rinse)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "the ewers' water runs down three of the four columns; stand in the one without an ewer",
    };

    public static readonly EnemyAction PuffLands = new(ActionId.PuffLands)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.5f },
        DeathExplanation = "a tethered puff jumps 10y toward its player and lands 4y wide; stand close to it",
    };

    public static readonly EnemyAction BuffetedPuffs = new(ActionId.BuffetedPuffs)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "two puffs landed on top of each other",
    };
}

// A blue soap freezes whoever stands still as it hits. Bots are taken to keep moving.
internal sealed class FreezesTheStill : IEnemyActionEffect
{
    public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
    {
        foreach (var hit in hits)
            if (hit is SimPlayer { IsMoving: false } && !ctx.IsKilled(hit) && hit.IsAlive())
                ctx.AddStatus(hit, StatusId.DeepFreeze, AssSilkieActions.DeepFreezeLasts);
    }
}
