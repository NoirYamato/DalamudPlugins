using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Ai;

// The human is guessed, not planned. From a standstill it walks straight to its spot at run speed, up to a second late,
// or sprints there; once it has stood still a second, it may also stay. Once it is seen off that walk, it is guessed
// again from where it is, keeping its heading a while before it turns for its spot, which covers a curving walk; one
// walking before the strat has given it a spot keeps its heading a while. A human that leaves a spot it reached is
// heading for the next spot the strat gives it, whether or not its cue has come. A bot
// in the human's way steps aside to the nearest clear spot round its own spot, so repeated step-asides never walk it
// further off, and back once it can; one the planner has not sent anywhere yet takes the spot it stood on for its
// order, due at once.
public sealed partial class ContactTraffic
{
    private const float HumanLatestStart = 1f;
    private const int HumanStarts = 6;
    private static readonly float[] HumanKeepsItsHeadingFor = [0f, 0.3f, 0.6f, 0.9f, 1.2f];
    private const float HumanTurnsWithin = 0.6f;
    private const float HumanMoving = 1f, HumanSprinting = RunSpeed + 0.25f;
    private const float HumanOffItsWalk = 0.5f;
    private const float HumanSettlesWithin = 3f;
    private const float HumanStaysOnceStillFor = 1f;
    private const float SameSpot = 2f;
    private const float StepAsideClearance = 2.6f;
    private static readonly float[] StepAsideDistances = [1f, 1.5f, 2f, 2.6f, 3.2f, 4f, 5f];
    private const int StepAsideDirections = 16;
    private const float StepAsideWithinTheRimBy = 1f;
    private const float StepBackAfter = 0.3f, StepBackRetry = 0.5f;
    private const float KeepsOutOfTheTouchBy = 0.5f;

    private Vector2? humanDestination;
    private Vector2 humanSetOffFrom;
    private bool humanReachedIt;
    private readonly Queue<Vector2> humansNextSpots = new();
    private (float Time, Vector2 At)? humanSeen;
    private Vector2 humanVelocity;
    private float? humanStillSince;
    private float guessedPace;
    private readonly Vector2?[] steppedAsideRound = new Vector2?[Seats];

    // The player's seat while a human plays it; under the debug driver it is planned as a bot.
    private int? Human
        => world.Party.Player is { } player && player.IsAlive() && !world.Party.IsBotDriven(player) ? (int)world.Party.PlayerRole : null;

    private bool IsHuman(int role) => Human == role;

    private bool TheHumanStandsStill => humanStillSince is { } since && now - since >= HumanStaysOnceStillFor;

    // As the watch last saw it: a strat that hands a human the spot it stands on asks this.
    public bool TheHumanHasStoodStillFor(float seconds)
        => Human is not null && humanStillSince is { } since && world.Events.Elapsed - since >= seconds;

    // The spots the strat gives the human from here, in order, so a human who goes before its cue is still guessed right.
    public void ExpectTheHumanToVisit(IEnumerable<Vector2> spots)
    {
        humansNextSpots.Clear();
        ThenExpectTheHumanToVisit(spots);
    }

    // More spots after those already expected: a later part's first, for a human that leaves this part's last before that
    // part begins.
    public void ThenExpectTheHumanToVisit(IEnumerable<Vector2> spots)
    {
        foreach (var spot in spots) humansNextSpots.Enqueue(spot);
    }

    // The seat the human passes something with, before the strat sends it anywhere for that pass: the watch never steps it
    // aside from the human, and the two may meet.
    public void TheHumanPassesWith(PartyRole partner)
    {
        if (Human is { } human) passesWith[human] = (int)partner;
    }

    // Polled by the strat while the human may walk into a bot: a human off its guess, or one that has just taken its own
    // spot, is guessed again, and every bot whose route now comes within the clearance of it steps aside.
    public void KeepWatchingTheHuman()
    {
        if (stoodDown || Human is not { } human) return;
        var tookItsOwnSpot = NoteWhereTheHumanIs(human);
        if (!tookItsOwnSpot && KeepsToItsGuess(human, Position(human), world.Events.Elapsed)) return;
        Observe();
        foreach (var role in InTheHumansWay(except: []))
            GetOutOfTheHumansWay(role);
    }

