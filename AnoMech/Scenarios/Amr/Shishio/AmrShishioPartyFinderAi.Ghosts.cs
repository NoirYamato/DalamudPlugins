using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amr.Shishio.AmrShishioConstants;

namespace AnoMech.Scenarios.Amr.Shishio;

public abstract partial class AmrShishioPartyFinderAi
{
    private const float FirstReisho = 195.89f, ReishosApart = 2.05f;
    private const int Reishos = 8;
    private const float LastReisho = FirstReisho + (Reishos - 1) * ReishosApart;
    private const float SoulsAreShown = 197.8f, SoulsGoOff = 211.9f;
    private const float RightAfterIt = 0.08f;
    private const float InTheCorner = 18f;
    private const float NoWayThere = 500f, OutOfPlace = 10f;
    private static readonly Vector2[] Corners = [new(InTheCorner, -InTheCorner), new(InTheCorner, InTheCorner), new(-InTheCorner, InTheCorner), new(-InTheCorner, -InTheCorner)];
    private const float FarFromTheAura = Geometry.StygianAuraReaches + 1.5f;

    private const float StepLasts = ReishosApart / 5f;
    private const float AHumanWalksOnFor = 0.8f, AHumanHeadsFor = 1.5f, FarFromAHuman = 3f, LessSureEachReisho = 0.85f;
    private const float AYalm = 0.05f;
    private const float InsideAReisho = 1000f, CloseToAReisho = 60f, CloseBy = 2.2f, GoodEnough = 10f;
    private const float TooLate = 2000f;

    private static readonly Vector2[] GhostSpots =
    [
        Vector2.Zero,
        .. Enumerable.Range(0, 12).Select(way => Bearing(way * 30f) * 17f),
        .. Enumerable.Range(0, 8).Select(way => Bearing(way * 45f) * 11f),
        new(17f, 17f), new(17f, -17f), new(-17f, 17f), new(-17f, -17f),
    ];

    private const int Rounds = 3, WaysWorthALook = 24;
    public static readonly List<double> Took = [];
    private static readonly Vector2[] ShortSteps = [.. Enumerable.Range(0, 8).SelectMany(way => new[] { Bearing(way * 45f) * 4f, Bearing(way * 45f) * 8f })];
    private const float EarlyAtTheCorner = 2f, InsideTheTower = 1.5f;
    private static readonly Vector2 FarAway = new(0f, 100f);

    private readonly record struct Leg(float Leaves, Vector2 To);

    private sealed record Seen(Vector2 Player, Vector2 Ghost);

    private readonly Dictionary<PartyRole, Leg[]> routes = [];
    private readonly Dictionary<PartyRole, Vector2> ends = [];
    private readonly Dictionary<PartyRole, (float At, Vector2 Spot, Vector2 Pace)> humans = [];

    private void GhostsAndSouls()
    {
        routes.Clear();
        ends.Clear();
        humans.Clear();
        clock.Add(191.3f, PlanTheRoutes);
        clock.Add(SoulsAreShown, PlanTheRoutes);
        for (var reisho = 0; reisho < Reishos; reisho++) clock.Add(FirstReisho + reisho * ReishosApart + RightAfterIt, PlanTheRoutes);
        clock.Every(StepLasts, 191.35f, SoulsGoOff - 0.3f, PlanAroundAHuman);
        clock.Every(LooksEvery / 2f, 191.4f, SoulsGoOff + 0.4f, FollowTheRoutes);
    }

    private void FollowTheRoutes()
    {
        foreach (var (role, route) in routes)
        {
            if (!world.Party.IsBotDriven(role) || world.Party.Living(role) is not { } bot) continue;
            var to = GoesTo(route, clock.Now);
            if (bot.MoveDestination is { } going && Vector2.Distance(going.Flat(), to) < 0.05f) continue;
            if (Vector2.Distance(bot.Position.Flat(), to) > 0.1f) bot.MoveTo(to.OnTheFloor(), AiManager.RunSpeed);
        }
    }

    private static Vector2 GoesTo(Leg[] route, float now)
    {
        var to = route[0].To;
        foreach (var leg in route)
            if (leg.Leaves <= now) to = leg.To;
        return to;
    }

