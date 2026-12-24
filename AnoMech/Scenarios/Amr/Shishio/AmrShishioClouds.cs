using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Amr.Shishio.AmrShishioConstants;

namespace AnoMech.Scenarios.Amr.Shishio;

// `Eaten` is at which of his breaths a cloud goes, null for one that stays.
public readonly record struct AmrCloud(Vector2 Stands, int? Eaten);

// Stormcloud Summons with Rokujo Revel: clouds over the floor, and lines through its middle that set them off.
public sealed class AmrRevel
{
    public const float LinesApart = 2.54f;
    // From a line's or a blast's hit to the blasts of the clouds it reaches.
    public const float SetsOffAfter = 1.07f;

    public AmrBreaths Breaths { get; }
    // Each line's bearing, in the order they come.
    public IReadOnlyList<float> Lines { get; }
    public IReadOnlyList<AmrCloud> Clouds { get; }

    // The clouds that stay, each with how long after the first line it goes off.
    public IReadOnlyList<(Vector2 Stands, float At)> Blasts { get; }

    private static readonly IReadOnlyDictionary<AmrBreaths, IReadOnlyList<float[]>> Orders = new Dictionary<AmrBreaths, IReadOnlyList<float[]>>
    {
        [AmrBreaths.One] = [[0f], [60f], [120f]],
        [AmrBreaths.Two] = [[0f, 60f], [0f, 120f], [60f, 120f], [120f, 60f]],
        [AmrBreaths.Three] = [[0f, 120f, 60f], [60f, 0f, 120f], [120f, 60f, 0f]],
    };

    public AmrRevel(AmrBreaths breaths, Rng rng)
    {
        Breaths = breaths;
        var order = rng.Next(12);
        var pattern = rng.Next(6);
        Lines = Orders[breaths][order % Orders[breaths].Count];
        Clouds = breaths switch
        {
            AmrBreaths.One => OneBreath(Lines, pattern % 3),
            AmrBreaths.Two => TwoBreaths(Lines, pattern % 2 == 0),
            _ => ThreeBreaths(Lines, pattern % 2 == 0),
        };
        Blasts = SetOff();
    }

    // The run's own, for the strat: when the first line hits on the fight's clock.
    internal float FirstLineAt { get; set; }

    private List<(Vector2, float)> SetOff()
    {
        var left = Clouds.Where(cloud => cloud.Eaten is null).Select(cloud => cloud.Stands).ToList();
        var reach = Geometry.LevinReaches[Breaths];
        var at = left.Select(cloud => Lines.Select((bearing, line) => FromTheLine(cloud, bearing) < Geometry.RevelIsWide / 2f
            ? line * LinesApart + SetsOffAfter : float.PositiveInfinity).Min()).ToArray();
        for (var again = true; again;)
        {
            again = false;
            for (var one = 0; one < left.Count; one++)
                for (var other = 0; other < left.Count; other++)
                    if (Vector2.Distance(left[one], left[other]) < reach && at[one] + SetsOffAfter < at[other])
                    {
                        at[other] = at[one] + SetsOffAfter;
                        again = true;
                    }
        }
        return left.Zip(at).ToList();
    }

