using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

public sealed partial class TfvPartyFinderAi
{
    private sealed record Hit(Vector2 Home, PartyRole By, float At, Vector2 From);

    private sealed record FlameTask(IReadOnlyList<Hit> Hits, Vector2 MeetsAt, params TfvPuddle[] BurstsIn)
    {
        public IReadOnlyList<Vector2> By { get; init; } = [];
        public bool ShrinksInTheFirst { get; init; }
    }

    private const float FlamesFrom = 355f, FlamesUntil = 395f;
    private const float BetweenBursts = 5.25f, LooksAtTheFlamesEvery = 0.2f, FlamesWalkAt = 2f;
    private const float KeepsApartFromTheRest = 5f, ReachesATurnWithin = 0.8f, MeetsHalfwayWithin = 12f, TurnsBackToAnUnhitOneWithin = 3f;
    private const float KeepsOutOfTheWayBy = 9f, CostsAnother = 12f, IntoAPool = 40f, TurnsRoundARingBy = 1.9f, PassesARingBy = 0.7f, KeepsClearOfARing = 1.3f, StandsClearOfARing = 2.5f, LooksAhead = 3f;

    private static readonly Vector2 NorthWest = new(-17f, -12f), SouthWest = new(-17f, 12f), NorthEast = new(17f, -12f), SouthEast = new(17f, 12f), Centre = Vector2.Zero;

    private static readonly IReadOnlyList<FlameTask> OneMerge =
    [
        new([new(SouthEast, R, 365.1f, new(19f, 0f))], default, TfvPuddle.LightEast),
        new([new(SouthWest, H, 367.3f, new(0f, 13f))], default, TfvPuddle.LightSouth),
        new([new(NorthWest, T, 366.4f, new(4f, -8f)), new(NorthEast, M, 366.4f, new(-4f, -8f))], new(0f, -7.6f), TfvPuddle.LightMiddle, TfvPuddle.LightWest),
        new([new(Centre, R, 368.3f, new(18.6f, 0f))], default, TfvPuddle.LightSouth) { By = [new(13f, 0f), new(14.5f, 8f), new(10f, 11.5f)] },
    ];

    private static readonly IReadOnlyList<FlameTask> TwoMerges =
    [
        new([new(Centre, H, 365.1f, new(6.5f, -7f))], default, TfvPuddle.LightMiddle),
        new([new(NorthWest, T, 365.4f, new(-8.1f, 8.5f)), new(SouthWest, M, 365.4f, new(-9f, -6.5f))], new(-12.8f, 0f), TfvPuddle.LightWest),
        new([new(NorthEast, R, 366.7f, new(0f, 8f)), new(SouthEast, R, 371.4f, new(0f, 8f))], default, TfvPuddle.LightWest),
    ];

    private static readonly IReadOnlyList<FlameTask> TripleMerge =
    [
        new([new(SouthEast, H, 365.4f, new(19f, 0f))], default, TfvPuddle.LightEast),
        new([new(NorthEast, H, 369f, new(17.7f, 13.6f))], default, TfvPuddle.LightEast),
        new([new(SouthWest, M, 365.4f, new(-9f, -7f)), new(Centre, T, 365.7f, new(-18.5f, 0.5f)), new(NorthWest, R, 367.6f, new(-7f, 10f))], new(-12.6f, 0f),
            TfvPuddle.LightMiddle, TfvPuddle.LightNorth) { ShrinksInTheFirst = true },
    ];

    private IReadOnlyList<FlameTask> Tasks => state.FlamePlan switch
    {
        TfvFlamePlan.TwoMerges => TwoMerges,
        TfvFlamePlan.TripleMerge => TripleMerge,
        _ => OneMerge,
    };

    private readonly TfvFlameLeads leads = new();
    private readonly Dictionary<TfvFlame, TfvPuddle> goesTo = [];
    private readonly Dictionary<TfvFlame, Vector2> goesRoundBy = [];
    private readonly Dictionary<TfvFlame, int> passed = [];
    private readonly Dictionary<PartyRole, Vector2> stands = [];
    private float lookedAtTheFlames = float.NegativeInfinity;

