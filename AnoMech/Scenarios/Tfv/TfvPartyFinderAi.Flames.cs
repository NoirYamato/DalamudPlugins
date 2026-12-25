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
    }

    private const float FlamesFrom = 355f, FlamesUntil = 396.5f;
    private const float BetweenBursts = 5.25f, LooksAtTheFlamesEvery = 0.2f, FlamesWalkAt = 2f;
    private const float KeepsApartFromTheRest = 5f, ReachesATurnWithin = 0.8f, MeetsHalfwayWithin = 12f, TurnsBackToAnUnhitOneWithin = 3f;
    private const float KeepsOutOfTheWayBy = 9f, PassesARingBy = 0.7f, KeepsClearOfARing = 1.3f, StandsClearOfARing = 2.5f, LooksAhead = 3f;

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
        new([new(NorthWest, T, 365.4f, new(-8.1f, 8.5f)), new(SouthWest, M, 365.4f, new(-8.1f, -9.5f))], new(-12.8f, 0f), TfvPuddle.LightWest),
        new([new(NorthEast, R, 366.7f, new(-1f, 9f)), new(SouthEast, R, 371.4f, new(-1f, 9f))], default, TfvPuddle.LightWest),
    ];

    private static readonly IReadOnlyList<FlameTask> TripleMerge =
    [
        new([new(SouthEast, H, 365.4f, new(19f, 0f))], default, TfvPuddle.LightEast),
        new([new(NorthEast, H, 369f, new(17.7f, 13.6f))], default, TfvPuddle.LightEast),
        new([new(SouthWest, M, 365.4f, new(-8f, -9.5f)), new(Centre, T, 365.7f, new(-18.5f, 0.5f)), new(NorthWest, R, 367.6f, new(-7f, 10f))], new(-12.6f, 0f),
            TfvPuddle.LightMiddle, TfvPuddle.LightNorth),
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
        walker.Rings = () => fight.Flames.CanBeHit ? fight.Flames.Up.Select(flame => (flame.At, flame.Ring)) : [];
        fight.Flames.BotsHit = HitsNow;
        walker.Go(FlamesUntil, role => fight.Flames.Up.Count == 0 ? Together(new(0f, 0.5f))(role) : null);
        EveryoneTakes(_ => fight.Flames.Up.Count == 0 ? TfvPuddle.LightMiddle : null, 392.8f, 397f);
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
        foreach (var task in Tasks)
        {
            var up = task.Hits.Select(hit => fight.Flames.From(hit.Home)).OfType<TfvFlame>().Where(flame => flame.IsUp).Distinct().ToList();
            if (up.Count == 0) continue;
            var arrives = up.Count > 1 ? fight.Now + Vector2.Distance(up[0].At, up[1].At) / FlamesWalkAt / 2f + AMergedOneTakesAfter
                : up[0].Size < 3 ? fight.Now + WayLeft(task, up[0]) / FlamesWalkAt : float.NegativeInfinity;
            var early = bursts + BetweenBursts - arrives;
            if (arrives > 0f) bursts = MathF.Max(arrives, bursts + BetweenBursts);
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
            }
        }
        foreach (var role in PartySeats.Light.Roles)
            if (!leading.Contains(role)) stands[role] = OutOfTheWay(NextHit(role)?.From ?? At(role), role);
    }

    private Hit? NextHit(PartyRole role) =>
        PlannedHits(role).FirstOrDefault(hit => fight.Flames.CameUpAt(hit.Home) is { IsUp: true, Owner: null });

    private Func<Vector2, bool> ClearFor(PartyRole role, TfvFlame? own) => spot => (own is null || GetsThere(role, spot, own)) &&
        fight.Flames.Up.All(flame => flame == own || Vector2.Distance(flame.At, spot) > flame.Ring + KeepsClearOfARing && OffItsWay(flame, spot, role) > flame.Ring + 1f);

    private bool GetsThere(PartyRole role, Vector2 spot, TfvFlame flame)
    {
        const float step = 0.1f;
        var (at, follows) = (At(role), flame.At);
        var nearest = MathF.Min(flame.Ring + PassesARingBy, Vector2.Distance(at, follows) - 0.2f);
        for (var now = fight.Now; Vector2.Distance(at, spot) > AiManager.RunSpeed * step; now += step)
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
            Vector2.Distance(flame.At, spot) > flame.Ring + StandsClearOfARing && OffItsWay(flame, spot, role) > flame.Ring + KeepsClearOfARing);
        if (IsFine(want)) return want;
        return NearestSpot(want, role, IsFine) ?? want;
    }

    private Vector2 KeepsAhead(PartyRole role, TfvFlame flame, float by)
    {
        bool IsFine(Vector2 spot) => Vector2.Distance(flame.At, spot) > flame.Ring + by && LeavesTheOtherColour(role, spot) && ClearFor(role, flame)(spot);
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
            var from = flame.Owner?.Position.Flat() ?? flame.At;
            pool = task.BurstsIn.Where(one => !flame.StandsIn.Contains(one)).MinBy(one =>
            {
                var lead = leads.Into(one, flame.At, flame.Ring, _ => true);
                var walks = Vector2.Distance(from, lead.Stand ?? one.At) / AiManager.RunSpeed;
                return MathF.Max(lead.Way / FlamesWalkAt, walks) + walks * 2f;
            }) ?? TfvPuddle.LightMiddle;
            if (flame.Owner is not null) goesTo[flame] = pool;
        }
        return leads.Into(pool, flame.At, flame.Ring, role is { } leader ? ClearFor(leader, flame) : _ => true);
    }

    private Vector2? GoesTheLongWay(PartyRole role, FlameTask task, TfvFlame flame, float early)
    {
        if (goesTo.TryGetValue(flame, out var pool) is false) return null;
        if (goesRoundBy.TryGetValue(flame, out var turn) && (Vector2.Distance(turn, flame.At) < ReachesATurnWithin || !TfvFlameLeads.IsFree(flame.At, turn, null))) goesRoundBy.Remove(flame);
        if (!goesRoundBy.TryGetValue(flame, out turn))
        {
            if ((PlannedTurn(task, pool!, flame, early * FlamesWalkAt) ?? LongWay(role, pool!, flame, early * FlamesWalkAt)) is not { } longWay) return null;
            goesRoundBy[flame] = turn = longWay;
        }
        return leads.To(turn, flame.At, flame.Ring, ClearFor(role, flame)).Stand;
    }

    private const float LateByATurnAtMost = 4f, AMergedOneTakesAfter = 5f;

    private Vector2? PlannedTurn(FlameTask task, TfvPuddle pool, TfvFlame flame, float longer)
    {
        var straight = leads.Into(pool, flame.At, flame.Ring, _ => true).Way;
        foreach (var turn in task.By)
        {
            var round = Vector2.Distance(turn, flame.At) + leads.Into(pool, turn, flame.Ring, _ => true).Way - straight;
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
        var straight = leads.Into(pool, flame.At, flame.Ring, _ => true).Way;
        var best = (Vector2?)null;
        var least = float.PositiveInfinity;
        for (var x = -18f; x <= 18f; x += 3f)
        for (var z = -13f; z <= 13f; z += 2.6f)
        {
            var turn = new Vector2(x, z);
            var there = Vector2.Distance(turn, flame.At);
            if (there < 1.5f || !TfvFlameLeads.IsFree(flame.At, turn, null) || MeetsAnother(flame, turn)) continue;
            var over = there + leads.Into(pool, turn, flame.Ring, _ => true).Way - straight - longer;
            if (leads.To(turn, flame.At, flame.Ring, ClearFor(role, flame)).Stand is not { } stand) continue;
            var costs = (over < 0f ? -2f * over : over) + 0.4f * Vector2.Distance(stand, At(role)) + (IsInTheWay(flame, turn) ? 12f : 0f);
            if (costs < least) (best, least) = (turn, costs);
        }
        return best;
    }

    private bool IsInTheWay(TfvFlame flame, Vector2 turn) =>
        fight.Flames.Up.Any(other => other != flame && goesTo.TryGetValue(other, out var pool) && TfvFlameLeads.Off(turn, other.At, pool.At) < KeepsOutOfTheWayBy);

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
        return leads.To(meets, own.At, own.Ring, spot => GetsThere(role, spot, own) && ClearOfTheRest(spot, role, group)).Stand ?? KeepsAhead(role, own, 2f);
    }

    private bool ClearOfTheRest(Vector2 spot, PartyRole role, IReadOnlyList<TfvFlame> group) =>
        fight.Flames.Up.All(flame => Vector2.Distance(flame.At, spot) > flame.Ring + (group.Contains(flame) ? 1.2f : KeepsClearOfARing)
            && (group.Contains(flame) || OffItsWay(flame, spot, role) > flame.Ring + 1f));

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
        var ring = MathF.Max(one.Ring, other.Ring);
        var best = at;
        var least = float.PositiveInfinity;
        for (var x = -18.5f; x <= 18.5f; x += 1.85f)
        for (var z = -13.5f; z <= 13.5f; z += 1.8f)
        {
            var spot = new Vector2(x, z);
            if (!LeavesTheOtherColour(role, spot) || !ClearOfTheRest(spot, role, [one, other]) || !GetsThere(role, spot, one) || !GetsThere(role, spot, other)) continue;
            var takes = MeetsAfter(one.At, other.At, spot, ring) + 0.25f * Vector2.Distance(spot, at);
            if (takes < least) (best, least) = (spot, takes);
        }
        return best;
    }

    private static float MeetsAfter(Vector2 one, Vector2 other, Vector2 stands, float ring)
    {
        const float step = 0.5f;
        var (from, second) = (one, other);
        for (var after = 0f; after < 9f; after += step)
        {
            if (Vector2.Distance(one, other) < 2.6f) return after + (Walks(from, one) && Walks(second, other) ? 0f : 40f);
            if (MathF.Min(Vector2.Distance(one, stands), Vector2.Distance(other, stands)) < ring + 1f) return 30f - after + Vector2.Distance(one, other);
            one += Vector2.Normalize(stands - one) * (FlamesWalkAt * step);
            other += Vector2.Normalize(stands - other) * (FlamesWalkAt * step);
        }
        return 20f + Vector2.Distance(one, other);

        static bool Walks(Vector2 from, Vector2 to) => TfvFlameLeads.IsFree(from, to, null);
    }
}