    public static Vector2 Bearing(float degrees)
    {
        var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180f);
        return new(sin, -cos);
    }

    public static float FromTheLine(Vector2 spot, float bearing)
    {
        var way = Bearing(bearing);
        return MathF.Abs(spot.X * way.Y - spot.Y * way.X);
    }

    private static Vector2 Turned(Vector2 spot, float degrees)
    {
        var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180f);
        return new(spot.X * cos - spot.Y * sin, spot.X * sin + spot.Y * cos);
    }

    private static List<AmrCloud> Put(IEnumerable<(Vector2[] Spots, int? Eaten)> clouds, float turned) =>
        clouds.SelectMany(group => group.Spots.Select(spot => new AmrCloud(Turned(spot, turned), group.Eaten))).ToList();

    // Laid out for a first line from north to south.
    private static List<AmrCloud> OneBreath(IReadOnlyList<float> lines, int pattern)
    {
        Vector2[] all =
        [
            new(5f, 15f), new(5f, 0f), new(5f, -15f), new(-5f, 15f), new(-5f, 0f), new(-5f, -15f), new(0f, 18f), new(0f, -18f),
            new(11f, 11f), new(11f, -11f), new(-11f, 11f), new(-11f, -11f), new(10f, 0f), new(-10f, 0f),
            new(15f, 5f), new(15f, -5f), new(-15f, 5f), new(-15f, -5f),
        ];
        Vector2[] eaten =
        [
            new(0f, 18f), new(0f, -18f),
            .. pattern switch
            {
                0 => new Vector2[] { new(-5f, 0f), new(5f, 15f) },
                1 => [new(-5f, -15f), new(5f, 0f)],
                _ => [new(-5f, 15f), new(5f, -15f)],
            },
        ];
        return Put([(eaten, 0), (all.Except(eaten).ToArray(), null)], lines[0]);
    }

    private static List<AmrCloud> TwoBreaths(IReadOnlyList<float> lines, bool turnedAbout)
    {
        Vector2[] ring =
        [
            new(5f, 15f), new(5f, -15f), new(-5f, 15f), new(-5f, -15f), new(10.5f, 11.5f), new(10.5f, -11.5f), new(-10.5f, 11.5f), new(-10.5f, -11.5f),
            new(15.5f, 3.2f), new(15.5f, -3.2f), new(-15.5f, 3.2f), new(-15.5f, -3.2f),
        ];
        var mirrored = (lines[1] - lines[0] + 180f) % 180f > 90f;
        Vector2[] second = [new(-15.5f, -3.2f), new(-10.5f, 11.5f), new(5f, 15f), new(10.5f, -11.5f)];
        second = second.Select(spot => new Vector2(mirrored ? -spot.X : spot.X, spot.Y) * (turnedAbout ? -1f : 1f)).ToArray();
        // As the world has them.
        Vector2[] first = (lines[0], lines[1]) switch
        {
            (0f, 120f) => [new(10.5f, 0f), new(-10.5f, 0f), new(-15.5f, 9f), new(15.5f, -9f), new(5.25f, 9.1f), new(-5.25f, -9.1f)],
            (0f, 60f) => [new(10.5f, 0f), new(-10.5f, 0f), new(0f, 18f), new(0f, -18f), new(-5.25f, 9.1f), new(5.25f, -9.1f)],
            _ => [new(5.25f, 9.1f), new(5.25f, -9.1f), new(-5.25f, 9.1f), new(-5.25f, -9.1f), new(-15.5f, -9f), new(15.5f, 9f)],
        };
        return [.. Put([(first, 0)], 0f), .. Put([(second, 1), (ring.Except(second).ToArray(), null)], lines[0])];
    }

    private static List<AmrCloud> ThreeBreaths(IReadOnlyList<float> lines, bool turnedAbout)
    {
        Vector2[] near = [new(5.25f, 9.1f), new(5.25f, -9.1f), new(-5.25f, 9.1f), new(-5.25f, -9.1f)];
        Vector2[] far = [new(15.6f, 9f), new(15.6f, -9f), new(-15.6f, 9f), new(-15.6f, -9f)];
        Vector2 north = new(0f, -18f), south = new(0f, 18f);
        // As the world has them.
        (Vector2[] First, Vector2[] Second) eaten = lines[0] switch
        {
            0f => ([.. near, north], [.. far, south]),
            60f => ([.. far, south], [.. near, north]),
            _ => ([.. near, south], [.. far, north]),
        };
        Vector2[] rest = [new(18f, 0f), new(-18f, 0f), new(-9f, 15.6f), new(9f, -15.6f), new(5f, 15f), new(-5f, -15f), new(10.5f, 11.8f), new(-10.5f, -11.8f)];
        Vector2[] stay = turnedAbout ? [new(-5f, -15f), new(-18f, 0f), new(10.5f, 11.8f)] : [new(5f, 15f), new(18f, 0f), new(-10.5f, -11.8f)];
        return [.. Put([(eaten.First, 0), (eaten.Second, 1)], 0f), .. Put([(rest.Except(stay).ToArray(), 2), (stay, null)], lines[0])];
    }
}

// One line of Cloud to Cloud: `Casts` after Stormcloud Summons' bar starts, from one place on the rim at another, or at where
// `Aimed` stands as its bar starts.
public readonly record struct AmrLine(float Casts, int From, int Toward, PartyRole? Aimed);

// Stormcloud Summons with Cloud to Cloud: 24 clouds round the rim, 15 degrees apart from the north on, that fire across the floor.
public sealed class AmrCrossfire
{
    public const int Places = 24;
    private const int Quarters = 4, InAQuarter = Places / Quarters;

    public AmrBreaths Breaths { get; }
    public IReadOnlyList<AmrCloud> Clouds { get; }
    public IReadOnlyList<AmrLine> Lines { get; }

    public static Vector2 Place(int place) => AmrRevel.Bearing(place * 360f / Places) * Geometry.Wall;

    // How long before a line is cast its bar starts.
    public float BarLasts => Breaths == AmrBreaths.One ? 2.5f : 4f;

