using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

public static class AaiStaticeActions
{
    public const float DamageDownLasts = 30f, VulnerableToFireFor = 1.96f;
    public const float PopThrows = 13f;
    // UNVERIFIED: how fast it throws.
    private const float PopThrowsAt = 20f;

    // The share of the hit a human tank has to take off with Require tank mitigation on: bare, it is over one and a half
    // times what most tanks have.
    public const float AbandonMitigation = 0.37f;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);

    // One is lived through, a second in the same moment is not.
    private static readonly IEnemyActionEffect[] AMistake = [Damage(VulnerableTo(StatusId.JustStruck)), ApplyStatus(StatusId.JustStruck, 0.25f), DamageDown];

    private static readonly ITargetAdjustment TheTank = new OnlyThose(DamageCheck.IsTank), TheRest = new OnlyThose(member => !DamageCheck.IsTank(member));

    // Two such hits are more than anybody has but a tank.
    private static IEnemyActionEffect[] TwiceKillsAllButATank(VulnSpec either, ushort marks, float markedFor) =>
        [On(TheTank, Damage(either)), On(TheRest, Damage(either.VulnerableTo(marks))), ApplyStatus(marks, markedFor)];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "Statice's swing goes at whoever she is on; the tank has to be up",
    };

    public static readonly EnemyAction AeroIV = new(ActionId.AeroIV)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + 0.67f },
    };

    public static readonly EnemyAction ShockingAbandon = new(ActionId.ShockingAbandon)
    {
        Effects = [Damage(TankBuster.MinMit(AbandonMitigation))],
        Timing = new() { ImpactDelay = AfterTheBar + 0.62f },
        DeathExplanation = "Shocking Abandon is a tank buster",
    };

    // -- The gun --

    public static readonly EnemyAction LoadedSlice = new(ActionId.LoadedSlice)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.31f },
        DeathExplanation = "Trigger Happy; the number of the round that misloaded in between, less one, is the safe slice's",
    };

    // UNVERIFIED: that a stack of three kills in Savage; the normal duty's is lived through by three.
    public static readonly EnemyAction TrapStack = new(ActionId.TrapStack)
    {
        Effects = [Damage(VulnerableTo(StatusId.JustStruck), split: Stack(4)), ApplyStatus(StatusId.JustStruck, 0.25f)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Trapshooting; a gun that misloads its first round stacks first and spreads last, one that loads it the other way round",
    };

    public static readonly EnemyAction TrapSpread = new(ActionId.TrapSpread)
    {
        Effects = TwiceKillsAllButATank(VulnSpec.None, StatusId.JustStruck, 0.25f),
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "Trapshooting; a gun that loads its first round spreads first and stacks last, one that misloads it the other way round",
    };

    // -- What she conjures --

    public static readonly EnemyAction Burst = new(ActionId.Burst)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.49f },
        DeathExplanation = "Burst goes 12y round the bomb that glows and the two linked to it",
    };

    // It leaves nobody anything but the hit: none of the four asks to be dodged.
    public static readonly EnemyAction SurpriseNeedle = new(ActionId.SurpriseNeedle)
    {
        Effects = [Damage(Harmless)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.8f },
    };

    public static readonly EnemyAction Pop = new(ActionId.Pop)
    {
        Effects = [Push(PopThrows, PopThrowsAt, ignoresKbi: false)],
        Timing = new() { ImpactDelay = AfterTheBar },
    };

    public static readonly EnemyAction FaerieRing = new(ActionId.FaerieRing)
    {
        Area = new() { Size = Geometry.StaffsHole },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.8f },
        DeathExplanation = "Faerie Ring burns from 6y to 12y round each staff",
    };

    private static EnemyAction Touch(uint actionId, string why) => new(actionId)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.65f },
        DeathExplanation = why,
    };

    public static readonly EnemyAction MissileTouches = Touch(ActionId.MissileTouches, "a missile goes after the player it is linked to and kills on contact");
    public static readonly EnemyAction ClawTouches = Touch(ActionId.ClawTouches, "a claw goes after the player it is linked to and kills on contact");

    // -- Fireworks --

    private static readonly VulnSpec OnTheBurnt = VulnerableTo(StatusId.FireResistanceDown);

    public static readonly EnemyAction FireworksPair = new(ActionId.FireworksPair)
    {
        Effects = [Damage(OnTheBurnt, split: Stack(2)), ApplyStatus(StatusId.FireResistanceDown, VulnerableToFireFor)],
        Timing = new() { ImpactDelay = 0.66f },
        DeathExplanation = "Fireworks: the marked player's stack needs the other one who isn't chained, and nobody who is",
    };

    public static readonly EnemyAction FireworksSpread = new(ActionId.FireworksSpread)
    {
        Effects = [Damage(OnTheBurnt), ApplyStatus(StatusId.FireResistanceDown, VulnerableToFireFor)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "Fireworks goes 20y round each chained player; it must reach nobody else",
    };

    // It takes the two an unbroken chain still holds, wherever they are.
    public static readonly EnemyAction BurningChains = new(ActionId.BurningChains)
    {
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = HavingStatus(StatusId.BurningChains) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "Burning Chains have to be broken before the fireworks go off; the two start together and run apart to opposite walls",
    };

    // -- The dartboard --

    // The sheet gives neither action a reach.
    private sealed class OnTheBoard(Func<SimCharacter, bool> keep) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => ctx.Party.ActiveMembers().Where(member => member.IsAlive() && keep(member)).ToList();
    }

    private static EnemyAction OverTheBoard(uint actionId, float impactDelay, Severity severity, Func<SimCharacter, bool> hits) => new(actionId)
    {
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = new OnTheBoard(hits) },
        Effects = [Damage(severity)],
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = "one dart to a colour, and none on the colour the homing pattern is on",
    };

    public static readonly EnemyAction DartsLand = OverTheBoard(ActionId.DartsLand, 0.25f, Harmless, _ => true);
    public static readonly EnemyAction DartsMissTheirMark = OverTheBoard(ActionId.DartsMissTheirMark, 0.22f, Lethal, member => member.HasStatus(StatusId.OnAFault));

    // Marked for longer than a step takes. Fire, so it kills whoever the fireworks have just burnt.
    private static readonly IEnemyActionEffect[] AnArm = [.. TwiceKillsAllButATank(OnTheBurnt, StatusId.JustBurnt, 1.3f), DamageDown];

    private const string ArmsRule = "the fire arms turn ten degrees at a time the way the ball of fire shows; follow behind one";

    public static readonly EnemyAction FirstArm = new(ActionId.FirstArm)
    {
        Effects = AnArm,
        Timing = new() { ImpactDelay = AfterTheBar + 0.63f },
        DeathExplanation = ArmsRule,
    };

    public static readonly EnemyAction NextArm = new(ActionId.NextArm)
    {
        Effects = AnArm,
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = ArmsRule,
    };
}