    private void TheHumanIsSentTo(Vector2 destination)
    {
        var reached = humansNextSpots.ToList().FindIndex(spot => Vector2.Distance(spot, destination) < SameSpot);
        for (var i = 0; i <= reached; i++) humansNextSpots.Dequeue();
        HeadFor(destination);
    }

    private void HeadFor(Vector2 destination)
    {
        if (Human is not { } human) return;
        var from = Position(human);
        humanDestination = destination;
        humanSetOffFrom = from;
        humanReachedIt = Vector2.Distance(from, destination) <= OffPlanDrift;
        plans[human] = LikelyWalks(from, destination);
    }

    // A human that stops near its spot, having walked there, has taken its own spot instead: true as it does.
    private bool NoteWhereTheHumanIs(int human)
    {
        var t = world.Events.Elapsed;
        var at = Position(human);
        if (humanSeen is { } seen && t > seen.Time) humanVelocity = (at - seen.At) / (t - seen.Time);
        humanSeen = (t, at);
        humanStillSince = humanVelocity.Length() < HumanMoving ? humanStillSince ?? t : null;
        if (humanDestination is not { } destination || humanReachedIt) return false;
        if (Vector2.Distance(at, destination) <= OffPlanDrift)
        {
            humanReachedIt = true;
            return false;
        }
        if (humanVelocity.Length() >= HumanMoving || Vector2.Distance(at, destination) > HumanSettlesWithin
            || Vector2.Distance(at, humanSetOffFrom) <= OffPlanDrift)
            return false;
        humanDestination = at;
        humanReachedIt = true;
        StandsAt(human, at, t);
        return true;
    }

    // Off its guess, or changing pace: setting off, stopping, breaking into a sprint.
    private bool KeepsToItsGuess(int human, Vector2 at, float t)
        => plans[human] is { } guess && DistanceTo(at, guess, t) <= HumanOffItsWalk && PaceOf(humanVelocity) == guessedPace;

    private static float PaceOf(Vector2 velocity)
        => velocity.Length() < HumanMoving ? 0f : velocity.Length() > HumanSprinting ? SprintSpeed : RunSpeed;

    private void StandsAt(int human, Vector2 at, float since)
    {
        plans[human] = [Path.Standing(at, since)];
        guessedPace = 0f;
    }

    private void GuessAgainIfTheHumanStrayed(Vector2 at)
    {
        if (Human is not { } human || KeepsToItsGuess(human, at, now)) return;
        if (humanDestination is not { } destination)
        {
            if (PaceOf(humanVelocity) == 0f) StandsAt(human, at, now);
            else plans[human] = KeepsItsHeading(at);
            return;
        }
        if (humanReachedIt && Vector2.Distance(at, destination) > OffPlanDrift && humansNextSpots.TryDequeue(out var next))
        {
            DiagnosticLog.Info($"[{rules.Name}] The human left for ({next.X:F1},{next.Y:F1}) before its cue.");
            HeadFor(next);
            return;
        }
        if (Vector2.Distance(at, destination) <= OffPlanDrift) StandsAt(human, at, now);
        else plans[human] = LikelyWalks(at, destination);
    }

    // Standing, it may set off now or up to a second late, or sprint, and once it has stood a second it may stay. Walking,
    // it may keep its heading a while before turning for its spot.
    private Path[] LikelyWalks(Vector2 from, Vector2 to)
    {
        guessedPace = PaceOf(humanVelocity);
        if (guessedPace == 0f)
        {
            var leaving = Enumerable.Range(0, HumanStarts).Select(i => Path.Walk(from, now, now + HumanLatestStart * i / (HumanStarts - 1), [to], RunSpeed));
            return TheHumanStandsStill
                ? [Path.Walk(from, now, now, [to], SprintSpeed), .. leaving, Path.Staying(from, now)]
                : [Path.Walk(from, now, now, [to], SprintSpeed), .. leaving];
        }
        var heading = Vector2.Normalize(humanVelocity);
        var farthest = HumanTurnsWithin * Vector2.Distance(from, to);
        return HumanKeepsItsHeadingFor
               .Select(k => Path.Walk(from, now, now, k == 0f ? [to] : [from + heading * Math.Min(guessedPace * k, farthest), to], guessedPace))
               .ToArray();
    }

