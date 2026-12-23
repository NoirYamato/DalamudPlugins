using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P4Eyes.DsrP4Constants;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

public sealed class DsrP4EyesLpduAi : IScenarioAi<DsrP4EyesState>
{
    public string Name => "[LPDU] Light PF";
    public string Group => "EU";

    public const float StackOnAlphinaudAt = -8.0f;
    public const float LeaveTheStackAt = 3.6f;
    public const float SortChainsAt = 20.9f;
    public const float LeaveForTheOrbsAt = 22.4f;
    public const float GiveUpSortingAt = 23.8f;
    public const float StepIntoYellowAt = 26.55f;
    public const float StopWaitingForAPartnerAt = 28.0f;
    public const float StepIntoBlueAt = 32.55f;
    public const float FormUpForDivesAt = 34.2f;
    public const float GatherAt = 62.4f;

    private const float PassAfterThePop = 1.1f;
    private const float WalkToAnUnpassedHumanAfter = 2.6f;
    private const float HandOverAfterTheDive = 1.4f;
    private const float WalkToALateHumanAfter = 3.1f;
    private const float HumanNearlyHere = 3.5f;
    private const float HumanHasSetOff = 1.5f;
    private const float ClearOfTheHuman = 1.8f;
    private const float LooksAhead = 1f;
    private const float PiercingEndsBeforeTheNextDive = 4.8f;
    private const float InReachOfAnOrb = 5.6f;

    private static readonly Vector2 Stack = new(0f, 9.2f);
    private static readonly Vector2 Middle = Vector2.Zero;

    internal static readonly Vector2[] OpeningSpots =
    [
        new(4.3f, -0.9f), new(4.2f, 2.4f), new(1.4f, -5.4f), new(1.5f, 5.9f),
        new(-4.8f, -1.2f), new(-4.8f, 2.2f), new(-3.0f, -5.6f), new(-3.7f, 5.8f),
    ];

    internal static readonly Vector2[] PassSpots = [new(9.5f, -2.7f), new(9.5f, 3.4f), new(-9.7f, -3.1f), new(-9.7f, 3.1f)];
    internal static readonly Vector2[] RestSpots = [new(-2.8f, -1.9f), new(-2.7f, 1.3f), new(-5.2f, -1.5f), new(-5.2f, 1.5f)];
    internal static readonly Vector2[] BlueOrbSpots = [new(10.2f, -7.4f), new(10.1f, 7.1f), new(-10.3f, -7.4f), new(-10.3f, 7.1f)];
    private static readonly Vector2[] BlueOrbWaits = [new(8.2f, -4.5f), new(8.2f, 4.5f), new(-8.2f, -4.5f), new(-8.2f, 4.5f)];

    internal static readonly Vector2[] DiveSpots =
    [
        new(-8.9f, -7.3f), new(-3.5f, -5.4f), new(-3.0f, 4.9f), new(-10.1f, 6.7f),
        new(-8.8f, -1.0f), new(-8.6f, 1.2f), new(-11.4f, -1.0f), new(-11.4f, 1.2f),
    ];

    private static readonly Vector2[] HandOverSpots = [new(-9.4f, -4.6f), new(-5.2f, -4.2f), new(-5.0f, 4.0f), new(-10.2f, 4.6f)];
    private static readonly Vector2[] GatherSpots = [new(-6.4f, -4.6f), new(-4.4f, -2.9f), new(-4.4f, 2.9f), new(-6.4f, 4.6f)];

    private sealed class HandOver(PartyRole hit, PartyRole relief, float divedAt)
    {
        public PartyRole Hit => hit;
        public PartyRole Relief { get; set; } = relief;
        public float DivedAt => divedAt;
    }

    private DsrP4EyesState state = null!;
    private SimWorld world = null!;
    private readonly Dictionary<PartyRole, (Vector2 Spot, Vector2 Going)> orders = [];
    private readonly Dictionary<PartyRole, float> lags = [];
    private readonly List<HandOver> handOvers = [];
    private PartyRole[] slots = [];
    private float?[] poppedAt = [];
    private int divesSeen;
    private bool formedUp;
    private Vector2? humanAt;
    private Vector2 humanGoing;
    private Vector2 humanSetsOffFrom;

    private float Now => world.Events.Elapsed + state.StartsAt;

