using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Lala.AaiLalaConstants;

namespace AnoMech.Scenarios.Aai.Lala;

public abstract partial class AaiLalaPartyFinderAi : IScenarioAi<AaiLalaState>
{
    public string Name => "Party finder";
    public abstract string? Group { get; }

    protected abstract PartyRole[] NearTheGolems { get; }
    protected abstract bool FirstPairSpreadsByItsBlueTiles { get; }

    private const float CloseTogether = 0.15f;

    private AaiLalaState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;
    private AiLooks looks = null!;

    public void Run(AaiLalaState s, SimWorld w)
    {
        state = s;
        world = w;
        looks = new AiLooks(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 5f), healer: new(-1.5f, 10f), melee: new(2f, 7f), ranged: new(1.5f, 11f)));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));

        moves.Move(0.3f, () => AiMove.Light(tank: new(0f, 5f), healer: new(-2f, 10f), melee: new(3f, 6f), ranged: new(3f, 10f)));
        moves.Move(5.0f, AroundHer);
        IntoTheOpenQuarter(state.Blights[0], at: 20.8f);
        moves.Move(26.8f, AroundHer);

        Analysis(state.FirstAnalysis, spread: 36.0f, firstOrb: 46.91f, lastOrb: 56.57f, light: 61.4f);
        IntoTheOpenQuarter(state.Blights[1], at: 47.6f);
        moves.Move(62.9f, AroundHer);

        PlanarTactics();
        moves.Move(109.2f, AroundHer);

        SpatialTactics();
        IntoTheOpenQuarter(state.Blights[2], at: 160.9f);
        moves.Move(166.5f, AroundHer);

        SymmetricSurge();
        moves.Move(239.3f, AroundHer);

        Analysis(state.SecondAnalysis, spread: 271.2f, firstOrb: 282.14f, lastOrb: 291.74f, light: 296.6f);
        IntoTheOpenQuarter(state.Blights[3], at: 282.8f);
        moves.Move(298.1f, AroundHer);
    }

    private static IAiMove AroundHer() => AiMove.Light(tank: new(0f, -6f), healer: new(-3f, 6.5f), melee: new(1.8f, 4.5f), ranged: new(3.2f, 7f));

    private Vector2? HumansSpot => world.Party.FirstHuman is { } role ? world.Party.Get(role)!.Position.Flat() : null;

    private static Vector2 Way(float facing) => new(MathF.Sin(facing), MathF.Cos(facing));

    private static Vector2 Turned(Vector2 spot, int quarters)
    {
        for (var turn = 0; turn < quarters; turn++) spot = new(-spot.Y, spot.X);
        return spot;
    }

    private static Vector2 TurnedBack(Vector2 spot, int quarters) => Turned(spot, (4 - quarters) % 4);

    private void Face(Func<SimCharacter, PartyRole, float?> facing)
    {
        foreach (var role in world.Party.Seats.Roles)
            if (world.Party.IsBotDriven(role) && world.Party.Living(role) is { MoveDestination: null } bot && facing(bot, role) is { } way) bot.TurnTo(way);
    }

    private void IntoTheOpenQuarter(AaiLalaBlight blight, float at) => moves.Move(at, () =>
    {
        var outward = Way(Geometry.North + blight.Leaves.FromTheFacing());
        var aside = new Vector2(-outward.Y, outward.X);
        return AiMove.Light(tank: outward * 3.2f - aside * 0.7f, healer: outward * 2.2f - aside * 0.7f, melee: outward * 2.2f + aside * 0.7f, ranged: outward * 3.2f + aside * 0.7f);
    }, CloseTogether);

    private void Analysis(AaiLalaAnalysis analysis, float spread, float firstOrb, float lastOrb, float light)
    {
        moves.Move(spread, () => AiMove.Light(tank: new(-1.8f, -1.8f), healer: new(-1.8f, 1.8f), melee: new(1.8f, -1.8f), ranged: new(1.8f, 1.8f)), CloseTogether);
        TurnTheirUnseenSideTo(analysis, () => analysis.FirstOrb.Middle, unseen => unseen.Side, from: firstOrb - 3f, until: firstOrb - 0.1f);
        TurnTheirUnseenSideTo(analysis, () => analysis.LastOrb.Middle, unseen => unseen.Side, from: lastOrb - 3.5f, until: lastOrb - 0.1f);
        moves.Move(lastOrb + 0.4f, () => AiMove.Light(tank: new(0f, -5f), healer: new(-5f, 0f), melee: new(5f, 0f), ranged: new(0f, 5f)));
        TurnTheirUnseenSideTo(analysis, () => Vector2.Zero, unseen => unseen.Turned, from: lastOrb + 1.2f, until: light - 0.1f);
    }

    private void TurnTheirUnseenSideTo(AaiLalaAnalysis analysis, Func<Vector2> source, Func<AaiLalaUnseen, AaiLalaSide> side, float from, float until) =>
        clock.Every(0.3f, from, until, () => Face((bot, role) => analysis.Unseens.TryGetValue(role, out var unseen)
            ? AaiLalaSides.FacingThatTurns(side(unseen), bot.Position, source().OnTheFloor()) : null));

    private static readonly IReadOnlyDictionary<AaiLalaHits, Vector2> TakesTheirHitsAt = new Dictionary<AaiLalaHits, Vector2>
    {
        [AaiLalaHits.One] = new(-1.5f, 0f), [AaiLalaHits.Two] = new(0.5f, 0f), [AaiLalaHits.Three] = new(6f, 0f), [AaiLalaHits.Four] = new(7.5f, 0f),
    };

    private void SpatialTactics()
    {
        moves.Move(145.6f, () => AiMove.BySeat(role => state.Hits.TryGetValue(role, out var hits) ? WithTheOrbNorth(TakesTheirHitsAt[hits]) : (Vector2?)null), CloseTogether);
        moves.Move(153.6f, () => AiMove.Single(WhoTakes(AaiLalaHits.One), WithTheOrbNorth(new(-6f, 0f))), CloseTogether);
        moves.Move(157.2f, () => AiMove.Single(WhoTakes(AaiLalaHits.Four), WithTheOrbNorth(new(13.5f, 0f))), CloseTogether);
    }

    private PartyRole WhoTakes(AaiLalaHits hits) => state.Hits.Single(held => held.Value == hits).Key;

    private Vector2 WithTheOrbNorth(Vector2 spot) => Turned(spot, state.SpatialArray.Quarters);
}