    // Walking before the strat has given it anywhere to go: it keeps its heading a while, and may stop anywhere along it.
    private Path[] KeepsItsHeading(Vector2 from)
    {
        guessedPace = PaceOf(humanVelocity);
        var heading = Vector2.Normalize(humanVelocity);
        return HumanKeepsItsHeadingFor.Select(k => Path.Walk(from, now, now, [from + heading * guessedPace * k], guessedPace)).ToArray();
    }

    // A human whose walks have all ended is in nobody's way unless it stands, from the first moment it does.
    private List<int> InTheHumansWay(IEnumerable<int> except)
    {
        if (Human is not { } human || plans[human] is not { } guess || guess.Max(p => p.Arrival) <= now && humanStillSince is null) return [];
        var skip = except.ToHashSet();
        return Enumerable.Range(0, Seats)
                         .Where(r => r != human && !skip.Contains(r) && Alive(r) && apart[r, human] && plans[r] is not null)
                         .Where(r => !PassTheirs(r, human) && ClosestApproach(plans[r]!, guess) < rules.Clearance)
                         .ToList();
    }

    // A bot on its way goes on round the human if it can, else stops and steps aside like one at rest, round where it
    // is, and carries on once it can. With neither clear, a walking bot keeps on its walk, takes the best way on or, unless
    // a decision holds it, stops where it is, as a step aside, whichever risks the touch least (TheLeastRisky). A bot
    // holding its spot for a decision, or planted, doesn't step aside: a planted one at rest stays put. A way on that arrives after the next
    // decision holding the bot is none: a way on may arrive a little later than the walk it replaces, so a bot planned
    // again each time the human steps into its guess would otherwise come later each time, past the decision its spot is
    // for.
    private void GetOutOfTheHumansWay(int role)
    {
        if (Human is not { } humanSeat) return;
        var plan = plans[role]![0];
        var following = follows[role] is not null;
        var walking = !following && steppedAsideRound[role] is null && plan.Arrival > now && ordered[role] is not null;
        var planted = !following && steppedAsideRound[role] is null && IsPlanted(role);
        if (planted && !walking) return;
        var decision = TheDecisionThatHoldsItNext(role);
        var onward = walking ? SearchRoutes(role, ordered[role]!.Value, MathF.Min(MathF.Max(deadlines[role], plan.Arrival), decision)) : default;
        var goesOnInTime = walking && onward.Route.Arrival <= decision;
        if (goesOnInTime && onward.Shortfall <= 0f)
        {
            Go(role, onward.Route, TrafficMoveKind.Order, 0f);
            return;
        }
        var round = steppedAsideRound[role] ?? (walking || following ? Position(role) : homes[role] ?? Position(role));
        var human = plans[humanSeat]!;
        var passed = MathF.Max(human.Max(p => p.Arrival), now);
        var holds = planted || passed + StepBackAfter >= HoldsItsSpotFrom(role);
        var aside = holds ? null : StepAsideSpots(role, round, human, passed)
                                   .Select(spot => ClearWalk(role, spot, hazardsLiveBy: passed + StepBackAfter))
                                   .FirstOrDefault(route => route is not null);
        if (aside is null && walking)
        {
            var stops = Path.Standing(Position(role), now);
            var ways = new List<(Path Route, float Shortfall)> { (plan, Shortfall(role, plan)) };
            if (goesOnInTime) ways.Add(onward);
            if (!holds) ways.Add((stops, Shortfall(role, stops)));
            var way = ways[TheLeastRisky(role, [.. ways])].Route;
            if (ReferenceEquals(way, onward.Route)) Go(role, onward.Route, TrafficMoveKind.Order, onward.Shortfall);
            else if (ReferenceEquals(way, stops)) aside = stops;
        }
        if (aside is null)
        {
            if (!holds) WarnOncePerOrder(role, "has nowhere to step aside from the human");
            return;
        }
        DiagnosticLog.Info($"[{rules.Name}] {(PartyRole)role} steps aside from the human to ({aside.Destination.X:F1},{aside.Destination.Y:F1}).");
        if (ordered[role] is null)
        {
            ordered[role] = new Order(round, Jitter: 0f);
            homes[role] = round;
            deadlines[role] = now;
        }
        steppedAsideRound[role] = round;
        Go(role, aside, TrafficMoveKind.StepAside, 0f);
        var version = versions[role];
        world.Events.Add(MathF.Min(passed + StepBackAfter, aside.Arrival + StepBackRetry) - now, () => StepBack(role, version));
    }