    public void Run(DsrP4EyesState s, SimWorld w)
    {
        state = s;
        world = w;
        orders.Clear();
        lags.Clear();
        handOvers.Clear();
        poppedAt = new float?[2];
        humanAt = null;
        humanGoing = Vector2.Zero;
        divesSeen = s.StartsWith == DsrP4EyesPart.SteepInRage ? DsrP4EyesState.Dives : 0;
        slots = s.StartsWith == DsrP4EyesPart.SteepInRage ? s.AfterTheDives().Seats : [.. DsrP4EyesState.DiveSeats];
        formedUp = s.StartsWith >= DsrP4EyesPart.MirageDive;
        var rng = w.Stream("ai-jitter");
        foreach (var role in PerRole.All) lags[role] = 0.25f * rng.NextSingle();
    }

    internal Vector2?[] StartSpots(DsrP4EyesState s)
    {
        var spots = new Vector2?[8];
        foreach (var role in PerRole.All)
        {
            var spot = s.StartsWith == DsrP4EyesPart.Hatebound ? OpeningSpots[(int)role] : DiveSpots[Array.IndexOf(slots, role)];
            spots[(int)role] = spot;
            orders[role] = (spot, spot);
        }
        return spots;
    }

    public void Tick(DsrP4EyesState s, SimWorld w, float delta)
    {
        WatchTheHuman(delta);
        if (Now >= FormUpForDivesAt) KeepTheDiveSlots();
        foreach (var role in PerRole.All)
            if (Bot(role) is { } member && GoalOf(role) is { } goal)
                Send(role, member, ClearOf(role, member, goal));
    }

    private void WatchTheHuman(float delta)
    {
        if (Human is not { } human || Living(human) is not { } him)
        {
            humanAt = null;
            return;
        }
        var here = Flat(him);
        if (humanAt is { } before && delta > 0f && Vector2.Distance(before, here) < 1f)
            humanGoing = Vector2.Lerp(humanGoing, (here - before) / delta, MathF.Min(1f, delta / 0.1f));
        humanAt = here;
    }

    private Goal ClearOf(PartyRole role, SimCharacter member, Goal goal)
    {
        if (goal.Chasing || humanAt is not { } him || Human is not { } human || WantsATrade(role, human) || !CouldTrade(role, human)) return goal;
        var here = Flat(member);
        var way = goal.Spot - here;
        var length = way.Length();
        if (length < 0.4f) return StepAside(here, him) ?? goal;
        var going = way / length * AiManager.RunSpeed;
        if (Closest(here, going, length / AiManager.RunSpeed, him) > ClearOfTheHuman) return goal;
        if (humanGoing.Length() > 1f) return StepAside(here, him) ?? new Goal(here, 0f);
        if (Vector2.Distance(goal.Spot, him) < ClearOfTheHuman) return new Goal(him + Outward(goal.Spot - him, way) * ClearOfTheHuman, 0f);
        var across = new Vector2(-way.Y, way.X) / length;
        var side = Vector2.Dot(here - him, across) >= 0f ? 1f : -1f;
        return new Goal(him + across * side * (ClearOfTheHuman + 0.5f), 0f);
    }

    private Goal? StepAside(Vector2 here, Vector2 him)
    {
        if (Closest(here, Vector2.Zero, 0f, him) > ClearOfTheHuman) return null;
        if (humanGoing.Length() <= 1f) return new Goal(him + Outward(here - him, Vector2.UnitX) * (ClearOfTheHuman + 0.2f), 0f);
        var across = Vector2.Normalize(new Vector2(-humanGoing.Y, humanGoing.X));
        var side = Vector2.Dot(here - him, across) >= 0f ? 1f : -1f;
        return new Goal(here + across * side * 2f, 0f);
    }

    private static Vector2 Outward(Vector2 from, Vector2 otherwise) => Vector2.Normalize(from.Length() > 0.05f ? from : otherwise);

    private float Closest(Vector2 here, Vector2 going, float arrivesIn, Vector2 him)
    {
        var closest = float.MaxValue;
        for (var ahead = 0f; ahead <= LooksAhead; ahead += 0.1f)
            closest = MathF.Min(closest, Vector2.Distance(here + going * MathF.Min(ahead, arrivesIn), him + humanGoing * ahead));
        return closest;
    }

    private bool CouldTrade(PartyRole role, PartyRole human)
        => state.Chains.Of(role) is { } mine && state.Chains.Of(human) is { } his && mine != his && FreeSoon(role) && FreeSoon(human);

    private bool FreeSoon(PartyRole role) => (Living(role)?.FindStatus(P4StatusId.BoundAndDetermined)?.RemainingTime ?? 0f) < LooksAhead;

