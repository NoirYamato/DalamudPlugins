using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;

namespace AnoMech.Core.Game.Ai;

// What a fight asks of the bots' walks. MustNotMeet: a touch between the two now would hand something on, so a walk keeps
// them Clearance apart, a bot from a bot, and HumanClearance from a guess of the human, more since the human can set off
// at any moment; Contact is the touch itself. Hazards, read as each walk is planned, are where nobody may stand when.
// KeepsApartOnceApart: a walk that sets off nearer such a seat than the clearance, as a pair does once it has passed,
// owes it the clearance again once it has drawn that far apart, rather than only not coming nearer than it set off; for
// a fight where what the two carry changes on the way, so that a touch later hands on what a touch now would not.
public sealed record ContactRules(
    string Name,
    Func<SimCharacter, SimCharacter, bool> MustNotMeet,
    float Clearance,
    float HumanClearance,
    float Contact,
    float ArenaRadius,
    Func<IReadOnlyList<TrafficHazard>> Hazards)
{
    public bool KeepsApartOnceApart { get; init; }
}

// Where a bot must not stand from From to Until on the run's clock, but the seats it Spares. Depth is how far inside it a
// point lies, zero or less outside.
public sealed record TrafficHazard(float From, float Until, Func<Vector2, float> Depth, IReadOnlyCollection<PartyRole>? Spares = null)
{
    public bool Spare(PartyRole seat) => Spares?.Contains(seat) == true;

    public static TrafficHazard Circle(Vector2 centre, float radius, float from, float until, IReadOnlyCollection<PartyRole>? spares = null)
        => new(from, until, point => radius - Vector2.Distance(point, centre), spares);

    // Within `halfWidth` of the line from `start` through `through`, ahead of `start`; behind it, within `halfWidth` of
    // `start` itself.
    public static TrafficHazard Strip(Vector2 start, Vector2 through, float halfWidth, float from, float until, IReadOnlyCollection<PartyRole>? spares = null)
    {
        var along = through - start;
        var heading = along.LengthSquared() < 1e-6f ? Vector2.UnitY : Vector2.Normalize(along);
        return new(from, until, point =>
        {
            var offset = point - start;
            var ahead = Vector2.Dot(offset, heading);
            return halfWidth - (ahead <= 0f ? offset.Length() : (offset - ahead * heading).Length());
        }, spares);
    }

    // Within `reach` of `apex` and `halfAngle` radians either side of `heading`.
    public static TrafficHazard Cone(Vector2 apex, Vector2 heading, float halfAngle, float reach, float from, float until, IReadOnlyCollection<PartyRole>? spares = null)
    {
        var facing = heading.LengthSquared() < 1e-6f ? Vector2.UnitY : Vector2.Normalize(heading);
        return new(from, until, point =>
        {
            var offset = point - apex;
            var distance = offset.Length();
            if (distance < 1e-4f) return 0f;
            var angle = MathF.Acos(Math.Clamp(Vector2.Dot(offset / distance, facing), -1f, 1f));
            var sideways = angle - halfAngle >= MathF.PI / 2f ? -distance : distance * MathF.Sin(halfAngle - angle);
            return MathF.Min(reach - distance, sideways);
        }, spares);
    }
}

public enum TrafficMoveKind { Order, Follow, StepAside, StepBack }

// One walk the planner gave a seat: when, when it leaves and arrives, by way of what, and how far short of the room it
// owes everyone it fell.
public sealed record TrafficMove(PartyRole Seat, float At, float Departs, float Arrives, IReadOnlyList<Vector2> Via, bool Sprint, TrafficMoveKind Kind,
    float Shortfall);

