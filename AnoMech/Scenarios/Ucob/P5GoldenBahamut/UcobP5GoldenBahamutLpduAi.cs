using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ucob.P5Exaflares;

namespace AnoMech.Scenarios.Ucob.P5GoldenBahamut;

public sealed class UcobP5GoldenBahamutLpduAi : IScenarioAi<UcobP5GoldenBahamutState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float WallAlongTheLanes = -14f;
    private const float UnderHimAcross = 0.6f;
    private const float UnderHimRowApart = 0.6f;
    private const float NorthForAkhMorn = -7f;

    private UcobP5GoldenBahamutState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;
    private PhaseClock clock = null!;

    private const float SwapsAt = 101.0f;

    public void Run(UcobP5GoldenBahamutState s, SimWorld w)
    {
        state = s;
        world = w;
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        var moves = new PhaseMoves(ai, clock);
        var holdAlongTheLanes = state.ExaflareDodge == UcobP5ExaflareDodge.Wall ? WallAlongTheLanes : 0f;
        foreach (var set in state.Exaflares.Where(set => clock.Plays(set.BossCast)))
            new UcobP5ExaflaresAi(holdAlongTheLanes, clock.StartsAt).Run(set, world);

        moves.Before(0f, EveryoneUnderHim);
        world.Events.Add(0f, state.StartsWith == UcobP5GoldenBahamutPart.Start ? PutEveryoneUnderHim : () => PlaceForALaterStart(moves));
        moves.Move(11.3f, BothTanksNorthEveryoneElseUnderHim);
        moves.Move(20.6f, EveryoneUnderHim);
        moves.Move(45.1f, MainTankNorthEveryoneElseUnderHim, arrivalTime: 47.9f);
        clock.Add(46.0f, () => InvulnerabilityFor(PartyRole.MainTank));
        moves.Move(53.5f, EveryoneUnderHim);
        moves.Move(94.0f, MainTankUnderHimAheadOfTheParty, arrivalTime: 96.7f);
        moves.Move(94.0f, TheRestUnderHim, arrivalTime: 98.5f);
        if (state.TankLimitBreak3ForMornAfah3) clock.Add(96.9f, MainTankLimitBreak3);
        moves.Move(100.0f, OffTankNorthEveryoneElseUnderHim);
        moves.Provoke(SwapsAt, PartyRole.OffTank, () => state.Bahamut);
        clock.Add(108.5f, () => InvulnerabilityFor(PartyRole.OffTank));
        moves.Move(117.5f, EveryoneUnderHim);
        moves.Move(143.8f, EveryoneUnderHim, arrivalTime: 148.5f);
        moves.Move(150.0f, BothTanksNorthEveryoneElseUnderHim);
        moves.Move(168.5f, EveryoneUnderHim);
        moves.Move(194.6f, EveryoneUnderHim, arrivalTime: 199.0f);
    }

    private void PlaceForALaterStart(PhaseMoves moves)
    {
        if (!clock.Plays(SwapsAt) && state.Bahamut is { } him && world.Party.Get(PartyRole.OffTank) is { } tank && tank.IsAlive())
            him.SetTarget(tank, follow: false);
        moves.PutEveryoneOnTheirStartSpots(world);
    }

    private void PutEveryoneUnderHim()
    {
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            var spot = UnderHim(seat);
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private void InvulnerabilityFor(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } tank) TankPresses.Invulnerability(tank);
    }

    private void MainTankLimitBreak3()
    {
        if (world.Party.Get(PartyRole.MainTank) is { } tank) TankPresses.LimitBreak3(world.Party, tank);
    }

    private static IAiMove EveryoneUnderHim() => Spots(_ => false);

    private static IAiMove MainTankUnderHimAheadOfTheParty() => AiMove.BySeat(seat => seat == PartyRole.MainTank ? UnderHim(seat) : (Vector2?)null);

    private static IAiMove TheRestUnderHim() => AiMove.BySeat(seat => seat == PartyRole.MainTank ? (Vector2?)null : UnderHim(seat));

    private static IAiMove BothTanksNorthEveryoneElseUnderHim() => Spots(seat => seat.IsTank());

    private static IAiMove MainTankNorthEveryoneElseUnderHim() => Spots(seat => seat == PartyRole.MainTank);

    private static IAiMove OffTankNorthEveryoneElseUnderHim() => Spots(seat => seat == PartyRole.OffTank);

    private static IAiMove Spots(System.Func<PartyRole, bool> northForAkhMorn)
        => AiMove.Create(PerRole.All.Select(seat => (Vector2?)(northForAkhMorn(seat) ? NorthOfHim(seat) : UnderHim(seat))).ToArray())
                 .Assignments(PerRole.All);

    private static Vector2 UnderHim(PartyRole seat)
    {
        var spot = UcobSeats.SpotOf(seat);
        return new Vector2(spot.IsLeft() ? -UnderHimAcross : UnderHimAcross, (spot.Number() - 2.5f) * UnderHimRowApart);
    }

    private static Vector2 NorthOfHim(PartyRole seat)
        => new(UcobSeats.SpotOf(seat).IsLeft() ? -UnderHimAcross : UnderHimAcross, NorthForAkhMorn);
}
