using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

public abstract partial class AaiStaticePartyFinderAi
{
    private const float ByTheWall = 16f;
    private const float RoundHer = 7f;
    private const float FarthestOut = 18.6f;
    private const float StandsWithThem = 2.5f;
    private const float ClearsABomb = Geometry.BombReaches + 1f;
    private const float RoomForAll = Geometry.BombReaches + 2f * BesideEachOther;
    private const float InsideTheColour = 1f;

    private static readonly float[] ApartFromEachOther = [8f, 7.4f, 7f, 6.6f];
    private static readonly IReadOnlyDictionary<PartyRole, AaiColour> NoDarts = new Dictionary<PartyRole, AaiColour>();

    private static readonly IReadOnlyList<Vector2> TheFloor =
        (from x in Enumerable.Range(-19, 39) from z in Enumerable.Range(-19, 39) select new Vector2(x, z)).Where(spot => spot.Length() <= FarthestOut).ToList();

    private static readonly IReadOnlyList<IReadOnlyList<PartyRole>> EveryOrder = Orders([.. Cardinals.Keys]).ToList();

    private static IEnumerable<IReadOnlyList<PartyRole>> Orders(IReadOnlyList<PartyRole> roles) =>
        roles.Count <= 1 ? [roles] : roles.SelectMany(first => Orders(roles.Where(role => role != first).ToList()).Select(rest => (IReadOnlyList<PartyRole>)[first, .. rest]));

    private static bool IsClear(Vector2 spot, IReadOnlyList<Vector2> lit, float clears = Geometry.BombReaches + 0.3f) => lit.All(bomb => Vector2.Distance(spot, bomb) >= clears);

    private IAiMove Spread(IReadOnlyList<Vector2> lit) => Spread(lit, NoDarts);

    private IAiMove Spread(IReadOnlyList<Vector2> lit, IReadOnlyDictionary<PartyRole, AaiColour> darts)
    {
        var spots = SpreadSpots(lit, darts);
        return Each(role => spots[role]);
    }

    private IReadOnlyDictionary<PartyRole, Vector2> SpreadSpots(IReadOnlyList<Vector2> lit, IReadOnlyDictionary<PartyRole, AaiColour> darts, bool theHumanIsStillToMarch = false)
    {
        var wishes = Cardinals.ToDictionary(own => own.Key, own => Geometry.At(own.Value, lit.Count == 0 ? RoundHer : ByTheWall));
        if (!theHumanIsStillToMarch && world.Party.FirstHuman is { } human && humanStandsAt is { } stands && IsClear(stands, lit))
            return ShareTheFloor(lit, darts.ContainsKey(human) ? WithTheHumansColour(darts, human, AaiDartboard.ColourAt(stands)) : darts, wishes, human, stands) ?? wishes;
        return ShareTheFloor(lit, darts, wishes, null, default) ?? wishes;
    }

    private static IReadOnlyDictionary<PartyRole, AaiColour> WithTheHumansColour(IReadOnlyDictionary<PartyRole, AaiColour> darts, PartyRole human, AaiColour standsOn) =>
        darts.ToDictionary(dart => dart.Key, dart => dart.Key == human ? standsOn : dart.Value == standsOn ? darts[human] : dart.Value);

    private static IReadOnlyDictionary<PartyRole, Vector2>? ShareTheFloor(IReadOnlyList<Vector2> lit, IReadOnlyDictionary<PartyRole, AaiColour> darts,
        IReadOnlyDictionary<PartyRole, Vector2> wishes, PartyRole? human, Vector2 humansSpot)
    {
        var clear = TheFloor.Where(spot => IsClear(spot, lit, ClearsABomb)).ToList();
        var nearest = wishes.ToDictionary(wish => wish.Key, wish =>
        {
            var allowed = darts.TryGetValue(wish.Key, out var colour) ? clear.Where(spot => IsWellInside(spot, colour)) : clear;
            return allowed.OrderBy(spot => Vector2.DistanceSquared(spot, wish.Value)).ToList();
        });
        foreach (var apart in ApartFromEachOther)
            if (EveryOrder.Select(order => TakeTurns(order, nearest, apart, human, humansSpot)).OfType<Dictionary<PartyRole, Vector2>>()
                    .MinBy(spots => spots.Sum(spot => Vector2.Distance(spot.Value, wishes[spot.Key]))) is { } shared) return shared;
        return null;
    }

    private static Dictionary<PartyRole, Vector2>? TakeTurns(IReadOnlyList<PartyRole> order, IReadOnlyDictionary<PartyRole, List<Vector2>> nearest, float apart,
        PartyRole? human, Vector2 humansSpot)
    {
        var taken = new Dictionary<PartyRole, Vector2>();
        if (human is { } stands) taken[stands] = humansSpot;
        foreach (var role in order.Where(role => role != human))
        {
            var spot = nearest[role].FindIndex(one => taken.Values.All(other => Vector2.DistanceSquared(one, other) >= apart * apart));
            if (spot < 0) return null;
            taken[role] = nearest[role][spot];
        }
        return taken;
    }

    private static bool IsWellInside(Vector2 spot, AaiColour colour) => AaiDartboard.ColourAt(spot) == colour && FromTheNextColour(spot) >= InsideTheColour;

    private static float FromTheNextColour(Vector2 spot)
    {
        var into = Geometry.Bearing(spot) % 30f;
        return MathF.Min(MathF.Abs(spot.Length() - Geometry.BoardSplitsAt), spot.Length() * MathF.Sin(MathF.Min(into, 30f - into) * MathF.PI / 180f));
    }
}