// Walks the bots between their spots without letting two that must not meet come near each other. Each order is planned
// when it is given, from where all eight stand, against what everyone else is about to do: the other bots' routes and the
// human's likely walks (the .Human part). A bot takes the straight walk when it keeps clear of everyone it must not meet
// and out of every live hazard, else the earliest clear wait, lane or corner, walking or sprinting. A departure it defers
// carries its seat's order version and does nothing once a newer order has been sent to that seat, which AiManager's
// deferred MoveTo can't. The player's seat under the debug driver is planned as a bot.
public sealed partial class ContactTraffic(SimWorld world, ContactRules rules)
{
    // Lane: points the walk may go by before its destination; KeepsToItsLane: it always does, so its last leg is the
    // lane's, reached straight or by one corner. Follows: it walks onto that seat, re-aimed every tick at a point half the
    // contact short of its centre, until its next order. Either seat of a pass (PassesWith, or Follows) may meet the other,
    // and from the order on each keeps clear of whoever the other must not meet.
    public readonly record struct Order(Vector2 Destination, float Jitter = 0.3f, IReadOnlyList<Vector2>? Lane = null, bool KeepsToItsLane = false,
        bool Sprint = false, PartyRole? Follows = null, PartyRole? PassesWith = null);

    private const int Seats = 8;
    private const float RunSpeed = 6.5f, SprintSpeed = AiManager.SprintSpeed;
    private const float SampleSeconds = 0.05f;
    private const float OffPlanDrift = 1f;
    private const float HoldsItsSpotAhead = 1.5f;
    private const float FollowLooksAhead = 0.1f;
    private const float FollowSettles = 0.05f;

    // Seconds a route may arrive later and still be preferred: walking over sprinting, a straight walk or the order's
    // lane over a corner of the planner's own, and an order's lane over any other corner.
    private const float SprintPenalty = 1.5f, CornerPenalty = 1f, OffLanePenalty = 4f;
    private const int MostRoutesTried = 400;
    private const float MayArriveLateBy = 1.5f;
    private static readonly float[] CornerRadii = [3f, 6f, 9f, 11.5f, 14f, 16.5f, 18.5f];
    private const float CornersWithinTheRimBy = 1.5f;
    private const float CornerStepDegrees = 15f;
    private static readonly float[] Waits = [0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f, 1.3f, 1.6f, 2f, 2.5f, 3f, 4f];

    private readonly Path[]?[] plans = new Path[]?[Seats];
    private readonly Order?[] ordered = new Order?[Seats];
    private readonly Vector2?[] homes = new Vector2?[Seats];
    private readonly float[] deadlines = new float[Seats];
    private readonly int[] versions = new int[Seats];
    private readonly int[] ordersGiven = new int[Seats], warnedOnOrder = Enumerable.Repeat(-1, Seats).ToArray();
    private readonly int?[] follows = new int?[Seats];
    private readonly int?[] passesWith = new int?[Seats];
    private readonly bool[,] apart = new bool[Seats, Seats];
    private readonly HashSet<int> pending = [];
    private readonly List<(float Decision, HashSet<PartyRole> Seats)> holds = [];
    private readonly List<(float From, float Until, Func<PartyRole, bool> Stands)> plants = [];
    private readonly List<TrafficMove> moves = [];
    private IReadOnlyList<TrafficHazard> hazards = [];
    private ContactRules rules = rules;
    private bool stoodDown;
    private float now;

    // Every walk given so far, in order.
    internal IReadOnlyList<TrafficMove> Moves => moves;

    // A fight in parts goes on under the next part's rules with the same walks: the bots' routes, departures and
    // follows, the guesses of the human and the holds carry over, and whatever is planned or checked from now on keeps
    // to `next`.
    public void GoesOnUnder(ContactRules next) => rules = next;

    // Still due to leave, or walking its order.
    public bool IsOnItsWay(PartyRole seat)
        => follows[(int)seat] is not null || plans[(int)seat] is { } plan && plan.Max(path => path.Arrival) > world.Events.Elapsed;

    // Where its order in hand takes it, as jittered.
    public Vector2? Destination(PartyRole seat) => homes[(int)seat];

    // From HoldsItsSpotAhead before `decision` until then the seats named keep their spots: no step aside starts. A walk
    // under way and every order the strat sends still go.
    public void Hold(float decision, IEnumerable<PartyRole> seats) => holds.Add((decision, seats.ToHashSet()));

    // From `from` until `until` a bot that `stands` names, at rest on its spot, stays planted there as a line the human
    // walks to: no step aside from the human starts, and the human may walk into it. Every order the strat sends still goes.
    public void Plant(float from, float until, Func<PartyRole, bool> stands) => plants.Add((from, until, stands));

