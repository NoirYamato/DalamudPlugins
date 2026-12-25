using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amt.Darya;

public sealed partial class AmtDaryaPartyFinderAi
{
    private enum Crosses { NearHer, BehindThat, ByTheWall }

    private sealed record Place(int Quarters, bool Mirrored, Crosses Crosses)
    {
        public Vector2 Of(Vector2 withTheTileInTheNorthWest) =>
            Turned(Mirrored ? withTheTileInTheNorthWest with { X = -withTheTileInTheNorthWest.X } : withTheTileInTheNorthWest, Quarters);

        public AmtDaryaTile Tile => AmtDaryaTile.Under(Of(PutsItsTile));
        public AmtDaryaTile CrossTile => AmtDaryaTile.Under(Of(Crosses switch { Crosses.NearHer => new(0f, -8f), Crosses.BehindThat => new(0f, -16f), _ => new(8f, -16f) }));
        public Vector2 Side => Of(new(0f, -1f));

        public Place InALayoutTurned(int quarters, bool mirrored) =>
            new(((quarters + (mirrored ? -Quarters : Quarters)) % 4 + 4) % 4, Mirrored != mirrored, Crosses);
    }

    private static readonly IReadOnlyDictionary<PartyRole, Place> UsualPlaces = new Dictionary<PartyRole, Place>
    {
        [PartyRole.MainTank] = new(0, Mirrored: false, Crosses.NearHer),
        [PartyRole.PhysRangedDps] = new(1, Mirrored: false, Crosses.ByTheWall),
        [PartyRole.RegenHealer] = new(2, Mirrored: true, Crosses.ByTheWall),
        [PartyRole.MeleeDpsA] = new(3, Mirrored: false, Crosses.NearHer),
    };

    private IReadOnlyDictionary<PartyRole, Place> places = UsualPlaces;

    private IAiMove OnTheirTiles(Func<Place, Vector2> spot) =>
        AiMove.BySeat(role => places.TryGetValue(role, out var place) ? place.Of(spot(place)) : (Vector2?)null);

    private Vector2? whereTheHumanWas;

