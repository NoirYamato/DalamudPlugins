using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// Its alpha spot as the strat gives it, the role its projection showed and the safe clone's bearing.
internal sealed record TeaP4AlphaSpot(Vector2 Spot, TeaP4AlphaRole Role, float SafeClone)
{
    public float PartysPoint => SafeClone + 180f;
}

internal sealed partial record TeaP4PerfectAlexanderHumanPlay
{
    // The job its client plays, in place of its seat's own.
    public JobId? Job { get; init; }
}

internal sealed partial record TeaP4HumanStance
{
    // Where it stands for the crosses, in place of its alpha spot; it walks in and back from there too.
    public Func<TeaP4AlphaSpot, Vector2>? AtAlpha { get; init; }

    // How far in it walks under the second Motion, staying there, in place of its walk in and back.
    public float? WalksInUnderTheSecondMotion { get; init; }

    // Where it stands from the crosses on, in place of its uptime spot.
    public Func<Vector2, Vector2>? OnTheUptimeLayout { get; init; }

    // The off tank: where it shares the first busters, in place of its share spot; never; and its step back.
    public Func<Vector2, Vector2>? SharesFrom { get; init; }
    public bool NeverShares { get; init; }
    public float StepsBackLate { get; init; }
    public bool NeverStepsBack { get; init; }

    // The off tank's Provoke: later than its beat, after the first hit instead, or never.
    public float ProvokesLate { get; init; }
    public bool ProvokesAfterTheFirstHit { get; init; }
    public bool NeverProvokes { get; init; }

    // A tank's own cooldowns for the busters; null: Rampart, which covers the three hits.
    public uint[]? Cooldowns { get; init; }

    // A non-tank that walks onto the main tank as the busters' bar shows.
    public bool StandsOnTheMainTank { get; init; }
}

// The alpha part. Its tether shows it its projection, and the casts on that projection its role: an Aggravated Assault
// (18597) or the Shared Sentence (18598) cast at it, the defamation (18596) cast where it stands, or none. The orders
// shown on the projections (19213/19214, then 18585/18586) tell it which order comes when, and the safe clone's tell
// (18858) which way the crosses leave room. 0.5 s after the third clone has shown its cross it goes to its alpha spot, a
// reaction time later: the Assaults r 18 at s - 8.5, the Shared Sentence and the nothings r 18 at s + 8.5, the defamation
// r 17.2 on the safe clone's bearing, s the safe clone's bearing + 180. His warp out tells it the orders' times, the first
// 3.97 s on and the second 4.11 s after it. Under Motion it holds its key from 0.8 s before the resolve, a reaction time
// later, to 0.3 s after it, and walks 4.2 y toward the middle from where it stands and straight back; under Stillness it
// stands from 1.0 s before the resolve. 0.5 s after the third cross has fired it goes to the uptime layout. The busters'
// bar sends the off tank to its share spot 0.3 s in; a tank on a tank's job presses Rampart 3.5 s in, as the bar ends on
// screen. 0.3 s after the third hit the off tank steps back to its uptime spot, and 1.4 s after it Provokes him.
internal sealed partial class TeaP4PerfectAlexanderHuman
{
    private const float TheAlphaSpotsBeat = 0.5f;
    private const float TheFirstAlphaOrderAfterHisWarp = 3.97f;
    private const float TheSecondAlphaOrderAfterTheFirst = 4.11f;
    private const float TheUptimeBeatAfterTheCrosses = 0.5f;
    private const float SharesAfterTheBar = 0.3f;
    private const float PressesItsCooldownsAfterTheBar = 3.5f;
    private const float StandsOnTheMainTankAfterTheBar = 0.3f;
    private const float StepsBackAfterTheThirdHit = 0.3f;
    private const float ProvokesAfterTheThirdHit = 1.4f;
    private const float ProvokesAfterTheFirstHitBeat = 0.3f;
    private const float ItsProjectionWithin = 1.5f;
    private const int Crosses = 3, Hits = 3;

    private const string ItsProjection = "its projection", TheFirstAlphaOrder = "the first alpha order", TheSafeClone = "the safe clone",
        ACrossShown = "a cross shown", TheSecondAlphaOrder = "the second alpha order", HisWarpOut = "his warp out",
        AnAlphaOrderResolving = "an alpha order resolving", ASacrament = "a sacrament", CapitalPunishment = "capital punishment",
        ACapitalPunishmentHit = "a capital punishment hit", Punishment = "punishment";

    // What a player sees by the part's end, if nobody died.
    internal static readonly string[] EveryAlphaCue =
    [
        $"{ItsProjection} 1", $"{TheFirstAlphaOrder} 1", $"{TheSafeClone} 1", $"{ACrossShown} {Crosses}", $"{TheSecondAlphaOrder} 1",
        $"{HisWarpOut} 1", $"{AnAlphaOrderResolving} 2", $"{ASacrament} {Crosses}", $"{CapitalPunishment} 1",
        $"{ACapitalPunishmentHit} {Hits}", $"{Punishment} 1",
    ];