    private bool WantsATrade(PartyRole role, PartyRole human)
    {
        if (formedUp) return handOvers.Any(one => (one.Hit, one.Relief) == (role, human) || (one.Hit, one.Relief) == (human, role));
        if (poppedAt.All(at => at is null)) return Misplaced(role) && Misplaced(human);
        var (red, blue) = state.Chains.Of(role) == DsrP4Chain.Red ? (role, human) : (human, role);
        return Burning(red) && !Burning(blue) && Now < StepIntoBlueAt;
    }

    private readonly record struct Goal(Vector2 Spot, float Jitter = 0.2f, bool Chasing = false);

    private Goal? GoalOf(PartyRole role)
    {
        var now = Now - lags[role];
        if (now < StackOnAlphinaudAt) return null;
        if (now < LeaveTheStackAt) return new Goal(BlessingSpot(role), 0.1f);
        if (now < SortChainsAt || !state.Chains.Out && now < FormUpForDivesAt) return new Goal(OpeningSpots[(int)role]);
        if (now < FormUpForDivesAt || !formedUp) return OrbGoal(role, now);
        if (now >= GatherAt && handOvers.Count == 0) return GatherGoal(role);
        return DiveGoal(role, now);
    }

    private Vector2 BlessingSpot(PartyRole role)
    {
        var middle = Stack;
        if (Living(state.MarkedForFriendship) is { } marked && !IsBot(state.MarkedForFriendship) && state.Alphinaud is { } boy)
        {
            var between = Flat(marked) - Flat(boy);
            var apart = between.Length();
            if (apart > 0.1f) middle = Flat(boy) + between / apart * Math.Clamp(apart / 2f, 0.8f, 3.6f);
        }
        var angle = (int)role * MathF.PI / 4f;
        return middle + 0.7f * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }

    private Goal? OrbGoal(PartyRole role, float now)
    {
        if (state.Chains.Of(role) is not { } chain) return null;
        if (now < GiveUpSortingAt && poppedAt.All(at => at is null))
        {
            if (Misplaced(role))
            {
                if (now >= LeaveForTheOrbsAt && Human is { } human && Misplaced(human) && state.Chains.Of(human) != chain && Living(human) is { } other)
                    return new Goal(Flat(other), Chasing: true);
                return new Goal(Middle, 0.3f);
            }
            if (now < LeaveForTheOrbsAt && !Locked(role)) return new Goal(OpeningSpots[(int)role]);
        }
        NoteThePops();
        return chain == DsrP4Chain.Red ? RedOrbGoal(role, now) : BlueOrbGoal(role, now);
    }

    private bool Misplaced(PartyRole role) => state.Chains.Of(role) is { } chain && DsrP4EyesState.PopsYellow(role) != (chain == DsrP4Chain.Red);

    private bool Locked(PartyRole role) => Living(role)?.HasStatus(P4StatusId.BoundAndDetermined) == true;

    private bool Burning(PartyRole role) => Living(role)?.HasStatus(StatusId.FireResistanceDownII) == true;

    private void NoteThePops()
    {
        for (var side = 0; side < poppedAt.Length; side++)
            if (poppedAt[side] is null && state.Orbs.All.Any(orb => orb.Yellow && orb.Spent && OnSide(orb.At.X, side)))
                poppedAt[side] = Now;
    }

    private static bool OnSide(float x, int side) => x > 0f == (side == East);

    private const int East = 0;

    private bool YellowsAreDone => state.Orbs.All.Count > 0 && !state.Orbs.Up(yellow: true).Any();

    private Goal? RedOrbGoal(PartyRole role, float now)
    {
        if (Burning(role)) return PassOnGoal(role, now);
        if (!YellowsAreDone && YellowSideOf(role) is { } side) return YellowGoal(role, side, now);
        return BlueOrbOf(role) is { } orb
            ? new Goal(now >= StepIntoBlueAt ? BlueOrbSpots[orb] : BlueOrbWaits[orb], 0.15f)
            : null;
    }

    private int? YellowSideOf(PartyRole role)
    {
        var teams = YellowTeams();
        for (var side = 0; side < teams.Length; side++)
            if (teams[side].Contains(role))
                return poppedAt[side] is null ? side : null;
        return null;
    }

