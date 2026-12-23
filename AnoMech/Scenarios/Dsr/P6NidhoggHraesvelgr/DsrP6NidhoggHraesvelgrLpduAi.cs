using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

using Plan = Dictionary<PartyRole, Vector2>;

public sealed class DsrP6NidhoggHraesvelgrLpduAi : IScenarioAi<DsrP6NidhoggHraesvelgrState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float LookEvery = 0.25f;
    private const float FireClearance = 7f;
    private const float VowClearance = 6.5f;
    private const float VowSteppedOff = 7.2f;
    private const float TakerSteppedOff = 5.9f;
    private const float StacksApart = 10.9f;
    private const float ClearlyElsewhere = 3f;
    private const float SprintsFrom = 5f;
    private const float HealerIsAtTheirStack = 6f;
    private const float Anywhere = float.MaxValue;
    private const float InsideTheWalls = 20.5f;

    private static readonly Vector2 PairSouthWest = new(-5.4f, 17.8f);
    private static readonly Vector2 PairSouthEast = new(5.3f, 17.8f);
    private static readonly Vector2 PairTowardsTheMiddle = new(0f, 8.4f);

    private static readonly PartyRole[] Tanks = [PartyRole.MainTank, PartyRole.OffTank];
    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] FlameOrder =
    [
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
    ];
    private static readonly PartyRole[] VowOrder =
    [
        PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.CasterDps, PartyRole.PhysRangedDps,
        PartyRole.ShieldHealer, PartyRole.RegenHealer,
    ];

    private DsrP6NidhoggHraesvelgrState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AiManager ai = null!;
    private readonly Plan sentTo = [];
    private readonly Plan stoodAt = [];

    public void Run(DsrP6NidhoggHraesvelgrState itsState, SimWorld itsWorld)
    {
        state = itsState;
        world = itsWorld;
        sentTo.Clear();
        stoodAt.Clear();
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt, state.EndsAt);
        var moves = new PhaseMoves(ai, clock);

        Go(moves, -3.3f, Gather);

        Go(moves, 12.3f, FirstWyrmsbreath);
        Follow(16.0f, 17.6f, () => MakingWayForHumans(FirstWyrmsbreath(), role => BreathOf(0, role)));
        Go(moves, 19.6f, SpreadForTheVow);

        Go(moves, 27.3f, () => AkhAfah(followingWithin: 0f));
        Follow(30.0f, 34.4f, () => AkhAfah(HealerIsAtTheirStack));
        Follow(34.5f, 36.6f, () => AkhAfah(Anywhere));

        Go(moves, 43.4f, FirstHallowedWings);
        Follow(46.5f, 50.6f, () => MakingWayForHumans(FirstHallowedWings(), role => role.IsTank()));

        Go(moves, 52.0f, () => RoundTheVow(0));
        PassTheVow(0);

        Go(moves, 61.0f, () => Stacked(Vector2.Zero));
        Go(moves, 69.9f, () => Stacked(AkhMornSpot(20f, 14.1f)), jitter: 0.05f);
        Go(moves, 77.85f, () => Stacked(ClearOfFires(AkhMornSpot(11.5f, 14.2f))), jitter: 0.05f);
        Go(moves, 79.41f, () => Stacked(ClearOfFires(AkhMornSpot(3f, 12.5f))), jitter: 0.05f);
        Go(moves, 80.97f, () => Stacked(ClearOfFires(AkhMornSpot(-2.5f, 12f))), jitter: 0.05f);
        Go(moves, 81.95f, () => Stacked(ClearOfFires(AkhMornSpot(-0.4f, 1.6f))), jitter: 0.05f);
        Go(moves, 84.4f, FlameLine, sprint: true);
        Follow(86.4f, 88.9f, FlameLineRoundTheHuman);

        Go(moves, 90.3f, () => RoundTheVow(1), sprint: true);
        PassTheVow(1);

        Go(moves, 96.3f, () => AkhAfah(followingWithin: 0f));
        Follow(99.0f, 103.6f, () => AkhAfah(HealerIsAtTheirStack));
        Follow(103.7f, 105.8f, () => AkhAfah(Anywhere));

        Go(moves, 113.4f, SecondHallowedWings);
        Follow(116.0f, 118.6f, () => MakingWayForHumans(SecondHallowedWings(), role => role.IsTank()));

        Go(moves, 120.3f, () => RoundTheVow(2));
        PassTheVow(2);

        Go(moves, 132.5f, SecondWyrmsbreath);
        Follow(135.4f, 137.9f, () => MakingWayForHumans(SecondWyrmsbreath(), role => BreathOf(1, role)));

        Go(moves, 139.8f, WaitForTheLastDives);
        Go(moves, 145.9f, UnderTheLastDives, jitter: 0.1f);
        Follow(147.2f, 150.9f, () => MakingWayForHumans(FrontsOfTheLastDives(), _ => true));
        foreach (var tank in Tanks) clock.Add(149.6f, () => Invulnerability(tank));

        Go(moves, 152.9f, () => RoundTheVow(3));
        PassTheVow(3);

        if (state.StartsWith != DsrP6NidhoggHraesvelgrPart.Wyrmsbreath) world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));
    }

    private void Go(PhaseMoves moves, float at, Func<Plan> plan, float jitter = 0.2f, bool sprint = false)
        => moves.Move(at, () =>
        {
            var spots = plan().Where(one => !HoldsStill(one.Key)).ToDictionary(one => one.Key, one => one.Value);
            foreach (var (role, spot) in spots) sentTo[role] = spot;
            return AiMove.Create(PerRole.All.Select(role => spots.TryGetValue(role, out var spot) ? spot : (Vector2?)null).ToArray()).NaturalOrder();
        }, jitter, sprint: sprint);

    private void Follow(float from, float until, Func<Plan> plan)
    {
        for (var at = from; at <= until; at += LookEvery)
            clock.Add(at, () =>
            {
                foreach (var (role, spot) in plan()) Send(role, spot);
            });
    }

    private void Send(PartyRole role, Vector2 to)
    {
        if (HoldsStill(role) || (sentTo.TryGetValue(role, out var last) && Vector2.Distance(last, to) < 0.3f)) return;
        sentTo[role] = to;
        ai.Move(0f, () => AiMove.Single(role, to), jitter: 0f, sprint: Vector2.Distance(Stands(role), to) > SprintsFrom);
    }

    private bool HoldsStill(PartyRole role) => world.Party.Get(role) is { } member && member.HasStatus(P6StatusId.Pyretic);

    private bool Human(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() && !world.Party.IsBotDriven(member);

    private Vector2 Stands(PartyRole role) => world.Party.Get(role) is { } member ? Flat(member.Position) : Vector2.Zero;

    private Plan MakingWayForHumans(Plan plan, Func<PartyRole, object?> kind)
    {
        foreach (var human in plan.Keys.Where(Human).ToList())
            if (InWhosePlace(human, plan, plan.Keys.Where(role => Equals(kind(role), kind(human)))) is { } other)
                (plan[human], plan[other]) = (plan[other], plan[human]);
        return plan;
    }

    private PartyRole? InWhosePlace(PartyRole human, Plan plan, IEnumerable<PartyRole> alike)
    {
        var stands = Stands(human);
        var nearest = alike.MinBy(role => Vector2.Distance(plan[role], stands));
        return nearest == human || Human(nearest) || Vector2.Distance(plan[human], stands) < Vector2.Distance(plan[nearest], stands) + ClearlyElsewhere
            ? null
            : nearest;
    }

    private static Plan Gather() => new()
    {
        [PartyRole.MainTank] = new(-4f, -3f), [PartyRole.OffTank] = new(4f, -3f),
        [PartyRole.RegenHealer] = new(-3f, 9f), [PartyRole.ShieldHealer] = new(-1f, 10f),
        [PartyRole.MeleeDpsA] = new(-3f, 2f), [PartyRole.MeleeDpsB] = new(3f, 2f),
        [PartyRole.PhysRangedDps] = new(3f, 9f), [PartyRole.CasterDps] = new(1f, 11f),
    };

    private DsrP6Breath? BreathOf(int turn, PartyRole role) => state.Tethers[turn].TryGetValue(role, out var breath) ? breath : null;

    private Plan FirstWyrmsbreath()
    {
        (PartyRole Stays, PartyRole Adjusts, Vector2 Spot)[] pairs =
        [
            (PartyRole.RegenHealer, PartyRole.ShieldHealer, PairSouthWest),
            (PartyRole.PhysRangedDps, PartyRole.CasterDps, PairSouthEast),
            (PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PairTowardsTheMiddle),
        ];
        var alike = Enumerable.Range(0, pairs.Length).Where(pair => BreathOf(0, pairs[pair].Stays) == BreathOf(0, pairs[pair].Adjusts)).ToList();
        if (alike.Count == 2)
            (pairs[alike[0]].Adjusts, pairs[alike[1]].Adjusts) = (pairs[alike[1]].Adjusts, pairs[alike[0]].Adjusts);
        var plan = new Plan();
        foreach (var (stays, adjusts, spot) in pairs)
        {
            plan[stays] = spot + new Vector2(-0.2f, 0f);
            plan[adjusts] = spot + new Vector2(0.2f, 0f);
        }
        var shared = state.Glow[0] == DsrP6Glow.Both;
        plan[PartyRole.MainTank] = shared ? new(-0.4f, -2.2f) : new(-13.2f, -13.2f);
        plan[PartyRole.OffTank] = shared ? new(0.4f, -2.2f) : new(12.6f, -13.8f);
        return plan;
    }

    private static Plan SpreadForTheVow() => new()
    {
        [PartyRole.MainTank] = new(0f, -2f), [PartyRole.OffTank] = new(2f, -1f),
        [PartyRole.RegenHealer] = new(-0.5f, 5.2f), [PartyRole.ShieldHealer] = new(2f, 5.6f),
        [PartyRole.MeleeDpsA] = new(-6.5f, 2f), [PartyRole.MeleeDpsB] = new(8.5f, 3f),
        [PartyRole.PhysRangedDps] = new(-6.5f, 11f), [PartyRole.CasterDps] = new(8.5f, 12f),
    };

    private Plan AkhAfah(float followingWithin)
    {
        var centres = new Plan { [PartyRole.RegenHealer] = new(0f, -4.8f), [PartyRole.ShieldHealer] = new(0f, 6.1f) };
        if (Healers.Where(healer => Human(healer) && Vector2.Distance(Stands(healer), centres[healer]) < followingWithin).Cast<PartyRole?>()
                .FirstOrDefault() is { } human)
        {
            var stands = Stands(human);
            var other = DsrLpdu.RolePartner(human);
            var far = stands.Y < 0.6f ? new Vector2(0f, 6.1f) : new Vector2(0f, -4.8f);
            if (Vector2.Distance(far, stands) < StacksApart - 1.5f) far = stands + Vector2.Normalize(far - stands) * StacksApart;
            centres[human] = stands;
            centres[other] = Human(other) ? Stands(other) : far;
        }
        var plan = new Plan();
        foreach (var (group, healer) in new[] { (DsrLpdu.GroupOne, PartyRole.RegenHealer), (DsrLpdu.GroupTwo, PartyRole.ShieldHealer) })
        {
            plan[healer] = centres[healer];
            foreach (var (member, nth) in group.Where(member => member != healer).Select((member, nth) => (member, nth)))
                plan[member] = centres[healer] + Around(nth, 3) * 0.8f;
        }
        return plan;
    }

    private Plan FirstHallowedWings()
    {
        var south = state.Wing[0] == DsrP6Half.North ? 1f : -1f;
        var far = state.Plumes[0] == DsrP6Plumes.Far;
        var eastIsSafe = state.NidhoggDives == DsrP6Side.West;
        var (middle, wall, party) = (eastIsSafe, far) switch
        {
            (true, false) => (new Vector2(20.2f, 2.4f), new Vector2(20.4f, 16.8f), new Vector2(2.6f, 11f)),
            (true, true) => (new Vector2(2.4f, 2.4f), new Vector2(3.0f, 20.0f), new Vector2(18.6f, 8f)),
            (false, false) => (new Vector2(-2.4f, 2.4f), new Vector2(-2.4f, 17.4f), new Vector2(-18.4f, 11f)),
            _ => (new Vector2(-19.5f, 2.4f), new Vector2(-19.5f, 19.8f), new Vector2(-3.4f, 8f)),
        };
        return UnderTheWing(Side(middle, south), Side(wall, south), Side(party, south));
    }

    private Plan SecondHallowedWings()
    {
        var south = state.Wing[1] == DsrP6Half.North ? 1f : -1f;
        var far = state.Plumes[1] == DsrP6Plumes.Far;
        var (middle, wall, party) = (state.Band[1] == DsrP6Band.HotWing, far) switch
        {
            (true, false) => (new Vector2(2f, 2f), new Vector2(20f, 2f), new Vector2(-18.6f, 2f)),
            (true, true) => (new Vector2(0f, 2f), new Vector2(-19f, 2f), new Vector2(18.6f, 2f)),
            (false, false) => (new Vector2(4.2f, 15f), new Vector2(20f, 16f), new Vector2(-18.6f, 14f)),
            _ => (new Vector2(-2f, 18.6f), new Vector2(-19.5f, 17f), new Vector2(17f, 14f)),
        };
        return UnderTheWing(Side(middle, south), Side(wall, south), Side(party, south));
    }

    private Plan UnderTheWing(Vector2 middle, Vector2 wall, Vector2 party)
    {
        var plan = new Plan { [state.MiddlePlume] = middle, [DsrLpdu.RolePartner(state.MiddlePlume)] = wall };
        foreach (var (role, nth) in PerRole.All.Where(role => !role.IsTank()).Select((role, nth) => (role, nth)))
            plan[role] = party + Around(nth, 6) * 0.6f;
        return plan;
    }

    private float TowardsTheThirdWave => DsrP6WrothFlamesState.CornerSign(state.WrothFlames.ThirdWave).Y;

    private Vector2 AkhMornSpot(float fromTheMiddle, float towardsTheThirdWave)
        => new(state.WrothFlames.CauterizeLane < 0 ? fromTheMiddle : -fromTheMiddle, towardsTheThirdWave * TowardsTheThirdWave);

    private static Plan Stacked(Vector2 centre)
        => PerRole.All.Select((role, slot) => (role, slot)).ToDictionary(one => one.role, one => centre + Around(one.slot, 8) * 0.3f);

    private Vector2 ClearOfFires(Vector2 spot)
    {
        foreach (var fire in Fires())
        {
            var away = spot - fire;
            if (away.Length() < FireClearance)
                spot += (away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : Vector2.UnitX) * (FireClearance - away.Length());
        }
        return spot;
    }

    private IEnumerable<Vector2> Fires()
        => world.Children.OfType<SimEventObject>().Where(o => o.IsAlive && o.EObjRowId == EObjId.AkhMornFire).Select(fire => Flat(fire.Position));

    private Plan FlameLine()
    {
        var hotWing = state.Band[0] == DsrP6Band.HotWing;
        var line = hotWing ? 0f : -14f * TowardsTheThirdWave;
        float[] pairs = hotWing ? [7.5f, 18.2f] : [6.9f, 18.1f];
        var plan = new Plan();
        foreach (var (role, x) in FlameOrder.Where(role => Holds(role, WrothFlame.Spreading)).Zip([-19f, -12.5f, -6f, 0f])) plan[role] = new(x, line);
        foreach (var (role, x) in FlameOrder.Where(role => Holds(role, WrothFlame.Entangled)).Zip(pairs)) plan[role] = new(x - 0.4f, line);
        foreach (var (role, x) in FlameOrder.Where(role => Holds(role, WrothFlame.None)).Zip(pairs)) plan[role] = new(x + 0.4f, line);
        return plan;
    }

    private Plan FlameLineRoundTheHuman()
    {
        var plan = FlameLine();
        if (FlameOrder.Count(Human) > 1) return MakingWayForHumans(plan, role => state.WrothFlames.Flame[role]);
        foreach (var human in FlameOrder.Where(Human))
        {
            var alike = FlameOrder.Where(role => Holds(role, state.WrothFlames.Flame[human])).ToList();
            if (InWhosePlace(human, plan, alike) is not { } other) continue;
            var spots = alike.Select(role => plan[role]).ToList();
            var place = alike.IndexOf(other);
            alike.Remove(human);
            alike.Insert(place, human);
            foreach (var (role, spot) in alike.Zip(spots)) plan[role] = spot;
        }
        return plan;
    }

    private bool Holds(PartyRole role, WrothFlame flame) => state.WrothFlames.Flame[role] == flame;

    private Plan SecondWyrmsbreath()
    {
        var south = BreathOf(1, PartyRole.RegenHealer);
        var plan = new Plan { [PartyRole.RegenHealer] = new(0f, 18.7f) };
        var north = BreathOf(1, PartyRole.ShieldHealer) != south ? PartyRole.ShieldHealer
            : BreathOf(1, PartyRole.CasterDps) != south ? PartyRole.CasterDps
            : PartyRole.PhysRangedDps;
        plan[north] = new(0f, -18.7f);
        foreach (var breath in new[] { DsrP6Breath.Fire, DsrP6Breath.Ice })
        {
            var side = breath == DsrP6Breath.Ice ? -1f : 1f;
            foreach (var (role, spot) in FlameOrder.Where(role => !role.IsTank() && !plan.ContainsKey(role) && BreathOf(1, role) == breath)
                         .Zip([new Vector2(13.4f * side, -13.0f), new Vector2(7.3f * side, -17.4f)]).ToList())
                plan[role] = spot;
        }
        var shared = state.Glow[1] == DsrP6Glow.Both;
        plan[PartyRole.MainTank] = shared ? new(-0.4f, 3.5f) : new(-14.7f, 11.9f);
        plan[PartyRole.OffTank] = shared ? new(0.4f, 3.5f) : new(14.7f, 11.9f);
        return plan;
    }

    private static Plan WaitForTheLastDives()
    {
        var plan = new Plan { [PartyRole.MainTank] = new(-4f, -17f), [PartyRole.OffTank] = new(4f, -17f) };
        foreach (var (role, nth) in PerRole.All.Where(role => !role.IsTank()).Select((role, nth) => (role, nth)))
            plan[role] = new Vector2(0f, -8f) + Around(nth, 6) * 1.5f;
        return plan;
    }

    private Plan UnderTheLastDives()
    {
        var plan = FrontsOfTheLastDives();
        var nidhoggs = state.NidhoggDivesLast == DsrP6Side.West ? -1f : 1f;
        foreach (var (role, nth) in PerRole.All.Where(role => !role.IsTank()).Select((role, nth) => (role, nth)))
        {
            var freezes = world.Party.Get(role) is { } member
                ? member.HasStatus(P6StatusId.Freezing) || (!member.HasStatus(P6StatusId.Boiling) && BreathOf(1, role) == DsrP6Breath.Ice)
                : BreathOf(1, role) == DsrP6Breath.Ice;
            plan[role] = new Vector2((freezes ? 7.3f : -7.3f) * nidhoggs, -8.7f) + Around(nth, 6) * 1f;
        }
        return plan;
    }

    private static Plan FrontsOfTheLastDives()
        => new() { [PartyRole.MainTank] = new(-9f, -19.7f), [PartyRole.OffTank] = new(9f, -19.7f) };

    private void Invulnerability(PartyRole tank)
    {
        if (world.Party.Get(tank) is { } member && member.IsAlive()) TankPresses.Invulnerability(member);
    }

    private PartyRole PlannedHolder(int pass) => pass == 0 ? state.FirstMortalVow : state.VowTakers[pass - 1];

    private Vector2 WhereTheVowPasses(int pass) => pass switch
    {
        1 when state.Band[0] == DsrP6Band.HotTail => new(0f, -3.3f * TowardsTheThirdWave),
        3 => new(0f, -20.2f),
        _ => Vector2.Zero,
    };

    private Plan RoundTheVow(int pass)
    {
        var passed = clock.Now > DsrP6NidhoggHraesvelgrScenario.VowPassesAt[pass];
        var holder = passed ? PlannedHolder(pass) : (state.VowHolder as ISimPartyMember)?.Role ?? PlannedHolder(pass);
        var taker = passed ? state.VowTakers[pass] : Taker(pass, holder);
        var at = WhereTheVowPasses(pass);
        var plan = new Plan { [holder] = at, [taker] = at + new Vector2(1.2f, 0f) };
        var others = PerRole.All.Where(role => role != holder && role != taker).ToList();
        if (pass == 3)
            foreach (var (role, x) in others.Zip([-8f, 8f, -11f, 11f, -14f, 14f])) plan[role] = new(x, at.Y);
        else if (pass == 1 && state.Band[0] == DsrP6Band.HotTail)
            foreach (var (role, spot) in FlameLine().Where(one => others.Contains(one.Key))) plan[role] = spot;
        else
            foreach (var role in others) plan[role] = Side(RoundTheMiddle(role), pass == 1 ? -TowardsTheThirdWave : 1f);
        return plan;
    }

    private static Vector2 RoundTheMiddle(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(-7.6f, -3f),
        PartyRole.OffTank => new(7.6f, -3f),
        PartyRole.RegenHealer => new(-5.4f, 6f),
        PartyRole.ShieldHealer => new(5.4f, 6f),
        PartyRole.MeleeDpsA => new(-8f, 1.5f),
        PartyRole.MeleeDpsB => new(8f, 1.5f),
        PartyRole.PhysRangedDps => new(-2.2f, 7.8f),
        _ => new(2.2f, 7.8f),
    };

    private PartyRole Taker(int pass, PartyRole holder)
    {
        return VowOrder.Prepend(state.VowTakers[pass]).FirstOrDefault(CanTake, state.VowTakers[pass]);

        bool CanTake(PartyRole role) => role != holder && world.Party.Get(role) is { } member && member.IsAlive() && !StillAtones(member, pass);
    }

    private bool StillAtones(SimCharacter member, int pass)
        => member.FindStatus(StatusId.MortalAtonement) is { } atonement
           && atonement.RemainingTime > DsrP6NidhoggHraesvelgrScenario.VowPassesAt[pass] - clock.Now;

    private void PassTheVow(int pass)
    {
        var passesAt = DsrP6NidhoggHraesvelgrScenario.VowPassesAt[pass];
        for (var at = passesAt - 3.2f; at < passesAt - 0.15f; at += LookEvery) clock.Add(at, () => BringTheVowTogether(pass, passesAt));
    }

    private void BringTheVowTogether(int pass, float passesAt)
    {
        if (state.VowHolder is not { } giver || !giver.IsAlive() || giver is not ISimPartyMember { Role: var holder }) return;
        var taker = Taker(pass, holder);
        var planned = WhereTheVowPasses(pass);
        var at = Human(holder) ? Stands(holder) : planned;
        if (Human(taker) && !Human(holder) && clock.Now > passesAt - 1.6f && Vector2.Distance(Stands(taker), Stands(holder)) > 3.5f)
        {
            at = Stands(taker);
            Send(holder, at);
        }
        var stoodInFor = clock.Now > passesAt - 1.6f && PerRole.All.Any(role => role != holder && role != taker && GoesTo(role, at)
            && world.Party.Get(role) is { } human && !StillAtones(human, pass));
        foreach (var role in PerRole.All) stoodAt[role] = Stands(role);
        foreach (var role in PerRole.All)
        {
            if (role == holder || Human(role)) continue;
            if (role == taker && !stoodInFor)
            {
                if (Vector2.Distance(sentTo.GetValueOrDefault(role, Stands(role)), at) > 1.5f) Send(role, at + new Vector2(0.8f, 0f));
                continue;
            }
            var bound = sentTo.GetValueOrDefault(role, Stands(role));
            var off = bound - at;
            if (off.Length() >= (role == taker ? TakerSteppedOff - 0.1f : VowClearance)) continue;
            Send(role, SteppedOff(bound, at, role == taker ? TakerSteppedOff : VowSteppedOff));
        }
    }

    private bool GoesTo(PartyRole role, Vector2 at)
    {
        var away = Vector2.Distance(Stands(role), at);
        return Human(role) && away < 6f && stoodAt.TryGetValue(role, out var before) && away < Vector2.Distance(before, at) + 0.05f;
    }

    private Vector2 SteppedOff(Vector2 bound, Vector2 at, float away)
        => Enumerable.Range(0, 24).Select(nth => at + Around(nth, 24) * away)
            .Where(spot => MathF.Max(MathF.Abs(spot.X), MathF.Abs(spot.Y)) < InsideTheWalls)
            .OrderBy(spot => Fires().Count(fire => Vector2.Distance(fire, spot) < FireClearance)).ThenBy(spot => Vector2.Distance(spot, bound)).First();

    private static Vector2 Side(Vector2 spot, float south) => spot with { Y = spot.Y * south };

    private static Vector2 Around(int nth, int of)
    {
        var radians = 2f * MathF.PI * nth / of;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);
}