    private bool IsPlanted(int role) => plants.Any(plant => now >= plant.From && now <= plant.Until && plant.Stands((PartyRole)role));

    // Every pending departure, lane leg, step back and follow does nothing from now on, and the watch ends until the next
    // order.
    public void StandDown()
    {
        stoodDown = true;
        for (var r = 0; r < Seats; r++)
        {
            versions[r]++;
            follows[r] = null;
            passesWith[r] = null;
        }
    }

    public void Send(IReadOnlyDictionary<PartyRole, Order> orders, float deadline)
    {
        stoodDown = false;
        Observe();
        var batch = new List<int>();
        for (var r = 0; r < Seats; r++)
        {
            if (!orders.TryGetValue((PartyRole)r, out var order) || !Alive(r)) continue;
            if (IsHuman(r))
            {
                passesWith[r] = (int?)(order.Follows ?? order.PassesWith);
                TheHumanIsSentTo(order.Destination);
                continue;
            }
            var follow = (int?)order.Follows;
            ordered[r] = order with { Destination = follow is null ? Jittered(order.Destination, order.Jitter) : order.Destination };
            homes[r] = ordered[r]!.Value.Destination;
            deadlines[r] = deadline;
            follows[r] = null;
            passesWith[r] = follow ?? (int?)order.PassesWith;
            steppedAsideRound[r] = null;
            ordersGiven[r]++;
            batch.Add(r);
        }
        KeepApartWhomTheyMustNotMeet();
        foreach (var role in InTheHumansWay(except: batch))
            GetOutOfTheHumansWay(role);

        // Farthest first, each against the routes planned before it: a seat of the batch not planned yet is left out, and
        // plans its own way round them. A route that falls short against the batch as planned, which a seat planned after
        // it could not plan clear of, is planned once more; the clearance between two routes is the same from either, so
        // whoever is clear of it stays so. One still short has the bots on their way that it falls short of plan theirs
        // once more round it, since they planned before its spot was known, and is planned once more itself. Each seat is
        // then sent its route, once.
        var inOrder = batch.OrderByDescending(r => Vector2.Distance(Position(r), ordered[r]!.Value.Destination)).ToList();
        pending.UnionWith(batch);
        foreach (var role in inOrder)
        {
            pending.Remove(role);
            if (ordered[role]!.Value.Follows is { } partner) Follow(role, (int)partner);
            else plans[role] = [SearchRoutes(role, ordered[role]!.Value, deadline).Route];
        }
        foreach (var role in inOrder.Where(r => ordered[r]!.Value.Follows is null))
        {
            var order = ordered[role]!.Value;
            var route = plans[role]![0];
            var shortfall = Shortfall(role, route);
            if (shortfall > 0f) (route, shortfall) = TheLessShort((route, shortfall), SearchRoutes(role, order, deadline));
            if (shortfall > 0f)
            {
                plans[role] = [route];
                if (WalkersMakeWayFor(role, route, batch))
                    (route, shortfall) = TheLessShort((route, Shortfall(role, route)), SearchRoutes(role, order, deadline));
            }
            if (shortfall > 0f) WarnOncePerOrder(role, $"has no clear way to ({order.Destination.X:F1},{order.Destination.Y:F1}); {shortfall:F2} y short");
            Go(role, route, TrafficMoveKind.Order, shortfall);
        }
    }

    private static (Path Route, float Shortfall) TheLessShort((Path Route, float Shortfall) a, (Path Route, float Shortfall) b) => b.Shortfall < a.Shortfall ? b : a;

    // Each bot still on its way that `route` falls short of plans its walk once more, round the routes planned now, where it
    // finds a clear one.
    private bool WalkersMakeWayFor(int role, Path route, IReadOnlyCollection<int> batch)
    {
        var madeWay = false;
        foreach (var q in WhomItFallsShortOf(role, route).ToList())
        {
            if (batch.Contains(q) || IsHuman(q) || follows[q] is not null || steppedAsideRound[q] is not null || ordered[q] is not { } order) continue;
            var walk = plans[q]![0];
            if (walk.Arrival <= now) continue;
            var (way, shortfall) = SearchRoutes(q, order, MathF.Max(deadlines[q], walk.Arrival));
            if (shortfall > 0f) continue;
            Go(q, way, TrafficMoveKind.Order, 0f);
            madeWay = true;
        }
        return madeWay;
    }

