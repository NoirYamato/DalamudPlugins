using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game;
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
    public const float GiveUpSortingAt = 25.6f;
    public const float StepIntoYellowAt = 26.55f;
    public const float StopWaitingForAPartnerAt = 28.0f;
    public const float StepIntoBlueAt = 32.55f;
    public const float StopWaitingForRoomAt = 33.9f;
    public const float FormUpForDivesAt = 34.2f;
    public const float GatherAt = 62.4f;

    private const float BluePopsFrom = StepIntoBlueAt - 1f;
    private const float PassAfterThePop = 1.1f;
    private const float WalkToAnUnpassedHumanAfter = 2.6f;
    private const float HandOverAfterTheDive = 1.4f;
    private const float ChooseForTheHumanAfter = 2.4f;
    private const float WalkToALateHumanAfter = 3.1f;
    private const float HumanNearlyHere = 3.5f;
    private const float HumanHasSetOff = 1.5f;
    private const float HumanWalks = 1f;
    private const float HumanHasPickedASide = 6f;
    private const float ApartFromBots = 1.8f;
    private const float ApartFromTheHuman = 2.2f;
    private const float FreeToTradeWithin = 1.5f;
    private const float PiercingEndsBeforeTheNextDive = 4.8f;
    private const float InReachOfAnOrb = 5.6f;
    private const float ClearOfAnOrb = 2.4f;
    private const float ClearOfAPop = 6.3f;
    private const float ClearOfADive = 4.6f;
    private const float RoundTheEye = 1.4f;
    private const float SamePairOfOrbs = 10f;
    private const float WalksInside = 20f;
    private const float LooksForRoomInside = 18.5f;
    private const float SpotHasMoved = 0.25f;
    private const float StopsShortOfAPartner = 0.6f;
    private const float OffItsSpot = 0.8f;
    private const float LooksAgainAfter = 1f;
    private const float WalksTakeAtMost = 3f;
    private const float WorthASprint = 1f;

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
    private ContactTraffic traffic = null!;
    private readonly Dictionary<PartyRole, (Goal Goal, float At)> sent = [];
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
        traffic = new ContactTraffic(w, new ContactRules("DSR P4", MustNotMeet, ApartFromBots, ApartFromTheHuman, DsrP4Chains.TouchDistance,
            WalksInside, OrbsNotToTouch) { KeepsApartOnceApart = true });
        sent.Clear();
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
            sent[role] = (new Goal(spot), 0f);
        }
        return spots;
    }

    public void Tick(DsrP4EyesState s, SimWorld w, float delta)
    {
        WatchTheHuman(delta);
        if (Now >= FormUpForDivesAt) KeepTheDiveSlots();
        var orders = new Dictionary<PartyRole, ContactTraffic.Order>();
        foreach (var role in PerRole.All)
        {
            if (world.Party.Living(role) is not { } member || GoalOf(role) is not { } goal) continue;
            goal = BesideAHumanStandingThere(role, goal);
            if (!IsNew(role, member, goal)) continue;
            sent[role] = (goal, Now);
            var walk = Vector2.Distance(member.Position.Flat(), goal.Spot) / AiManager.RunSpeed;
            orders[role] = new ContactTraffic.Order(goal.Spot, goal.Jitter, Sprint: walk > WorthASprint && Now + walk > goal.By);
        }
        if (orders.Count > 0) traffic.Send(orders, w.Events.Elapsed + WalksTakeAtMost);
        traffic.KeepWatchingTheHuman();
        traffic.Tick();
    }

    private bool IsNew(PartyRole role, SimCharacter member, Goal goal)
    {
        if (!sent.TryGetValue(role, out var before) || before.Goal.Onto != goal.Onto) return true;
        if (Vector2.Distance(before.Goal.Spot, goal.Spot) >= SpotHasMoved) return true;
        return world.Party.IsBotDriven(role) && Now - before.At > LooksAgainAfter && !traffic.IsOnItsWay(role)
               && traffic.Destination(role) is { } spot && Vector2.Distance(member.Position.Flat(), spot) > OffItsSpot;
    }

    private void WatchTheHuman(float delta)
    {
        if (world.Party.FirstHuman is not { } human || world.Party.Living(human) is not { } him)
        {
            humanAt = null;
            return;
        }
        var here = him.Position.Flat();
        if (humanAt is { } before && delta > 0f && Vector2.Distance(before, here) < 1f)
            humanGoing = Vector2.Lerp(humanGoing, (here - before) / delta, MathF.Min(1f, delta / 0.1f));
        humanAt = here;
    }

    private bool HumanStands => humanAt is not null && humanGoing.Length() < HumanWalks;

    private Goal BesideAHumanStandingThere(PartyRole role, Goal goal)
    {
        if (goal.Onto is not null || !HumanStands || humanAt is not { } him || world.Party.FirstHuman is not { } human || role == human) return goal;
        if (Vector2.Distance(goal.Spot, him) >= ApartFromTheHuman || !MustNotMeet(role, human)) return goal;
        var away = goal.Spot - him;
        return goal with { Spot = him + Vector2.Normalize(away.Length() > 0.05f ? away : Vector2.UnitX) * ApartFromTheHuman, Jitter = 0f };
    }

    private bool MustNotMeet(SimCharacter one, SimCharacter other)
        => one is ISimPartyMember { Role: var a } && other is ISimPartyMember { Role: var b } && MustNotMeet(a, b);

    private bool MustNotMeet(PartyRole one, PartyRole other)
        => state.Chains.Of(one) is { } mine && state.Chains.Of(other) is { } theirs && mine != theirs
           && FreeSoon(one) && FreeSoon(other) && !ShouldTrade(mine == DsrP4Chain.Red ? one : other, mine == DsrP4Chain.Red ? other : one);

    private bool FreeSoon(PartyRole role) => (world.Party.Living(role)?.FindStatus(P4StatusId.BoundAndDetermined)?.RemainingTime ?? 0f) < FreeToTradeWithin;

    private bool ShouldTrade(PartyRole red, PartyRole blue)
    {
        if (formedUp) return handOvers.Any(one => one.Hit == red && (one.Relief == blue || blue == world.Party.FirstHuman && IsRelief(blue)));
        if (NothingPopped) return Misplaced(red) && Misplaced(blue);
        return Burning(red) && !Burning(blue) && Now < StepIntoBlueAt;
    }

    private bool IsRelief(PartyRole role) => handOvers.Any(one => one.Relief == role);

    private IReadOnlyList<TrafficHazard> OrbsNotToTouch()
        => state.Orbs.All.Where(orb => !orb.Spent)
            .Select(orb => (At: orb.At.Flat(), Room: orb.Yellow || Now >= BluePopsFrom ? ClearOfAPop : ClearOfAnOrb))
            .Select(orb => TrafficHazard.Circle(orb.At, orb.Room, 0f, float.PositiveInfinity, SentWithin(orb.Room, orb.At))).ToList();

    private List<PartyRole> SentWithin(float room, Vector2 orb)
        => sent.Where(one => Vector2.Distance(one.Value.Goal.Spot, orb) < room).Select(one => one.Key).ToList();

    private readonly record struct Goal(Vector2 Spot, float Jitter = 0.2f, PartyRole? Onto = null, float? By = null);

    private Goal WalkOnto(PartyRole role, PartyRole partner)
    {
        var (from, to) = (world.Party.Living(role)!.Position.Flat(), world.Party.Living(partner)!.Position.Flat());
        var apart = Vector2.Distance(from, to);
        return new Goal(apart > StopsShortOfAPartner ? Vector2.Lerp(to, from, StopsShortOfAPartner / apart) : from, 0f, partner);
    }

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
        if (world.Party.Living(state.MarkedForFriendship) is { } marked && !world.Party.IsBotDriven(state.MarkedForFriendship) && state.Alphinaud is { } boy)
        {
            var between = marked.Position.Flat() - boy.Position.Flat();
            var apart = between.Length();
            if (apart > 0.1f) middle = boy.Position.Flat() + between / apart * Math.Clamp(apart / 2f, 0.8f, 3.6f);
        }
        var angle = (int)role * MathF.PI / 4f;
        return middle + 0.7f * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }

    private Goal? OrbGoal(PartyRole role, float now)
    {
        if (state.Chains.Of(role) is not { } chain) return null;
        if (now < GiveUpSortingAt && NothingPopped)
        {
            if (Misplaced(role))
            {
                if (now >= LeaveForTheOrbsAt && world.Party.FirstHuman is { } human && Misplaced(human) && state.Chains.Of(human) != chain) return WalkOnto(role, human);
                return new Goal(Middle, 0.3f);
            }
            if (now < LeaveForTheOrbsAt && !Locked(role)) return new Goal(OpeningSpots[(int)role]);
        }
        NoteThePops();
        return chain == DsrP4Chain.Red ? RedOrbGoal(role, now) : BlueOrbGoal(role, now);
    }

    private bool NothingPopped => poppedAt.All(at => at is null);

    private bool Misplaced(PartyRole role) => state.Chains.Of(role) is { } chain && DsrP4EyesState.PopsYellow(role) != (chain == DsrP4Chain.Red);

    private bool Locked(PartyRole role) => world.Party.Living(role)?.HasStatus(P4StatusId.BoundAndDetermined) == true;

    private bool Burning(PartyRole role) => world.Party.Living(role)?.HasStatus(StatusId.FireResistanceDownII) == true;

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
        if (BlueOrbOf(role) is not { } orb) return null;
        var steps = now >= StopWaitingForRoomAt || now >= StepIntoBlueAt && !SomeoneElseIsNear(role, BlueOrbSpots[orb]);
        return new Goal(steps ? BlueOrbSpots[orb] : BlueOrbWaits[orb], 0.15f, By: StepIntoBlueAt);
    }

    private bool SomeoneElseIsNear(PartyRole role, Vector2 orb)
        => PerRole.All.Any(other => other != role && world.Party.Living(other) is { } member && Vector2.Distance(member.Position.Flat(), orb) < ClearOfAPop);

    private int? YellowSideOf(PartyRole role)
    {
        var teams = YellowTeams();
        return teams[East].Contains(role) ? East : teams[1 - East].Contains(role) ? 1 - East : null;
    }

    private IEnumerable<PartyRole> YellowTakers()
        => Now < GiveUpSortingAt && NothingPopped && PerRole.All.Any(Misplaced)
            ? PerRole.All.Where(role => DsrP4EyesState.PopsYellow(role) && world.Party.Living(role) is not null)
            : state.Chains.With(DsrP4Chain.Red).Where(red => !Burning(red));

    private List<PartyRole>[] YellowTeams()
    {
        List<PartyRole>[] teams = [[], []];
        foreach (var red in YellowTakers().OrderBy(red => red == world.Party.FirstHuman ? 0 : DsrP4EyesState.PopsYellow(red) ? 1 : 2).ThenBy(red => red))
        {
            var wanted = SideWantedBy(red);
            if (HasRoom(wanted)) teams[wanted].Add(red);
            else if (HasRoom(1 - wanted)) teams[1 - wanted].Add(red);
        }
        foreach (var team in teams) team.Sort();
        return teams;

        bool HasRoom(int side) => poppedAt[side] is null && teams[side].Count < 2;
    }

    private int SideWantedBy(PartyRole role)
    {
        if (role == world.Party.FirstHuman && humanAt is { } him && him.X + humanGoing.X is var soon && MathF.Abs(soon) > HumanHasPickedASide) return soon > 0f ? East : 1 - East;
        return role is MainTank or OffTank or RegenHealer or ShieldHealer ? East : 1 - East;
    }

    private Goal YellowGoal(PartyRole role, int side, float now)
    {
        var team = YellowTeams()[side];
        var orb = new Vector2(side == East ? 17f : -17f, 0f);
        var partner = team.FirstOrDefault(other => other != role, role);
        var ready = partner != role && world.Party.Living(partner) is { } other && Vector2.Distance(other.Position.Flat(), orb) <= InReachOfAnOrb;
        var alone = now >= StopWaitingForAPartnerAt && role is MainTank or OffTank;
        var steps = now >= StepIntoYellowAt && (ready || alone);
        var reach = steps ? 16f : 13.4f;
        var north = team.Count < 2 ? DsrLpdu.InGroupOne(role) : team[0] == role;
        return new Goal(new Vector2(side == East ? reach : -reach, north ? -0.8f : steps ? 1f : 1.5f), 0.12f, By: StepIntoYellowAt);
    }

    private Goal? PassOnGoal(PartyRole red, float now)
    {
        if (now < LastPop() + PassAfterThePop) return null;
        var blue = Pairs().FirstOrDefault(pair => pair.Red == red);
        if (blue.Blue is not { } partner) return null;
        return PassSpotOf(partner) is { } spot && world.Party.IsBotDriven(partner) ? new Goal(spot, 0.1f) : WalkOnto(red, partner);
    }

    private float LastPop() => poppedAt.Max() ?? float.MaxValue;

    private Goal? BlueOrbGoal(PartyRole role, float now)
    {
        if (Burning(role) || now >= StepIntoBlueAt) return Rest(role);
        var red = Pairs().FirstOrDefault(pair => pair.Blue == role).Red;
        if (red is null && YellowsAreDone) return Rest(role);
        if (red is { } human && !world.Party.IsBotDriven(human) && now >= LastPop() + WalkToAnUnpassedHumanAfter) return WalkOnto(role, human);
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
            if (blues.Where(blue => Corner(blue) == Corner(red) && Apart(blue, red) < SamePairOfOrbs).Cast<PartyRole?>().FirstOrDefault() is { } partner)
                Pair(red, partner);
        foreach (var red in reds.ToList())
            if (blues.OrderBy(blue => Apart(blue, red)).Cast<PartyRole?>().FirstOrDefault() is { } nearest)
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
            .Where(orb => state.Orbs.Up(yellow: false).Any(one => Vector2.Distance(one.At.Flat(), BlueOrbSpots[orb]) < 2f)).ToList();
        var takers = state.Chains.With(DsrP4Chain.Red).Where(red => !Burning(red)).ToList();
        var taken = new Dictionary<PartyRole, int>();
        if (world.Party.FirstHuman is { } human && takers.Contains(human) && world.Party.Living(human) is { } him && up.Count > 0)
        {
            var nearest = up.OrderBy(orb => Vector2.Distance(BlueOrbSpots[orb], him.Position.Flat())).First();
            Take(human, Vector2.Distance(BlueOrbSpots[nearest], him.Position.Flat()) < 5f || !up.Contains(Corner(human)) ? nearest : Corner(human));
        }
        foreach (var red in takers.ToList())
            if (up.Contains(Corner(red))) Take(red, Corner(red));
        foreach (var red in takers.ToList())
            if (up.Count > 0) Take(red, up.OrderBy(orb => Vector2.Distance(BlueOrbSpots[orb], world.Party.Living(red)!.Position.Flat())).First());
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
        handOvers.RemoveAll(one => world.Party.Living(one.Hit) is null || state.Chains.Of(one.Hit) != DsrP4Chain.Red);
        PairTheHandOvers();
        MatchSlotsToChains();
        FollowTheHumansSpot();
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
            .Where(role => state.Chains.Of(role) == DsrP4Chain.Blue && world.Party.Living(role) is { } member
                           && (member.FindStatus(P4StatusId.PiercingResistanceDown)?.RemainingTime ?? 0f) < PiercingEndsBeforeTheNextDive);
    }

    private void PairTheHandOvers()
    {
        var spare = Reliefs().Except(handOvers.Select(one => one.Relief)).ToList();
        foreach (var one in handOvers.Where(one => world.Party.Living(one.Relief) is null || state.Chains.Of(one.Relief) != DsrP4Chain.Blue).ToList())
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
        if (handOvers.Count != 2 || world.Party.FirstHuman is not { } human || humanAt is not { } him) return;
        if (handOvers.Find(one => one.Relief == human) is not { } his || Vector2.Distance(him, humanSetsOffFrom) < HumanHasSetOff) return;
        var others = handOvers.Single(one => one != his);
        if (Toward(others) > Toward(his) + 0.05f) (his.Relief, others.Relief) = (others.Relief, his.Relief);

        float Toward(HandOver one)
            => Vector2.Dot(Vector2.Normalize(him - humanSetsOffFrom), Vector2.Normalize(world.Party.Living(one.Hit)!.Position.Flat() - humanSetsOffFrom));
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
        if (world.Party.FirstHuman is not { } human || humanAt is not { } him || state.Chains.Of(human) != DsrP4Chain.Red || IsHandingOver(human)) return;
        var his = SlotOf(human);
        var soon = him + humanGoing * 0.6f;
        if (his >= DsrP4EyesState.RedChains || Now < 38f || Vector2.Distance(soon, DiveSpots[his]) < 3.5f) return;
        var nearest = Enumerable.Range(0, DsrP4EyesState.RedChains).OrderBy(slot => Vector2.Distance(soon, DiveSpots[slot])).First();
        if (nearest == his || Vector2.Distance(soon, DiveSpots[nearest]) > 2f) return;
        if (world.Party.Living(slots[nearest]) is not { } bot || IsHandingOver(slots[nearest])) return;
        if (Now + RoundTheEye * Vector2.Distance(bot.Position.Flat(), DiveSpots[his]) / AiManager.RunSpeed + 0.3f > NextDiveAt) return;
        (slots[his], slots[nearest]) = (slots[nearest], slots[his]);
    }

    private float NextDiveAt => DsrP4EyesScenario.DivesAt.Where(at => at > Now).DefaultIfEmpty(float.PositiveInfinity).Min();

    private bool IsHandingOver(PartyRole role) => handOvers.Any(one => one.Hit == role || one.Relief == role);

    private Vector2 RoomBeside(PartyRole role, Vector2 him)
    {
        var spot = DiveSpots[SlotOf(role)];
        var others = PerRole.All.Where(other => other != role && other != world.Party.FirstHuman && world.Party.Living(other) is not null).Select(other => DiveSpots[SlotOf(other)]).Append(him).ToList();
        for (var farther = 1f; farther <= 12f; farther++)
            for (var bearing = 0; bearing < 24; bearing++)
            {
                var room = spot + farther * new Vector2(MathF.Cos(bearing * MathF.Tau / 24f), MathF.Sin(bearing * MathF.Tau / 24f));
                if (room.Length() < LooksForRoomInside && others.All(other => Vector2.Distance(room, other) >= ClearOfADive)) return room;
            }
        return spot;
    }

    private int SlotOf(PartyRole role) => Array.IndexOf(slots, role);

    private Goal DiveGoal(PartyRole role, float now)
    {
        if (handOvers.Find(one => one.Hit == role || one.Relief == role) is not { } handOver || now < handOver.DivedAt + HandOverAfterTheDive
            || role == handOver.Relief && world.Party.IsBotDriven(role) && TheHumanHasYetToChoose(handOver.DivedAt))
            return DiveSpotGoal(role);
        var spot = HandOverSpots[SlotOf(handOver.Hit)];
        var other = role == handOver.Hit ? handOver.Relief : handOver.Hit;
        if (world.Party.IsBotDriven(other) || humanAt is not { } him) return new Goal(spot, 0.1f);
        var walksOnto = role == handOver.Relief || now >= handOver.DivedAt + WalkToALateHumanAfter || Vector2.Distance(him, world.Party.Living(role)!.Position.Flat()) < HumanNearlyHere;
        return walksOnto ? WalkOnto(role, other) : new Goal(spot, 0.1f);
    }

    private Goal DiveSpotGoal(PartyRole role)
    {
        var slot = SlotOf(role);
        var spot = DiveSpots[slot];
        var taken = slot < DsrP4EyesState.RedChains && role != world.Party.FirstHuman && HumanStands && world.Party.FirstHuman is { } human && state.Chains.Of(human) == DsrP4Chain.Red
                    && !IsHandingOver(human);
        return new Goal(taken && humanAt is { } him && Vector2.Distance(him, spot) < ClearOfADive ? RoomBeside(role, him) : spot, By: NextDiveAt - 0.5f);
    }

    private bool TheHumanHasYetToChoose(float divedAt)
        => handOvers.Count == 2 && world.Party.FirstHuman is { } human && IsRelief(human) && Now < divedAt + ChooseForTheHumanAfter
           && humanAt is { } him && Vector2.Distance(him, humanSetsOffFrom) < HumanHasSetOff;

    private Goal GatherGoal(PartyRole role)
    {
        var slot = SlotOf(role);
        return new Goal(slot < GatherSpots.Length ? GatherSpots[slot] : DiveSpots[slot]);
    }

    private float Apart(PartyRole one, PartyRole other) => world.Party.Living(one)!.Position.FlatDistance(world.Party.Living(other)!.Position);
}