    private void Flames()
    {
        EveryoneKeeps(341.1f, _ => TfvColour.Light);
        walker.Go(FlamesFrom, role => PlannedHits(role).FirstOrDefault()?.From);
        walker.Go(364f, StandsAmongTheFlames);
        walker.Rings = () => fight.Flames.CanBeHit ? fight.Flames.Up.Select(flame => (flame.At, flame.RingToCome)) : [];
        fight.Flames.BotsHit = HitsNow;
        walker.Go(FlamesUntil, role => fight.Flames.Up.Count == 0 ? Together(new(0f, 0.5f))(role) : null);
        EveryoneTakes(LightRoundTheThirdCombo, 392.8f, 408.3f);
    }

    private TfvPuddle? LightRoundTheThirdCombo(PartyRole role)
    {
        if (fight.Flames.Up.Count > 0) return null;
        TfvPuddle[] pools = [TfvPuddle.LightMiddle, TfvPuddle.LightWest];
        if (fight.Now > 405.6f) return pools.MinBy(pool => Vector2.Distance(At(role), pool.At));
        return pools.FirstOrDefault(pool => fight.Now + (Vector2.Distance(At(role), pool.At) + ToAColumn(pool)) / AiManager.RunSpeed < OnTheirColumnsBy);

        float ToAColumn(TfvPuddle pool)
        {
            var column = new Vector2(SafeColumn(state.Combos[2]), 0f);
            return MathF.Min(Vector2.Distance(pool.At, column), state.Combos[2].HitsTheMiddle ? Vector2.Distance(pool.At, -column) : float.PositiveInfinity);
        }
    }

    private IEnumerable<Hit> PlannedHits(PartyRole role) => Tasks.SelectMany(task => task.Hits).Where(hit => hit.By == role).OrderBy(hit => hit.At);

    private TfvFlame? HitsNow(PartyRole role)
    {
        foreach (var hit in PlannedHits(role))
        {
            if (fight.Now < hit.At || fight.Flames.CameUpAt(hit.Home) is not { } flame) continue;
            if (flame.IsUp && flame.Owner is null) return IsStillBusy(role, hit) ? null : flame;
            if (Human is { } human && LeftByTheHuman(human, hit) is { } left) return left;
        }
        return null;
    }

    private bool IsStillBusy(PartyRole role, Hit hit)
    {
        var task = Tasks.First(task => task.Hits.Contains(hit));
        return fight.Now < hit.At + 4.5f && fight.Flames.Up.Any(flame => flame.Owner == fight.World.Party.Get(role) && !IsOf(task, flame));
    }

    private TfvFlame? LeftByTheHuman(PartyRole human, Hit planned)
    {
        if (fight.Flames.CameUpAt(planned.Home)?.FirstOwner != fight.World.Party.Get(human)) return null;
        return PlannedHits(human).Select(hit => fight.Flames.CameUpAt(hit.Home)).FirstOrDefault(flame => flame is { IsUp: true, Owner: null });
    }

    private bool IsOf(FlameTask task, TfvFlame flame) => task.Hits.Any(hit => fight.Flames.From(hit.Home) == flame);

    private Vector2? StandsAmongTheFlames(PartyRole role)
    {
        if (!fight.Flames.CanBeHit) return PlannedHits(role).FirstOrDefault()?.From;
        if (fight.Now >= lookedAtTheFlames + LooksAtTheFlamesEvery)
        {
            lookedAtTheFlames = fight.Now;
            LookAtTheFlames();
        }
        return stands.TryGetValue(role, out var stand) ? stand : null;
    }

    private void LookAtTheFlames()
    {
        var bursts = fight.Flames.LastBurst;
        var leading = new HashSet<PartyRole>();
        foreach (var (task, up, arrives) in InTheOrderTheyBurst())
        {
            var early = bursts + BetweenBursts - arrives;
            if (arrives < float.PositiveInfinity) bursts = MathF.Max(arrives, bursts + BetweenBursts);
            foreach (var (role, member) in fight.Living.ToList())
            {
                if (role == Human || leading.Contains(role)) continue;
                var its = up.Where(flame => flame.Owner == member).ToList();
                if (its.Count == 0) continue;
                leading.Add(role);
                stands[role] = its.Count > 1 ? DrawsTogether(role, its[0], its[1])
                    : up.Count > 1 ? ToMeet(role, task, its[0], up)
                    : early > 0f && GoesTheLongWay(role, task, its[0], early) is { } round ? round
                    : LeadTo(role, task, its[0]).Stand ?? KeepsAhead(role, its[0], 2f);
                if (its.Count == 1) stands[role] = TurnsAt(role, stands[role], its[0]) ?? stands[role];
            }
        }
        foreach (var role in PartySeats.Light.Roles)
            if (!leading.Contains(role)) stands[role] = OutOfTheWay(NextHit(role) is { } hit ? WithinReach(role, hit) : At(role), role);
    }