    private IEnumerable<int> WhomItFallsShortOf(int role, Path route)
    {
        var others = Enumerable.Range(0, Seats)
                               .Where(q => q != role && Alive(q) && !pending.Contains(q) && plans[q] is not null && apart[role, q] && !PassTheirs(role, q));
        foreach (var q in others)
        {
            var required = ClearanceOwed(route, q, strict: false);
            var end = MathF.Max(route.Arrival, plans[q]!.Max(p => p.Arrival)) + SampleSeconds;
            for (var t = now; t <= end; t += SampleSeconds)
            {
                if (DistanceTo(route.At(t), plans[q]!, t) >= required) continue;
                yield return q;
                break;
            }
        }
    }

    // Re-aims every follow at its seat, walking on or waiting where it stands as WalksOnOrWaits picks. From the strat's
    // Tick. A follower whose seat has died stops where it is, planned standing there, and the bots on their way that this
    // falls short of plan theirs once more round it, since they were planned round its walk.
    public void Tick()
    {
        if (stoodDown || follows.All(partner => partner is null)) return;
        now = world.Events.Elapsed;
        KeepApartWhomTheyMustNotMeet();
        for (var r = 0; r < Seats; r++)
        {
            if (follows[r] is not { } partner) continue;
            var member = world.Party.Get(r);
            if (!Alive(r) || !Alive(partner))
            {
                follows[r] = null;
                member?.StopMoving();
                if (!Alive(r)) continue;
                Observe();
                var stands = Path.Standing(Position(r), now);
                plans[r] = [stands];
                WalkersMakeWayFor(r, stands, []);
                continue;
            }
            var at = Position(r);
            var aim = FollowAim(at, Position(partner));
            if (Vector2.Distance(at, aim) <= FollowSettles)
            {
                if (member!.MoveDestination is not null) member.StopMoving();
                plans[r] = [Path.Standing(at, now)];
                continue;
            }
            var way = WalksOnOrWaits(r, partner, aim);
            if (way.Legs.Length == 0) member!.StopMoving();
            else member!.MoveTo(new Vector3(aim.X, 0f, aim.Y), RunSpeed);
            plans[r] = [way];
        }
    }

    private void Follow(int role, int partner)
    {
        var aim = FollowAim(Position(role), PlannedEnd(partner));
        Go(role, WalksOnOrWaits(role, partner, aim), TrafficMoveKind.Follow, 0f);
        follows[role] = partner;
    }

    // A follower walks on toward `aim` while its next step comes within the clearance of no seat it must not meet and the
    // walk keeps the room it owes every bot's plan. Else it waits where it stands while that keeps the room it owes them:
    // a bot planned while it waited was planned round it waiting there, and one planned round its walk round it walking,
    // so setting off or stopping against their plans would put it in their way. Else it takes whichever of the two risks
    // the touch least (TheLeastRisky), warning when that falls short of the room. The human, whose walks nobody plans, is
    // the watch's.
    private Path WalksOnOrWaits(int role, int partner, Vector2 aim)
    {
        var at = Position(role);
        var walk = Path.Walk(at, now, now, [aim], RunSpeed);
        var waits = Path.Standing(at, now);
        var next = at + Vector2.Normalize(aim - at) * MathF.Min(RunSpeed * FollowLooksAhead, Vector2.Distance(at, aim));
        var closesIn = Enumerable.Range(0, Seats).Any(q => q != role && q != partner && Alive(q) && apart[role, q] && Vector2.Distance(next, Position(q)) < rules.Clearance
                                                           && Vector2.Distance(next, Position(q)) < Vector2.Distance(at, Position(q)));
        var walkFallsShort = ShortOfTheBotsPlans(role, walk);
        if (!closesIn && walkFallsShort <= 0f) return walk;
        var waitFallsShort = ShortOfTheBotsPlans(role, waits);
        if (waitFallsShort <= 0f) return waits;
        var (way, shortfall) = TheLeastRisky(role, (walk, walkFallsShort), (waits, waitFallsShort)) == 0 ? (walk, walkFallsShort) : (waits, waitFallsShort);
        if (shortfall > 0f) WarnOncePerOrder(role, $"can neither walk on nor wait clear of the bots it must not meet; {shortfall:F2} y short");
        return way;
    }

