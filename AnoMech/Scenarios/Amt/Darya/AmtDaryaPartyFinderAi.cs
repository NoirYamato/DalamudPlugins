using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

public sealed partial class AmtDaryaPartyFinderAi : IScenarioAi<AmtDaryaState>
{
    public string Name => "Party finder";
    public string? Group => "EU/NA";

    private const float CloseTogether = 0.15f;

    private AmtDaryaState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;
    private AiLooks looks = null!;

    public void Run(AmtDaryaState s, SimWorld w)
    {
        state = s;
        world = w;
        looks = new AiLooks(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 7f), healer: new(-2f, 12f), melee: new(1.5f, 9f), ranged: new(2.5f, 13f)));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));

        moves.Move(0.3f, AroundHer);
        FirstCall();
        moves.Move(61.3f, AroundHer);

        FirstMarch();
        moves.Move(94.8f, AroundHer);

        CeaselessCurrent();
        moves.Move(122.3f, AroundHer);

        SecondMarch();
        moves.Move(177.2f, AroundHer);

        AquaSpear();
        LaneWaves(state.SecondCall, first: 214.2f, after: [217.6f, 220.7f, 223.8f]);
        BaitsAndCrosses();
        LaneWaves(state.ThirdCall, first: 254.2f, after: [257.6f, 260.7f, 263.8f]);
        OutOfTheLastCones();
        moves.Move(273.3f, AroundHer);

        SeaShackles();
        moves.Move(312.2f, AroundHer);
    }

    private static IAiMove AroundHer() => AiMove.Light(tank: new(0f, -6f), healer: new(-3f, 6.5f), melee: new(1.8f, 4.5f), ranged: new(3.2f, 7f));

    private Vector2? HumansSpot => world.Party.FirstHuman is { } role ? world.Party.Get(role)!.Position.Flat() : null;

    private static Vector2 Turned(Vector2 spot, int quarters)
    {
        for (var turn = 0; turn < quarters; turn++) spot = new(-spot.Y, spot.X);
        return spot;
    }

    private static float Bearing(Vector2 way) => MathF.Atan2(way.X, way.Y);

    private static Vector2 Mirrored(Vector2 spot) => new(spot.Y, spot.X);

    private void Face(Func<PartyRole, float?> facing)
    {
        foreach (var role in world.Party.Seats.Roles)
            if (world.Party.IsBotDriven(role) && world.Party.Living(role) is { MoveDestination: null } bot && facing(role) is { } way) bot.TurnTo(way);
    }

    private readonly Dictionary<PartyRole, AmtDaryaCorner> quadrants = new()
    {
        [PartyRole.MainTank] = AmtDaryaCorner.NorthWest,
        [PartyRole.PhysRangedDps] = AmtDaryaCorner.NorthEast,
        [PartyRole.RegenHealer] = AmtDaryaCorner.SouthWest,
        [PartyRole.MeleeDpsA] = AmtDaryaCorner.SouthEast,
    };

    private const float WaitsOut = 10.5f, NearColumn = 10.2f, FarColumn = 17f, ByTheWall = 18.9f, AsideOfTheCones = 9f;
    private const float IsInAQuadrant = 5f;

    private void FirstCall()
    {
        moves.Move(27.0f, () => InTheirQuadrants(way => way * WaitsOut));
        clock.Every(0.5f, 28.5f, 41.5f, ChangePlacesWithAHuman);
        moves.Move(40.6f, () => ForWave(0));
        clock.Every(0.5f, 41.2f, 42.8f, () => looks.Send(ForWave(0), worthMaking: 1f));
        moves.Move(43.65f, () => ForWave(1));
        moves.Move(46.9f, () => ForWave(2));
        moves.Move(49.9f, () => ForWave(3));
        moves.Move(53.2f, () => RoundHer(afterTheFirstCones: false), CloseTogether);
        moves.Move(58.2f, () => RoundHer(afterTheFirstCones: true), CloseTogether);
    }

    private IAiMove InTheirQuadrants(Func<Vector2, Vector2> spot) =>
        AiMove.BySeat(role => quadrants.TryGetValue(role, out var corner) ? spot(corner.Way()) : (Vector2?)null);

    private void ChangePlacesWithAHuman()
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } at || !quadrants.TryGetValue(human, out var own)) return;
        if (MathF.Abs(at.X) < IsInAQuadrant || MathF.Abs(at.Y) < IsInAQuadrant) return;
        var stands = quadrants.Single(held => MathF.Sign(at.X) == (int)held.Value.Way().X && MathF.Sign(at.Y) == (int)held.Value.Way().Y);
        if (stands.Value == own) return;
        quadrants[stands.Key] = own;
        quadrants[human] = stands.Value;
        looks.Send(clock.Now < 40.6f ? InTheirQuadrants(way => way * WaitsOut) : ForWave(0));
    }

    private IAiMove ForWave(int wave) => InTheirQuadrants(way => state.FirstCall[wave].IsLanes ? OnTheOpenTile(state.FirstCall[wave], way) : ClearOfTheCones(state.FirstCall[wave], way));

    private static Vector2 OnTheOpenTile(AmtDaryaWave wave, Vector2 way) => new(
        way.X * Open(wave.Stands.Where(stand => stand.Wall is AmtDaryaWall.North or AmtDaryaWall.South), way.X),
        way.Y * Open(wave.Stands.Where(stand => stand.Wall is AmtDaryaWall.East or AmtDaryaWall.West), way.Y));

    private static float Open(IEnumerable<AmtDaryaStand> stands, float side) => stands.Any(stand => stand.Along == (int)side) ? FarColumn : NearColumn;

    private static Vector2 ClearOfTheCones(AmtDaryaWave wave, Vector2 way) => wave.Stands[0].Wall is AmtDaryaWall.East or AmtDaryaWall.West
        ? new(way.X * AsideOfTheCones, way.Y * ByTheWall)
        : new(way.X * ByTheWall, way.Y * AsideOfTheCones);

    private IAiMove RoundHer(bool afterTheFirstCones)
    {
        var side = state.FirstCones == AmtDaryaDiagonal.NorthEastSouthWest != afterTheFirstCones ? 1f : -1f;
        return AiMove.Light(tank: new(-1.5f * side, -3.4f), healer: new(-3.4f, -1.5f * side), melee: new(3.4f, 1.5f * side), ranged: new(1.5f * side, 3.4f));
    }
}