    private readonly HashSet<FlameTask> goesFirst = [];

    private IEnumerable<(FlameTask Task, List<TfvFlame> Up, float Arrives)> InTheOrderTheyBurst()
    {
        var left = Tasks.Select(task => (Task: task, Up: UpOf(task))).Where(one => one.Up.Count > 0).Select(one => (one.Task, one.Up, Arrives: ArrivesAt(one.Task, one.Up))).ToList();
        for (var i = 1; i < left.Count; i++)
        {
            var before = left.Take(i).Max(one => one.Arrives);
            var inOrder = MathF.Max(before + BetweenBursts, left[i].Arrives);
            var ahead = MathF.Max(left[i].Arrives + BetweenBursts, before);
            if (left[i].Up.All(flame => flame.Owner is not null) && inOrder < float.PositiveInfinity && inOrder > BurstsAreDoneBy && ahead + 1f < inOrder) goesFirst.Add(left[i].Task);
        }
        return left.OrderBy(one => goesFirst.Contains(one.Task) ? 0 : 1);
    }

    private List<TfvFlame> UpOf(FlameTask task) =>
        task.Hits.Select(hit => fight.Flames.From(hit.Home)).OfType<TfvFlame>().Where(flame => flame.IsUp).Distinct().ToList();

    private float ArrivesAt(FlameTask task, IReadOnlyList<TfvFlame> up) =>
        up.Count > 1 ? fight.Now + Vector2.Distance(up[0].At, up[1].At) / FlamesWalkAt * (up[0].Owner == up[1].Owner ? 1.5f : 0.5f) + AMergedOneTakesAfter
        : up[0].Becomes < TfvFlames.Largest ? fight.Now + WayLeft(task, up[0]) / FlamesWalkAt
        : float.PositiveInfinity;

    private Vector2 WithinReach(PartyRole role, Hit hit)
    {
        if (fight.Now < hit.At + 1f || fight.Flames.CameUpAt(hit.Home) is not { } flame || TfvFlames.Reaches(role, hit.From, flame)) return hit.From;
        return flame.At + Vector2.Normalize(hit.From - flame.At) * 17f;
    }

    private Hit? NextHit(PartyRole role) =>
        PlannedHits(role).FirstOrDefault(hit => fight.Flames.CameUpAt(hit.Home) is { IsUp: true, Owner: null });

    private Func<Vector2, bool> ClearFor(PartyRole role, TfvFlame? own) => spot => (own is null || GetsThere(role, spot, own)) &&
        fight.Flames.Up.All(flame => flame == own || Vector2.Distance(flame.At, spot) > flame.RingToCome + KeepsClearOfARing && OffItsWay(flame, spot, role) > flame.RingToCome + 1f);

    private bool GetsThere(PartyRole role, Vector2 spot, TfvFlame flame) => TurnsAt(role, spot, flame) is not null;

    private Vector2? TurnsAt(PartyRole role, Vector2 spot, TfvFlame flame)
    {
        var at = At(role);
        if (Passes(flame, at, [spot])) return spot;
        if (Vector2.Distance(at, spot) < 1f) return null;
        var way = Vector2.Normalize(spot - at);
        var aside = new Vector2(-way.Y, way.X) * (flame.RingToCome + TurnsRoundARingBy);
        return new[] { flame.At + aside, flame.At - aside }
            .Where(turn => MathF.Abs(turn.X) < Geometry.EastWall - 0.5f && MathF.Abs(turn.Y) < Geometry.SouthWall - 0.5f && Passes(flame, at, [turn, spot]))
            .OrderBy(turn => Vector2.Distance(at, turn)).Select(turn => (Vector2?)turn).FirstOrDefault();
    }

