using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top.P2OmegaMF;

public sealed class TopP2OmegaMFLpduAi : IScenarioAi<TopP2OmegaMFState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float TanksStandOut = 19f;
    private const float FetchAheadOfTheHolder = 2f;
    private const float BeyondDefenseBaitOut = 6.3f;
    private const float BeyondDefenseBaitAside = 3.1f;
    private const float JumpedTankBack = 2f;
    private const float JumpedTankAside = 10f;
    private const float AngleOffTheArrowAtLeast = 23f;
    private static readonly float[] TankAnglesPastTheirClone = [27f, 40f, 50f, 15f];
    private static readonly PartyRole[] LineUpOrder =
    [
        PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps,
        PartyRole.CasterDps, PartyRole.MeleeDpsB, PartyRole.ShieldHealer, PartyRole.OffTank,
    ];

    private TopP2OmegaMFState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AiManager ai = null!;
    private bool mainTankHolds;
    private bool offTankHolds;
    private bool jumpedTankSent;

    public void Run(TopP2OmegaMFState s, SimWorld w)
    {
        state = s;
        world = w;
        mainTankHolds = false;
        offTankHolds = false;
        jumpedTankSent = false;
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        var moves = new PhaseMoves(ai, clock);

        moves.Move(0.5f, FirewallSpots);

        if (Reaches(TopP2OmegaMFPart.PartySynergy)) moves.Move(63.5f, BeforeLimitlessSynergy);

        if (Reaches(TopP2OmegaMFPart.LimitlessSynergy))
        {
            moves.Move(84.0f, TightOnTheMiddle, jitter: 0.1f);
            moves.Move(87.0f, LinedUpAcrossTheBladedance, jitter: 0f);
            for (var look = 0; look <= 12; look++) clock.Add(89.0f + 0.25f * look, FetchTheTethers);
            moves.Move(92.5f, TheRestOnTheMiddle, jitter: 0.1f);
            moves.Move(99.0f, TanksBaitBeyondDefense, jitter: 0.15f);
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
                new(-1.3f, -1.8f), new(0.2f, -2.3f),
                new(-1.2f, 7.5f), new(1.2f, 7.5f),
                new(-1.2f, 9.5f), new(1.2f, 9.5f),
                new(-2.4f, 8.5f), new(2.4f, 8.5f))
            .NaturalOrder();

    private static IAiMove TightOnTheMiddle()
        => AiMove.Create(Enumerable.Range(0, 8).Select(slot => (Vector2?)AroundTheMiddle(slot, 8)).ToArray())
            .NaturalOrder();

    private IAiMove LinedUpAcrossTheBladedance()
    {
        var across = Bearing(state.BladedanceMBearing + 90f);
        var spots = new Vector2?[8];
        for (var i = 0; i < LineUpOrder.Length; i++) spots[(int)LineUpOrder[i]] = across * (i - 3.5f);
        return AiMove.Create(spots).NaturalOrder();
    }

    private void FetchTheTethers()
    {
        var (northern, southern) = ClonesNorthAndSouth();
        Fetch(PartyRole.MainTank, northern.Tether, northern.Bearing, ref mainTankHolds);
        Fetch(PartyRole.OffTank, southern.Tether, southern.Bearing, ref offTankHolds);
    }

    private ((SimTether? Tether, float Bearing) North, (SimTether? Tether, float Bearing) South) ClonesNorthAndSouth()
    {
        var ofM = (state.TetherOfM, state.BladedanceMBearing);
        var ofF = (state.TetherOfF, state.BladedanceFBearing);
        return Bearing(state.BladedanceMBearing).Y < 0f ? (ofM, ofF) : (ofF, ofM);
    }

    private void Fetch(PartyRole tankRole, SimTether? tether, float cloneBearing, ref bool holds)
    {
        if (holds || tether is not { IsActive: true, A: { } clone, B: { } holder }) return;
        if (world.Party.Get(tankRole) is not { } tank) return;
        if (holder == tank)
        {
            holds = true;
            var outThere = Bearing(cloneBearing + TankAngleOffTheirClone()) * TanksStandOut;
            ai.Move(0f, () => AiMove.Single(tankRole, outThere), jitter: 0f, sprint: clock.Now >= 91.5f);
            return;
        }
        var toward = Flat(clone.Position) - Flat(holder.Position);
        if (toward.LengthSquared() < 1e-4f) return;
        var ahead = Flat(holder.Position) + Vector2.Normalize(toward) * FetchAheadOfTheHolder;
        ai.Move(0f, () => AiMove.Single(tankRole, ahead), jitter: 0f, sprint: true);
    }

    private float TankAngleOffTheirClone()
    {
        foreach (var angle in TankAnglesPastTheirClone)
        {
            var apart = Mod(state.BladedanceMBearing + angle - state.ArrowBearing, 180f);
            if (MathF.Min(apart, 180f - apart) >= AngleOffTheArrowAtLeast) return angle;
        }
        return TankAnglesPastTheirClone[0];
    }

    private static IAiMove TheRestOnTheMiddle()
        => AiMove.Create(new Vector2?[] { null, null }
                .Concat(Enumerable.Range(0, 6).Select(slot => (Vector2?)AroundTheMiddle(slot, 6)))
                .ToArray())
            .NaturalOrder();

    private IAiMove TanksBaitBeyondDefense()
    {
        var toTheShield = Bearing(state.ShieldBearing);
        var aside = Clockwise(toTheShield);
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = toTheShield * BeyondDefenseBaitOut + aside * BeyondDefenseBaitAside;
        spots[(int)PartyRole.OffTank] = toTheShield * BeyondDefenseBaitOut - aside * BeyondDefenseBaitAside;
        return AiMove.Create(spots).NaturalOrder();
    }

    private void LeaveTheLandedShield()
    {
        if (jumpedTankSent) return;
        var toTheShield = Bearing(state.ShieldBearing);
        var aside = Clockwise(toTheShield);
        foreach (var (jumped, other, side) in new[]
                 {
                     (PartyRole.MainTank, PartyRole.OffTank, 1f),
                     (PartyRole.OffTank, PartyRole.MainTank, -1f),
                 })
        {
            if (world.Party.Get(jumped) is not { } tank || !tank.HasStatus(StatusId.TwiceComeRuin)) continue;
            jumpedTankSent = true;
            var away = -toTheShield * JumpedTankBack - aside * (side * JumpedTankAside);
            ai.Move(0f, () => AiMove.Single(jumped, away), jitter: 0f, sprint: true);
            ai.Move(0f, () => AiMove.Single(other, Vector2.Zero), jitter: 0.2f, sprint: true);
            return;
        }
    }

    private static IAiMove NorthForCosmoMemory()
        => AiMove.Create(Enumerable.Range(0, 8).Select(slot => (Vector2?)(new Vector2(0f, -7f) + AroundTheMiddle(slot, 8) * 1.5f)).ToArray())
            .NaturalOrder();

    private static IAiMove UnderOmegaM()
        => AiMove.Create(Enumerable.Range(0, 8).Select(slot => (Vector2?)(new Vector2(0f, -10.5f) + AroundTheMiddle(slot, 8) * 1.5f)).ToArray())
            .NaturalOrder();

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

    private static float Mod(float value, float by) => ((value % by) + by) % by;
}
