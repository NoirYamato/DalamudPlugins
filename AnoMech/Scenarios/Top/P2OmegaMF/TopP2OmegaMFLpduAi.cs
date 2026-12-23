using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP2Constants;

namespace AnoMech.Scenarios.Top.P2OmegaMF;

public sealed class TopP2OmegaMFLpduAi : IScenarioAi<TopP2OmegaMFState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float TanksStandOut = 19f;
    private const float FetchAheadOfTheHolder = 1.6f;
    private const float WaitsToBeRelievedUntil = 93f;
    private const float BeyondDefenseBaitOut = 6.9f;
    private const float BeyondDefenseBaitAside = 4.2f;
    private const float ClearlyOnItsSide = 1f;
    private const float JumpedTankBack = 2f;
    private const float JumpedTankAside = 10f;
    private const float PartyOffTheArrow = 5.7f;
    private const float TankOffTheArrow = 6.5f;
    private const float PartyStepsInWithin = 10f;
    private const float HumanTankIsOutPast = 14f;
    private const float HumanTankKeepsTheOtherPast = 5f;
    private const float InsideTheRim = 19.3f;
    private static readonly float[] DegreesOffTheCones = [6f, 3f, 1f];
    private static readonly float[] TankAnglesPastTheirClone = [27f, 33f, 20f, 40f, 47f, 14f, 54f];

    private TopP2OmegaMFState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AiManager ai = null!;
    private Dictionary<PartyRole, float>? coneBearings;
    private bool tradedClones;
    private readonly Dictionary<PartyRole, Vector2> sentTo = [];
    private bool jumpedTankSent;

    public void Run(TopP2OmegaMFState s, SimWorld w)
    {
        state = s;
        world = w;
        coneBearings = null;
        tradedClones = false;
        sentTo.Clear();
        jumpedTankSent = false;
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        var moves = new PhaseMoves(ai, clock);

        moves.Move(0.5f, FirewallSpots);

        if (Reaches(TopP2OmegaMFPart.PartySynergy)) moves.Move(63.5f, BeforeLimitlessSynergy);

        if (Reaches(TopP2OmegaMFPart.LimitlessSynergy))
        {
            moves.Move(82.5f, StackedAtC, jitter: 0f);
            for (var look = 0; look <= 30; look++) clock.Add(89.0f + 0.25f * look, FetchTheTethers);
            for (var look = 0; look <= 6; look++) clock.Add(95.0f + 0.25f * look, StepInBesideTheArrow);
            moves.Move(98.0f, TheRestOnTheMiddle, jitter: 0.1f);
            for (var look = 0; look <= 34; look++) clock.Add(99.0f + 0.25f * look, TanksBaitBeyondDefense);
            for (var look = 0; look <= 8; look++) clock.Add(108.2f + 0.25f * look, LeaveTheLandedShield);
            moves.Move(112.5f, NorthForCosmoMemory, jitter: 0.2f);
            moves.Move(122.0f, UnderOmegaM, jitter: 0.2f);
        }

        if (state.StartsWith != TopP2OmegaMFPart.Firewall) world.Events.Add(0f, () => PlaceForALaterStart(moves));
    }

    private bool Reaches(TopP2OmegaMFPart part) => part <= state.Parts.Last;

    private void PlaceForALaterStart(PhaseMoves moves)
    {
        var spots = moves.StartSpots();
        foreach (var (seat, slot) in PerRole.All.Select((seat, slot) => (seat, slot)))
        {
            if (world.Party.Get(seat) is not { } member || spots[slot] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private static IAiMove FirewallSpots()
        => AiMove.Create(
                new(-3.5f, -5.7f), new(4.0f, -5.2f),
                new(-7.5f, 0.5f), new(7.5f, 0.5f),
                new(-6.7f, 3.5f), new(6.7f, 3.5f),
                new(-6.3f, 5.4f), new(6.3f, 5.4f))
            .NaturalOrder();

    private static IAiMove BeforeLimitlessSynergy()
        => AiMove.Create(
                new(0.2f, -0.6f), new(0f, -3.0f),
                new(-1.0f, 6.0f), new(1.0f, 6.0f),
                new(-1.0f, 3.6f), new(1.0f, 3.6f),
                new(-1.6f, 5.0f), new(1.6f, 5.0f))
            .NaturalOrder();

    private static IAiMove StackedAtC()
        => AiMove.Create(Enumerable.Range(0, 8).Select(slot => (Vector2?)(AtC + AroundTheMiddle(slot, 8) * 0.5f)).ToArray())
            .NaturalOrder();

    private void FetchTheTethers()
    {
        var traded = AHumanTankKeepsTheOthersTether();
        if (coneBearings is null || traded != tradedClones || TankRoles.Any(IsOutWithItsTether))
        {
            tradedClones = traded;
            coneBearings = PlanTheCones();
        }
        var (mainTanks, offTanks) = ClonesOfTheTanks();
        Fetch(PartyRole.MainTank, mainTanks.Tether, offTanks.Tether);
        Fetch(PartyRole.OffTank, offTanks.Tether, mainTanks.Tether);
    }

    private ((SimTether? Tether, float Bearing) MainTanks, (SimTether? Tether, float Bearing) OffTanks) ClonesOfTheTanks()
    {
        var (northern, southern) = ClonesNorthAndSouth();
        return tradedClones ? (southern, northern) : (northern, southern);
    }

    private ((SimTether? Tether, float Bearing) North, (SimTether? Tether, float Bearing) South) ClonesNorthAndSouth()
    {
        var ofM = (state.TetherOfM, state.BladedanceMBearing);
        var ofF = (state.TetherOfF, state.BladedanceFBearing);
        return Bearing(state.BladedanceMBearing).Y < 0f ? (ofM, ofF) : (ofF, ofM);
    }

    private bool AHumanTankKeepsTheOthersTether()
    {
        var (northern, southern) = ClonesNorthAndSouth();
        return Keeps(PartyRole.MainTank, southern.Tether, northern.Tether) || Keeps(PartyRole.OffTank, northern.Tether, southern.Tether);

        bool Keeps(PartyRole role, SimTether? theOthers, SimTether? its)
            => Human(role) && world.Party.Get(role) is { } tank && theOthers?.B == tank && its?.B != tank
               && Vector2.Distance(Flat(tank.Position), AtC) > HumanTankKeepsTheOtherPast;
    }

    private void Fetch(PartyRole tankRole, SimTether? its, SimTether? theOther)
    {
        if (its is not { IsActive: true, A: { } clone, B: { } holder } || world.Party.Get(tankRole) is not { } tank || !tank.IsAlive()) return;
        if (holder == tank)
        {
            if (theOther?.B == tank && clock.Now < WaitsToBeRelievedUntil) return;
            Send(tankRole, Bearing(coneBearings![tankRole]) * TanksStandOut);
            return;
        }
        var toward = Flat(clone.Position) - Flat(holder.Position);
        if (toward.LengthSquared() < 1e-4f) return;
        var ahead = Flat(holder.Position) + Vector2.Normalize(toward) * FetchAheadOfTheHolder;
        Send(tankRole, ahead.Length() > InsideTheRim ? Vector2.Normalize(ahead) * InsideTheRim : ahead);
    }

    private void Send(PartyRole role, Vector2 to)
    {
        if (sentTo.TryGetValue(role, out var last) && Vector2.Distance(last, to) < 0.3f) return;
        sentTo[role] = to;
        ai.Move(0f, () => AiMove.Single(role, to), jitter: 0f, sprint: true);
    }

    private Dictionary<PartyRole, float> PlanTheCones()
    {
        var (mainTanks, offTanks) = ClonesOfTheTanks();
        var plans =
            from main in AnglesPast(PartyRole.MainTank, mainTanks.Bearing)
            from off in AnglesPast(PartyRole.OffTank, offTanks.Bearing)
            let mainAt = Bearing(mainTanks.Bearing + main) * TanksStandOut
            let offAt = Bearing(offTanks.Bearing + off) * TanksStandOut
            let party = BesideTheArrow([(mainTanks.Bearing, mainAt), (offTanks.Bearing, offAt)], DegreesOffTheCones[0])
            let tanksShort = MathF.Max(0f, TankOffTheArrow - OffTheArrow(mainAt)) + MathF.Max(0f, TankOffTheArrow - OffTheArrow(offAt))
            orderby tanksShort * 100f + (party is { } spot ? spot.Length() * 10f : 1000f) + MathF.Abs(main - 27f) + MathF.Abs(off - 27f)
            select (main, off);
        var (mainAngle, offAngle) = plans.First();
        return new()
        {
            [PartyRole.MainTank] = mainTanks.Bearing + mainAngle,
            [PartyRole.OffTank] = offTanks.Bearing + offAngle,
        };
    }

    private IEnumerable<float> AnglesPast(PartyRole role, float cloneBearing)
    {
        if (!IsOutWithItsTether(role)) return TankAnglesPastTheirClone;
        var stands = Flat(world.Party.Get(role)!.Position);
        return [MathF.IEEERemainder(MathF.Atan2(stands.X, -stands.Y) * 180f / MathF.PI - cloneBearing, 360f)];
    }

    private bool IsOutWithItsTether(PartyRole role)
        => Human(role) && world.Party.Get(role) is { } tank && Flat(tank.Position).Length() > HumanTankIsOutPast
           && (state.TetherOfM?.B == tank || state.TetherOfF?.B == tank);

    private void StepInBesideTheArrow()
    {
        var cones = new List<(float Clone, Vector2 Holder)>();
        foreach (var (tether, clone) in new[] { (state.TetherOfM, state.BladedanceMBearing), (state.TetherOfF, state.BladedanceFBearing) })
        {
            if (tether is not { IsActive: true, B: { } holder }) continue;
            var tank = TankRoles.Where(role => world.Party.Get(role) == holder).Cast<PartyRole?>().FirstOrDefault();
            cones.Add((clone, tank is { } role && world.Party.IsBotDriven(holder) && coneBearings is { } planned
                ? Bearing(planned[role]) * TanksStandOut
                : Flat(holder.Position)));
        }
        var spot = DegreesOffTheCones.Select(degrees => BesideTheArrow(cones, degrees)).FirstOrDefault(found => found is not null)
                   ?? BesideTheArrow([], 0f) ?? Vector2.Zero;
        foreach (var (role, slot) in NonTanks.Select((role, slot) => (role, slot)))
            Send(role, spot + AroundTheMiddle(slot, 6) * 0.3f);
    }

    private Vector2? BesideTheArrow(IReadOnlyList<(float Clone, Vector2 Holder)> cones, float degreesOffTheCones)
    {
        var spots = from out_ in Enumerable.Range(0, 25)
            from turn in Enumerable.Range(0, 24)
            let spot = Bearing(15f * turn) * (0.5f * out_)
            where OffTheArrow(spot) >= PartyOffTheArrow && Vector2.Distance(spot, AtC) <= PartyStepsInWithin
                  && cones.All(cone => DegreesOffTheAxis(cone, spot) >= P2Geometry.BladedanceHalfAngleDegrees + degreesOffTheCones)
            orderby spot.LengthSquared()
            select (Vector2?)spot;
        return spots.FirstOrDefault();
    }

    private float OffTheArrow(Vector2 spot)
    {
        if (state.ArrowLine is not { } line) return float.MaxValue;
        var along = new Vector2(MathF.Sin(line.Rotation), MathF.Cos(line.Rotation));
        var from = spot - Flat(line.Position);
        return MathF.Abs(from.X * along.Y - from.Y * along.X);
    }

    private static float DegreesOffTheAxis((float Clone, Vector2 Holder) cone, Vector2 spot)
    {
        var clone = Bearing(cone.Clone) * P2Geometry.ClonesStand;
        var axis = Vector2.Normalize(cone.Holder - clone);
        var toSpot = Vector2.Normalize(spot - clone);
        return MathF.Acos(Math.Clamp(Vector2.Dot(axis, toSpot), -1f, 1f)) * 180f / MathF.PI;
    }

    private static IAiMove TheRestOnTheMiddle()
        => AiMove.Create(new Vector2?[] { null, null }
                .Concat(Enumerable.Range(0, 6).Select(slot => (Vector2?)AroundTheMiddle(slot, 6)))
                .ToArray())
            .NaturalOrder();

    private void TanksBaitBeyondDefense()
    {
        var toTheShield = Bearing(state.ShieldBearing);
        var aside = Clockwise(toTheShield);
        float Side(PartyRole role) => world.Party.Get(role) is { } tank && tank.IsAlive() ? Vector2.Dot(Flat(tank.Position), aside) : 0f;
        float mainTanks;
        if (Human(PartyRole.OffTank) && MathF.Abs(Side(PartyRole.OffTank)) > ClearlyOnItsSide) mainTanks = -MathF.Sign(Side(PartyRole.OffTank));
        else if (Human(PartyRole.MainTank) && MathF.Abs(Side(PartyRole.MainTank)) > ClearlyOnItsSide) mainTanks = MathF.Sign(Side(PartyRole.MainTank));
        else if (sentTo.TryGetValue(PartyRole.MainTank, out var kept) && MathF.Abs(kept.Length() - TanksStandOut) > 1f)
            mainTanks = MathF.Sign(Vector2.Dot(kept, aside));
        else mainTanks = Side(PartyRole.MainTank) >= Side(PartyRole.OffTank) ? 1f : -1f;
        Send(PartyRole.MainTank, toTheShield * BeyondDefenseBaitOut + aside * (mainTanks * BeyondDefenseBaitAside));
        Send(PartyRole.OffTank, toTheShield * BeyondDefenseBaitOut - aside * (mainTanks * BeyondDefenseBaitAside));
    }

    private bool Human(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() && !world.Party.IsBotDriven(member);

    private void LeaveTheLandedShield()
    {
        if (jumpedTankSent) return;
        var toTheShield = Bearing(state.ShieldBearing);
        var aside = Clockwise(toTheShield);
        foreach (var (jumped, other) in new[] { (PartyRole.MainTank, PartyRole.OffTank), (PartyRole.OffTank, PartyRole.MainTank) })
        {
            if (world.Party.Get(jumped) is not { } tank || !tank.HasStatus(StatusId.TwiceComeRuin)) continue;
            jumpedTankSent = true;
            var side = Vector2.Dot(Flat(tank.Position), aside) >= 0f ? 1f : -1f;
            Send(jumped, -toTheShield * JumpedTankBack + aside * (side * JumpedTankAside));
            Send(other, Vector2.Zero);
            return;
        }
    }

    private static IAiMove NorthForCosmoMemory()
        => AiMove.Create(Enumerable.Range(0, 8).Select(slot => (Vector2?)(new Vector2(0f, -7f) + AroundTheMiddle(slot, 8) * 1.5f)).ToArray())
            .NaturalOrder();

    private static IAiMove UnderOmegaM()
        => AiMove.Create(Enumerable.Range(0, 8).Select(slot => (Vector2?)(new Vector2(0f, -10.5f) + AroundTheMiddle(slot, 8) * 1.5f)).ToArray())
            .NaturalOrder();

    private static readonly Vector2 AtC = new(0f, 5.5f);
    private static readonly PartyRole[] TankRoles = [PartyRole.MainTank, PartyRole.OffTank];
    private static readonly IReadOnlyList<PartyRole> NonTanks = PerRole.All.Except(TankRoles).ToList();

    private static Vector2 AroundTheMiddle(int slot, int of)
    {
        var radians = 2f * MathF.PI * slot / of;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians)) * 0.8f;
    }

    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Clockwise(Vector2 v) => new(-v.Y, v.X);

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