    private List<PartyRole>[] YellowTeams()
    {
        List<PartyRole>[] teams = [[], []];
        var reds = state.Chains.With(DsrP4Chain.Red).Where(red => !Burning(red)).ToList();
        foreach (var red in reds.OrderBy(red => red == Human ? 0 : DsrP4EyesState.PopsYellow(red) ? 1 : 2).ThenBy(red => red))
        {
            var wanted = SideWantedBy(red);
            teams[teams[wanted].Count < 2 || teams[1 - wanted].Count >= 2 ? wanted : 1 - wanted].Add(red);
        }
        foreach (var team in teams) team.Sort();
        return teams;
    }

    private int SideWantedBy(PartyRole role)
    {
        if (role == Human && Living(role) is { } human && MathF.Abs(human.Position.X) > 7f) return human.Position.X > 0f ? East : 1 - East;
        return role is MainTank or OffTank or RegenHealer or ShieldHealer ? East : 1 - East;
    }

    private Goal YellowGoal(PartyRole role, int side, float now)
    {
        var team = YellowTeams()[side];
        var orb = new Vector2(side == East ? 17f : -17f, 0f);
        var partner = team.FirstOrDefault(other => other != role, role);
        var ready = partner != role && Living(partner) is { } other && Vector2.Distance(Flat(other), orb) <= InReachOfAnOrb;
        var alone = now >= StopWaitingForAPartnerAt && role is MainTank or OffTank;
        var steps = now >= StepIntoYellowAt && (ready || alone);
        var reach = steps ? 15.4f : 13.4f;
        var north = team.Count < 2 ? DsrLpdu.InGroupOne(role) : team[0] == role;
        return new Goal(new Vector2(side == East ? reach : -reach, north ? -0.8f : steps ? 1.2f : 1.5f), 0.12f);
    }

    private Goal? PassOnGoal(PartyRole red, float now)
    {
        if (now < LastPop() + PassAfterThePop) return null;
        var blue = Pairs().FirstOrDefault(pair => pair.Red == red);
        if (blue.Blue is not { } partner) return null;
        return PassSpotOf(partner) is { } spot && IsBot(partner) ? new Goal(spot, 0.1f) : new Goal(Flat(Living(partner)!), Chasing: true);
    }

    private float LastPop() => poppedAt.Max() ?? float.MaxValue;

    private Goal? BlueOrbGoal(PartyRole role, float now)
    {
        if (Burning(role) || now >= StepIntoBlueAt) return Rest(role);
        var red = Pairs().FirstOrDefault(pair => pair.Blue == role).Red;
        if (red is { } human && !IsBot(human) && poppedAt.Any(at => at is not null) && now >= LastPop() + WalkToAnUnpassedHumanAfter)
            return new Goal(Flat(Living(human)!), Chasing: true);
        return PassSpotOf(role) is { } spot ? new Goal(spot) : Rest(role);
    }

    private Goal Rest(PartyRole role) => new(RestSpots[(int)role switch { 0 => 0, 1 => 1, 4 => 2, 5 => 3, 2 => 0, 3 => 1, 6 => 2, _ => 3 }]);

    private Vector2? PassSpotOf(PartyRole blue)
    {
        var waiting = state.Chains.With(DsrP4Chain.Blue).Where(one => !Burning(one)).ToList();
        var spots = new PartyRole?[PassSpots.Length];
        foreach (var one in waiting)
            if (Corner(one) is var corner && !DsrP4EyesState.PopsYellow(one)) spots[corner] = one;
        foreach (var one in waiting.Where(DsrP4EyesState.PopsYellow))
        {
            var free = spots[Corner(one)] is null ? Corner(one) : Array.IndexOf(spots, null);
            if (free >= 0) spots[free] = one;
        }
        var mine = Array.IndexOf(spots, blue);
        return mine >= 0 ? PassSpots[mine] : null;
    }

    private static int Corner(PartyRole role) => role switch
    {
        MainTank or RegenHealer => 0,
        OffTank or ShieldHealer => 1,
        MeleeDpsA or PhysRangedDps => 2,
        _ => 3,
    };

