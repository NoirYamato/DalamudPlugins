using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P7DragonKing.DsrP7Constants;

namespace AnoMech.Scenarios.Dsr.P7DragonKing;

internal static class DsrP7Actions
{
    private static readonly ITargetAdjustment Invulnerable = new OnlyThose(TankPresses.InvulnerabilityUp);
    private static readonly ITargetAdjustment Mortal = new OnlyThose(member => !TankPresses.InvulnerabilityUp(member));
    private static readonly ITargetAdjustment Tanks = new OnlyThose(member => DamageCheck.IsTank(member) && !TankPresses.InvulnerabilityUp(member));
    private static readonly ITargetAdjustment OnATanksJob = new OnlyThose(TankPresses.OnATankJob);
    private static readonly ITargetAdjustment NotTanks = new OnlyThose(member => !DamageCheck.IsTank(member) && !TankPresses.InvulnerabilityUp(member));

    // Kills a party with no cooldowns up, which are pressed before the run starts: nothing is asked for here.
    public static readonly EnemyAction AlternativeEnd = new(P7ActionId.AlternativeEnd)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.34f },
    };

    // UNVERIFIED: how a tower with too few in it kills. Each hit is shared, about 106k in a front one and, as a tank takes
    // it, 133k in the rear one.
    private const float AkhMornLandsAfter = 0.2f;

    private static EnemyAction FrontTower(uint actionId, float bar) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [On(new TooFew(tanks: 3, others: 3), Damage(Lethal)), On(new Enough(tanks: 3, others: 3), Damage())],
        Timing = new() { ImpactDelay = bar + AkhMornLandsAfter },
        DeathExplanation = "too few in a front tower of Akh Morn's Edge: each takes its whole group of three, for every hit",
    };

    private static EnemyAction RearTower(uint actionId, float bar) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [On(new TooFew(tanks: 2, others: 4), Damage(Lethal)), On(new Enough(tanks: 2, others: 4), Damage())],
        Timing = new() { ImpactDelay = bar + AkhMornLandsAfter },
        DeathExplanation = "too few in the rear tower of Akh Morn's Edge: it takes both tanks, or one who is invulnerable, for every hit",
    };

    public static readonly IReadOnlyDictionary<DsrP7Corner, EnemyAction> AkhMornFirstHit = new Dictionary<DsrP7Corner, EnemyAction>
    {
        [DsrP7Corner.Rear] = RearTower(P7ActionId.AkhMornsEdgeTower[DsrP7Corner.Rear], CastSpec.ActionEffectOffset),
        [DsrP7Corner.FrontLeft] = FrontTower(P7ActionId.AkhMornsEdgeTower[DsrP7Corner.FrontLeft], CastSpec.ActionEffectOffset),
        [DsrP7Corner.FrontRight] = FrontTower(P7ActionId.AkhMornsEdgeTower[DsrP7Corner.FrontRight], CastSpec.ActionEffectOffset),
    };

    private static readonly EnemyAction FrontAgain = FrontTower(P7ActionId.AkhMornsEdgeFront, 0f);
    private static readonly EnemyAction RearAgain = RearTower(P7ActionId.AkhMornsEdgeRear, 0f);

    public static EnemyAction AkhMornHitsAgain(DsrP7Corner corner) => corner == DsrP7Corner.Rear ? RearAgain : FrontAgain;

    public static bool IsAkhMornTower(EnemyAction action) => action == FrontAgain || action == RearAgain || AkhMornFirstHit.Values.Contains(action);

    // UNVERIFIED: that it kills everyone.
    public static readonly EnemyAction AkhMornEmpty = new(P7ActionId.AkhMornsEdgeEmpty)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "an empty tower of Akh Morn's Edge",
    };

    // Everyone takes about 60k past 20.8 and up to 100k at 19, which any seat lives through under its party's mitigation.
    // UNVERIFIED: that it kills nearer than that.
    private const float GigaflareKills = 19f;

    public static readonly IReadOnlyList<EnemyAction> GigaflareBlasts =
    [
        .. P7ActionId.GigaflaresEdgeBlasts.Select(actionId => new EnemyAction(actionId)
        {
            Cast = new() { AnimationLock = 2.1f },
            Effects =
            [
                On(Mortal, Damage(split: Distribution.Falloff(GigaflareKills))),
                On(Invulnerable, Damage()),
            ],
            Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.57f },
            DeathExplanation = "too near a blast of Gigaflare's Edge: stand across Thordan from each, just inside his ring for a blue sword",
        }),
    ];

    // Each tank's own element hits for 40k with no stacks of its Resistance Down, 62k on two, 77k on three and 91k on four, of
    // a tank's 98k; a player who is no tank takes 57k once and nothing more. UNVERIFIED: that a fifth kills whatever is up.
    // The mitigation four want is asked only of a player on a tank's job, as a buster's.
    private static EnemyAction Trinity(uint actionId, ushort own, string which) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            On(Tanks, Damage(VulnerableTo(own, minStacks: 5)),
                On(OnATanksJob, Damage(VulnerableTo(own, requiredMitigation: 0.2f, minStacks: 4)))),
            On(NotTanks, Damage(VulnerableTo(own))),
            On(Invulnerable, Damage()),
            ApplyStatus(own, DsrP7Timeline.ResistanceDownLasts, atImpact: true),
        ],
        Timing = new() { ImpactDelay = DsrP7Timeline.TrinityLandsAfter },
        DeathExplanation = $"Trinity's {which} in Thordan's enmity: two such hits in a row are a tank's share, so the tanks swap on every Edge, "
            + "and everyone else keeps more than 3y from both",
    };

    public static readonly EnemyAction TrinityDark = Trinity(P7ActionId.TrinityDark, P7StatusId.DarkResistanceDown, "dark hit round whoever is first");

    public static readonly EnemyAction TrinityLight = Trinity(P7ActionId.TrinityLight, P7StatusId.LightResistanceDown, "light hit round whoever is second");

    private static readonly EnemyAction OnTheNearest = new(P7ActionId.TrinityNearest)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            On(Mortal, Damage(VulnerableTo(StatusId.PhysicalVulnerabilityUp))),
            On(Invulnerable, Damage()),
            ApplyStatus(P7StatusId.DarkResistanceDown, DsrP7Timeline.ResistanceDownLasts, atImpact: true),
            ApplyStatus(P7StatusId.LightResistanceDown, DsrP7Timeline.ResistanceDownLasts, atImpact: true),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, DsrP7Timeline.VulnerabilityUpLasts, atImpact: true),
        ],
        Timing = new() { ImpactDelay = DsrP7Timeline.TrinityLandsAfter },
    };

    private static readonly IReadOnlyDictionary<PartyRole, EnemyAction> OnTheNearestInTurn = DsrP7DragonKingState.BaitOrder.ToDictionary(seat => seat,
        seat => OnTheNearest with
        {
            DeathExplanation = "Trinity's hit on the player nearest to Thordan, a second time within a minute: "
                + $"{string.Join(", ", DsrP7DragonKingState.BaitOrder.Select(SettingsGrid.RoleLabel))} stand under him in turn, and this one was {SettingsGrid.RoleLabel(seat)}'s",
        });

    public static EnemyAction TrinityNearest(PartyRole whoseTurn) => OnTheNearestInTurn[whoseTurn];

    private static bool Falls(SimCharacter member, int inIt, int tanks, int others)
        => inIt < (DamageCheck.IsTank(member) ? tanks : others) && !TankPresses.InvulnerabilityUp(member);

    // Those a tower kills, by how many share its hit: fewer than `tanks` kill a tank, fewer than `others` anyone else.
    private sealed class TooFew(int tanks, int others) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => [.. hits.Where(member => Falls(member, hits.Count, tanks, others))];
    }

    private sealed class Enough(int tanks, int others) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => [.. hits.Where(member => !Falls(member, hits.Count, tanks, others))];
    }
}
