using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static AnoMech.Scenarios.Umad.UmadP5Constants;

namespace AnoMech.Scenarios.Umad.P5UltimaKefka;

// Where Forsaken Ground opens the floor, a pair a round, as indexes of ForsakenHoles: the middle with a corner in the
// south, two more corners, the last corner with one of the two edges nearest the party, and two of the edges left. One
// edge never opens.
public sealed class UmadP5ForsakenGround
{
    private const int Middle = 0;
    // Clockwise from the north, and from the north-east.
    private static readonly int[] Edges = [2, 1, 4, 3];
    private static readonly int[] Corners = [6, 5, 8, 7];

    private readonly int firstCorner;
    private readonly int[] secondCorners;
    private readonly int thirdCorner;
    private readonly int staysAfterThem;
    private readonly bool thirdEdgeIsClockwise;
    private int? thirdEdge;

    // UNVERIFIED: that each of these is an even roll.
    public UmadP5ForsakenGround(Rng rng, UmadP5UltimaKefkaStateOverrides overrides)
    {
        var southEast = (overrides.FirstCornerIsSouthEast, overrides.ThirdCorner) switch
        {
            ({ } picked, _) => picked,
            (null, UmadP5Corner.SouthEast) => false,
            (null, UmadP5Corner.SouthWest) => true,
            _ => rng.NextBool(),
        };
        firstCorner = Corners[(int)(southEast ? UmadP5Corner.SouthEast : UmadP5Corner.SouthWest)];
        var others = rng.Shuffle(Corners.Where(corner => corner != firstCorner));
        var third = overrides.ThirdCorner is { } wanted && Corners[(int)wanted] != firstCorner ? Corners[(int)wanted] : others[0];
        thirdCorner = third;
        secondCorners = [.. others.Where(corner => corner != third)];
        thirdEdgeIsClockwise = overrides.ThirdEdgeIsClockwise ?? rng.NextBool();
        staysAfterThem = rng.NextInt(3);
    }

    // `bait` is where the party stands as the round's circles are cast.
    public (int First, int Second) Pair(int round, Vector2 bait)
    {
        switch (round)
        {
            case 0: return (Middle, firstCorner);
            case 1: return (secondCorners[0], secondCorners[1]);
            case 2: return (thirdCorner, EdgeBy(bait));
            default:
                var left = Edges.Where(edge => edge != EdgeBy(bait)).ToList();
                left.RemoveAt(staysAfterThem);
                return (left[0], left[1]);
        }
    }

    // Read once, by the third round's.
    private int EdgeBy(Vector2 bait)
    {
        if (thirdEdge is { } edge) return edge;
        var quarters = (int)MathF.Floor((MathF.Atan2(bait.X, -bait.Y) / (MathF.PI / 2f)) + 4f);
        thirdEdge = Edges[(quarters + (thirdEdgeIsClockwise ? 1 : 0)) % 4];
        return thirdEdge.Value;
    }

    // The free spot nearest to `bait`, of those a baited circle can land on, out of the holes and of this round's circles.
    public static Vector2 PuddleSpot(Vector2 bait, IEnumerable<int> taken)
    {
        var closed = taken.Select(hole => ForsakenHoles[hole]).ToHashSet();
        return PuddleSpots.Where(spot => !closed.Contains(spot)).MinBy(spot => Vector2.Distance(spot, bait));
    }
}
