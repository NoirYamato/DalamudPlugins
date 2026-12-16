using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.P3Titan.UwuP3TitanState;

namespace AnoMech.Scenarios.Uwu.P3Titan;

public sealed class UwuP3TitanLpduAi : IScenarioAi<UwuP3TitanState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float PlanSpeed = 6f;
    private const float ReactionDelay = 0.3f;
    private const float DepartSpread = 0.3f;
    private const float SearchStep = 0.5f;
    private const int WaysTried = 400;
    private const float HazardMargin = 1.2f;
    private const float TightMargin = 0.9f;
    private const float RoomTie = 0.05f;
    private const float Spread = 0.6f;
    private const float TightSpread = 0.3f;
    // Right on the wall for his landing, where the user's party stood (18 to 19 y out, the wall at 19.4): the landing
    // kills inside 17 y.
    private const float OnTheWall = 18.4f;
    // How far out the planned spots reach before the first jump shrinks the floor.
    private const float WallRadius = 17.5f;
    private const float WeightStep = 8f;
    private const float OppositeTheFirstJump = 13.5f;
    private const float UpheavalStandOff = 3.8f;
    private const float OppositeTheSecondJump = 10f;
    private const float AfterTheSecondShrink = 8.5f;
    private const float WallSideOfTitan = 7.5f;
    private const float MerryGoRoundRadius = 11.2f;
    private const float FloorMargin = 0.6f;
    private const float MerryGoRoundStep = 40f;
    private const float MainTankFromTitan = 7f;
    private const float KeepsTitanOffTheWall = 8f;
    private const float TitansReach = 7.5f;
    private const float ReachDetour = 3f;
    private const float LastStackRadius = 6.5f;

    private static readonly Vector2 WaymarkA = new(-0.125f, -7f);
    private static readonly Vector2 WaymarkC = new(-0.125f, 7f);
    private static readonly Vector2 WaymarkFour = new(-0.125f, 0f);

    private static readonly Dictionary<PartyRole, (float Bearing, float Out)> HealerGaolLandslide = new()
    {
        [PartyRole.MainTank] = (-80f, 8.4f),
        [PartyRole.OffTank] = (1f, 9.4f),
        [PartyRole.MeleeDpsA] = (56f, 7.3f),
        [PartyRole.MeleeDpsB] = (56f, 7.3f),
        [PartyRole.PhysRangedDps] = (-162f, 8.9f),
        [PartyRole.CasterDps] = (-170f, 8.7f),
        [PartyRole.RegenHealer] = (-151f, 8.3f),
        [PartyRole.ShieldHealer] = (-145f, 9f),
    };

    private static readonly Dictionary<PartyRole, (float Bearing, float Out)> HealerGaolSecondSet = new()
    {
        [PartyRole.MainTank] = (-61f, 10.2f),
        [PartyRole.OffTank] = (12f, 9.2f),
        [PartyRole.MeleeDpsA] = (18f, 9f),
        [PartyRole.MeleeDpsB] = (18f, 9f),
        [PartyRole.PhysRangedDps] = (180f, 9.1f),
        [PartyRole.CasterDps] = (-179f, 8.9f),
        [PartyRole.RegenHealer] = (-146f, 9.9f),
        [PartyRole.ShieldHealer] = (-145f, 9.5f),
    };
    private static readonly Vector2 MainTankWeightStep = new(-6.4f, -4f);
    private static readonly Vector2 TitansLeft = new(11f, -6f);
    private static readonly Vector2 TitansRight = new(11.5f, 6f);
    private static readonly PartyRole[] TanksAndMelee = [PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];

    private UwuP3TitanState state = null!;
    private SimWorld world = null!;

    private const float MarksTheGaols = 46.31f;
    private const float ClearsTheMarks = 58.0f;

    internal sealed record Beat(float At, Func<Vector2?[]> Spots, bool Plans = false, float Jitter = 0.3f, float? Arrival = null, float Until = float.MaxValue, bool KeepsTitan = false,
        float? ThenAt = null, float ThenUntil = float.MaxValue)
    {
        public float? ReachFor(PartyRole seat) => KeepsTitan && seat == PartyRole.MainTank ? TitansReach : null;
    }

    public void Run(UwuP3TitanState s, SimWorld w)
    {
        Bind(s, w);
        var ai = new AiManager(world);
        var startsAt = state.StartsAt;
        var beats = Beats();
        // A later start finds each seat where its last beat sent it.
        world.Events.Add(0f, () => PutEveryoneOn(startsAt > 0f ? LastSpots.Before(startsAt, beats.Select(beat => (beat.At, beat.Spots))) : OnTheNorthWall()));
        foreach (var beat in beats.Where(beat => beat.At >= startsAt))
            ai.Move(beat.At - startsAt, () => AiMove.Create(SpotsOf(beat)).NaturalOrder(), beat.Jitter, beat.Arrival - startsAt);
        if (state.Automarkers != Automarkers.On || startsAt > MarksTheGaols) return;
        ai.Automarker(MarksTheGaols - startsAt, MarkTheGaolsInPriority);
        ai.Automarker(ClearsTheMarks - startsAt, () => []);
    }

    internal void Bind(UwuP3TitanState s, SimWorld w)
    {
        state = s;
        world = w;
    }

    internal IReadOnlyList<Beat> Beats() =>
    [
        new(0.1f, OnTheNorthWall, Jitter: 0.1f),
        new(6.1f, PartyOnAMainTankOnCLightTakerIntoIfritsLight, Jitter: 0.1f),
        new(8.6f, PartyOnAMainTankOnC),
        new(24.7f, () => PartyAndMainTankStep(1f), Plans: true),
        new(27.8f, () => PartyAndMainTankStep(0f), Plans: true),
        new(30.8f, () => Gather(At(state.FirstJumpBearing + 180f, OppositeTheFirstJump), Spread), Arrival: 35.67f),
        new(36.0f, () => Gather(state.FromJumpFrame(new Vector2(JumpRadius - UpheavalStandOff, 0f)), 0.1f), Jitter: 0f, Arrival: 40.1f),
        new(40.1f, () => Gather(UpheavalStandingSpot(), 0.1f), Jitter: 0f, Arrival: 43.85f),
        new(46.8f, JailedBesideTheirGaolSpotsOutOfTheLandslide, Jitter: 0f),
        new(46.8f, StackOnTheAxisToBaitTheLandslide, Jitter: 0f, Arrival: 48.49f),
        new(48.6f, () => PartyOffTheAxis(new Vector2(-0.8f, -6.1f)), Jitter: 0f, Arrival: 50.73f),
        new(48.6f, () => Only(PartyRole.MainTank, state.FromJumpFrame(new Vector2(-11f, -5f * state.SafeSide))), Arrival: 50.73f),
        new(50.70f, JailedIntoTheChain, Jitter: 0.5f, Arrival: 51.26f),
        new(50.75f, StackOnTheAxisToBaitTheLandslide, Jitter: 0f, Arrival: 53.0f),
        new(53.1f, () => Baiters(state.FromJumpFrame(new Vector2(-8f, -6f * state.SafeSide))), Jitter: 0f, Arrival: 54.81f),
        new(56.3f, () => FreedOutOfItsSludge(0), Jitter: 0f),
        new(56.95f, () => FreedOutOfItsSludge(1), Jitter: 0f),
        new(57.3f, () => TheTumults(withTheGaoled: false), Jitter: 0f),
        new(57.6f, () => FreedOutOfItsSludge(2), Jitter: 0f),
        new(59.0f, () => TheTumults(withTheGaoled: true), Jitter: 0f),
        new(70.4f, () => TheTumults(withTheGaoled: true), Plans: true),
        new(73.4f, () => TheTumults(withTheGaoled: true), Plans: true),
        new(76.3f, () => TheTumults(withTheGaoled: true), Plans: true, Until: 78.0f),
        new(78.05f, () => TheTumults(withTheGaoled: true), Plans: true),
        new(80.5f, () => TheTumults(withTheGaoled: true)),
        new(84.8f, () => Gather(At(state.SecondJumpBearing + 180f, OppositeTheSecondJump), Spread)),
        new(90.3f, PartyAfterTheSecondShrinkOffTankToTitan),
        new(92.6f, TheHealersGaol, Jitter: 0.1f),
        new(105.2f, () => OutOfTheHealersGaol(HealerGaolLandslide), Plans: true, Until: 106.9f),
        new(106.85f, () => OutOfTheHealersGaol(HealerGaolSecondSet), Plans: true),
        new(109.2f, TheHealersGaol),
        new(125.0f, () => MerryGoRound(0f)),
        new(126.3f, () => MerryGoRound(0f), Plans: true, Until: 129.9f, KeepsTitan: true),
        new(128.5f, () => MerryGoRound(-MerryGoRoundStep), Plans: true, Until: 131.5f, KeepsTitan: true),
        new(131.5f, () => MerryGoRound(0f), Plans: true, Until: 134.6f, KeepsTitan: true),
        new(134.4f, () => MerryGoRound(-MerryGoRoundStep), Plans: true, Until: 137.1f, KeepsTitan: true),
        new(134.6f, () => MerryGoRound(-MerryGoRoundStep), Plans: true, Until: 137.1f, KeepsTitan: true, ThenAt: 136.6f, ThenUntil: 138.8f),
        new(136.6f, () => MerryGoRound(-MerryGoRoundStep), Plans: true, Until: 138.8f, KeepsTitan: true),
        new(138.6f, () => MerryGoRound(-MerryGoRoundStep), Plans: true, KeepsTitan: true),
        new(140.7f, TheLastBusters, Plans: true, KeepsTitan: true),
        new(151.2f, TheLastBusters, Plans: true, KeepsTitan: true),
        new(154.25f, TheLastBusters, Plans: true, KeepsTitan: true),
        new(157.25f, TheLastBusters, Plans: true, KeepsTitan: true),
        new(160.5f, TheLastBusters),
        new(175.5f, () => Only(state.TakesTitansLight, state.TitanAt), Jitter: 0f),
    ];

    private Vector2?[] OnTheNorthWall()
    {
        var spots = Ring(At(0f, OnTheWall), Spread);
        spots[(int)state.TakesIfritsLight] = At(state.IfritFell, OnTheWall);
        return spots;
    }

    private void PutEveryoneOn(Vector2?[] spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private static Vector2?[] PartyOnAMainTankOnC()
    {
        var spots = Ring(WaymarkA, Spread);
        spots[(int)PartyRole.MainTank] = WaymarkC;
        return spots;
    }

    private Vector2?[] PartyOnAMainTankOnCLightTakerIntoIfritsLight()
    {
        var spots = PartyOnAMainTankOnC();
        spots[(int)state.TakesIfritsLight] = state.IfritsLight;
        return spots;
    }

    private static Vector2?[] PartyAndMainTankStep(float steps)
    {
        var spots = Ring(WaymarkA + new Vector2(WeightStep * steps, 0f), Spread);
        spots[(int)PartyRole.MainTank] = WaymarkC + MainTankWeightStep * steps;
        return spots;
    }

    private Vector2?[] Gather(Vector2 anchor, float spread) => Ring(anchor, spread);

    private Vector2 UpheavalStandingSpot()
    {
        var titan = new Vector2(JumpRadius, 0f);
        var landing = new Vector2(-13.5f, 4f * state.SafeSide);
        return state.FromJumpFrame(titan + Vector2.Normalize(landing - titan) * UpheavalStandOff);
    }

    private Vector2 BesideGaolSpot(int order) => state.FromJumpFrame(order switch
    {
        0 => new Vector2(-6.7f, 3.8f * state.SafeSide),
        1 => new Vector2(0f, 3.8f * state.SafeSide),
        _ => new Vector2(5.5f, 3.5f * state.SafeSide),
    });

    private Vector2?[] JailedBesideTheirGaolSpotsOutOfTheLandslide()
    {
        var spots = new Vector2?[8];
        for (var i = 0; i < state.GaolTargets.Count; i++) spots[(int)state.GaolTargets[i]] = BesideGaolSpot(i);
        return spots;
    }

    private Vector2?[] JailedIntoTheChain()
    {
        var spots = new Vector2?[8];
        for (var i = 0; i < state.GaolTargets.Count; i++) spots[(int)state.GaolTargets[i]] = state.GaolSpot(i);
        return spots;
    }

    private Vector2?[] StackOnTheAxisToBaitTheLandslide() => Baiters(state.FromJumpFrame(new Vector2(-11f, 0f)));

    private Vector2?[] Baiters(Vector2 anchor)
    {
        var spots = new Vector2?[8];
        var ring = Ring(anchor, TightSpread);
        foreach (var role in PerRole.All)
            if (!state.GaolTargets.Contains(role)) spots[(int)role] = ring[(int)role];
        return spots;
    }

    private Vector2?[] PartyOffTheAxis(Vector2 jumpFrameSpot)
    {
        var spots = Baiters(state.FromJumpFrame(jumpFrameSpot));
        spots[(int)PartyRole.MainTank] = null;
        return spots;
    }

    private Vector2?[] FreedOutOfItsSludge(int order)
    {
        var spots = new Vector2?[8];
        var prisoner = state.GaolTargets[order];
        var gaol = state.Gaols.TryGetValue(prisoner, out var stood) ? stood : state.GaolSpot(order);
        spots[(int)prisoner] = gaol + state.FromJumpFrame(new Vector2(0f, -7f));
        return spots;
    }

    private Vector2?[] TheTumults(bool withTheGaoled)
    {
        var spots = Ring(state.FromJumpFrame(TitansLeft), TightSpread);
        spots[(int)PartyRole.OffTank] = state.FromJumpFrame(TitansRight);
        if (!withTheGaoled)
            foreach (var role in state.GaolTargets) spots[(int)role] = null;
        return spots;
    }

    private Vector2?[] PartyAfterTheSecondShrinkOffTankToTitan()
    {
        var spots = Gather(At(state.SecondJumpBearing + 180f, AfterTheSecondShrink), Spread);
        spots[(int)PartyRole.OffTank] = At(state.SecondJumpBearing, WallSideOfTitan);
        return spots;
    }

    private Vector2?[] TheHealersGaol()
    {
        var near = state.SecondJumpBearing;
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = At(near - 110f, 2f);
        spots[(int)PartyRole.OffTank] = At(near, 6.6f);
        spots[(int)PartyRole.MeleeDpsA] = At(near + 180f, 2f) + SpreadOffset(0, Spread);
        spots[(int)PartyRole.MeleeDpsB] = At(near + 180f, 2f) + SpreadOffset(4, Spread);
        spots[(int)PartyRole.PhysRangedDps] = At(near + 180f, 3f);
        spots[(int)PartyRole.CasterDps] = At(near + 180f, 4f);
        spots[(int)OtherHealer] = At(near - 137f, 3.7f);
        spots[(int)state.JailedHealer] = WaymarkFour;
        return spots;
    }

    private Vector2?[] OutOfTheHealersGaol(IReadOnlyDictionary<PartyRole, (float Bearing, float Out)> layout)
    {
        var near = state.SecondJumpBearing;
        var spots = new Vector2?[8];
        foreach (var role in PerRole.All)
        {
            var seat = role == state.JailedHealer ? PartyRole.RegenHealer : role == OtherHealer ? PartyRole.ShieldHealer : role;
            var (bearing, outward) = layout[seat];
            spots[(int)role] = At(near + bearing, outward) + SpreadOffset((int)role, TightSpread);
        }
        return spots;
    }

    private PartyRole OtherHealer => state.JailedHealer == PartyRole.RegenHealer ? PartyRole.ShieldHealer : PartyRole.RegenHealer;

    private Vector2?[] MerryGoRound(float step)
    {
        var spots = new Vector2?[8];
        var near = state.SecondJumpBearing;
        foreach (var role in PerRole.All)
        {
            var wall = TanksAndMelee.Contains(role) ? near : near + 180f;
            spots[(int)role] = At(wall + step, MerryGoRoundRadius) + SpreadOffset((int)role, TightSpread);
        }
        spots[(int)PartyRole.MainTank] = WithinTitansReach(spots[(int)PartyRole.MainTank]!.Value);
        return spots;
    }

    private Vector2 WithinTitansReach(Vector2 spot)
    {
        var titan = state.TitanAt;
        var apart = Vector2.Distance(titan, spot);
        return apart <= MainTankFromTitan ? spot : titan + (spot - titan) * (MainTankFromTitan / apart);
    }

    private Vector2?[] TheLastBusters()
    {
        var spots = Ring(At(state.SecondJumpBearing + 180f, LastStackRadius), Spread);
        spots[(int)PartyRole.MainTank] = At(state.SecondJumpBearing, KeepsTitanOffTheWall);
        return spots;
    }

    private Dictionary<PartyRole, Sign> MarkTheGaolsInPriority() =>
        state.GaolTargets.Select((role, order) => (role, order)).ToDictionary(x => x.role, x => Sign.Attack1 + x.order);

    private static Vector2?[] Ring(Vector2 anchor, float spread)
    {
        var spots = new Vector2?[8];
        for (var slot = 0; slot < 8; slot++) spots[slot] = anchor + SpreadOffset(slot, spread);
        return spots;
    }

    private static Vector2 SpreadOffset(int slot, float spread)
    {
        var angle = slot * MathF.PI / 4f;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * spread;
    }

    private static Vector2?[] Only(PartyRole seat, Vector2 spot)
    {
        var spots = new Vector2?[8];
        spots[(int)seat] = spot;
        return spots;
    }

    internal Vector2?[] SpotsOf(Beat beat) => beat.Plans ? Plan(beat) : beat.Spots();

    private Vector2?[] Plan(Beat beat)
    {
        var spots = beat.Spots();
        var depart = beat.At + ReactionDelay;
        var planned = (Vector2?[])spots.Clone();
        for (var slot = 0; slot < 8; slot++)
        {
            if (spots[slot] is not { } preferred || world.Party.Get(slot) is not { } member || !member.IsAlive()) continue;
            var from = Flat(member.Position);
            var then = beat.ThenAt is { } thenAt ? (thenAt, beat.ThenUntil) : ((float, float)?)null;
            var anywhere = NearestClear(preferred, from, beat.At, depart, beat.Until, then: then);
            planned[slot] = beat.ReachFor((PartyRole)slot) is { } reach
                && NearestClear(preferred, from, beat.At, depart, beat.Until, reach, then: then) is { } inReach
                && (anywhere is not { } spot || Vector2.Distance(inReach, preferred) <= Vector2.Distance(spot, preferred) + ReachDetour)
                    ? inReach
                    : anywhere;
            if (planned[slot] is null && then is not null) planned[slot] = NearestClear(preferred, from, beat.At, depart, beat.Until);
            planned[slot] ??= NearestClear(preferred, from, beat.At, depart, beat.Until, margin: TightMargin);
            if (planned[slot] is null) planned[slot] = Roomiest(preferred, from, beat.At, depart, beat.Until);
        }
        return planned;
    }

    internal Vector2? NearestClear(Vector2 preferred, Vector2 from, float now, float depart, float until = float.MaxValue, float? withinOfTitan = null,
        float margin = HazardMargin, (float At, float Until)? then = null)
    {
        var hazards = state.Hazards.Where(hazard => hazard.At > now && hazard.At <= until).ToList();
        if (hazards.Count == 0 && then is null) return preferred;
        var reach = Reach(now);
        var steps = Steps(preferred, reach);
        var candidates = new List<(Vector2 Spot, float Shift)>();
        for (var i = -steps; i <= steps; i++)
            for (var j = -steps; j <= steps; j++)
            {
                var offset = new Vector2(i, j) * SearchStep;
                var shift = offset.Length();
                var spot = preferred + offset;
                if (spot.Length() > reach) continue;
                if (withinOfTitan is { } within && Vector2.Distance(spot, state.TitanAt) > within) continue;
                if (!hazards.All(hazard => ClearAsItLands(from, spot, depart, hazard, margin))) continue;
                candidates.Add((spot, shift));
            }
        var ordered = candidates.OrderBy(candidate => candidate.Shift);
        if (then is not { } next) return ordered.Select(candidate => (Vector2?)candidate.Spot).FirstOrDefault();
        return ordered.Take(WaysTried).Where(candidate => HasAWayOn(candidate.Spot, preferred, next.At, next.Until))
            .Select(candidate => (Vector2?)candidate.Spot).FirstOrDefault();
    }

    private bool HasAWayOn(Vector2 from, Vector2 preferred, float now, float until)
    {
        var hazards = state.Hazards.Where(hazard => hazard.At > now && hazard.At <= until).ToList();
        var depart = now + ReactionDelay;
        var reach = Reach(now);
        var steps = Steps(preferred, reach) / 2;
        for (var i = -steps; i <= steps; i++)
            for (var j = -steps; j <= steps; j++)
            {
                var spot = preferred + new Vector2(i, j) * (2f * SearchStep);
                if (spot.Length() > reach) continue;
                if (hazards.All(hazard => ClearAsItLands(from, spot, depart, hazard, HazardMargin))) return true;
            }
        return false;
    }

    private Vector2 Roomiest(Vector2 preferred, Vector2 from, float now, float depart, float until)
    {
        var hazards = state.Hazards.Where(hazard => hazard.At > now && hazard.At <= until).ToList();
        var reach = Reach(now);
        var steps = Steps(preferred, reach);
        var best = preferred;
        float[]? bestRoom = null;
        var spots = new List<Vector2>();
        for (var i = -steps; i <= steps; i++)
            for (var j = -steps; j <= steps; j++)
            {
                var spot = preferred + new Vector2(i, j) * SearchStep;
                if (spot.Length() <= reach) spots.Add(spot);
            }
        foreach (var spot in spots.OrderBy(spot => Vector2.Distance(spot, preferred)))
        {
            var room = hazards.Select(hazard => RoomAsItLands(from, spot, depart, hazard)).OrderBy(r => r).ToArray();
            if (bestRoom is not null && !Roomier(room, bestRoom)) continue;
            best = spot;
            bestRoom = room;
        }
        return best;
    }

    private static bool Roomier(float[] room, float[] than)
    {
        for (var i = 0; i < room.Length; i++)
        {
            if (room[i] > than[i] + RoomTie) return true;
            if (room[i] < than[i] - RoomTie) return false;
        }
        return false;
    }

    private static int Steps(Vector2 preferred, float reach) => (int)MathF.Ceiling((reach + preferred.Length()) / SearchStep);

    private static float Reach(float now) => now < 36.7f ? WallRadius : now < 91.04f ? FirstShrinkRadius - 1f : SecondShrinkRadius - FloorMargin;

    private static float RoomAsItLands(Vector2 from, Vector2 to, float depart, Hazard hazard) =>
        WhereItMayBe(from, to, depart, hazard.At).Min(hazard.Clearance);

    private static bool ClearAsItLands(Vector2 from, Vector2 to, float depart, Hazard hazard, float margin) =>
        !WhereItMayBe(from, to, depart, hazard.At).Any(spot => hazard.Catches(spot, margin));

    private static IEnumerable<Vector2> WhereItMayBe(Vector2 from, Vector2 to, float depart, float at)
    {
        var distance = Vector2.Distance(from, to);
        var direction = distance > 0.01f ? (to - from) / distance : Vector2.Zero;
        var least = MathF.Min(distance, PlanSpeed * MathF.Max(0f, at - depart - DepartSpread));
        var most = MathF.Min(distance, AiManager.RunSpeed * MathF.Max(0f, at - depart + ReactionDelay));
        for (var walked = least; walked < most; walked += SearchStep) yield return from + direction * walked;
        yield return from + direction * most;
    }

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
}