    private static readonly Vector2 TheMainTanksSpot = TeaP4PerfectAlexanderPlan.BusterDuty(1).HolderSpot;

    private uint? projection;
    private TeaP4AlphaRole? role;
    private float? safeClone;
    private TeaP4Order? firstAlphaOrder, secondAlphaOrder;
    private string? his;
    private readonly HashSet<string> crossesShown = [], sacramentsFired = [];

    public TeaP4AlphaRole AlphaRole => role ?? TeaP4AlphaRole.Nothing;

    public float? SafeClone => safeClone;

    private void SawItsTether(ScenarioProbe p, uint[] args)
    {
        if (projection is not null || args.Length < 3 || args[1] != P4TetherId.Projection || p.Member(seat) is not { } me) return;
        projection = args[2];
        Count(ItsProjection, p);
    }

    private void SawAWarp(ScenarioProbe p, string actor, uint[] args)
    {
        if (actor != his || args.Length == 0 || args[0] != ActionTimelineId.WarpStart || firstAlphaOrder is not { } first || secondAlphaOrder is not { } second) return;
        if (Count(HisWarpOut, p) != 1) return;
        var firstResolves = p.Time + TheFirstAlphaOrderAfterHisWarp;
        AnAlphaOrder(1, first, firstResolves);
        AnAlphaOrder(2, second, firstResolves + TheSecondAlphaOrderAfterTheFirst);
    }

    private void SawAnAlphaAction(ScenarioProbe p, string rowKind, uint id, Dictionary<string, string> row)
    {
        switch (id)
        {
            case P4ActionId.FateProjectionAlpha or P4ActionId.FateCalibrationAlpha when rowKind == "cast":
                his ??= row["actor"];
                break;
            case P4ActionId.ShownFirstMotion or P4ActionId.ShownFirstStillness when firstAlphaOrder is null:
                firstAlphaOrder = id == P4ActionId.ShownFirstMotion ? TeaP4Order.Motion : TeaP4Order.Stillness;
                Count(TheFirstAlphaOrder, p);
                break;
            case P4ActionId.ShownSecondMotion or P4ActionId.ShownSecondStillness when secondAlphaOrder is null:
                secondAlphaOrder = id == P4ActionId.ShownSecondMotion ? TeaP4Order.Motion : TeaP4Order.Stillness;
                Count(TheSecondAlphaOrder, p);
                break;
            case P4ActionId.ShownAssault or P4ActionId.ShownSharedSentence when role is null && OnItsProjection(row):
                role = id == P4ActionId.ShownAssault ? TeaP4AlphaRole.AggravatedAssault : TeaP4AlphaRole.SharedSentence;
                break;
            case P4ActionId.ShownDefamation when role is null && ItsProjectionAt(p) is { } stands && Vector2.Distance(PlacedAt(row), stands) <= ItsProjectionWithin:
                role = TeaP4AlphaRole.Defamation;
                break;
            case P4ActionId.SafeCloneTell when safeClone is null:
                safeClone = PlacedAt(row).X < 0f ? 337.5f : 22.5f;
                Count(TheSafeClone, p);
                break;
            case P4ActionId.ShownCross when crossesShown.Add(row["actor"]):
                seen.Add($"{ACrossShown} {crossesShown.Count}");
                if (crossesShown.Count == Crosses)
                    At("its alpha spot", p.Time + TheAlphaSpotsBeat + late, (_, from) => WalkTo(from, false, AlphaSpot()));
                break;
            case P4ActionId.AlphaMotion or P4ActionId.AlphaStillness:
                Count(AnAlphaOrderResolving, p);
                break;
            case P4ActionId.Sacrament when sacramentsFired.Add(row["actor"]):
                seen.Add($"{ASacrament} {sacramentsFired.Count}");
                if (sacramentsFired.Count == Crosses)
                    At("the uptime layout after the crosses", p.Time + TheUptimeBeatAfterTheCrosses + late, (_, from) => WalkTo(from, false, ItsUptimeSpot()));
                break;
            case P4ActionId.CapitalPunishment when rowKind == "cast":
                SawTheBustersBar(p);
                break;
            case P4ActionId.CapitalPunishmentHit when rowKind == "ability":
                SawABustersHit(p, Count(ACapitalPunishmentHit, p));
                break;
            case P4ActionId.Punishment when rowKind == "cast":
                Count(Punishment, p);
                break;
        }
    }

    // Where its projection stands now: the projections walk, so the defamation shows wherever its own has got to.
    private Vector2? ItsProjectionAt(ScenarioProbe p)
        => projection is { } its && p.World.Children.OfType<SimEnemy>().FirstOrDefault(enemy => enemy.EntityId == its) is { } stands
            ? Stage.Flat(stands.Position)
            : null;

    private bool OnItsProjection(Dictionary<string, string> row)
        => projection is { } its && uint.TryParse(row["target"], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var target) && target == its;

