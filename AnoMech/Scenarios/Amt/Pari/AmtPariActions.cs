using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amr.Moko;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

public static class AmtPariActions
{
    // UNVERIFIED: the share of the hit a human tank has to take off with Require tank mitigation on.
    public const float FireOfVictoryMitigation = 0.2f;
    public const float DamageDownLasts = 30f;
    public const float VulnerabilityLasts = 1.96f;
    public const float DarkResistanceDownLasts = 9.96f;

    // A bar decides whom it hits this much before it goes off, and the hits below show counted from there.
    private const float AfterTheBar = CastSpec.ActionEffectOffset;

    private static readonly VulnSpec OnTheStruck = VulnerableTo(StatusId.JustStruck).VulnerableTo(StatusId.FireResistanceDown).VulnerableTo(StatusId.MagicVulnerabilityUp);
    private static readonly VulnSpec OnTheHardStruck = OnTheStruck.VulnerableTo(StatusId.StruckHard);

    // Two hits within a second or so are lived through by a tank alone, and what nobody was to be in leaves too little health for longer.
    private static readonly IEnemyActionEffect StrikesAllButATank = On(new WhoeverIsNoTank(), ApplyStatus(StatusId.JustStruck, 1.0f));
    private static readonly IEnemyActionEffect StrikesHardAllButATank = On(new WhoeverIsNoTank(), ApplyStatus(StatusId.StruckHard, AfterTheBar + 3.2f));

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);
    private static readonly IEnemyActionEffect LeavesFireResistanceDown = ApplyStatus(StatusId.FireResistanceDown, VulnerabilityLasts);
    private static readonly IEnemyActionEffect LeavesVulnerable = ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerabilityLasts);

    private static readonly IEnemyActionEffect[] AMistake = [Damage(OnTheHardStruck), StrikesAllButATank, StrikesHardAllButATank, DamageDown];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.49f },
    };

    private static EnemyAction Raidwide(uint actionId, float shows) => new(actionId)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + shows },
    };

    public static readonly EnemyAction HeatBurst = Raidwide(ActionId.HeatBurst, 0.63f);
    public static readonly EnemyAction ParisCurse = Raidwide(ActionId.ParisCurse, 0.63f);
    public static readonly EnemyAction SpurningFlames = Raidwide(ActionId.SpurningFlames, 0.63f);
    public static readonly EnemyAction ScouringScorn = Raidwide(ActionId.ScouringScorn, 0.80f);
    public static readonly EnemyAction LastSpurningFlames = Raidwide(ActionId.LastSpurningFlames, 0.65f);

    public static readonly EnemyAction FireOfVictory = new(ActionId.FireOfVictory)
    {
        Effects = [Damage(TankBuster.MinMit(FireOfVictoryMitigation))],
        Timing = new() { ImpactDelay = AfterTheBar + 0.63f },
        DeathExplanation = "Fire of Victory is a tank buster 4y round the tank; keep away from it",
    };

    private static IReadOnlyDictionary<AmtArm, EnemyAction> ByArm(uint rightArms, Func<uint, AmtArm, EnemyAction> action)
        => Enum.GetValues<AmtArm>().ToDictionary(arm => arm, arm => action(rightArms + (uint)arm, arm));

    // -- Strips and rides --

    private static IReadOnlyDictionary<AmtArm, EnemyAction> Strip(uint rightArms, string rule) => ByArm(rightArms, (actionId, arm) => new(actionId)
    {
        Cast = new() { Rotation = arm == AmtArm.Right ? -MathF.PI / 2f : MathF.PI / 2f },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.65f },
        DeathExplanation = rule,
    });

    private static IReadOnlyDictionary<AmtArm, EnemyAction> RidesHalf(uint rightArms, string rule, bool runsOn = false) => ByArm(rightArms, (actionId, arm) => new(actionId)
    {
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = new WhoeverIsBesideTheWay(arm, runsOn) },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.18f },
        DeathExplanation = rule,
    });

    private const string StripRule = "a strip of fire 4y wide runs from her glowing arm as the bar ends";
    private const string RideRule = "as she rides from wall to wall, everything on the side of her glowing arm burns";

    public static readonly IReadOnlyDictionary<AmtArm, EnemyAction> FireflightSpread = Strip(ActionId.FireflightSpread, StripRule);
    public static readonly IReadOnlyDictionary<AmtArm, EnemyAction> FireflightStack = Strip(ActionId.FireflightStack, StripRule);
    public static readonly IReadOnlyDictionary<AmtArm, EnemyAction> CarpetRidesHalf = RidesHalf(ActionId.CarpetRidesHalf, RideRule);
    public static readonly IReadOnlyDictionary<AmtArm, EnemyAction> FourLongNights = Strip(ActionId.FourLongNights, StripRule);
    public static readonly IReadOnlyDictionary<AmtArm, EnemyAction> CharmedFlight = Strip(ActionId.CharmedFlight, StripRule);
    public static readonly IReadOnlyDictionary<AmtArm, EnemyAction> WheelOfFableflight = Strip(ActionId.WheelOfFableflight,
        "a strip of fire runs from each clone's glowing arm; stand in the corner none of them crosses");
    public static readonly IReadOnlyDictionary<AmtArm, EnemyAction> ClonesLongFableflight = Strip(ActionId.ClonesLongFableflight,
        "a strip of fire runs from the clone's glowing arm at Pari's Curse");

    private const string DoublingRule = "at Doubling a clone burns a strip along its own wall, then rides at its player and burns everything on the side of its glowing arm, past that player too";

    public static readonly IReadOnlyDictionary<AmtArm, EnemyAction> FirstFableflight = Strip(ActionId.FirstFableflight, DoublingRule);
    public static readonly IReadOnlyDictionary<AmtArm, EnemyAction> SecondFableflight = Strip(ActionId.SecondFableflight, DoublingRule);
    public static readonly IReadOnlyDictionary<AmtArm, EnemyAction> DoublingsHalf = RidesHalf(ActionId.DoublingsHalf, DoublingRule, runsOn: true);

    // -- Half the floor --

    // The cast goes the way it burns, not the way she faces, which she keeps.
    private static EnemyAction HalfCut(uint actionId, AmtHalf half) => new(actionId)
    {
        Cast = new() { Rotation = half == AmtHalf.Front ? 0f : MathF.PI },
        Area = new() { Size = MathF.PI / 2f },
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "the sign over whoever cuts shows which half burns, in front of it or behind it; she faces north, south, north and south for hers",
    };

    public static readonly IReadOnlyDictionary<(AmtArm Arm, AmtHalf Half), EnemyAction> HalfCuts = new Dictionary<(AmtArm, AmtHalf), EnemyAction>
    {
        [(AmtArm.Right, AmtHalf.Front)] = HalfCut(ActionId.RightArmsFront, AmtHalf.Front),
        [(AmtArm.Right, AmtHalf.Rear)] = HalfCut(ActionId.RightArmsRear, AmtHalf.Rear),
        [(AmtArm.Left, AmtHalf.Front)] = HalfCut(ActionId.LeftArmsFront, AmtHalf.Front),
        [(AmtArm.Left, AmtHalf.Rear)] = HalfCut(ActionId.LeftArmsRear, AmtHalf.Rear),
    };

    // -- Round the players --

    private const int AStackNeeds = 2, FireflightsStackNeeds = 3, AFireWellNeeds = 3;

    private static EnemyAction RoundAPlayer(uint actionId, float shows, Distribution? split, IEnemyActionEffect? leaves, string rule, VulnSpec? vulns = null) => new(actionId)
    {
        Effects = [Damage(vulns ?? OnTheHardStruck, split: split), StrikesAllButATank, .. leaves is null ? [] : new[] { leaves }],
        Timing = new() { ImpactDelay = shows },
        DeathExplanation = rule,
    };

    public static readonly EnemyAction FireflightsCircle = RoundAPlayer(ActionId.FireflightsCircle, 0.63f, null, LeavesFireResistanceDown,
        "Fireflight ends in a fire 3y round each player, and nobody lives through two; spread");
    public static readonly EnemyAction FireflightsStack = RoundAPlayer(ActionId.FireflightsStack, 0.67f, Stack(FireflightsStackNeeds), null,
        "Fireflight ends in a stack of fire at the healer that takes three to live through; share it");
    public static readonly EnemyAction KindlingsCircle = RoundAPlayer(ActionId.KindlingsCircle, 0.63f, null, LeavesFireResistanceDown,
        "Scattered Kindling goes off 6y round each player, and nobody lives through two; spread");

    private const string KindledFlameRule = "Kindled Flame goes at two players; each takes one other, and nobody lives through two";

    public static readonly EnemyAction FlamesStack = RoundAPlayer(ActionId.FlamesStack, 0.63f, Stack(AStackNeeds), LeavesFireResistanceDown, KindledFlameRule);
    public static readonly EnemyAction FlamesStackAgain = RoundAPlayer(ActionId.FlamesStackAgain, 0.63f, Stack(AStackNeeds), LeavesFireResistanceDown, KindledFlameRule);

    public static readonly EnemyAction FellFirework = new(ActionId.FellFirework)
    {
        Effects =
        [
            Damage(OnTheStruck.VulnerableTo(StatusId.DarkResistanceDown)), StrikesAllButATank,
            ApplyStatus(StatusId.DarkResistanceDown, DarkResistanceDownLasts),
        ],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "Fell Firework goes at the nearest or the farthest player as the sign over her head said; nobody lives through it with Fire Well, or a second within 10s",
    };

    public static readonly EnemyAction FireWell = RoundAPlayer(ActionId.FireWell, 0.67f, Stack(AFireWellNeeds), LeavesVulnerable,
        "Fire Well takes the three who don't bait Fell Firework", OnTheStruck);

    public static readonly EnemyAction SunCirclet = new(ActionId.SunCirclet)
    {
        Area = new() { Size = Geometry.SunCircletSpares },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.63f },
        DeathExplanation = "Sun Circlet goes off everywhere but 8y round her; step in",
    };

    // -- Baubles --

    private static EnemyAction Gleam(uint actionId, IReadOnlyList<IEnemyActionEffect> effects, string rule) => new(actionId)
    {
        Effects = effects,
        Timing = new() { ImpactDelay = AfterTheBar + 0.49f },
        DeathExplanation = rule,
    };

    public static readonly EnemyAction BurningGleam = Gleam(ActionId.BurningGleam, AMistake, "a lit fiery bauble burns a cross from wall to wall, one tile wide");
    public static readonly EnemyAction ChillingGleam = Gleam(ActionId.ChillingGleam,
        [On(NotHavingStatus(StatusId.CurseOfImmolation), AMistake), RemoveStatus(StatusId.CurseOfImmolation, atImpact: true)],
        "the icy bauble's cross puts out the Curse of Immolation and hurts whoever doesn't burn");

    // -- Pari's Curse --

    public static readonly EnemyAction FirePowder = RoundAPlayer(ActionId.FirePowder, 0.63f, null, LeavesVulnerable,
        "the Curse of Solitude goes off 15y round its holder, and nobody lives through two of the curses");
    public static readonly EnemyAction HighFirePowder = RoundAPlayer(ActionId.HighFirePowder, 0.27f, Stack(AStackNeeds), LeavesVulnerable,
        "the Curse of Companionship takes two to live through, its holder and the one who has no curse to share");

    public static readonly EnemyAction UtterImmolation = new(ActionId.UtterImmolation)
    {
        Effects = [Damage(InstantDeath)],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "the Curse of Immolation ran out; only the icy bauble's cross puts it out",
    };

    // -- Spurning Flames --

    public static readonly EnemyAction Stain = new(ActionId.Stain)
    {
        Effects = [Damage(TankBuster), DamageDown],
        Timing = new() { ImpactDelay = AfterTheBar + 0.49f },
        DeathExplanation = "a spark goes off 8y round where it fell; four waves of four, and the first ones' tiles are the way out of the later ones",
    };

    public static readonly EnemyAction BurningPillar = new(ActionId.BurningPillar)
    {
        Effects = [Damage(OnTheStruck), StrikesAllButATank, DamageDown],
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "a pillar rises where a player stood as it was drawn, 10y round, and goes on burning; walk away from it",
    };

    public static readonly EnemyAction HotFoot = new(ActionId.HotFoot)
    {
        Effects = [Damage(OnTheHardStruck), LeavesFireResistanceDown],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "Hot Foot goes off 10y round each player, and nobody lives through two; spread",
    };

    public static readonly EnemyAction BurningChains = new(ActionId.BurningChains)
    {
        Effects = [Damage(TankBuster), DamageDown],
        Timing = new() { ImpactDelay = 0.80f },
        DeathExplanation = "chains that aren't broken in 7s; the two with the same letter run apart",
    };

    // -- Doubling --

    public static readonly EnemyAction Tower = new(ActionId.Tower)
    {
        Effects = [Damage(OnTheStruck), StrikesAllButATank],
        Timing = new() { ImpactDelay = AfterTheBar + 0.18f },
        DeathExplanation = "the clone's ride burned a player its tower had just hit",
    };

    public static readonly EnemyAction TowerLeftEmpty = new(ActionId.TowerLeftEmpty)
    {
        Effects = [Damage(InstantDeath)],
        Timing = new() { ImpactDelay = 0.36f },
        DeathExplanation = "a tower at Doubling was left empty",
    };
}

// A ride burns that side of the way from where the rider set off to where it stops, no further along than either end, or across the
// whole floor where it `runsOn`.
internal sealed class WhoeverIsBesideTheWay(AmtArm arm, bool runsOn) : ITargetAdjustment
{
    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        => ctx.Party.ActiveMembers().Where(member => member.IsAlive()
            && AmtPariPlaces.Burns(ctx.Caster.Position.Flat(), ctx.Origin.Position.Flat(), arm, member.Position.Flat(), runsOn)).ToList();
}
