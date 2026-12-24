using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Amr.Gorai.AmrGoraiConstants;

namespace AnoMech.Scenarios.Amr.Gorai;

public static class AmrGoraiActions
{
    public const float DamageDownLasts = 30f, BurnsLast = 12f;
    public const float VulnerableAfterACone = 2.96f, VulnerableAfterATower = 0.96f, VulnerableToFireFor = 1.96f, VulnerableAfterACross = 13f;
    private const float ShrunkFor = 6f, TheOrbIsShrunkFor = 12f;

    public const float SmallShockReaches = 8f, LargeShockReaches = 18f;
    public const float FightingSpiritsThrows = 16f;
    // UNVERIFIED: how fast it throws.
    private const float FightingSpiritsThrowsAt = 20f;

    // UNVERIFIED: the share of the hit a human tank has to take off with Require tank mitigation on.
    public const float TormentMitigation = 0.2f;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;

    // UNVERIFIED: that a magic hit with it on kills a tank every time.
    private static readonly VulnSpec OnTheVulnerable = VulnerableTo(StatusId.MagicVulnerabilityUp);

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);

    // One is lived through, a second in the same moment or one with Magic Vulnerability Up on is not.
    private static readonly IEnemyActionEffect[] AMistake =
        [Damage(OnTheVulnerable.VulnerableTo(StatusId.JustStruck)), ApplyStatus(StatusId.JustStruck, 0.25f), DamageDown];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Gorai's swing goes at whoever he is on; the tank has to be up",
    };

    public static readonly EnemyAction Unenlightenment = new(ActionId.UnenlightenmentHit)
    {
        Effects = [Damage(), ApplyStatus(StatusId.Burns, BurnsLast, atImpact: true)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    // -- The seals --

    // What gives each player its hands.
    private static EnemyAction HandsTakeHold(uint actionId) => new(actionId) { Effects = [Damage()], Timing = new() { ImpactDelay = 0.18f } };

    public static readonly EnemyAction TheHandsTakeHold = HandsTakeHold(ActionId.TheHandsTakeHold);
    public static readonly EnemyAction TheLastHandsTakeHold = HandsTakeHold(ActionId.TheLastHandsTakeHold);

    private static readonly VulnSpec OnTheBurnt = VulnerableTo(StatusId.FireResistanceDown);

    public static readonly EnemyAction StackOfFire = new(ActionId.StackOfFire)
    {
        Effects = [Damage(OnTheBurnt, split: Stack(2)), ApplyStatus(StatusId.FireResistanceDown, VulnerableToFireFor)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Greater Ball of Fire is a stack of two; two of them on one player kill",
    };

    public static readonly EnemyAction SpreadOfFire = new(ActionId.SpreadOfFire)
    {
        Effects = [Damage(OnTheBurnt), ApplyStatus(StatusId.FireResistanceDown, VulnerableToFireFor)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Great Ball of Fire goes 10y round each player; two of them on one player kill",
    };

    private const string RocksRule = "read the ballad: red rocks grow to 11y, blue ones split into a ring from 6y to 16y";

    public static readonly EnemyAction GrownRock = new(ActionId.GrownRock)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = $"Falling Rock; {RocksRule}",
    };

    public static readonly EnemyAction SplitRock = new(ActionId.SplitRock)
    {
        Area = new() { Size = 6f },
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = $"Falling Rock; {RocksRule}",
    };

    private static EnemyAction Line(uint actionId, float impactDelay, string why) => new(actionId)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = why,
    };

    public static readonly EnemyAction WideFireSpread = Line(ActionId.WideFireSpread, 0.6f, "Fire Spread; red flames burn a line 10y wide");
    public static readonly EnemyAction SplitFireSpread = Line(ActionId.SplitFireSpread, 0.6f, "Fire Spread; a blue flame splits into two lines 5y wide");
    public static readonly EnemyAction FlickeringLine = Line(ActionId.FlickeringLine, AfterTheBar + 0.6f,
        "Fire Spread; stand in a cell the first lines leave, then step across into one of theirs");

    private static EnemyAction Cone(uint actionId, float impactDelay, string why) => new(actionId)
    {
        Area = new() { Size = MathF.PI / 8f },
        Effects = [Damage(OnTheVulnerable), ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableAfterACone)],
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = why,
    };

    public static readonly EnemyAction FirstImpureCone = Cone(ActionId.FirstImpureCone, 0.6f, "Impure Purgation sends a cone at each player; keep them apart");
    public static readonly EnemyAction SecondImpureCone = Cone(ActionId.SecondImpureCone, AfterTheBar + 0.6f,
        "Impure Purgation burns the same four cones again; step into a gap");

    // -- Thundercall --

    public static readonly EnemyAction HumbleHammer = new(ActionId.HumbleHammerHit)
    {
        Effects =
        [
            Damage(),
            ApplyStatus(StatusId.Minimum, ShrunkFor, atImpact: true, statusParam: StatusParam.Minimum),
            OnNpcs(BNpcBaseId.BallOfLevin, ApplyStatus(StatusId.Shrunk, TheOrbIsShrunkFor, statusParam: StatusParam.Shrunk)),
        ],
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
    };

    // Only the one it goes at is spared the whole of it, behind somebody else. UNVERIFIED: seen once, that a third player in the
    // line takes the whole of it too, and that whoever stands in front has to be a tank.
    private sealed record SparesItsTargetBehindAnother : Distribution
    {
        internal override (Hit? Hit, string? Reason) Assign(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits, int index, SimCharacter target)
            => (index > 0 && target == ctx.Target ? null : TankBuster, null);
    }

    public static readonly EnemyAction Flintlock = new(ActionId.FlintlockLine)
    {
        Effects = [Damage(split: new SparesItsTargetBehindAnother())],
        Timing = new() { ImpactDelay = 0.27f },
        DeathExplanation = "Flintlock is a line at the healer; the tank stands in it, in front, and nobody else does",
    };

    // UNVERIFIED: that one is lived through.
    private static EnemyAction Shock(uint actionId, ITargetAdjustment? reaches) => new(actionId)
    {
        Area = new() { AdjustTargets = reaches },
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Shock goes 18y round a ball of levin, 8y round one the Humble Hammer shrank",
    };

    public static readonly EnemyAction SmallShock = Shock(ActionId.SmallShock, null);
    // The sheet gives it the small one's reach.
    public static readonly EnemyAction LargeShock = Shock(ActionId.LargeShock, new Within(LargeShockReaches));

    private sealed class Within(float reach) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits) => ctx.Party.ActiveMembers()
            .Where(member => member.IsAlive() && member.Position.FlatDistance(ctx.Origin.Position) <= reach)
            .OrderBy(member => member.Position.FlatDistance(ctx.Origin.Position)).ToList();
    }

    public static readonly EnemyAction TorchingTorment = new(ActionId.TorchingTormentHit)
    {
        Effects = [Damage(TankBuster.MinMit(TormentMitigation)), ApplyStatus(StatusId.Burns, BurnsLast, atImpact: true)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "Torching Torment is a tank buster 6y round the tank; keep out of it",
    };

    // -- The Reincarnations --

    public static readonly EnemyAction PurgationCone = Cone(ActionId.PurgationCone, 0.6f, "Pointed Purgation sends a cone at whoever holds a tether");

    // One for each wave: whoever holds that hand loses it to the tower.
    private static EnemyAction[] Bursts(uint actionId, ushort firstHand) => Enumerable.Range(0, 4).Select(wave => new EnemyAction(actionId)
    {
        Effects =
        [
            Damage(OnTheVulnerable),
            ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableAfterATower),
            RemoveStatus((ushort)(firstHand + wave), atImpact: true, inActionEffect: false),
        ],
        Timing = new() { ImpactDelay = 0.64f },
        DeathExplanation = "a tower's burst hits whoever carries Magic Vulnerability Up twice as hard",
    }).ToArray();

    public static readonly IReadOnlyList<EnemyAction> OrangeBursts = Bursts(ActionId.OrangeBurst, StatusId.FirstOrangeHand);
    public static readonly IReadOnlyList<EnemyAction> BlueBursts = Bursts(ActionId.BlueBurst, StatusId.FirstBlueHand);

    private static EnemyAction DramaticBurst(uint actionId) => new(actionId)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "Dramatic Burst: a tower needs someone in it whose hand of its colour is due, and two dropped towers must not overlap",
    };

    public static readonly EnemyAction OrangeDramaticBurst = DramaticBurst(ActionId.OrangeDramaticBurst);
    public static readonly EnemyAction BlueDramaticBurst = DramaticBurst(ActionId.BlueDramaticBurst);

    // -- Cloud to Ground and Fighting Spirits --

    private static EnemyAction Bolt(uint actionId, float impactDelay) => new(actionId)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = "Cloud to Ground goes 6y a step along its lane",
    };

    public static readonly EnemyAction FirstBolt = Bolt(ActionId.FirstBolt, AfterTheBar + 0.6f);
    public static readonly EnemyAction NextBolt = Bolt(ActionId.NextBolt, 0.6f);

    public static readonly EnemyAction FightingSpirits = new(ActionId.FightingSpiritsHit)
    {
        Effects = [Damage(), Push(FightingSpiritsThrows, FightingSpiritsThrowsAt, ignoresKbi: false)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
    };

    public static readonly EnemyAction WorldlyPursuit = new(ActionId.WorldlyPursuitCross)
    {
        Effects = [Damage(VulnerableTo(StatusId.BluntResistanceDown)), ApplyStatus(StatusId.BluntResistanceDown, VulnerableAfterACross, atImpact: true)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.53f },
        DeathExplanation = "Worldly Pursuit's cross hits its own number; a second one kills",
    };
}
