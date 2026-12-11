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

    public void Run(UcobP5GoldenBahamutState s, SimWorld w)
    {
        state = s;
        world = w;
        ai = new AiManager(world);
        var holdAlongTheLanes = state.ExaflareDodge == UcobP5ExaflareDodge.Wall ? WallAlongTheLanes : 0f;
        foreach (var set in state.Exaflares) new UcobP5ExaflaresAi(holdAlongTheLanes).Run(set, world);

        world.Events.Add(0f, PutEveryoneUnderHim);
        ai.Move(11.3f, BothTanksNorthEveryoneElseUnderHim);
        ai.Move(20.6f, EveryoneUnderHim);
        ai.Move(45.1f, MainTankNorthEveryoneElseUnderHim, arrivalTime: 47.9f);
        world.Events.Add(46.0f, () => InvulnerabilityFor(PartyRole.MainTank));
        ai.Move(53.5f, EveryoneUnderHim);
        ai.Move(94.0f, EveryoneUnderHim, arrivalTime: 98.5f);
        if (state.TankLimitBreak3ForMornAfah3) world.Events.Add(96.5f, MainTankLimitBreak3);
        ai.Move(100.0f, OffTankNorthEveryoneElseUnderHim);
        ai.Provoke(101.0f, PartyRole.OffTank, () => state.Bahamut);
        world.Events.Add(108.5f, () => InvulnerabilityFor(PartyRole.OffTank));
        ai.Move(117.5f, EveryoneUnderHim);
        ai.Move(143.8f, EveryoneUnderHim, arrivalTime: 148.5f);
        ai.Move(150.0f, BothTanksNorthEveryoneElseUnderHim);
        ai.Move(168.5f, EveryoneUnderHim);
        ai.Move(194.6f, EveryoneUnderHim, arrivalTime: 199.0f);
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
