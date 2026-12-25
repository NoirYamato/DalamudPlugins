using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Amt.Swordmaster.AmtSwordmasterConstants;

namespace AnoMech.Scenarios.Amt.Swordmaster;

public static class AmtSwordmasterActions
{
    public const float DamageDownLasts = 30f;
    public const float BindLasts = 3f;

    // How long he leaves whom he jumps on, and whom the areas after it hit, to the next one's mercy.
    public const float VulnerableAfterAJump = 2.96f, VulnerableAfterAnArea = 1.96f;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;
    private const float QuarterCone = MathF.PI / 4f;

    private static readonly VulnSpec OnTheStruck = VulnerableTo(StatusId.JustStruck);
    private static readonly VulnSpec OnTheVulnerable = OnTheStruck.VulnerableTo(StatusId.PhysicalVulnerabilityUp);
    private static readonly VulnSpec ThroughAnInvulnerability = VulnSpec.None with { Protections = TankPresses.InvulnerabilityStatuses };

    private static readonly IEnemyActionEffect Strikes = ApplyStatus(StatusId.JustStruck, 0.5f);

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);

    // One is lived through, a second in the same moment only by a tank.
    private static readonly IEnemyActionEffect[] AMistake = [Damage(OnTheStruck), On(new WhoeverIsNoTank(), Strikes), DamageDown];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.53f },
    };

    private static EnemyAction Raidwide(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + 1.08f },
    };

    public static readonly EnemyAction SteelsbreathRelease = Raidwide(ActionId.SteelsbreathRelease);
    public static readonly EnemyAction SteelsbreathReleaseWithLava = Raidwide(ActionId.SteelsbreathReleaseWithLava);

    // -- Near and Far from Heaven --

    private const string HeavenRule =
        "he jumps on the Prey, then the areas go off on the first and the second mark; nobody lives through two, one sword over his head is the Prey's alone and two are shared";

    private static readonly IEnemyActionEffect LeavesVulnerableAfterAJump = ApplyStatus(StatusId.PhysicalVulnerabilityUp, VulnerableAfterAJump);
    private static readonly IEnemyActionEffect LeavesVulnerableAfterAnArea = ApplyStatus(StatusId.PhysicalVulnerabilityUp, VulnerableAfterAnArea);

    private static EnemyAction Jump(uint actionId, params IEnemyActionEffect[] effects) => new(actionId)
    {
        Cast = new() { AnimationLock = 0f },
        Effects = [.. effects, LeavesVulnerableAfterAJump],
        Timing = new() { ImpactDelay = 1.52f },
        DeathExplanation = HeavenRule,
    };

    // Whoever has no part in the jump lives through the hit and is thrown off to its death.
    private static readonly IEnemyActionEffect[] ThePreysAlone = [Damage(OnTheVulnerable), On(new WhoeverIsNotThePrey(), DamageDown, Instakill())];
    // UNVERIFIED: that a tank alone under two swords dies as anybody does.
    private static readonly IEnemyActionEffect[] ForTwo = [Damage(OnTheVulnerable), On(new OneAlone(), DamageDown, Instakill())];

    public static readonly EnemyAction JumpNearAlone = Jump(ActionId.JumpNearAlone, ThePreysAlone);
    public static readonly EnemyAction JumpFarAlone = Jump(ActionId.JumpFarAlone, ThePreysAlone);
    public static readonly EnemyAction JumpNearShared = Jump(ActionId.JumpNearShared, ForTwo);
    public static readonly EnemyAction JumpFarShared = Jump(ActionId.JumpFarShared, ForTwo);

    public static readonly EnemyAction HeavensCircle = new(ActionId.HeavensCircle)
    {
        Effects = [Damage(OnTheVulnerable), LeavesVulnerableAfterAnArea],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = HeavenRule,
    };

    public static readonly EnemyAction HeavensRing = new(ActionId.HeavensRing)
    {
        Area = new() { Size = Geometry.RingSpares },
        Effects = [Damage(OnTheVulnerable), LeavesVulnerableAfterAnArea, DamageDown],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = HeavenRule,
    };

    // -- What comes from a side --

    private const string SideRule = "a Malefic side was turned to where it came from; turn an open one to it";

    private static readonly IEnemyActionEffect[] FromASide =
    [
        On(new TheShut(isShut: true), Damage(ThroughAnInvulnerability, Lethal), DamageDown),
        On(new TheShut(isShut: false), Damage()),
    ];

    private static readonly EnemyAction Portent = new(ActionId.MaleficPortent)
    {
        Cast = new() { FaceTarget = false },
        Effects = FromASide,
        Timing = new() { ImpactDelay = 0.18f },
        DeathExplanation = "Malefic Portent strikes the side its tether shows; whoever holds it needs that side open",
    };

    // By the side the tether shows.
    public static readonly IReadOnlyDictionary<AmtSide, EnemyAction> Portents = AmtSideExtensions.All.ToDictionary(side => side, _ => Portent with { });

    private static EnemyAction Leg(uint actionId) => new(actionId)
    {
        Area = new() { AdjustTargets = new AlongTheWay() },
        Effects = FromASide,
        Timing = new() { ImpactDelay = 0.31f },
        DeathExplanation = SideRule,
    };

    public static readonly EnemyAction UnyieldingWillFirstLeg = Leg(ActionId.UnyieldingWillFirstLeg);
    public static readonly EnemyAction UnyieldingWillLastLeg = Leg(ActionId.UnyieldingWillLastLeg);

    private static EnemyAction Will(uint actionId) => new(actionId)
    {
        Effects = FromASide,
        Timing = new() { ImpactDelay = AfterTheBar + 0.49f },
        DeathExplanation = SideRule,
    };

    public static readonly EnemyAction WillOfTheUnderworldLong = Will(ActionId.WillOfTheUnderworldLong);
    public static readonly EnemyAction WillOfTheUnderworld = Will(ActionId.WillOfTheUnderworld);

    public static readonly EnemyAction LargeWillOfTheUnderworld = Will(ActionId.LargeWillOfTheUnderworld) with
    {
        Effects = [On(new OutOfARocksShadow(), FromASide)],
        DeathExplanation = "a Malefic side was turned to a sword half the room wide; stand behind a rock on that side",
    };

    public static readonly EnemyAction MaleficAlignment = new(ActionId.MaleficAlignment)
    {
        Area = new() { Size = QuarterCone },
        Effects = FromASide,
        Timing = new() { ImpactDelay = AfterTheBar + 0.18f },
        DeathExplanation = "Malefic Alignment comes from him; stand so that the open side faces him",
    };

    // Null for what asks for no side.
    public static AmtSide? ComesFrom(EnemyAction action, Placement origin)
    {
        foreach (var (side, portent) in Portents)
            if (ReferenceEquals(portent, action)) return side;
        return action.ActionId is ActionId.UnyieldingWillFirstLeg or ActionId.UnyieldingWillLastLeg or ActionId.WillOfTheUnderworldLong
            or ActionId.WillOfTheUnderworld or ActionId.LargeWillOfTheUnderworld or ActionId.MaleficAlignment
            ? AmtSideExtensions.ComesFrom(new Vector2(MathF.Sin(origin.Rotation), MathF.Cos(origin.Rotation)))
            : null;
    }

    public static bool IsInARocksShadow(SimCharacter who, Placement origin, IReadOnlyList<SimEnemy> caught)
    {
        var way = new Vector2(MathF.Sin(origin.Rotation), MathF.Cos(origin.Rotation));
        return caught.Where(npc => npc.SpawnConfig.BNpcBaseId == BNpcBaseId.Rock).Any(rock =>
        {
            var behind = who.Position.Flat() - rock.Position.Flat();
            return Vector2.Dot(behind, way) > 0f && MathF.Abs(behind.X * way.Y - behind.Y * way.X) <= Geometry.ARocksShadowIsWide / 2f;
        });
    }

    // -- His own --

    public static readonly EnemyAction LashOfLight = new(ActionId.LashOfLight)
    {
        Area = new() { Size = QuarterCone },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.49f },
        DeathExplanation = "in one of the cones his swords point along",
    };

    public static readonly EnemyAction EchoingHush = new(ActionId.EchoingHush)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.49f },
        DeathExplanation = "Echoing Hush goes off 8y round where each stood as its bar began; move off once it has",
    };

    public static readonly EnemyAction EchoingOrbit = new(ActionId.EchoingOrbit)
    {
        Area = new() { Size = Geometry.RingSpares },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.49f },
        DeathExplanation = "Echoing Orbit goes off everywhere but 8y round each Echoing Hush; step back in",
    };

    public static readonly EnemyAction EchoingEight = new(ActionId.EchoingEight)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.63f },
        DeathExplanation = "a star of eight arms goes off from where each area went down; stand between them",
    };

    public static readonly EnemyAction WaitingWounds = new(ActionId.WaitingWounds)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.49f },
        DeathExplanation = "nine Waiting Wounds go off three at a time; step into the first three once they have",
    };

    public static readonly EnemyAction ResoundingSilence = new(ActionId.ResoundingSilence)
    {
        Effects = [Damage(OnTheVulnerable), LeavesVulnerableAfterAJump],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "Resounding Silence goes off 8y round each, and nobody lives through two; spread",
    };

    public static readonly EnemyAction MawOfTheWolf = new(ActionId.MawOfTheWolf)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.18f },
        DeathExplanation = "Maw of the Wolf bites everywhere in front of him; stand behind him",
    };

    private const int FangsNeed = 2;

    // UNVERIFIED: that two are enough for whoever is no tank.
    public static readonly EnemyAction Fangs = new(ActionId.Fangs)
    {
        Effects = [Damage(OnTheStruck, split: Stack(FangsNeed, understacked: TankBuster))],
        Timing = new() { ImpactDelay = 0.36f },
        DeathExplanation = "his fangs run three times through the healer, a line all four share",
    };

    // -- The rocks --

    private static EnemyAction Falling(uint actionId, float shows, string rule) => new(actionId)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + shows },
        DeathExplanation = rule,
    };

    private const string PlummetRule = "rocks fall all over the room but in the corner across from the largest";

    public static readonly EnemyAction SmallPlummet = Falling(ActionId.SmallPlummet, 0.62f, PlummetRule);
    public static readonly EnemyAction LargePlummet = Falling(ActionId.LargePlummet, 0.63f, PlummetRule);

    // UNVERIFIED: nobody was seen under one.
    public static readonly EnemyAction FallingRock = Falling(ActionId.FallingRock, 0.49f, "under one of the two rocks that stay");

    public static readonly EnemyAction Plummet = new(ActionId.Plummet)
    {
        Effects =
        [
            On(new WhoeverIsNoTank(), Damage(split: Falloff(Geometry.PlummetKillsWithin))),
            On(new OnlyThose(DamageCheck.IsTank), Damage(split: Falloff(Geometry.PlummetKillsATankWithin))),
        ],
        Timing = new() { ImpactDelay = AfterTheBar + 0.68f },
        DeathExplanation = "the largest rock kills whoever is near; stand in the corner across from it",
    };

    public static readonly EnemyAction SteelScream = new(ActionId.SteelScream)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.31f },
        DeathExplanation = "the two of a bond have to run apart until it snaps",
    };
}