    private Func<Vector2, bool> DragsNoneInto(PartyRole role, TfvFlame own, IEnumerable<TfvPuddle> pools, Func<Vector2, bool> clear)
    {
        var its = fight.Flames.Up.Where(one => one == own || one.Owner == fight.World.Party.Get(role)).ToList();
        var none = pools.ToList();
        return spot => clear(spot) && !its.Any(one => DragsInto(none, role, spot, one));
    }

    private bool DragsInto(IReadOnlyList<TfvPuddle> pools, PartyRole role, Vector2 spot, TfvFlame flame)
    {
        const float step = 0.2f, looksOnFor = 2.4f;
        if (TurnsAt(role, spot, flame) is not { } turn) return false;
        var (at, follows, now) = (At(role), flame.At, fight.Now);
        foreach (var next in turn == spot ? (Vector2[])[spot] : [turn, spot])
            for (; Vector2.Distance(at, next) > AiManager.RunSpeed * step; now += step)
            {
                at += Vector2.Normalize(next - at) * (AiManager.RunSpeed * step);
                if (Drags()) return true;
            }
        for (var until = now + looksOnFor; now < until; now += step)
            if (Drags()) return true;
        return false;

        bool Drags()
        {
            if (now >= flame.StandsUntil && Vector2.Distance(at, follows) > 0.5f) follows += Vector2.Normalize(at - follows) * (FlamesWalkAt * step);
            return pools.Any(pool => pool.Holds(follows) && !flame.StandsIn.Contains(pool));
        }
    }

    private bool Passes(TfvFlame flame, Vector2 at, IReadOnlyList<Vector2> by)
    {
        const float step = 0.1f;
        var follows = flame.At;
        var apart = Vector2.Distance(at, follows);
        var nearest = MathF.Max(MathF.Min(flame.RingToCome + PassesARingBy, apart - 0.2f), MathF.Min(flame.RingToCome + 0.3f, apart - 0.02f));
        var now = fight.Now;
        foreach (var spot in by)
            for (; Vector2.Distance(at, spot) > AiManager.RunSpeed * step; now += step)
            {
                at += Vector2.Normalize(spot - at) * (AiManager.RunSpeed * step);
                if (now >= flame.StandsUntil && Vector2.Distance(at, follows) > 0.3f) follows += Vector2.Normalize(at - follows) * (FlamesWalkAt * step);
                if (Vector2.Distance(at, follows) < nearest) return false;
            }
        return true;
    }

    private float OffItsWay(TfvFlame flame, Vector2 spot, PartyRole role)
    {
        if (flame.Owner is not { } owner || owner == fight.World.Party.Get(role)) return float.PositiveInfinity;
        var to = owner.Position.Flat() - flame.At;
        var ahead = MathF.Min(to.Length(), LooksAhead * FlamesWalkAt);
        return to.LengthSquared() < 0.01f ? float.PositiveInfinity : TfvFlameLeads.Off(spot, flame.At, flame.At + Vector2.Normalize(to) * ahead);
    }

    private Vector2 OutOfTheWay(Vector2 want, PartyRole role)
    {
        bool IsFine(Vector2 spot) => LeavesTheOtherColour(role, spot) && fight.Flames.Up.All(flame =>
            Vector2.Distance(flame.At, spot) > flame.RingToCome + StandsClearOfARing && OffItsWay(flame, spot, role) > flame.RingToCome + KeepsClearOfARing);
        if (IsFine(want)) return want;
        return NearestSpot(want, role, IsFine) ?? want;
    }

    private Vector2 KeepsAhead(PartyRole role, TfvFlame flame, float by)
    {
        bool IsFine(Vector2 spot) => Vector2.Distance(flame.At, spot) > flame.RingToCome + by && LeavesTheOtherColour(role, spot) && ClearFor(role, flame)(spot);
        return IsFine(At(role)) ? At(role) : NearestSpot(At(role), role, IsFine) ?? At(role);
    }