    // Which of its routes to take, by index: first those that keep out of the touch and half a yalm of every bot it must
    // not meet, then of those that keep so of the guess of the human, then the least short; one that doesn't keep out is
    // ranked by how far off it keeps. A bot's walk is as planned, while the human sees a walk coming and may wait for it.
    private int TheLeastRisky(int role, params (Path Route, float Shortfall)[] routes)
    {
        var risksTheTouch = rules.Contact + KeepsOutOfTheTouchBy;
        return routes.Select((route, i) => (Index: i, Bots: NearestItComes(role, route.Route, theHuman: false),
                         Human: NearestItComes(role, route.Route, theHuman: true), route.Shortfall))
                     .OrderBy(route => route.Bots < risksTheTouch)
                     .ThenBy(route => route.Bots < risksTheTouch ? -route.Bots : 0f)
                     .ThenBy(route => route.Human < risksTheTouch)
                     .ThenBy(route => route.Human < risksTheTouch ? -route.Human : route.Shortfall)
                     .First()
                     .Index;
    }

    // How near a route comes to the bots it must not meet, or to the guess of the human.
    private float NearestItComes(int role, Path route, bool theHuman)
        => Enumerable.Range(0, Seats)
                     .Where(q => q != role && IsHuman(q) == theHuman && Alive(q) && plans[q] is not null && apart[role, q] && !PassTheirs(role, q))
                     .Select(q => ClosestApproach([route], plans[q]!))
                     .DefaultIfEmpty(float.MaxValue)
                     .Min();

    // Until a new order comes, it keeps trying to get back to its spot, or onto the seat it follows, and goes back anyway
    // in time for a decision that holds it, or for a hazard that goes live where it stepped aside to (StepAsideSpots lets
    // it stand in one that goes live later): early enough to sprint the rest of its way there, which a bot that stepped
    // aside mid-walk may still have most of, and short of the human standing on its spot, by what a still human is owed;
    // the bots on their way that this way back falls short of plan theirs once more round it, as a batch's do. With no
    // decision ahead to hold it, it stops trying once its order is overdue and stays where it stepped.
    private void StepBack(int role, int version)
    {
        if (versions[role] != version || stoodDown || !Alive(role) || ordered[role] is not { } order) return;
        Observe();
        if (order.Follows is { } partner)
        {
            if (Alive((int)partner) && (Human is not { } human || ClosestApproach(Position(role), plans[human]!, now + 1f) >= StepAsideClearance
                                        || now + StepBackRetry >= HoldsItsSpotFrom(role)))
            {
                steppedAsideRound[role] = null;
                Follow(role, (int)partner);
            }
            else world.Events.Add(StepBackRetry, () => StepBack(role, version));
            return;
        }
        var holdsFrom = MathF.Min(HoldsItsSpotFrom(role), AHazardGoesLiveWhereItStands(role));
        var deadline = MathF.Min(MathF.Max(deadlines[role], now + Waits[^1] + 1f), holdsFrom);
        var route = ClearRoute(role, order, deadline);
        var sprintingThere = Length(Position(role), order.KeepsToItsLane ? [.. order.Lane ?? [], order.Destination] : [order.Destination]) / SprintSpeed;
        if (route is null && now + StepBackRetry + sprintingThere >= holdsFrom)
        {
            var shortOfTheHuman = ShortOfAStandingHuman(role, order);
            route = BestRoute(role, shortOfTheHuman, holdsFrom, out var shortfall);
            plans[role] = [route];
            if (shortfall > 0f && WalkersMakeWayFor(role, route, [])) route = TheLessShort((route, Shortfall(role, route)), SearchRoutes(role, shortOfTheHuman, holdsFrom)).Route;
        }
        if (route is not null)
        {
            steppedAsideRound[role] = null;
            Go(role, route, TrafficMoveKind.StepBack, 0f);
        }
        else if (float.IsPositiveInfinity(holdsFrom) && now > deadlines[role] + MayArriveLateBy)
            DiagnosticLog.Info($"[{rules.Name}] {(PartyRole)role} stays where it stepped aside: its order is overdue and no decision holds it.");
        else world.Events.Add(StepBackRetry, () => StepBack(role, version));
    }