    private IReadOnlyList<(PartyRole? Red, PartyRole? Blue)> Pairs()
    {
        var reds = state.Chains.With(DsrP4Chain.Red).Where(Burning).ToList();
        var blues = state.Chains.With(DsrP4Chain.Blue).Where(blue => !Burning(blue)).ToList();
        var pairs = new List<(PartyRole? Red, PartyRole? Blue)>();
        foreach (var red in reds.ToList())
            if (blues.Where(blue => Corner(blue) == Corner(red)).Cast<PartyRole?>().FirstOrDefault() is { } partner)
                Pair(red, partner);
        foreach (var red in reds.ToList())
            if (blues.OrderBy(blue => Vector2.Distance(Flat(Living(blue)!), Flat(Living(red)!))).Cast<PartyRole?>().FirstOrDefault() is { } nearest)
                Pair(red, nearest);
        return pairs;

        void Pair(PartyRole red, PartyRole blue)
        {
            pairs.Add((red, blue));
            reds.Remove(red);
            blues.Remove(blue);
        }
    }

    private int? BlueOrbOf(PartyRole role)
    {
        var up = Enumerable.Range(0, BlueOrbSpots.Length)
            .Where(orb => state.Orbs.Up(yellow: false).Any(one => Vector2.Distance(new Vector2(one.At.X, one.At.Z), BlueOrbSpots[orb]) < 2f)).ToList();
        var takers = state.Chains.With(DsrP4Chain.Red).Where(red => !Burning(red)).ToList();
        var taken = new Dictionary<PartyRole, int>();
        if (Human is { } human && takers.Contains(human) && Living(human) is { } him && up.Count > 0)
        {
            var nearest = up.OrderBy(orb => Vector2.Distance(BlueOrbSpots[orb], Flat(him))).First();
            Take(human, Vector2.Distance(BlueOrbSpots[nearest], Flat(him)) < 5f || !up.Contains(Corner(human)) ? nearest : Corner(human));
        }
        foreach (var red in takers.ToList())
            if (up.Contains(Corner(red))) Take(red, Corner(red));
        foreach (var red in takers.ToList())
            if (up.Count > 0) Take(red, up.OrderBy(orb => Vector2.Distance(BlueOrbSpots[orb], Flat(Living(red)!))).First());
        return taken.TryGetValue(role, out var mine) ? mine : null;

        void Take(PartyRole red, int orb)
        {
            taken[red] = orb;
            takers.Remove(red);
            up.Remove(orb);
        }
    }

    private void KeepTheDiveSlots()
    {
        formedUp = true;
        SeeTheDives();
        handOvers.RemoveAll(one => Living(one.Hit) is null || state.Chains.Of(one.Hit) != DsrP4Chain.Red);
        PairTheHandOvers();
        MatchSlotsToChains();
        if (handOvers.Count == 0) FollowTheHumansSpot();
    }

    private void SeeTheDives()
    {
        if (divesSeen >= state.DivesTaken.Count) return;
        var dived = state.DivesTaken[divesSeen++];
        if (divesSeen >= DsrP4EyesState.Dives) return;
        foreach (var hit in dived.Where(hit => state.Chains.Of(hit) == DsrP4Chain.Red).OrderBy(SlotOf))
            handOvers.Add(new HandOver(hit, hit, Now));
        humanSetsOffFrom = humanAt ?? Vector2.Zero;
        var reliefs = Reliefs().Take(handOvers.Count).ToList();
        for (var i = 0; i < reliefs.Count; i++) handOvers[i].Relief = reliefs[i];
        handOvers.RemoveAll(one => one.Relief == one.Hit);
    }

    private IEnumerable<PartyRole> Reliefs()
    {
        PartyRole[] first = [MainTank, OffTank, MeleeDpsA, MeleeDpsB];
        return first.Concat(state.DivesTaken.SelectMany(dive => dive)).Concat(PerRole.All).Distinct()
            .Where(role => state.Chains.Of(role) == DsrP4Chain.Blue && Living(role) is { } member
                           && (member.FindStatus(P4StatusId.PiercingResistanceDown)?.RemainingTime ?? 0f) < PiercingEndsBeforeTheNextDive);
    }

    private void PairTheHandOvers()
    {
        var spare = Reliefs().Except(handOvers.Select(one => one.Relief)).ToList();
        foreach (var one in handOvers.Where(one => Living(one.Relief) is null || state.Chains.Of(one.Relief) != DsrP4Chain.Blue).ToList())
        {
            if (spare.Count > 0)
            {
                one.Relief = spare[0];
                spare.RemoveAt(0);
            }
            else
            {
                handOvers.Remove(one);
            }
        }
        if (handOvers.Count != 2 || Human is not { } human || humanAt is not { } him) return;
        if (handOvers.Find(one => one.Relief == human) is not { } his || Vector2.Distance(him, humanSetsOffFrom) < HumanHasSetOff) return;
        var others = handOvers.Single(one => one != his);
        if (Toward(others) > Toward(his) + 0.15f) (his.Relief, others.Relief) = (others.Relief, his.Relief);

        float Toward(HandOver one)
            => Vector2.Dot(Vector2.Normalize(him - humanSetsOffFrom), Vector2.Normalize(Flat(Living(one.Hit)!) - humanSetsOffFrom));
    }