    private Vector2? NearestSpot(Vector2 want, PartyRole role, Func<Vector2, bool> isFine)
    {
        var at = At(role);
        var best = (Vector2?)null;
        var nearest = float.PositiveInfinity;
        for (var x = -18f; x <= 18f; x += 1.5f)
        for (var z = -13.5f; z <= 13.5f; z += 1.5f)
        {
            var spot = new Vector2(x, z);
            var far = Vector2.Distance(spot, at) + 0.3f * Vector2.Distance(spot, want);
            if (far < nearest && isFine(spot)) (best, nearest) = (spot, far);
        }
        return best;
    }

    private float WayLeft(FlameTask task, TfvFlame flame) => LeadTo(null, task, flame).Way;

    private TfvFlameLeads.Lead LeadTo(PartyRole? role, FlameTask task, TfvFlame flame)
    {
        if (goesTo.TryGetValue(flame, out var going) && flame.StandsIn.Contains(going)) goesTo.Remove(flame);
        if (!goesTo.TryGetValue(flame, out var pool))
        {
            pool = InItsOrder(task, flame) ?? Quickest(task, flame, _ => true) ?? TfvPuddle.LightMiddle;
            if (flame.Owner is not null) goesTo[flame] = pool;
        }
        if (role is not { } leader) return leads.Into(pool, flame.At, flame.RingToCome, _ => true);
        if (TfvFlameLeads.EntersOnItsWayTo(pool, flame.At, At(leader), flame.RingToCome)) return new(At(leader), Vector2.Distance(flame.At, pool.At));
        var clear = ClearFor(leader, flame);
        var dragsNone = DragsNoneInto(leader, flame, TfvPuddle.Of(TfvColour.Dark), clear);
        var lead = leads.Into(pool, flame.At, flame.RingToCome, dragsNone);
        if (lead.Stand is not null) return lead;
        if (Quickest(task, flame, dragsNone) is { } other) return leads.Into(other, flame.At, flame.RingToCome, dragsNone);
        lead = leads.Into(pool, flame.At, flame.RingToCome, clear);
        return lead.Stand is not null || Quickest(task, flame, clear) is not { } any ? lead : leads.Into(any, flame.At, flame.RingToCome, clear);
    }

    private static TfvPuddle? InItsOrder(FlameTask task, TfvFlame flame) =>
        !task.ShrinksInTheFirst ? null : flame.Becomes switch { TfvFlames.Largest => task.BurstsIn[0], 1 => task.BurstsIn[1], _ => null };

    private TfvPuddle? Quickest(FlameTask task, TfvFlame flame, Func<Vector2, bool> clear)
    {
        var from = flame.Owner?.Position.Flat() ?? flame.At;
        return PoolsFor(task, flame).Where(one => !flame.StandsIn.Contains(one)).Select(one => (Pool: one, Lead: leads.Into(one, flame.At, flame.RingToCome, clear)))
            .Where(one => one.Lead.Stand is not null).Select(one => (one.Pool, one.Lead.Way, Walks: Vector2.Distance(from, one.Lead.Stand!.Value) / AiManager.RunSpeed))
            .OrderBy(one => MathF.Max(one.Way / FlamesWalkAt, one.Walks) + one.Walks * 2f).Select(one => one.Pool).FirstOrDefault();
    }

    private IEnumerable<TfvPuddle> PoolsFor(FlameTask task, TfvFlame flame) =>
        task.Hits.Count < 2 || Vector2.Distance(flame.At, task.MeetsAt) < MetWhereItWasMeantTo ? task.BurstsIn
        : [.. task.BurstsIn, .. TfvPuddle.Of(TfvColour.Light).Except(task.BurstsIn).Where(pool =>
            TfvFlameLeads.LeadsStraight(pool, flame.At, flame.RingToCome) && !goesTo.Any(other => other.Key != flame && other.Key.IsUp && other.Value == pool))];

    private Vector2? GoesTheLongWay(PartyRole role, FlameTask task, TfvFlame flame, float early)
    {
        if (goesTo.TryGetValue(flame, out var pool) is false) return null;
        if (goesRoundBy.TryGetValue(flame, out var turn) && (Vector2.Distance(turn, flame.At) < ReachesATurnWithin || !TfvFlameLeads.IsFree(flame.At, turn, null))) goesRoundBy.Remove(flame);
        if (!goesRoundBy.TryGetValue(flame, out turn))
        {
            if ((PlannedTurn(task, pool!, flame, early * FlamesWalkAt) ?? LongWay(role, pool!, flame, early * FlamesWalkAt)) is not { } longWay) return null;
            goesRoundBy[flame] = turn = longWay;
        }
        return LeadRoundBy(turn, flame, DragsNoneInto(role, flame, TfvPuddle.Of(TfvColour.Dark), ClearFor(role, flame)));
    }

