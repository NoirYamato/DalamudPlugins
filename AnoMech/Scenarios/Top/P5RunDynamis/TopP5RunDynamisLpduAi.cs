using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5RunDynamis;

public sealed class TopP5RunDynamisLpduAi : IScenarioAi<TopP5RunDynamisState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private static readonly Vector2 OffTankAsideOfTheRay = new(7f, -3f);
    private static readonly Vector2 MainTankAsideOfTheRay = new(-7f, -3f);

    private TopP5RunDynamisState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;

    public void Run(TopP5RunDynamisState s, SimWorld w)
    {
        state = s;
        world = w;
        var ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        var moves = new PhaseMoves(ai, clock);

        moves.Move(14.0f, TanksEitherSideForTheFirstRayTheRestSouth);
        moves.Provoke(25.0f, PartyRole.OffTank, () => state.Omega);

        moves.Before(99.4f, OffTankUnderTheSecondRayTheRestSouth);
        moves.Move(100.5f, OffTankUnderTheSecondRayTheRestSouth);
        clock.Add(103.5f, () => InvulnerabilityFor(PartyRole.OffTank));

        moves.Before(187.28f, TanksNorthTheRestSouth);
        moves.Provoke(187.3f, PartyRole.MainTank, () => state.Omega);
        moves.Move(187.6f, OffTankAside);
        clock.Add(192.5f, () => InvulnerabilityFor(PartyRole.MainTank));

        moves.Move(270.0f, OffTankAside);
        moves.Provoke(279.5f, PartyRole.OffTank, () => state.Omega);

        if (state.StartsWith != TopP5RunDynamisPart.Delta) world.Events.Add(0f, () => PlaceForALaterStart(moves));
    }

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

    private void InvulnerabilityFor(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } tank) TankPresses.Invulnerability(tank);
    }

    private static IAiMove TanksEitherSideForTheFirstRayTheRestSouth()
        => WithTheRestSouth(new(-4.5f, -4.0f), new(4.5f, -4.0f));

    private static IAiMove OffTankUnderTheSecondRayTheRestSouth()
        => WithTheRestSouth(MainTankAsideOfTheRay, new(0f, -5.7f));

    private static IAiMove TanksNorthTheRestSouth()
        => WithTheRestSouth(new(-2.1f, -5.08f), new(2.1f, -5.08f));

    private static IAiMove OffTankAside()
        => AiMove.Create([null, OffTankAsideOfTheRay, null, null, null, null, null, null]).Assignments(PerRole.All);

    private static IAiMove WithTheRestSouth(Vector2 mainTank, Vector2 offTank)
        => AiMove.Create(
                     mainTank, offTank,
                     new(-0.7f, 5.7f), new(-0.7f, 6.5f), new(-0.7f, 7.3f),
                     new(0.7f, 5.7f), new(0.7f, 6.5f), new(0.7f, 7.3f))
                 .NaturalOrder();
}