    // How far `way` falls short, at its worst, of the room the planner owes each bot it must not meet by that bot's plan,
    // sampled until both have arrived; zero when it keeps it.
    private float ShortOfTheBotsPlans(int role, Path way)
    {
        var worst = 0f;
        for (var q = 0; q < Seats; q++)
        {
            if (q == role || IsHuman(q) || !Alive(q) || pending.Contains(q) || plans[q] is not { } plan || !apart[role, q] || PassTheirs(role, q)) continue;
            var required = ClearanceOwed(way, q, strict: false);
            var end = MathF.Max(way.Arrival, plan.Max(p => p.Arrival)) + SampleSeconds;
            for (var t = now; t <= end; t += SampleSeconds)
                worst = MathF.Max(worst, required - DistanceTo(way.At(t), plan, t));
        }
        return worst;
    }

    private Vector2 FollowAim(Vector2 from, Vector2 partner)
    {
        var shortBy = rules.Contact / 2f;
        var away = from - partner;
        return away.Length() <= shortBy ? from : partner + Vector2.Normalize(away) * shortBy;
    }

    private Vector2 PlannedEnd(int role) => plans[role] is { } plan && !IsHuman(role) ? plan[0].Destination : Position(role);

    private Path BestRoute(int role, Order order, float deadline, out float shortfall)
    {
        (var route, shortfall) = SearchRoutes(role, order, deadline);
        if (shortfall > 0f) WarnOncePerOrder(role, $"has no clear way to ({order.Destination.X:F1},{order.Destination.Y:F1}); {shortfall:F2} y short");
        return route;
    }

    private Path? ClearRoute(int role, Order order, float deadline)
        => SearchRoutes(role, order, deadline) is ({ } route, <= 0f) ? route : null;

    // The earliest clear route by the deadline, else the earliest clear one a little after it, else the one that falls
    // least short of those that keep out of the touch of every bot it must not meet, else the least short: a sum of
    // shortfalls weighs a touch, which hands on or kills, like a shortfall from a clearance.
    private (Path Route, float Shortfall) SearchRoutes(int role, Order order, float deadline)
    {
        var from = Position(role);
        var to = order.Destination;
        float[] speeds = order.Sprint ? [SprintSpeed] : [RunSpeed, SprintSpeed];
        if (!order.KeepsToItsLane)
        {
            var straight = Path.Walk(from, now, now, [to], speeds[0]);
            if (straight.Arrival <= deadline && Shortfall(role, straight, giveUpAbove: 0f) <= 0f) return (straight, 0f);
        }

        var candidates = Shapes(from, order)
            .SelectMany(shape => Waits.SelectMany(wait => speeds.Select(speed =>
            {
                var arrival = now + wait + Length(from, shape.Via) / speed;
                return (shape.Via, Wait: wait, Speed: speed, Arrival: arrival,
                        Score: arrival + shape.Penalty + (speed > RunSpeed && !order.Sprint ? SprintPenalty : 0f));
            })))
            .OrderBy(c => c.Score)
            .ToList();
        Path? least = null, leastOutOfTheBotsTouch = null;
        var leastShortfall = float.MaxValue;
        var leastOutOfTheTouchShortfall = float.MaxValue;
        foreach (var c in candidates.Where(c => c.Arrival <= deadline).Take(MostRoutesTried))
        {
            var route = Path.Walk(from, now, now + c.Wait, c.Via, c.Speed);
            var shortfall = Shortfall(role, route, giveUpAbove: leastOutOfTheBotsTouch is null ? float.MaxValue : leastOutOfTheTouchShortfall);
            if (shortfall <= 0f) return (route, 0f);
            if (shortfall < leastShortfall) (least, leastShortfall) = (route, shortfall);
            if (shortfall < leastOutOfTheTouchShortfall && KeepsOutOfTheBotsTouch(role, route))
                (leastOutOfTheBotsTouch, leastOutOfTheTouchShortfall) = (route, shortfall);
        }
        if (leastOutOfTheBotsTouch is not null) (least, leastShortfall) = (leastOutOfTheBotsTouch, leastOutOfTheTouchShortfall);
        foreach (var c in candidates.Where(c => c.Arrival > deadline && c.Arrival <= deadline + MayArriveLateBy).Take(MostRoutesTried))
        {
            var route = Path.Walk(from, now, now + c.Wait, c.Via, c.Speed);
            if (Shortfall(role, route, giveUpAbove: 0f) <= 0f) return (route, 0f);
        }
        if (least is null)
        {
            var fastest = candidates.MinBy(c => c.Arrival);
            least = Path.Walk(from, now, now + fastest.Wait, fastest.Via, fastest.Speed);
            leastShortfall = Shortfall(role, least);
        }
        return (least, leastShortfall);
    }