    private Vector2? LeadRoundBy(Vector2 turn, TfvFlame flame, Func<Vector2, bool> clear) =>
        leads.To(turn, flame.At, flame.RingToCome, spot => Vector2.Distance(spot, turn) > flame.RingToCome + KeepsClearOfARing && !IsInACorner(spot, 4f) && clear(spot)).Stand;

    private static bool IsInACorner(Vector2 spot, float within) => Geometry.EastWall - MathF.Abs(spot.X) < within && Geometry.SouthWall - MathF.Abs(spot.Y) < within;

    private const float LateByATurnAtMost = 4f, AMergedOneTakesAfter = 5f, BurstsAreDoneBy = 394.5f, MetWhereItWasMeantTo = 8f;

    private Vector2? PlannedTurn(FlameTask task, TfvPuddle pool, TfvFlame flame, float longer)
    {
        var straight = leads.Into(pool, flame.At, flame.RingToCome, _ => true).Way;
        foreach (var turn in task.By)
        {
            var round = Vector2.Distance(turn, flame.At) + leads.Into(pool, turn, flame.RingToCome, _ => true).Way - straight;
            if (round > ReachesATurnWithin && round < longer + LateByATurnAtMost && !HasPassed(task, flame, turn) && TfvFlameLeads.IsFree(flame.At, turn, null)) return turn;
        }
        return null;
    }

    private bool HasPassed(FlameTask task, TfvFlame flame, Vector2 turn)
    {
        for (var i = 0; i < task.By.Count; i++)
            if (Vector2.Distance(flame.At, task.By[i]) < ReachesATurnWithin + 0.3f) passed[flame] = i;
        return passed.TryGetValue(flame, out var last) && task.By.ToList().IndexOf(turn) <= last;
    }

    private Vector2? LongWay(PartyRole role, TfvPuddle pool, TfvFlame flame, float longer)
    {
        var straight = leads.Into(pool, flame.At, flame.RingToCome, _ => true).Way;
        var clear = DragsNoneInto(role, flame, TfvPuddle.Of(TfvColour.Dark), ClearFor(role, flame));
        var best = (Vector2?)null;
        var least = float.PositiveInfinity;
        for (var x = -18f; x <= 18f; x += 3f)
        for (var z = -13f; z <= 13f; z += 2.6f)
        {
            var turn = new Vector2(x, z);
            var there = Vector2.Distance(turn, flame.At);
            if (there < 1.5f || !TfvFlameLeads.IsFree(flame.At, turn, null) || MeetsAnother(flame, turn)) continue;
            var over = there + leads.Into(pool, turn, flame.RingToCome, _ => true).Way - straight - longer;
            if (LeadRoundBy(turn, flame, clear) is not { } stand) continue;
            var costs = (over < 0f ? -2f * over : over) + 0.4f * Vector2.Distance(stand, At(role)) + (IsInTheWay(turn, flame) ? CostsAnother : 0f);
            if (costs < least) (best, least) = (turn, costs);
        }
        return best;
    }

    private bool IsInTheWay(Vector2 turn, params TfvFlame[] own) =>
        fight.Flames.Up.Any(other => !own.Contains(other) && goesTo.TryGetValue(other, out var pool) && TfvFlameLeads.Off(turn, other.At, pool.At) < KeepsOutOfTheWayBy);

    private bool MeetsAnother(TfvFlame flame, Vector2 turn) =>
        fight.Flames.Up.Any(other => other != flame && TfvFlameLeads.Off(other.At, flame.At, turn) < KeepsApartFromTheRest);