    public AmrCrossfire(AmrBreaths breaths, Rng rng, PartySeats seats)
    {
        Breaths = breaths;
        var quarters = Shuffled(Enumerable.Range(0, Quarters), rng);
        var inEach = quarters.Select(quarter => Shuffled(Enumerable.Range(quarter * InAQuarter, InAQuarter), rng)).ToList();
        var stays = breaths switch
        {
            AmrBreaths.One => inEach.Select(places => places.Take(5).ToList()).ToList(),
            AmrBreaths.Two => inEach.Select(places => places.Take(3).ToList()).ToList(),
            _ => inEach.Select((places, turn) => places.Take(turn < 2 ? 2 : 1).ToList()).ToList(),
        };
        var eaten = Enumerable.Range(0, Quarters).SelectMany(quarter => EatenIn(quarter, inEach[quarter].Skip(stays[quarter].Count)))
            .ToDictionary(cloud => cloud.Place, cloud => cloud.Breath);
        Clouds = Enumerable.Range(0, Places).Select(place => new AmrCloud(Place(place), eaten.TryGetValue(place, out var breath) ? breath : null)).ToList();
        var fire = breaths switch
        {
            AmrBreaths.One => Pairs(stays),
            AmrBreaths.Two => Volleys(stays),
            _ => OneByOne(stays),
        };
        Lines = Enumerable.Range(0, Rounds[breaths]).SelectMany(round => fire.Select(one =>
        {
            // How many places off the opposite one: none or one, then two or three, then four or five, and again.
            var (near, further, side) = (rng.Next(3) - 1, rng.Next(2), rng.Next(2) == 0 ? 1 : -1);
            var off = round % 3 == 0 ? near : side * (2 * (round % 3) + further);
            var toward = (one.From + Places / 2 + off + Places) % Places;
            var aimed = seats.Roles[rng.Next(seats.Roles.Count)];
            return new AmrLine(FirstCast[breaths] + round * RoundLasts[breaths] + one.After, one.From, toward, one.AtAPlayer ? aimed : null);
        })).ToList();
    }

    // Each of his breaths takes one or two clouds of every quarter, two where the one before took one.
    private IEnumerable<(int Place, int Breath)> EatenIn(int quarter, IEnumerable<int> places)
    {
        var twoFirst = Breaths == AmrBreaths.Two ? quarter < 2 : Breaths == AmrBreaths.Three && quarter >= 2;
        return places.Zip(Enumerable.Range(0, (int)Breaths + 1).SelectMany(breath => Enumerable.Repeat(breath, breath % 2 == 0 == twoFirst ? 2 : 1)));
    }

    private static readonly IReadOnlyDictionary<AmrBreaths, int> Rounds = new Dictionary<AmrBreaths, int>
    {
        [AmrBreaths.One] = 6, [AmrBreaths.Two] = 4, [AmrBreaths.Three] = 3,
    };

    private static readonly IReadOnlyDictionary<AmrBreaths, float> FirstCast = new Dictionary<AmrBreaths, float>
    {
        [AmrBreaths.One] = 17.02f, [AmrBreaths.Two] = 20.57f, [AmrBreaths.Three] = 22.59f,
    };

    private static readonly IReadOnlyDictionary<AmrBreaths, float> RoundLasts = new Dictionary<AmrBreaths, float>
    {
        [AmrBreaths.One] = 2.71f, [AmrBreaths.Two] = 5.09f, [AmrBreaths.Three] = 6.05f,
    };

    private readonly record struct Fires(float After, int From, bool AtAPlayer);

    private static readonly float[] PairsGo = [0f, 0.22f, 0.41f, 0.62f, 0.81f, 1.51f, 1.74f, 1.92f, 2.14f, 2.32f];

    // One from each of two quarters, then one from each of the other two; the fifth pair and the tenth go at players.
    private static List<Fires> Pairs(List<List<int>> quarters) => PairsGo.SelectMany((after, pair) =>
        new[] { 0, 1 }.Select(half => new Fires(after, quarters[pair % 2 * 2 + half][pair / 2], pair % 5 == 4))).ToList();

    private static readonly float[] VolleysGo = [0f, 0.54f, 1.02f, 1.56f];

    // One from each quarter but the volley's own; two of the quarters always go at players.
    private static List<Fires> Volleys(List<List<int>> quarters) => VolleysGo.SelectMany((after, volley) =>
        Enumerable.Range(0, Quarters).Where(quarter => quarter != volley).Select(quarter =>
            new Fires(after, quarters[quarter][volley < quarter ? volley : volley - 1], quarter % 2 == 0))).ToList();

    private const float OneAfterAnother = 1.008f;

    private static List<Fires> OneByOne(List<List<int>> quarters) => Enumerable.Range(0, 6)
        .Select(turn => new Fires(turn * OneAfterAnother, quarters[turn % Quarters][turn / Quarters], turn % 2 == 1)).ToList();

    private static List<int> Shuffled(IEnumerable<int> from, Rng rng)
    {
        var all = from.ToList();
        for (var last = all.Count - 1; last > 0; last--)
        {
            var other = rng.Next(last + 1);
            (all[last], all[other]) = (all[other], all[last]);
        }
        return all;
    }
}