    private static Vector2 PlacedAt(Dictionary<string, string> row)
    {
        var origin = TeaZone.Instance.Origin;
        return new Vector2(float.Parse(row["x"], CultureInfo.InvariantCulture) - origin.X, float.Parse(row["z"], CultureInfo.InvariantCulture) - origin.Z);
    }

    private Vector2 AlphaSpot()
    {
        var safe = safeClone ?? 337.5f;
        var spot = AlphaRole switch
        {
            TeaP4AlphaRole.AggravatedAssault => Stage.OnBearing(Stage.AlphaClumpRadius, safe + 180f - Stage.AlphaClumpSide),
            TeaP4AlphaRole.Defamation => Stage.OnBearing(Stage.DefamationRadius, safe),
            _ => Stage.OnBearing(Stage.AlphaClumpRadius, safe + 180f + Stage.AlphaClumpSide),
        };
        return stance.AtAlpha?.Invoke(new TeaP4AlphaSpot(spot, AlphaRole, safe)) ?? spot;
    }

    private Vector2 ItsUptimeSpot() => stance.OnTheUptimeLayout?.Invoke(Stage.UptimeLayout[seat]) ?? Stage.UptimeLayout[seat];

    private void AnAlphaOrder(int nth, TeaP4Order order, float resolvesAt)
    {
        orders.Add((order, resolvesAt));
        var plays = PlaysUnder(order);
        if (plays is TeaP4OrderPlay.Steps || (plays is TeaP4OrderPlay.AsItAsks && order == TeaP4Order.Motion))
            At($"alpha's {order} {nth}'s step", resolvesAt - AnOrdersStepBeforeItResolves + late, (_, from) => StepsUnderAnAlphaOrder(nth, from));
        if (plays is TeaP4OrderPlay.StepsAsTheBarEnds)
            At($"alpha's {order} {nth}'s late step", resolvesAt - StepsAsTheBarEndsOnScreen, (_, from) => StepsUnderAnAlphaOrder(nth, from));
        if (plays is TeaP4OrderPlay.HardCasts) At($"a hard cast through alpha's {order} {nth}", resolvesAt - AHardCastStartsBeforeItResolves, (_, _) => HardCasts());
    }

    // 4.2 y toward the middle and straight back, or under the second order as far in as its stance says, staying there.
    private void StepsUnderAnAlphaOrder(int nth, Vector2 from)
    {
        var inward = -Toward(Vector2.Zero, from);
        if (nth == 2 && stance.WalksInUnderTheSecondMotion is { } stays) WalkTo(from, false, from + stays * inward);
        else WalkTo(from, false, from + Stage.MotionsStep * inward, from);
    }

    private void SawTheBustersBar(ScenarioProbe p)
    {
        Count(CapitalPunishment, p);
        var bar = p.Time;
        if (seat == OffTank && !stance.NeverShares)
            At("its share of the busters", bar + SharesAfterTheBar + late,
                (_, from) => WalkTo(from, false, stance.SharesFrom?.Invoke(Stage.OffTanksShareSpot) ?? Stage.OffTanksShareSpot));
        if (seat.IsTank() && (stance.Cooldowns ?? [TopP6HumanMitigation.Rampart]) is { Length: > 0 } cooldowns)
            At("its cooldowns for the busters", bar + PressesItsCooldownsAfterTheBar + late, (q, _) =>
            {
                if (OnATanksJob(q)) TopP6HumanMitigation.PressNow(q.World, cooldowns);
            });
        if (stance.StandsOnTheMainTank)
            At("onto the main tank", bar + StandsOnTheMainTankAfterTheBar + late,
                (q, from) => WalkTo(from, false, q.Member(MainTank) is { } mainTank ? Stage.Flat(mainTank.Position) : TheMainTanksSpot));
    }

    private void SawABustersHit(ScenarioProbe p, int nth)
    {
        if (seat != OffTank) return;
        if (nth == 1 && stance.ProvokesAfterTheFirstHit)
            At("its Provoke after the first hit", p.Time + ProvokesAfterTheFirstHitBeat + late, (q, _) => Provokes(q));
        if (nth != Hits) return;
        if (!stance.NeverStepsBack)
            At("its step back", p.Time + StepsBackAfterTheThirdHit + late + stance.StepsBackLate, (_, from) => WalkTo(from, false, ItsUptimeSpot()));
        if (!stance.NeverProvokes && !stance.ProvokesAfterTheFirstHit)
            At("its Provoke", p.Time + ProvokesAfterTheThirdHit + late + stance.ProvokesLate, (q, _) => Provokes(q));
    }

    // A tank's own button: only a tank's job has it.
    private void Provokes(ScenarioProbe p)
    {
        if (!OnATanksJob(p) || Stage.Fight(p).Alexander.Enemy is not { } alexander) return;
        p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.Provoke, (ulong)alexander.GameObjectId));
    }

    private bool OnATanksJob(ScenarioProbe p) => p.Member(seat) is { } me && TankPresses.OnATankJob(me);
}
