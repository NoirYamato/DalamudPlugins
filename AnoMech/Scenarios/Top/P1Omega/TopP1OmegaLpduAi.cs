using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopP1Constants;

namespace AnoMech.Scenarios.Top.P1Omega;

public sealed class TopP1OmegaLpduAi : IScenarioAi<TopP1OmegaState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    public static readonly IReadOnlyList<PartyRole> Priority =
    [
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.RegenHealer, PartyRole.ShieldHealer,
    ];

    public static readonly IReadOnlyList<PartyRole> GroupOne =
        [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];

    private const float SprintsFrom = 12f;
    private const float FirstRoundFrom = 18.6f;
    private const float NextRoundAfterBlaster = 0.6f;
    private const float HoldersWalkOutBefore = 3.6f;
    private const float GrabAfterBlaster = 0.1f;
    private const float NumbersLineUpFrom = 15.6f;
    private const float PantokratorClockFrom = 56.25f;
    private const float PreSpotFrom = 71.05f;
    private const float FirstSpotFrom = 73.05f;
    private const float WaveCannonFrom = 101.0f;
    private const float InvulnerabilityAt = 106.9f;
    private const float CarrotStep = 40f;

    private static readonly Dictionary<PartyRole, float> NumbersClock = new()
    {
        [PartyRole.MainTank] = 0f, [PartyRole.OffTank] = 180f, [PartyRole.MeleeDpsA] = 315f,
        [PartyRole.MeleeDpsB] = 45f, [PartyRole.PhysRangedDps] = 225f, [PartyRole.CasterDps] = 135f,
        [PartyRole.RegenHealer] = 270f, [PartyRole.ShieldHealer] = 90f,
    };

    private static readonly Dictionary<PartyRole, float> PullStack = new()
    {
        [PartyRole.OffTank] = 180f, [PartyRole.RegenHealer] = 135f, [PartyRole.ShieldHealer] = 225f,
        [PartyRole.MeleeDpsA] = 150f, [PartyRole.MeleeDpsB] = 210f, [PartyRole.PhysRangedDps] = 165f,
        [PartyRole.CasterDps] = 195f,
    };

    private static readonly Dictionary<PartyRole, float> PantokratorClock = new()
    {
        [PartyRole.MeleeDpsA] = 315f, [PartyRole.MainTank] = 345f, [PartyRole.PhysRangedDps] = 15f,
        [PartyRole.RegenHealer] = 45f, [PartyRole.ShieldHealer] = 135f, [PartyRole.OffTank] = 165f,
        [PartyRole.MeleeDpsB] = 195f, [PartyRole.CasterDps] = 225f,
    };

    private static readonly Dictionary<PartyRole, (float R, float Bearing)> WaveCannonSpots = new()
    {
        [PartyRole.MainTank] = (15f, 350f), [PartyRole.OffTank] = (15f, 10f),
        [PartyRole.RegenHealer] = (10f, 270f), [PartyRole.MeleeDpsA] = (10f, 232f),
        [PartyRole.PhysRangedDps] = (10f, 196f), [PartyRole.CasterDps] = (10f, 164f),
        [PartyRole.MeleeDpsB] = (10f, 128f), [PartyRole.ShieldHealer] = (10f, 90f),
    };

    private static readonly (PartyRole A, PartyRole B, int Mask)[] Swaps =
    [
        (PartyRole.MainTank, PartyRole.OffTank, 8), (PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, 4),
        (PartyRole.PhysRangedDps, PartyRole.CasterDps, 2), (PartyRole.RegenHealer, PartyRole.ShieldHealer, 1),
    ];

    private static readonly Dictionary<(int Spot, int Number), (float Phi, float R)> PantokratorSpots = new()
    {
        [(1, 1)] = (53f, 14.2f), [(2, 1)] = (57f, 15.2f), [(3, 1)] = (59f, 16f),
        [(4, 1)] = (53.5f, 17f), [(4, 2)] = (53f, 14.2f), [(5, 1)] = (48.5f, 13.5f), [(5, 2)] = (57f, 15.2f),
        [(6, 2)] = (59f, 16f), [(7, 2)] = (53.5f, 17f), [(7, 3)] = (53f, 14.2f), [(8, 2)] = (48.5f, 13.5f),
        [(8, 3)] = (57f, 15.2f), [(9, 3)] = (59f, 16f), [(10, 3)] = (53.5f, 17f), [(10, 4)] = (53f, 14.2f),
        [(11, 3)] = (48.5f, 13.5f), [(11, 4)] = (57f, 15.2f), [(12, 4)] = (59f, 16f), [(13, 4)] = (59f, 16f),
    };

    private const float PantokratorPhi = 45f;
    private const float PantokratorRadius = 11.2f;

    public static readonly IReadOnlyList<float> SpotMovesAt = SpotMoves();

    private TopP1OmegaState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private Dictionary<PartyRole, int> pantokratorGroup = [];

    public void Run(TopP1OmegaState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        pantokratorGroup = PantokratorGroups(state);
        world.Events.Add(0f, PlaceEveryone);
        clock.Add(InvulnerabilityAt, () => InvulnerabilityFor(PartyRole.MainTank));
        clock.Add(InvulnerabilityAt, () => InvulnerabilityFor(PartyRole.OffTank));
    }

    public void Tick(TopP1OmegaState s, SimWorld w, float delta)
    {
        var now = clock.Now;
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive() || !world.Party.IsBotDriven(member)) continue;
            var spot = Want(seat, now);
            var from = Flat(member.Position);
            var speed = Vector2.Distance(from, spot) > SprintsFrom ? AiManager.SprintSpeed : AiManager.RunSpeed;
            Go(member, Carrot(from, spot), speed);
        }
    }

    public Vector2 Want(PartyRole seat, float now)
    {
        if (now >= WaveCannonFrom) return WaveCannonSpot(seat);
        if (now >= PreSpotFrom) return PantokratorSpot(seat, now);
        if (now >= PantokratorClockFrom) return Polar(2.5f, PantokratorClock[seat]);
        if (now >= FirstRoundFrom) return RoundSpot(seat, Round(now), now);
        if (now >= NumbersLineUpFrom) return NumbersLineUp(seat);
        return seat == PartyRole.MainTank ? new Vector2(0f, -2.5f) : Polar(3f, PullStack[seat]);
    }

    public static int Round(float now)
    {
        var round = 0;
        for (var k = 0; k < TopP1OmegaState.Rounds - 1; k++)
            if (now >= TopP1OmegaScenario.BlastersAt[k] + NextRoundAfterBlaster) round = k + 1;
        return round;
    }

    private Vector2 NumbersLineUp(PartyRole seat)
    {
        if (state.ProgramLoopNumber(seat) == 3) return Polar(1f, PairIndex(seat, state.ProgramLoopNumber) == 0 ? 0f : 180f);
        return Polar(4.5f, NumbersClock[seat]);
    }

    private Vector2 RoundSpot(PartyRole seat, int round, float now)
    {
        var n = state.ProgramLoopNumber(seat);
        var i = PairIndex(seat, state.ProgramLoopNumber);
        var towers = SortedTowers(round);
        var free = FreeCardinals(towers);
        var role = ((n - 1 - round) % 4 + 4) % 4;
        var blaster = TopP1OmegaScenario.BlastersAt[round];
        return role switch
        {
            0 => Polar(P1Geometry.TowerRing, towers[i]),
            1 => Polar(4f, IdleBearing(towers, i)),
            2 => now < blaster - HoldersWalkOutBefore ? Polar(1f, free[i]) : Polar(19f, free[i]),
            _ => round < TopP1OmegaState.Rounds - 1 && now >= blaster + GrabAfterBlaster
                ? Polar(3f, free[i])
                : Polar(3f, free[i] + 30f),
        };
    }

    private float[] SortedTowers(int round)
    {
        var (a, b) = state.TowerPairs[round];
        return new[] { a, b }.OrderBy(bearing => (bearing + 14f) % 360f).ToArray();
    }

    public static float Cardinal(float bearing) => Norm(MathF.Round(bearing / 90f) * 90f);

    private static float[] FreeCardinals(float[] towers)
    {
        var used = towers.Select(Cardinal).ToHashSet();
        return new[] { 0f, 90f, 180f, 270f }.Where(c => !used.Contains(c)).ToArray();
    }

    private static float IdleBearing(float[] towers, int i)
    {
        var cardinals = towers.Select(Cardinal).OrderBy(c => c).ToArray();
        if (MathF.Abs(Delta(cardinals[0], cardinals[1])) > 135f) return cardinals[i];
        var low = Norm(cardinals[0] + 90f) == cardinals[1] ? cardinals[0] : cardinals[1];
        return low + 45f + (i == 0 ? -15f : 15f);
    }

    private int PairIndex(PartyRole seat, Func<PartyRole, int> number)
    {
        var n = number(seat);
        var partner = PerRole.All.First(other => other != seat && number(other) == n);
        return Rank(seat) < Rank(partner) ? 0 : 1;
    }

    private static int Rank(PartyRole seat) => Priority.ToList().IndexOf(seat);

    public static Dictionary<PartyRole, int> PantokratorGroups(TopP1OmegaState state)
    {
        var best = 0;
        var bestSwaps = int.MaxValue;
        for (var mask = 15; mask >= 0; mask--)
        {
            var groups = GroupsUnder(mask);
            var fits = new[] { 0, 1 }.All(g =>
                groups.Where(pair => pair.Value == g).Select(pair => state.PantokratorNumber(pair.Key)).Distinct().Count() == 4);
            var swaps = System.Numerics.BitOperations.PopCount((uint)mask);
            if (!fits || swaps >= bestSwaps) continue;
            best = mask;
            bestSwaps = swaps;
        }
        return bestSwaps == int.MaxValue ? GroupsUnder(0) : GroupsUnder(best);
    }

    private static Dictionary<PartyRole, int> GroupsUnder(int mask)
    {
        var groups = PerRole.All.ToDictionary(seat => seat, seat => GroupOne.Contains(seat) ? 0 : 1);
        foreach (var (a, b, bit) in Swaps)
        {
            if ((mask & bit) == 0) continue;
            (groups[a], groups[b]) = (groups[b], groups[a]);
        }
        return groups;
    }

    private Vector2 PantokratorSpot(PartyRole seat, float now)
    {
        var g = pantokratorGroup[seat];
        var start = state.FlameStart;
        if (now < FirstSpotFrom) return Polar(PantokratorRadius, start + 90f + GroupSide(start, 1) + 180f * g);
        var turn = state.FlameTurn;
        var spot = SpotIndex(now);
        var n = state.PantokratorNumber(seat);
        var (phi, r) = PantokratorSpots.TryGetValue((spot, n), out var moved) ? moved : (PantokratorPhi, PantokratorRadius);
        return Polar(r, start + 30f * turn * spot + turn * phi + 180f * g + GroupSide(start, turn));
    }

    private static int SpotIndex(float now)
    {
        var spot = 0;
        for (var k = 0; k < SpotMovesAt.Count; k++)
            if (now >= SpotMovesAt[k]) spot = k + 1;
        return spot;
    }

    private static IReadOnlyList<float> SpotMoves()
    {
        var moves = new List<float>();
        for (var k = 0; k < TopP1OmegaState.FlamePairs - 1; k++)
        {
            var decides = TopP1OmegaScenario.FlamePairsFrom + TopP1OmegaScenario.FlamePairsApart * k
                + TopP1OmegaScenario.FlameDecidesAfter;
            var t = decides + 0.05f;
            foreach (var snap in TopP1OmegaScenario.SnapsAt)
                if (snap > decides - 0.01f && snap < t + 0.3f) t = MathF.Max(t, snap + 0.05f);
            moves.Add(t);
        }
        return moves;
    }

    private static float GroupSide(float start, int turn)
    {
        var mid = Norm(start + 90f * turn);
        var toNorth = MathF.Min(mid, 360f - mid);
        var across = Norm(mid + 180f);
        var acrossToNorth = MathF.Min(across, 360f - across);
        if (MathF.Abs(toNorth - acrossToNorth) < 1e-3f) return mid < 180f ? 0f : 180f;
        return toNorth < acrossToNorth ? 0f : 180f;
    }

    private static Vector2 WaveCannonSpot(PartyRole seat)
    {
        var (r, bearing) = WaveCannonSpots[seat];
        return Polar(r, bearing);
    }

    private void InvulnerabilityFor(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } tank && tank.IsAlive()) TankPresses.Invulnerability(tank);
    }

    private void PlaceEveryone()
    {
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            var spot = Want(seat, clock.StartsAt);
            member.StopMoving();
            member.SetPosition(new Placement(Lift(spot), 0f).Face(Vector3.Zero));
        }
    }

    private static Vector2 Carrot(Vector2 from, Vector2 to)
    {
        var fromRadius = from.Length();
        var toRadius = to.Length();
        if (fromRadius < 0.5f || toRadius < 0.5f) return to;
        var fromBearing = Bearing(from);
        var gap = Delta(fromBearing, Bearing(to));
        if (MathF.Abs(gap) <= CarrotStep) return to;
        var step = MathF.Sign(gap) * CarrotStep;
        var radius = MathF.Max(fromRadius + (toRadius - fromRadius) * CarrotStep / MathF.Abs(gap),
            MathF.Min(3.5f, MathF.Min(fromRadius, toRadius)));
        return Polar(radius, fromBearing + step);
    }

    private static void Go(SimCharacter member, Vector2 spot, float speed)
    {
        var heading = member.MoveDestination is { } dest ? Flat(dest) : Flat(member.Position);
        if (Vector2.Distance(heading, spot) < 0.2f) return;
        if (Vector2.Distance(Flat(member.Position), spot) < 0.15f) return;
        if (speed > AiManager.RunSpeed && member is ISimPartyMember partyMember)
            partyMember.UseAction(Core.UserActions.JobActions.Sprint);
        member.MoveTo(Lift(spot), speed);
    }

    public static Vector2 Polar(float radius, float bearing)
    {
        var rad = bearing * MathF.PI / 180f;
        return new Vector2(radius * MathF.Sin(rad), -radius * MathF.Cos(rad));
    }

    private static float Bearing(Vector2 v) => Norm(MathF.Atan2(v.X, -v.Y) * 180f / MathF.PI);

    private static float Delta(float from, float to) => ((to - from) % 360f + 540f) % 360f - 180f;

    private static float Norm(float degrees) => ((degrees % 360f) + 360f) % 360f;

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);
}