    private readonly record struct Shape(Vector2[] Via, float Penalty);

    private IEnumerable<Shape> Shapes(Vector2 from, Order order)
    {
        var to = order.Destination;
        var lane = order.Lane ?? [];
        if (!order.KeepsToItsLane) yield return new Shape([to], 0f);
        if (lane.Count > 0) yield return new Shape([.. lane, to], 0f);
        var penalty = lane.Count > 0 && !order.KeepsToItsLane ? OffLanePenalty : CornerPenalty;
        foreach (var radius in CornerRadii.Where(radius => radius < rules.ArenaRadius - CornersWithinTheRimBy))
        for (var bearing = 0f; bearing < 360f; bearing += CornerStepDegrees)
            yield return new Shape(order.KeepsToItsLane ? [OnRing(bearing, radius), .. lane, to] : [OnRing(bearing, radius), to], penalty);
    }

    // How far a route falls short of the room it owes, summed over everyone it passes and every hazard: the clearance from
    // whoever it must not meet, and how deep it goes into a hazard while that is live. Two spots the strat puts closer
    // than the clearance only owe that gap, unless strict, and a pair already closer only owes not closing in; a seat
    // already in a live hazard only owes going no deeper. A human's stay is owed apart from its walks, so that where no
    // route clears the stay, one clear of the walks still counts for less. Hazards that go live after hazardsLiveBy are
    // left out. Stops counting once past giveUpAbove.
    private float Shortfall(int role, Path route, float giveUpAbove = float.MaxValue, bool strict = false, float hazardsLiveBy = float.PositiveInfinity)
    {
        var others = Enumerable.Range(0, Seats).Where(q => q != role && Alive(q) && !pending.Contains(q) && plans[q] is not null).ToList();
        var mustNotMeet = others.Where(q => apart[role, q] && !PassTheirs(role, q))
                                .Select(q => (Who: q, Required: ClearanceOwed(route, q, strict, walker: role),
                                              OnceApart: rules.KeepsApartOnceApart ? ClearanceOwed(route, q, strict, asItSetsOff: false, walker: role) : 0f,
                                              Walks: plans[q]!.Where(guess => !guess.StandsApart).ToArray(), Stays: plans[q]!.Where(guess => guess.StandsApart).ToArray()))
                                .ToList();
        var end = others.Select(q => plans[q]!.Max(p => p.Arrival)).Append(route.Arrival).Max() + SampleSeconds;

        var shortfall = new float[2 * Seats];
        var farthest = new float[2 * Seats];
        var total = 0f;
        void Owe(int q, float missing)
        {
            if (missing <= shortfall[q]) return;
            total += missing - shortfall[q];
            shortfall[q] = missing;
        }
        for (var t = now; t <= end && total <= giveUpAbove; t += SampleSeconds)
        {
            var at = route.At(t);
            foreach (var (q, required, onceApart, walks, stays) in mustNotMeet)
            {
                if (walks.Length > 0) Owe(q, Missing(q, required, onceApart, DistanceTo(at, walks, t)));
                if (stays.Length > 0) Owe(Seats + q, Missing(Seats + q, required, onceApart, DistanceTo(at, stays, t)));
            }
        }
        float Missing(int slot, float required, float onceApart, float apartBy)
        {
            if (!rules.KeepsApartOnceApart) return required - apartBy;
            farthest[slot] = MathF.Max(farthest[slot], apartBy);
            return MathF.Max(required, MathF.Min(onceApart, farthest[slot])) - apartBy;
        }
        foreach (var hazard in hazards.Where(hazard => !hazard.Spare((PartyRole)role) && hazard.Until >= now && hazard.From <= hazardsLiveBy))
        {
            if (total > giveUpAbove) break;
            total += HazardShortfall(route, hazard);
        }
        return total;
    }