    private void PlanAroundAHuman()
    {
        var anyone = false;
        foreach (var role in world.Party.Seats.Roles.Where(role => !world.Party.IsBotDriven(role)))
        {
            if (world.Party.Living(role)?.Position.Flat() is not { } spot) continue;
            var pace = humans.TryGetValue(role, out var before) && clock.Now > before.At ? (spot - before.Spot) / (clock.Now - before.At) : Vector2.Zero;
            humans[role] = (clock.Now, spot, pace);
            anyone = true;
        }
        if (anyone) PlanTheRoutes();
    }

    private Vector2 InAWhile(PartyRole role, Vector2 from, float seconds) => humans.TryGetValue(role, out var human) ? from + human.Pace * seconds : from;

    private void PlanTheRoutes()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        PlanThem();
        lock (Took) Took.Add(watch.Elapsed.TotalMilliseconds);
    }

    private void PlanThem()
    {
        var seen = world.Party.Seats.Roles.Where(role => world.Party.Living(role) is not null)
            .ToDictionary(role => role, role => new Seen(world.Party.Living(role)!.Position.Flat(), State.Ghosts.GetValueOrDefault(role)?.Position.Flat() ?? FarAway));
        if (clock.Now >= SoulsAreShown - 0.05f) WhereTheyEnd(seen);
        var bots = seen.Keys.Where(world.Party.IsBotDriven).ToList();
        var walks = seen.ToDictionary(one => one.Key, one => Walk(one.Value, bots.Contains(one.Key) && routes.TryGetValue(one.Key, out var route) ? route : [new(clock.Now, InAWhile(one.Key, one.Value.Player, AHumanWalksOnFor))], !bots.Contains(one.Key)));
        foreach (var human in seen.Keys.Except(bots).ToList())
        {
            var sensible = BestRoute(seen[human], OthersThan(human), EndOf(human)).Where(leg => leg.Leaves > clock.Now + 0.01f);
            walks[human] = Walk(seen[human], [new(clock.Now, InAWhile(human, seen[human].Player, AHumanWalksOnFor)), .. sensible], aHuman: true);
        }
        for (var round = 0; round < Rounds; round++)
        {
            var inTrouble = bots.Select(role => (Role: role, Costs: TroubleNow(role))).Where(one => one.Costs >= GoodEnough).OrderByDescending(one => one.Costs).ToList();
            if (inTrouble.Count == 0) break;
            foreach (var (role, _) in inTrouble)
            {
                if (TroubleNow(role) < GoodEnough) continue;
                var route = BestRoute(seen[role], OthersThan(role), EndOf(role));
                var walk = Walk(seen[role], route);
                if (routes.ContainsKey(role) && Costs(walk, OthersThan(role), EndOf(role)) >= Costs(walks[role], OthersThan(role), EndOf(role))) continue;
                (routes[role], walks[role]) = (route, walk);
            }
        }
        foreach (var role in bots.Where(ends.ContainsKey).Where(role => TroubleNow(role) >= NoWayThere).ToList())
        foreach (var spot in SpotsFor(State.Souls[role]).Where(spot => spot != ends[role]).ToList())
            if (TroubleNow(role) >= NoWayThere) TryAnotherEnd(role, spot);

        void TryAnotherEnd(PartyRole role, Vector2 spot)
        {
            var holder = ends.Where(end => end.Value == spot).Select(end => (PartyRole?)end.Key).FirstOrDefault();
            if (holder is { } someone && !bots.Contains(someone)) return;
            PartyRole[] both = holder is { } other ? [role, other] : [role];
            var before = both.Select(one => (Role: one, End: ends[one], Route: routes[one], Walk: walks[one])).ToList();
            var trouble = both.Sum(TroubleNow);
            if (holder is { } swaps) ends[swaps] = ends[role];
            ends[role] = spot;
            foreach (var one in both)
            {
                routes[one] = BestRoute(seen[one], OthersThan(one), EndOf(one));
                walks[one] = Walk(seen[one], routes[one]);
            }
            if (both.Sum(TroubleNow) < trouble - NoWayThere / 2f) return;
            foreach (var one in before) (ends[one.Role], routes[one.Role], walks[one.Role]) = (one.End, one.Route, one.Walk);
        }

        float TroubleNow(PartyRole role) => routes.ContainsKey(role) ? Trouble(walks[role], OthersThan(role), EndOf(role)) : float.PositiveInfinity;
        List<Walked> OthersThan(PartyRole role) => walks.Where(walk => walk.Key != role).Select(walk => walk.Value).ToList();
        Vector2? EndOf(PartyRole role) => ends.TryGetValue(role, out var end) ? end : null;
    }

    private sealed record Way(Seen At, float Costs, Way? Before, Leg Leg);

    private Leg[] BestRoute(Seen seen, List<Walked> others, Vector2? end)
    {
        List<Way> ways = [new(seen, 0f, null, new(clock.Now, seen.Player))];
        var now = clock.Now;
        for (var reisho = NextReisho(now); reisho < Reishos; reisho++)
        {
            var falls = FirstReisho + reisho * ReishosApart;
            ways = ways.SelectMany(way => SpotsFrom(way.At.Player, now == clock.Now).Select(spot => Goes(way, now, falls, spot, reisho)))
                .OrderBy(way => way.Costs).DistinctBy(way => Roughly(way.At)).Take(WaysWorthALook).ToList();
            now = falls;
        }
        List<Leg> route = end is { } there ? [new(MathF.Max(now, clock.Now), there)] : [];
        for (var way = ways[0]; way.Before is not null; way = way.Before) route.Insert(0, way.Leg);
        return route.Count > 0 ? [.. route] : [new(clock.Now, seen.Player)];

        Way Goes(Way way, float leaves, float falls, Vector2 spot, int reisho)
        {
            var leg = new Leg(leaves, spot);
            var (at, far) = Chase(way.At, leaves, falls, [leg]);
            var costs = way.Costs + far * AYalm + Dangers(at, reisho, others);
            if (end is { } last && LateBy(at.Player, last, SoulsGoOff - falls) is > 0f and var late) costs += TooLate + 100f * late;
            if (end is { } its && MathF.Max(0f, Vector2.Distance(at.Player, its) - NearBy(its, reisho)) is > 0f and var off) costs += OutOfPlace * off;
            return new(at, costs, way, leg);
        }
    }

    private static IEnumerable<Vector2> SpotsFrom(Vector2 from, bool withShortSteps) => GhostSpots.Append(from)
        .Concat(withShortSteps ? ShortSteps.Select(step => from + step).Where(to => MathF.Abs(to.X) < 17.5f && MathF.Abs(to.Y) < 17.5f) : []);

    private static float LateBy(Vector2 from, Vector2 end, float left) =>
        Vector2.Distance(from, end) - left * AiManager.RunSpeed - (InATower(end) ? InsideTheTower : -EarlyAtTheCorner);

    private static float NearBy(Vector2 end, int reisho) => (InATower(end), reisho) switch
    {
        (_, < 5) => 100f,
        (true, 5) => 17f,
        (true, 6) => 13f,
        (true, _) => 7f,
        (_, 5) => 20f,
        (_, 6) => 8f,
        _ => 4f,
    };

    private static bool InATower(Vector2 end) => end.Length() < InTheCorner - 1f;

    private static (int, int, int, int) Roughly(Seen at) =>
        ((int)MathF.Round(at.Player.X / 2f), (int)MathF.Round(at.Player.Y / 2f), (int)MathF.Round(at.Ghost.X / 2f), (int)MathF.Round(at.Ghost.Y / 2f));

    private static int NextReisho(float now) => Math.Max(0, (int)MathF.Ceiling((now - FirstReisho) / ReishosApart));

    private sealed record Walked(Seen?[] AtReishos, Seen Ends, float Far, bool AHuman);

    private Walked Walk(Seen from, Leg[] route, bool aHuman = false)
    {
        var (at, now, walked) = (from, clock.Now, 0f);
        var atReishos = new Seen?[Reishos];
        for (var reisho = NextReisho(now); reisho < Reishos; reisho++)
        {
            var falls = FirstReisho + reisho * ReishosApart;
            (at, var far) = Chase(at, now, falls, route);
            (atReishos[reisho], now, walked) = (at, falls, walked + far);
        }
        var (last, further) = Chase(at, now, SoulsGoOff, route);
        return new(atReishos, last, walked + further, aHuman);
    }

    private static (Seen At, float Far) Chase(Seen from, float now, float until, Leg[] route)
    {
        var (player, ghost, far) = (from.Player, from.Ghost, 0f);
        while (now < until - 0.001f)
        {
            var next = MathF.Min(until, now < FirstReisho - 0.001f ? FirstReisho : now + StepLasts);
            var stepped = Step(player, GoesTo(route, now + 0.01f), AiManager.RunSpeed * (next - now));
            far += Vector2.Distance(stepped, player);
            player = stepped;
            if (now >= FirstReisho - 0.001f) ghost = Step(ghost, player, AmrShishioScenario.GhostsWalkAt * (next - now));
            now = next;
        }
        return (new(player, ghost), far);
    }

    private static Vector2 Step(Vector2 from, Vector2 to, float far)
    {
        var left = Vector2.Distance(from, to);
        return left <= far ? to : from + (to - from) * (far / left);
    }

    private static float Costs(Walked mine, List<Walked> others, Vector2? end) => Trouble(mine, others, end) + mine.Far * AYalm;

    private static float Trouble(Walked mine, List<Walked> others, Vector2? end)
    {
        var cost = 0f;
        for (var reisho = 0; reisho < Reishos; reisho++)
            if (mine.AtReishos[reisho] is { } me) cost += Dangers(me, reisho, others);
        if (end is { } there && Vector2.Distance(mine.Ends.Player, there) is > InsideTheTower and var left) cost += TooLate + 100f * left;
        return cost;
    }

    private static float Dangers(Seen me, int reisho, List<Walked> others)
    {
        var dangers = Near(me.Player, me.Ghost);
        foreach (var other in others)
            if (other.AtReishos[reisho] is { } they) dangers += HowSure(other, reisho) * (Near(me.Player, they.Ghost, other.AHuman) + Near(they.Player, me.Ghost, other.AHuman));
        return dangers;
    }

    private static float HowSure(Walked other, int reisho) => other.AHuman ? MathF.Pow(LessSureEachReisho, reisho - Array.FindIndex(other.AtReishos, at => at is not null)) : 1f;

    private static float Near(Vector2 player, Vector2 ghost, bool aHuman = false)
    {
        var closeBy = aHuman ? FarFromAHuman : CloseBy;
        return (Vector2.Distance(player, ghost) - Geometry.ReishoReaches) switch
        {
            < 0f and var inside => InsideAReisho - 50f * inside,
            var close when close < closeBy => CloseToAReisho * (1f - close / closeBy) * (1f - close / closeBy),
            _ => 0f,
        };
    }

    private void WhereTheyEnd(Dictionary<PartyRole, Seen> seen)
    {
        foreach (var soul in Enum.GetValues<AmrSouls>()) Deal(soul, SpotsFor(soul), seen);
    }

    private IReadOnlyList<Vector2> SpotsFor(AmrSouls soul) => soul == AmrSouls.Tower ? State.Towers
        : Corners.Where(corner => State.Towers.All(tower => Vector2.Distance(corner, tower) > FarFromTheAura)).ToList();

    private void Deal(AmrSouls soul, IReadOnlyList<Vector2> spots, Dictionary<PartyRole, Seen> seen)
    {
        var roles = seen.Keys.Where(role => State.Souls[role] == soul).ToList();
        foreach (var human in roles.Where(role => !world.Party.IsBotDriven(role)))
        {
            var heads = InAWhile(human, seen[human].Player, MathF.Min(AHumanHeadsFor, SoulsGoOff - clock.Now));
            ends[human] = spots.MinBy(spot => Vector2.Distance(spot, heads));
        }
        if (roles.All(ends.ContainsKey) && roles.Select(role => ends[role]).Distinct().Count() == roles.Count) return;
        var dealt =
            from one in spots
            from other in spots
            where one != other && roles.Zip([one, other]).All(deal => world.Party.IsBotDriven(deal.First) || ends[deal.First] == deal.Second)
            orderby roles.Zip([one, other]).Sum(deal => Vector2.Distance(seen[deal.First].Player, deal.Second))
            select new[] { one, other };
        foreach (var (role, spot) in roles.Zip(dealt.First())) ends[role] = spot;
    }
}