internal sealed class WhoeverIsNoTank : ITargetAdjustment
{
    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits) => hits.Where(hit => !DamageCheck.IsTank(hit)).ToList();
}

internal sealed class WhoeverIsNotThePrey : ITargetAdjustment
{
    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits) => hits.Where(hit => hit != ctx.Target).ToList();
}

internal sealed class OneAlone : ITargetAdjustment
{
    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits) => hits.Count == 1 ? hits : [];
}

// Whoever has the side the hit comes from shut, or open.
internal sealed class TheShut(bool isShut) : ITargetAdjustment
{
    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits) =>
        AmtSwordmasterActions.ComesFrom(ctx.Action, ctx.Origin) is { } side ? hits.Where(hit => AmtSides.Of(hit).Shuts(side) == isShut).ToList() : [];
}

internal sealed class OutOfARocksShadow : ITargetAdjustment
{
    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits) =>
        hits.Where(hit => !AmtSwordmasterActions.IsInARocksShadow(hit, ctx.Origin, ctx.NpcHits)).ToList();
}

// A charge runs from its caster to where it is aimed and no further.
internal sealed class AlongTheWay : ITargetAdjustment
{
    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
    {
        var from = ctx.Caster.Position.Flat();
        var way = (ctx.Target?.Position ?? ctx.Origin.Position).Flat() - from;
        return ctx.Party.ActiveMembers().Where(member => member.IsAlive() && (member == ctx.Target || IsOnIt(member.Position.Flat() - from))).ToList();

        bool IsOnIt(Vector2 off)
        {
            var gone = way.LengthSquared() > 0f ? Math.Clamp(Vector2.Dot(off, way) / way.LengthSquared(), 0f, 1f) : 0f;
            return Vector2.Distance(off, way * gone) <= Geometry.LineIsWide / 2f;
        }
    }
}