    private bool KeepsOutOfTheBotsTouch(int role, Path route)
        => Enumerable.Range(0, Seats).All(q => q == role || IsHuman(q) || !Alive(q) || pending.Contains(q) || plans[q] is null || !apart[role, q] || PassTheirs(role, q)
                                               || ClosestApproach([route], plans[q]!) >= rules.Contact);

    private float HazardShortfall(Path route, TrafficHazard hazard)
    {
        var allowed = hazard.From <= now ? MathF.Max(0f, hazard.Depth(route.At(now))) : 0f;
        var until = MathF.Min(hazard.Until, MathF.Max(hazard.From, route.Arrival) + SampleSeconds);
        var deepest = 0f;
        for (var t = MathF.Max(now, hazard.From); t <= until; t += SampleSeconds)
            deepest = MathF.Max(deepest, hazard.Depth(route.At(t)) - allowed);
        return deepest;
    }

    // The gap the two are meant to end with is the nearest any guess of `other` ends to the route's end: a human that
    // stays ends where it stands, one that goes where it is sent. A human is owed at least keeping out of its touch by
    // half a yalm, so no route ends in it, and once it has stood still a second, the touch and a yalm. A step aside,
    // strict, owes the human no more than that on its way: it is a way out of a human already coming within its clearance,
    // which the spot it ends on keeps. A walker heading onto a planted seat it passes with, beside which the human stands,
    // owes the human only the touch and half a yalm: the line stands where it stands, and the human may stand in it. A
    // human farther off is owed its full clearance, as by any walk.
    private float ClearanceOwed(Path route, int other, bool strict, bool asItSetsOff = true, int? walker = null)
    {
        var human = IsHuman(other);
        var wanted = human ? rules.HumanClearance : rules.Clearance;
        if (human && walker is { } w && ordered[w] is { } order && (order.PassesWith ?? order.Follows) is { } partner && IsPlanted((int)partner)
            && Vector2.Distance(Position(other), Position((int)partner)) <= rules.HumanClearance + KeepsOutOfTheTouchBy)
            wanted = MathF.Min(wanted, rules.Contact + KeepsOutOfTheTouchBy);
        var already = asItSetsOff ? DistanceTo(route.At(now), plans[other]!, now) - 0.05f : float.MaxValue;
        var touch = TheHumanStandsStill ? StillHumanIsOwed : rules.Contact + KeepsOutOfTheTouchBy;
        if (strict && human) return MathF.Min(touch, already);
        var designed = strict ? wanted : plans[other]!.Min(guess => Vector2.Distance(route.Destination, guess.Destination)) - 0.05f;
        if (human) designed = MathF.Max(designed, touch);
        return MathF.Min(wanted, MathF.Min(designed, already));
    }

