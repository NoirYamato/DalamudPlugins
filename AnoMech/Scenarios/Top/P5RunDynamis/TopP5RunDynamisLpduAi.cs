using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Top.P5RunDynamis;

public sealed class TopP5RunDynamisLpduAi : IScenarioAi<TopP5RunDynamisState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private static readonly float[] ReadyForTheRayAt = [14.0f, 100.5f, 187.6f, 270.0f];
    private static readonly float[] ProvokeAheadOfTheRayAt = [17.0f, 99.9f, 189.3f, 272.5f];
    private static readonly float[] InvulnerabilityForTheRayAt = [21.6f, 103.5f, 192.5f, 276.0f];
    private static readonly float[] ProvokeAfterTheFirstHitAt = [25.0f, 106.9f, 196.3f, 279.5f];

    private static readonly Vector2 UnderTheRay = new(0f, -5.7f);
    private static readonly Vector2 MainTankAsideOfTheRay = new(-7f, -3f);
    private static readonly Vector2 OffTankAsideOfTheRay = new(7f, -3f);
    private static readonly Vector2 MainTankForASwap = new(-4.5f, -4.0f);
    private static readonly Vector2 OffTankForASwap = new(4.5f, -4.0f);

    private TopP5RunDynamisState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private TopP5RunDynamisTankPlan plan = null!;

    public void Run(TopP5RunDynamisState s, SimWorld w)
    {
        state = s;
        world = w;
        plan = TopP5RunDynamisTankPlan.For(world.Party);
        var ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        var moves = new PhaseMoves(ai, clock);

        moves.Move(ReadyForTheRayAt[0], () => TanksForTheRayTheRestSouth(0));
        moves.Before(99.4f, () => TanksForTheRayTheRestSouth(1));
        moves.Move(ReadyForTheRayAt[1], () => TanksForTheRayTheRestSouth(1));
        moves.Before(187.28f, TanksNorthTheRestSouth);
        moves.Move(ReadyForTheRayAt[2], () => TanksForTheRay(2));
        moves.Move(ReadyForTheRayAt[3], () => TanksForTheRay(3));

        for (var ray = 0; ray < TopP5RunDynamisTankPlan.Rays; ray++)
        {
            var thisRay = ray;
            clock.Add(ProvokeAheadOfTheRayAt[ray], () => ProvokeFor(plan.FirstHitAt(thisRay)));
            if (plan.InvulnerableAt(ray) is { } invulnerable)
                clock.Add(InvulnerabilityForTheRayAt[ray], () => InvulnerabilityFor(invulnerable));
            else
                clock.Add(ProvokeAfterTheFirstHitAt[ray], () => ProvokeFor(plan.SecondHitAt(thisRay)));
        }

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

    private void ProvokeFor(PartyRole seat)
    {
        if (world.Party.Get(seat) is not { } tank || !tank.IsAlive() || state.Omega is not { } omega || omega.Target == tank) return;
        if (plan.StandsIn(seat)) omega.Provoke(tank);
        else if (tank is ISimPartyMember member) member.UseAction(JobActions.Provoke, omega);
    }

    private void InvulnerabilityFor(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } tank) TankPresses.Invulnerability(tank, plan.JobOf(seat));
    }

    private IAiMove TanksForTheRayTheRestSouth(int ray)
    {
        var (mainTank, offTank) = TankSpotsFor(ray);
        return WithTheRestSouth(mainTank, offTank);
    }

    private IAiMove TanksForTheRay(int ray)
    {
        var (mainTank, offTank) = TankSpotsFor(ray);
        return AiMove.Create([mainTank, offTank, null, null, null, null, null, null]).Assignments(PerRole.All);
    }

    private (Vector2 MainTank, Vector2 OffTank) TankSpotsFor(int ray) => plan.InvulnerableAt(ray) switch
    {
        MainTank => (UnderTheRay, OffTankAsideOfTheRay),
        OffTank => (MainTankAsideOfTheRay, UnderTheRay),
        _ => (MainTankForASwap, OffTankForASwap),
    };

    private static IAiMove TanksNorthTheRestSouth() => WithTheRestSouth(new(-2.1f, -5.08f), new(2.1f, -5.08f));

    private static IAiMove WithTheRestSouth(Vector2 mainTank, Vector2 offTank)
        => AiMove.Create(mainTank, offTank, new(-0.7f, 5.7f), new(-0.7f, 6.5f), new(-0.7f, 7.3f), new(0.7f, 5.7f), new(0.7f, 6.5f), new(0.7f, 7.3f)).NaturalOrder();
}