    private Vector2 ToMeet(PartyRole role, FlameTask task, TfvFlame own, IReadOnlyList<TfvFlame> group)
    {
        var other = group.Where(flame => flame != own).MinBy(flame => Vector2.Distance(flame.At, own.At))!;
        var apart = Vector2.Distance(own.At, other.At);
        var meets = other.Owner is null
            ? Vector2.Distance(own.At, task.MeetsAt) < TurnsBackToAnUnhitOneWithin ? other.At : task.MeetsAt
            : apart < MeetsHalfwayWithin ? (own.At + other.At) / 2f
            : (Human is { } human && other.Owner == fight.World.Party.Get(human)) ? WhereItWillPass(own.At, other) : task.MeetsAt;
        return leads.To(meets, own.At, RingOnceTheyMeet(own, group), spot => GetsThere(role, spot, own) && ClearOfTheRest(spot, role, group)).Stand ?? KeepsAhead(role, own, 2f);
    }

    private static float RingOnceTheyMeet(TfvFlame own, IReadOnlyList<TfvFlame> group) =>
        TfvFlame.RingOf(Math.Min(TfvFlames.Largest, group.Where(flame => Vector2.Distance(flame.At, own.At) < MeetsHalfwayWithin).Sum(flame => Math.Max(flame.Size, flame.Becomes))));

    private bool ClearOfTheRest(Vector2 spot, PartyRole role, IReadOnlyList<TfvFlame> group) =>
        fight.Flames.Up.All(flame => Vector2.Distance(flame.At, spot) > flame.RingToCome + (group.Contains(flame) ? 1.2f : KeepsClearOfARing)
            && OffItsWay(flame, spot, role) > flame.RingToCome + (group.Contains(flame) ? PassesARingBy : 1f));

    private static Vector2 WhereItWillPass(Vector2 from, TfvFlame other)
    {
        var to = other.Owner!.Position.Flat() - other.At;
        var apart = other.At - from;
        if (to.LengthSquared() < 0.01f) return other.At;
        var way = Vector2.Normalize(to);
        var closing = -Vector2.Dot(way, apart);
        if (closing < 0.5f) return other.At;
        var meets = apart.LengthSquared() / (2f * closing);
        return other.At + way * MathF.Min(meets, to.Length());
    }

    private Vector2 DrawsTogether(PartyRole role, TfvFlame one, TfvFlame other)
    {
        var at = At(role);
        var ring = MathF.Max(one.RingToCome, other.RingToCome);
        var best = at;
        var least = float.PositiveInfinity;
        for (var x = -18.5f; x <= 18.5f; x += 1.85f)
        for (var z = -13.5f; z <= 13.5f; z += 1.8f)
        {
            var spot = new Vector2(x, z);
            if (IsInACorner(spot, 4f) || !LeavesTheOtherColour(role, spot) || !ClearOfTheRest(spot, role, [one, other]) || !GetsThere(role, spot, one) || !GetsThere(role, spot, other)) continue;
            var (after, meets) = MeetsAfter(one.At, other.At, spot, ring);
            var takes = after + 0.25f * Vector2.Distance(spot, at) + (IsInTheWay(meets, one, other) ? CostsAnother : 0f) + (IsInACorner(spot, 6f) ? CostsAnother : 0f);
            if (takes < least && (DragsInto(TfvPuddle.All, role, spot, one) || DragsInto(TfvPuddle.All, role, spot, other))) takes += IntoAPool;
            if (takes < least) (best, least) = (spot, takes);
        }
        return best;
    }

    private static (float After, Vector2 At) MeetsAfter(Vector2 one, Vector2 other, Vector2 stands, float ring)
    {
        const float step = 0.5f;
        var (from, second) = (one, other);
        var after = 0f;
        var tooNear = false;
        for (; after < 9f && !tooNear && Vector2.Distance(one, other) >= 2.6f; after += step)
        {
            tooNear = MathF.Min(Vector2.Distance(one, stands), Vector2.Distance(other, stands)) < ring + 1f;
            one += Vector2.Normalize(stands - one) * (FlamesWalkAt * step);
            other += Vector2.Normalize(stands - other) * (FlamesWalkAt * step);
        }
        var past = TfvFlameLeads.IsFree(from, one, null) && TfvFlameLeads.IsFree(second, other, null) ? 0f : IntoAPool;
        return (past + (tooNear ? 30f - after + Vector2.Distance(one, other) : Vector2.Distance(one, other) < 2.6f ? after : 20f + Vector2.Distance(one, other)), (one + other) / 2f);
    }
}