    private void Go(int role, Path route, TrafficMoveKind kind, float shortfall)
    {
        plans[role] = [route];
        var version = ++versions[role];
        if (kind != TrafficMoveKind.Follow) follows[role] = null;
        var member = world.Party.Get(role)!;
        var sprint = route.Legs.Length > 0 && route.Legs[0].Speed > RunSpeed;
        moves.Add(new TrafficMove((PartyRole)role, now, route.Legs.Length > 0 ? route.Legs[0].Depart : now, route.Arrival,
            route.Legs.Select(leg => leg.To).ToList(), sprint, kind, shortfall));
        DiagnosticLog.Info($"[{rules.Name}] {(PartyRole)role} {kind} at {now:F2}: leaves at {(route.Legs.Length > 0 ? route.Legs[0].Depart : now):F2} via "
                           + string.Join(" ", route.Legs.Select(l => $"({l.To.X:F1},{l.To.Y:F1})"))
                           + $"{(sprint ? " sprinting" : "")}, arriving {route.Arrival:F2}{(shortfall > 0f ? $", {shortfall:F2} y short" : "")}.");
        if (route.Legs.Length == 0 || route.Legs[0].Depart > now) member.StopMoving();
        for (var i = 0; i < route.Legs.Length; i++)
        {
            var (depart, to, speed) = route.Legs[i];
            var first = i == 0;
            void Walk()
            {
                if (versions[role] != version || !member.IsAlive()) return;
                if (first && speed > RunSpeed) (member as ISimPartyMember)?.UseAction(JobActions.Sprint);
                member.MoveTo(new Vector3(to.X, 0f, to.Y), speed);
            }
            if (depart <= now) Walk();
            else world.Events.Add(depart - now, Walk);
        }
    }

    // A bot that has strayed from its plan (a death, a knockback, a takeover) is replaced by where it stands; the human is
    // guessed again.
    private void Observe()
    {
        now = world.Events.Elapsed;
        hazards = rules.Hazards();
        for (var r = 0; r < Seats; r++)
        {
            if (!Alive(r)) continue;
            var at = Position(r);
            if (IsHuman(r)) GuessAgainIfTheHumanStrayed(at);
            else if (plans[r] is not { } fan || follows[r] is null && DistanceTo(at, fan, now) > OffPlanDrift)
                plans[r] = [Path.Standing(at, now)];
        }
        KeepApartWhomTheyMustNotMeet();
    }

    // The fight's rule, and for a pass each of its two keeps clear of whoever the other must not meet: what one hands on,
    // the other will hold.
    private void KeepApartWhomTheyMustNotMeet()
    {
        for (var a = 0; a < Seats; a++)
        for (var b = 0; b < Seats; b++)
            apart[a, b] = a != b && Alive(a) && Alive(b) && rules.MustNotMeet(world.Party.Get(a)!, world.Party.Get(b)!);
        for (var a = 0; a < Seats; a++)
        {
            if (passesWith[a] is not { } b || !Alive(a) || !Alive(b)) continue;
            for (var q = 0; q < Seats; q++)
            {
                if (q == a || q == b || !(apart[a, q] || apart[b, q])) continue;
                apart[a, q] = apart[q, a] = apart[b, q] = apart[q, b] = true;
            }
        }
    }

    private bool PassTheirs(int role, int with) => passesWith[role] == with || passesWith[with] == role;

    private void WarnOncePerOrder(int role, string problem)
    {
        if (warnedOnOrder[role] == ordersGiven[role]) return;
        warnedOnOrder[role] = ordersGiven[role];
        DiagnosticLog.Warn($"[{rules.Name}] {(PartyRole)role} {problem}.");
    }

    private float HoldsItsSpotFrom(int role) => TheDecisionThatHoldsItNext(role) - HoldsItsSpotAhead;

    private float TheDecisionThatHoldsItNext(int role)
        => holds.Where(hold => hold.Decision >= now && hold.Seats.Contains((PartyRole)role))
                .Select(hold => hold.Decision)
                .DefaultIfEmpty(float.PositiveInfinity)
                .Min();

    // AiManager's jitter, from the same stream.
    private Vector2 Jittered(Vector2 spot, float radius)
    {
        var rng = world.Stream("ai-jitter");
        var theta = rng.NextDouble() * 2.0 * Math.PI;
        var r = radius * MathF.Sqrt((float)rng.NextDouble());
        return spot + new Vector2(r * MathF.Cos((float)theta), r * MathF.Sin((float)theta));
    }

    private bool Alive(int role) => world.Party.Get(role).IsAlive();

    private Vector2 Position(int role)
    {
        var p = world.Party.Get(role)!.Position;
        return new Vector2(p.X, p.Z);
    }
}