    private void MatchSlotsToChains()
    {
        for (var red = 0; red < DsrP4EyesState.RedChains; red++)
        {
            if (state.Chains.Of(slots[red]) != DsrP4Chain.Blue) continue;
            var takers = Enumerable.Range(DsrP4EyesState.RedChains, 4).Where(slot => state.Chains.Of(slots[slot]) == DsrP4Chain.Red).ToList();
            if (takers.Count == 0) return;
            var tradedWith = state.Chains.Trades.LastOrDefault(trade => trade.NowBlue == slots[red])?.NowRed;
            var taker = takers.Find(slot => slots[slot] == tradedWith) is var partner and not 0 ? partner : takers[0];
            (slots[red], slots[taker]) = (slots[taker], slots[red]);
        }
    }

    private void FollowTheHumansSpot()
    {
        if (Human is not { } human || humanAt is not { } him || state.Chains.Of(human) != DsrP4Chain.Red) return;
        var his = SlotOf(human);
        var soon = him + humanGoing * 0.6f;
        if (his >= DsrP4EyesState.RedChains || Now < 38f || Vector2.Distance(soon, DiveSpots[his]) < 3.5f) return;
        var nearest = Enumerable.Range(0, DsrP4EyesState.RedChains).OrderBy(slot => Vector2.Distance(soon, DiveSpots[slot])).First();
        if (nearest == his || Vector2.Distance(soon, DiveSpots[nearest]) > 2f) return;
        (slots[his], slots[nearest]) = (slots[nearest], slots[his]);
    }

    private int SlotOf(PartyRole role) => Array.IndexOf(slots, role);

    private Goal DiveGoal(PartyRole role, float now)
    {
        if (handOvers.Find(one => one.Hit == role || one.Relief == role) is not { } handOver || now < handOver.DivedAt + HandOverAfterTheDive)
            return new Goal(DiveSpots[SlotOf(role)]);
        var spot = HandOverSpots[SlotOf(handOver.Hit)];
        var other = role == handOver.Hit ? handOver.Relief : handOver.Hit;
        if (IsBot(other) || Living(other) is not { } human) return new Goal(spot, 0.1f);
        var chases = role == handOver.Relief || now >= handOver.DivedAt + WalkToALateHumanAfter
                     || Vector2.Distance(Flat(human), Flat(Living(role)!)) < HumanNearlyHere;
        return chases ? new Goal(Flat(human), Chasing: true) : new Goal(spot, 0.1f);
    }

    private Goal GatherGoal(PartyRole role)
    {
        var slot = SlotOf(role);
        return new Goal(slot < GatherSpots.Length ? GatherSpots[slot] : DiveSpots[slot]);
    }

    private void Send(PartyRole role, SimCharacter member, Goal goal)
    {
        if (orders.TryGetValue(role, out var before))
        {
            var same = Vector2.Distance(before.Spot, goal.Spot) < (goal.Chasing ? 0.4f : 0.05f);
            var stranded = member.MoveDestination is null && Vector2.Distance(Flat(member), before.Going) > 0.6f;
            if (same && !stranded) return;
        }
        var going = goal.Chasing ? goal.Spot : Jittered(goal.Spot, goal.Jitter);
        orders[role] = (goal.Spot, going);
        member.MoveTo(new Vector3(going.X, 0f, going.Y), AiManager.RunSpeed);
    }

    private Vector2 Jittered(Vector2 spot, float by)
    {
        var rng = world.Stream("ai-jitter");
        var angle = MathF.Tau * rng.NextSingle();
        return spot + by * MathF.Sqrt(rng.NextSingle()) * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }

    private PartyRole? Human => PerRole.All.Where(role => Living(role) is not null && !IsBot(role)).Cast<PartyRole?>().FirstOrDefault();

    private bool IsBot(PartyRole role) => world.Party.Get(role) is { } member && world.Party.IsBotDriven(member);

    private SimCharacter? Bot(PartyRole role) => Living(role) is { } member && world.Party.IsBotDriven(member) ? member : null;

    private SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;

    private static Vector2 Flat(SimCharacter member) => new(member.Position.X, member.Position.Z);
}