    private void PutTheTilesAsAHumanDoes()
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } at) return;
        var goesTo = OutToTheTiles(whereTheHumanWas ?? at, at);
        whereTheHumanWas = at;
        if (NearestTileToPutOn(goesTo) is not { } tile || places[human].Tile == tile) return;
        places = PlacesWith(human, tile);
        looks.Send(OnTheirTiles(_ => PutsItsTile));
    }

    private const float IsWalking = 0.3f, TilesLieOut = 16f, IsOutByTheTiles = 12f, IsClearlyNearer = 3f;

    private static Vector2 OutToTheTiles(Vector2 was, Vector2 at)
    {
        var step = at - was;
        if (step.Length() < IsWalking) return at;
        while (FarthestAlongAnAxis(at) < TilesLieOut) at += step * 0.1f;
        return at;
    }

    private static float FarthestAlongAnAxis(Vector2 spot) => MathF.Max(MathF.Abs(spot.X), MathF.Abs(spot.Y));

    private static AmtDaryaTile? NearestTileToPutOn(Vector2 spot)
    {
        if (FarthestAlongAnAxis(spot) < IsOutByTheTiles) return null;
        var nearest = EveryLayout().Select(layout => UsualPlaces[PartyRole.MainTank].InALayoutTurned(layout.Quarters, layout.Mirrored).Tile)
            .OrderBy(tile => Vector2.Distance(tile.Middle, spot)).Take(2).ToList();
        return Vector2.Distance(nearest[1].Middle, spot) - Vector2.Distance(nearest[0].Middle, spot) < IsClearlyNearer ? null : nearest[0];
    }

    private static IEnumerable<(int Quarters, bool Mirrored)> EveryLayout() =>
        from quarters in Enumerable.Range(0, 4) from mirrored in new[] { false, true } select (quarters, mirrored);

    private static IReadOnlyDictionary<PartyRole, Place> PlacesWith(PartyRole human, AmtDaryaTile tile)
    {
        var (quarters, mirrored) = EveryLayout().Single(layout => UsualPlaces[human].InALayoutTurned(layout.Quarters, layout.Mirrored).Tile == tile);
        var laidOut = UsualPlaces.ToDictionary(held => held.Key, held => held.Value.InALayoutTurned(quarters, mirrored));
        var bots = laidOut.Keys.Where(role => role != human).ToList();
        var nearest = EveryOrder(bots).MinBy(order => bots.Zip(order, (bot, other) =>
            Vector2.DistanceSquared(UsualPlaces[bot].Tile.Middle, laidOut[other].Tile.Middle)).Sum())!;
        return bots.Zip(nearest, (bot, other) => (bot, Place: laidOut[other])).Append((human, laidOut[human])).ToDictionary(held => held.Item1, held => held.Item2);
    }

    private static IEnumerable<IReadOnlyList<PartyRole>> EveryOrder(IReadOnlyList<PartyRole> roles) => roles.Count == 0
        ? [[]]
        : roles.SelectMany(first => EveryOrder(roles.Where(role => role != first).ToList()).Select(rest => (IReadOnlyList<PartyRole>)[first, .. rest]));

    private void SeeWhereAHumanPutItsTile()
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } at || places[human].Tile == AmtDaryaTile.Under(at)) return;
        var put = EveryLayout().Select(layout => UsualPlaces[human].InALayoutTurned(layout.Quarters, layout.Mirrored)).FirstOrDefault(place => place.Tile == AmtDaryaTile.Under(at));
        if (put is null) return;
        places = places.ToDictionary(held => held.Key, held =>
            held.Key == human ? put : IsInItsLanes(held.Value.CrossTile, put.CrossTile) ? held.Value with { Crosses = Crosses.BehindThat } : held.Value);
    }

    private static bool IsInItsLanes(AmtDaryaTile tile, AmtDaryaTile other) => tile.East == other.East || tile.South == other.South;

    private static readonly Vector2 PutsItsTile = new(-8f, -16f), RestsAt = new(1.2f, -14.2f), RoundTheCorner = new(2.4f, -14.2f);

    private void AquaSpear()
    {
        moves.Move(187.0f, () => OnTheirTiles(_ => PutsItsTile));
        clock.Every(0.3f, 187.2f, 191.9f, PutTheTilesAsAHumanDoes);
        clock.Add(192.87f, SeeWhereAHumanPutItsTile);
        moves.Move(193.0f, () => OnTheirTiles(_ => RestsAt));
    }

    private static Vector2 ClearOf(AmtDaryaLanes lanes) => lanes switch
    {
        AmtDaryaLanes.Outer => new(0.6f, -9.8f),
        AmtDaryaLanes.Inner => new(1.2f, -14.4f),
        _ => new(5.8f, -15.2f),
    };

    private static AmtDaryaLanes LanesOf(AmtDaryaWave wave) => Enum.GetValues<AmtDaryaLanes>().Single(lanes => lanes.Stands().SequenceEqual(wave.Stands));

    private void LaneWaves(IReadOnlyList<AmtDaryaWave> waves, float first, IReadOnlyList<float> after)
    {
        moves.Move(first, () => OnTheirTiles(_ => ClearOf(LanesOf(waves[0]))));
        for (var wave = 0; wave < after.Count; wave++)
        {
            var next = LanesOf(waves[wave + 1]);
            moves.Move(after[wave], () => OnTheirTiles(_ => ClearOf(next)));
        }
    }

    private readonly record struct Baits(Vector2 First, Vector2 Second, Vector2 Third, Vector2 Cross);

    private static readonly IReadOnlyDictionary<AmtDaryaLanes, Baits> CrossingNearHer = new Dictionary<AmtDaryaLanes, Baits>
    {
        [AmtDaryaLanes.Outer] = new(new(0.6f, -9.8f), new(0.4f, -18.3f), new(5.2f, -14.6f), new(-0.8f, -8.2f)),
        [AmtDaryaLanes.Inner] = new(new(1.2f, -14.4f), new(7.9f, -16f), new(2.2f, -17.6f), new(0f, -8.4f)),
        [AmtDaryaLanes.Middle] = new(new(8.3f, -16.6f), new(0f, -18.2f), new(2.4f, -13.4f), new(-0.8f, -7.7f)),
    };

    private static readonly IReadOnlyDictionary<AmtDaryaLanes, Baits> CrossingBehindThat = new Dictionary<AmtDaryaLanes, Baits>
    {
        [AmtDaryaLanes.Outer] = new(new(0.6f, -9.8f), new(0.4f, -18.3f), new(6.4f, -15f), new(0.9f, -12.45f)),
        [AmtDaryaLanes.Inner] = new(new(1.2f, -14.4f), new(7.9f, -16f), new(2.4f, -17.9f), new(-1.6f, -12.8f)),
        [AmtDaryaLanes.Middle] = new(new(8.3f, -16.6f), new(0f, -18.2f), new(0f, -8.4f), new(0f, -14.2f)),
    };

    private static readonly IReadOnlyDictionary<AmtDaryaLanes, Baits> CrossingByTheWall = new Dictionary<AmtDaryaLanes, Baits>
    {
        [AmtDaryaLanes.Outer] = new(new(0.6f, -9.8f), new(-2.4f, -18f), new(2.8f, -15.5f), new(9.5f, -17f)),
        [AmtDaryaLanes.Inner] = new(new(1.2f, -14.4f), new(9.6f, -17.8f), new(1.4f, -17.6f), new(6.1f, -13.4f)),
        [AmtDaryaLanes.Middle] = new(new(8.3f, -16.6f), new(0f, -18f), new(0.5f, -12.6f), new(9f, -16f)),
    };

    private void BaitsAndCrosses()
    {
        var last = LanesOf(state.SecondCall[^1]);
        moves.Move(224.6f, () => OnTheirTiles(place => BaitsOf(place, last).First));
        moves.Move(226.8f, () => OnTheirTiles(place => BaitsOf(place, last).Second));
        moves.Move(last == AmtDaryaLanes.Inner ? 229.45f : 228.8f, () => OnTheirTiles(place => BaitsOf(place, last).Third));
        moves.Move(230.8f, () => OnTheirTiles(place => BaitsOf(place, last).Cross));
        moves.Move(233.9f, () => OnTheirTiles(_ => RestsAt));
    }

    private static Baits BaitsOf(Place place, AmtDaryaLanes last) => place.Crosses switch
    {
        Crosses.NearHer => CrossingNearHer[last],
        Crosses.BehindThat => CrossingBehindThat[last],
        _ => CrossingByTheWall[last],
    };

    private void OutOfTheLastCones()
    {
        var side = state.LastCones == AmtDaryaDiagonal.NorthEastSouthWest ? 1f : -1f;
        var hasToGoRoundACorner = LanesOf(state.ThirdCall[^1]) == AmtDaryaLanes.Middle;
        if (hasToGoRoundACorner) moves.Move(266.95f, () => OnTheirTiles(_ => RoundTheCorner));
        moves.Move(hasToGoRoundACorner ? 267.5f : 266.95f, () => InTheirInnerTiles(side), CloseTogether);
        moves.Move(269.8f, () => InTheirInnerTiles(-side), CloseTogether);
    }

    private IAiMove InTheirInnerTiles(float side) =>
        AiMove.BySeat(role => places.TryGetValue(role, out var place) ? place.Side * 7.4f + new Vector2(place.Side.Y, place.Side.X) * 1.9f * side : (Vector2?)null);
}