    // As HoldsItsSpotFrom reads a decision: the earliest hazard not live yet that holds where it stands, ahead by as much.
    private float AHazardGoesLiveWhereItStands(int role)
    {
        var at = Position(role);
        return hazards.Where(hazard => !hazard.Spare((PartyRole)role) && hazard.From > now && hazard.Depth(at) > 0f)
                      .Select(hazard => hazard.From)
                      .DefaultIfEmpty(float.PositiveInfinity)
                      .Min() - HoldsItsSpotAhead;
    }

    // What a human that has stood still is owed: the touch and a yalm, within the human's own clearance.
    private float StillHumanIsOwed => MathF.Min(rules.HumanClearance, rules.Contact + 1f);

    // `order`, or, with the human standing nearer its spot than a still human is owed, the nearest point that keeps that
    // room: toward the spot from the human, or toward where the bot stands when that point would lie at the rim.
    private Order ShortOfAStandingHuman(int role, Order order)
    {
        if (Human is not { } human || humanStillSince is null) return order;
        var at = Position(human);
        if (Vector2.Distance(order.Destination, at) >= StillHumanIsOwed) return order;
        Vector2 Away(Vector2 toward) => (toward - at).LengthSquared() < 1e-6f ? Vector2.UnitX : Vector2.Normalize(toward - at);
        var spot = at + Away(order.Destination) * StillHumanIsOwed;
        if (spot.Length() > rules.ArenaRadius - StepAsideWithinTheRimBy) spot = at + Away(Position(role)) * StillHumanIsOwed;
        return order with { Destination = spot };
    }

    // The nearest spots round it, inside the rim and out of every hazard live before the human has passed, that the human's
    // walks pass far enough from. One that goes live later is no bar: the bot is back by then, or brought back for the
    // decision that holds it.
    private IEnumerable<Vector2> StepAsideSpots(int role, Vector2 round, Path[] human, float passed)
    {
        var at = Position(role);
        var liveBy = passed + StepBackAfter;
        return StepAsideDistances
               .SelectMany(k => Enumerable.Range(0, StepAsideDirections).Select(i => round + k * Heading(360f * i / StepAsideDirections)))
               .Prepend(round)
               .Where(spot => spot.Length() < rules.ArenaRadius - StepAsideWithinTheRimBy)
               .Where(spot => hazards.All(hazard => hazard.Spare((PartyRole)role) || hazard.Until < now || hazard.From > liveBy || hazard.Depth(spot) <= 0f))
               .OrderBy(spot => Vector2.Distance(spot, at))
               .Where(spot => ClosestApproach(spot, human, passed) >= StepAsideClearance);
    }

    private Path? ClearWalk(int role, Vector2 to, float hazardsLiveBy)
        => new[] { RunSpeed, SprintSpeed }.Select(speed => Path.Walk(Position(role), now, now, [to], speed))
                                          .FirstOrDefault(route => Shortfall(role, route, giveUpAbove: 0f, strict: true, hazardsLiveBy: hazardsLiveBy) <= 0f);
}
