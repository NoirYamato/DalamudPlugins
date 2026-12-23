using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2KingThordanState;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

public sealed partial class DsrP2KingThordanLpduAi : IScenarioAi<DsrP2KingThordanState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float TankInFront = 4f;
    private const float PartyBehind = 5.5f;
    private const float InFrontOfHim = 75f;
    private const float RoundHimAt = 8f;
    private const float ClearsAConeBy = 26f;
    private const float WorthAStep = 0.5f;
    private const float WorthATurn = 20f;
    private const float OffTankSpotOut = TankInFront + 0.8f;

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> BeforeThePull = new Dictionary<PartyRole, Vector2>
    {
        [PartyRole.MainTank] = new(0f, 13.5f),
        [PartyRole.OffTank] = new(1.5f, 14.5f),
        [PartyRole.RegenHealer] = new(-1.5f, 16f),
        [PartyRole.ShieldHealer] = new(1.5f, 16f),
        [PartyRole.MeleeDpsA] = new(-1.5f, 14.5f),
        [PartyRole.MeleeDpsB] = new(3f, 15.5f),
        [PartyRole.PhysRangedDps] = new(-3f, 15.5f),
        [PartyRole.CasterDps] = new(0f, 16.5f),
    };

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> InTheMiddle = new Dictionary<PartyRole, Vector2>
    {
        [PartyRole.MainTank] = new(0f, -TankInFront),
        [PartyRole.OffTank] = new(3.5f, 3f),
        [PartyRole.RegenHealer] = new(-2f, 5.5f),
        [PartyRole.ShieldHealer] = new(2f, 5.5f),
        [PartyRole.MeleeDpsA] = new(-3.5f, 3f),
        [PartyRole.MeleeDpsB] = new(1.2f, 4.2f),
        [PartyRole.PhysRangedDps] = new(-1.2f, 6.5f),
        [PartyRole.CasterDps] = new(0.8f, 6.5f),
    };

    private DsrP2KingThordanState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AiManager ai = null!;
    private readonly Dictionary<PartyRole, Vector2> sentTo = [];
    private readonly HashSet<PartyRole> sprinted = [];
    private float tanksBearing;

    public void Run(DsrP2KingThordanState s, SimWorld w)
    {
        state = s;
        world = w;
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        sentTo.Clear();
        sprinted.Clear();
        tanksBearing = 0f;
        ForgetStrength();
        ForgetSanctity();
        ForgetThePrey();

        world.Events.Add(0f, PutEveryoneOnTheirSpots);
        Opening();
        FirstHalfOfStrength();
        SecondHalfOfStrength();
        QuagaAndHeel();
        FirstHalfOfSanctity();
        SecondHalfOfSanctity();
        UltimateEnd();
    }

    private void PutEveryoneOnTheirSpots()
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member) continue;
            var spot = StartSpot(role);
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private Vector2 StartSpot(PartyRole role) => state.StartsWith switch
    {
        DsrP2KingThordanPart.Pull => BeforeThePull[role],
        DsrP2KingThordanPart.StrengthOfTheWard or DsrP2KingThordanPart.SanctityOfTheWard => InTheMiddle[role],
        DsrP2KingThordanPart.SkywardLeap => Polar(OwnEnd(role), WalkedIn),
        DsrP2KingThordanPart.QuagaAndHeel => role.IsTank() ? AsTheBashLeftIt(role) : InTheMiddle[role],
        DsrP2KingThordanPart.PreyAndComets => Polar(Home(role) * 90f, PairsOut),
        _ => BeforeUltimateEnd(role),
    };

    private void Opening()
    {
        for (var at = 0.3f; at < 12f; at += 0.4f)
        {
            var now = at;
            clock.Add(at, () => Everyone(role => role == PartyRole.MainTank ? BehindHim() : now < 2.4f ? null : AcrossFromHisTarget(role), 0.25f));
        }
        clock.Add(12.45f, () => Everyone(role => AsideFromTheCones(role, 1), 0.1f));
        clock.Add(14.90f, () =>
        {
            if (IsABot(PartyRole.MainTank) && Living(PartyRole.MainTank) is { } tank) TankPresses.Invulnerability(tank);
        });
        clock.Add(22.40f, () => Everyone(role => InTheMiddle[role], 0.25f));
    }

    private Vector2? BehindHim() => At(state.Thordan) + new Vector2(0f, -TankInFront);

    private Vector2? AcrossFromHisTarget(PartyRole role)
    {
        var boss = At(state.Thordan);
        var tank = At(state.Thordan?.Target) - boss;
        if (tank.Length() < 0.5f) return boss + new Vector2(0f, PartyBehind);
        var front = Bearing(tank);
        var turn = Turn(front, Bearing(At(Living(role)) - boss));
        return Human == PartyRole.MainTank && MathF.Abs(turn) < InFrontOfHim
            ? boss + Polar(front + (turn < 0f ? -90f : 90f), RoundHimAt)
            : boss + Polar(front + 180f, PartyBehind);
    }

    private Vector2? AsideFromTheCones(PartyRole role, int way)
    {
        if (Living(role) is not { } member || state.LockedCones.Count == 0) return null;
        var boss = At(state.Thordan);
        var from = At(member) - boss;
        return boss + Polar(ClearBearing(Bearing(from), way), MathF.Max(from.Length(), TankInFront));
    }

    private float ClearBearing(float from, int way)
    {
        bool Clears(float bearing) => state.LockedCones.All(cone => MathF.Abs(Turn(cone, bearing)) >= ClearsAConeBy);
        for (var turn = 0f; turn <= 60f; turn += 1f)
            if (Clears(from + way * turn)) return from + way * turn;
        for (var turn = 0f; turn <= 180f; turn += 1f)
            foreach (var side in new[] { way, -way })
                if (Clears(from + side * turn)) return from + side * turn;
        return from;
    }

    private void QuagaAndHeel()
    {
        Look(62.05f, 73.2f, 0.4f, () => Everyone(RoundHim, 0.25f));
        Look(73.40f, 81.9f, 0.3f, () => Everyone(role => role == PartyRole.OffTank ? FromTheTank(90f, OffTankSpotOut) : RoundHim(role), 0.1f));
        clock.Add(75.00f, () => Provoke(PartyRole.OffTank));
        clock.Add(82.00f, () =>
        {
            if (Living(PartyRole.MainTank) is { } tank && !tank.ActiveStatuses.Any(status => status.StatusId == StatusId.SlashingResistanceDown))
                Provoke(PartyRole.MainTank);
        });
        Look(82.30f, 88.50f, 0.3f, () => Everyone(role => role == PartyRole.OffTank && state.Thordan?.Target == Living(role) ? null : RoundHim(role), 0.1f));
    }

    private Vector2? RoundHim(PartyRole role) => FromTheTank(Bearing(InTheMiddle[role]), InTheMiddle[role].Length());

    private Vector2? FromTheTank(float turn, float radius)
    {
        if (!HasAHumanMainTank) return Polar(turn, radius);
        var boss = At(state.Thordan);
        var tank = At(state.Thordan?.Target) - boss;
        if (state.Thordan!.Target == Living(PartyRole.MainTank) && tank.Length() > 1f && MathF.Abs(Turn(tanksBearing, Bearing(tank))) > WorthATurn)
            tanksBearing = Bearing(tank);
        return boss + Polar(tanksBearing + turn, radius);
    }

    private bool HasAHumanMainTank => Human == PartyRole.MainTank && state.Thordan is { Targetable: true };

    private void Provoke(PartyRole role)
    {
        if (Living(role) is { } tank && state.Thordan is { } thordan && thordan.Target != tank) ai.Provoke(0f, role, () => thordan);
    }

    private void UltimateEnd()
    {
        clock.Add(147.10f, () => Everyone(role => BeforeUltimateEnd(role), 0.3f));
        clock.Add(170.90f, () => Everyone(BeforeHisSwing, 0.2f));
        SwingsRound(173.0f, 180.2f);
        clock.Add(180.60f, () => Everyone(BeforeHisSwing, 0.2f));
        SwingsRound(181.5f, 188.8f);
    }

    private static Vector2 BeforeUltimateEnd(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(-0.8f, -13.6f),
        PartyRole.OffTank => new(0.8f, -13.6f),
        PartyRole.MeleeDpsA => new(-1.6f, -12.4f),
        PartyRole.MeleeDpsB => new(1.6f, -12.4f),
        PartyRole.RegenHealer => new(-1f, -8.7f),
        PartyRole.ShieldHealer => new(1f, -8.7f),
        PartyRole.PhysRangedDps => new(-1f, -5f),
        _ => new(1f, -5f),
    };

    private static Vector2? BeforeHisSwing(PartyRole role) => role == PartyRole.MainTank ? new(0f, -13.2f) : new(0f, -4.4f);

    private const float SwingWaitsAt = 140f;
    private const float SwingStepsTo = 95f;
    private const float SwingStandsOut = 4.6f;
    private const float FirstSwingLandsAfter = 3.9f;

    private void SwingsRound(float from, float until)
    {
        float? barStarted = null;
        for (var at = from; at <= until; at += 0.1f)
        {
            clock.Add(at, () =>
            {
                if (state.Swinging is not { } swing || state.Thordan is not { } thordan) return;
                barStarted ??= clock.Now;
                var side = swing == DsrP2Swing.RightFirst ? 1f : -1f;
                var round = clock.Now - barStarted < FirstSwingLandsAfter ? SwingWaitsAt : SwingStepsTo;
                var front = Bearing(new Vector2(MathF.Sin(thordan.Rotation), MathF.Cos(thordan.Rotation)));
                Everyone(_ => At(thordan) + Polar(front + side * round, SwingStandsOut), 0.15f);
            });
        }
    }

    private void Everyone(Func<PartyRole, Vector2?> spot, float jitter, bool sprint = false)
    {
        foreach (var role in PerRole.All)
        {
            if (!IsABot(role) || Living(role) is not { } member) continue;
            if (member.MovementLocked) sentTo.Remove(role);
            else if (spot(role) is { } to) SendTo(role, to, jitter, sprint);
        }
    }

    private void SendTo(PartyRole role, Vector2 spot, float jitter, bool sprint = false)
    {
        if (sentTo.TryGetValue(role, out var last) && Vector2.Distance(last, spot) < WorthAStep) return;
        Send(role, spot, jitter, sprint);
    }

    private void Send(PartyRole role, Vector2 spot, float jitter, bool sprint = false)
    {
        sentTo[role] = spot;
        if (sprint && !sprinted.Add(role)) Living(role)?.MoveTo(new Vector3(spot.X, 0f, spot.Y), AiManager.SprintSpeed);
        else ai.Move(0f, () => AiMove.Single(role, spot), jitter, sprint: sprint);
    }

    private void Look(float from, float until, float every, Action look)
    {
        for (var at = from; at <= until; at += every) clock.Add(at, look);
    }

    private static Dictionary<PartyRole, T> Cheapest<T>(IReadOnlyList<PartyRole> roles, IReadOnlyList<T> spots, Func<PartyRole, T, float> cost) where T : notnull
    {
        Dictionary<PartyRole, T> best = [];
        var least = float.MaxValue;
        void Give(int next, float spent, List<T> given)
        {
            if (spent >= least - 0.01f) return;
            if (next == roles.Count)
            {
                least = spent;
                best = Enumerable.Range(0, roles.Count).ToDictionary(i => roles[i], i => given[i]);
                return;
            }
            foreach (var spot in spots.Where(spot => !given.Contains(spot)))
                Give(next + 1, spent + cost(roles[next], spot), [.. given, spot]);
        }
        Give(0, 0f, []);
        return best;
    }

    private static void Swap<T>(Dictionary<PartyRole, T> given, PartyRole role, T to) where T : notnull
    {
        if (given.TryGetValue(role, out var had) && had.Equals(to)) return;
        foreach (var other in given.Where(one => one.Key != role && one.Value.Equals(to)).Select(one => one.Key).ToList())
            if (had is not null) given[other] = had;
        given[role] = to;
    }

    private PartyRole? Human => PerRole.All.Where(role => Living(role) is not null && !IsABot(role)).Select(role => (PartyRole?)role).FirstOrDefault();

    private static Vector2 Polar(float degrees, float radius) => Flat(DsrP2Constants.At(degrees, radius));

    private static float Bearing(Vector2 spot) => DegreesOf(new Vector3(spot.X, 0f, spot.Y));

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static Vector2 At(IPositioned? who) => who is null ? Vector2.Zero : Flat(who.Position);

    private SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;

    private bool IsABot(PartyRole role) => world.Party.Get(role) is { } member && world.Party.IsBotDriven(member);
}
