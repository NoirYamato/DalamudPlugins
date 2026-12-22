using System;
using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// A coarse map of the arena for bots crossing it among puddles: cells a yalm wide, each blocked when its centre lies
// within a hazard's reach or past the wall. Paths run cell to cell (diagonals too) and are pulled straight wherever the
// line between two points clears every hazard.
internal sealed class UcobP3PuddleMap
{
    private const int Half = 21;
    private const int Size = 2 * Half + 1;
    private static readonly (int X, int Y)[] Steps = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];

    private const float SightStep = 0.5f;
    private const float StepsOutWithin = 3f;
    private const float EdgeSlack = 0.05f;

    private readonly IReadOnlyList<(Vector2 At, float Keep)> hazards;
    private readonly Func<Vector2, bool>? alsoBlocks;
    private readonly bool noDeeper;
    private readonly bool[] blocked = new bool[Size * Size];
    private readonly Dictionary<int, int[]> fromCell = [];

    public IReadOnlyList<(Vector2 At, float Keep)> Hazards => hazards;

    // `alsoBlocks` shuts more floor than the hazards' circles, such as a stretch about to be struck. With `noDeeper` a
    // walker inside a hazard, or a hair over its edge, may walk out of it or along it but no deeper in.
    public UcobP3PuddleMap(IReadOnlyList<(Vector2 At, float Keep)> hazards, float wall, Func<Vector2, bool>? alsoBlocks = null, bool noDeeper = false)
    {
        this.hazards = hazards;
        this.alsoBlocks = alsoBlocks;
        this.noDeeper = noDeeper;
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                var centre = Centre(x, y);
                blocked[y * Size + x] = centre.Length() > wall || !Clears(centre) || (alsoBlocks?.Invoke(centre) ?? false);
            }
    }

    // Steps from `from` to every cell, or -1 where no path reaches. A walker standing in a hazard may still step out.
    public int[] From(Vector2 from)
    {
        var start = Index(from);
        if (fromCell.TryGetValue(start, out var known)) return known;
        var distances = new int[Size * Size];
        fromCell[start] = distances;
        Array.Fill(distances, -1);
        distances[start] = 0;
        var queue = new Queue<int>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var at = queue.Dequeue();
            var (x, y) = (at % Size, at / Size);
            foreach (var (dx, dy) in Steps)
            {
                var (nx, ny) = (x + dx, y + dy);
                if (nx < 0 || ny < 0 || nx >= Size || ny >= Size) continue;
                var next = ny * Size + nx;
                if (blocked[next] || distances[next] >= 0) continue;
                distances[next] = distances[at] + 1;
                queue.Enqueue(next);
            }
        }
        return distances;
    }

    public static bool Reaches(int[] distances, Vector2 spot) => distances[Index(spot)] >= 0;

    // Where to walk now on the way from `from` to `to`: the farthest point along the path that is in a straight,
    // clear line.
    public Vector2 NextStep(Vector2 from, Vector2 to)
    {
        if (InSight(from, to)) return to;
        var distances = From(to);
        var at = Index(from);
        var path = new List<Vector2>();
        // A walker clear of every hazard can still stand in a blocked cell, the cell's centre being nearer one: it
        // joins the path at its nearest open neighbour.
        if (distances[at] < 0)
        {
            var entry = Closer(at, distances);
            if (entry == at) return to;
            at = entry;
            path.Add(Centre(at % Size, at / Size));
        }
        while (distances[at] > 0)
        {
            var best = Closer(at, distances);
            if (best == at) break;
            at = best;
            path.Add(Centre(at % Size, at / Size));
        }
        path.Add(to);
        for (var i = path.Count - 1; i >= 0; i--)
            if (InSight(from, path[i])) return path[i];
        return path[0];
    }

    // The neighbour fewest steps from the path's end, or the cell itself when none is nearer.
    private static int Closer(int at, int[] distances)
    {
        var (x, y) = (at % Size, at / Size);
        var best = at;
        foreach (var (dx, dy) in Steps)
        {
            var (nx, ny) = (x + dx, y + dy);
            if (nx < 0 || ny < 0 || nx >= Size || ny >= Size) continue;
            var next = ny * Size + nx;
            if (distances[next] >= 0 && (distances[best] < 0 || distances[next] < distances[best])) best = next;
        }
        return best;
    }

    // A walker already inside a hazard may walk straight out of it, and one on blocked floor may step straight off it
    // within a few yalms, but neither into another.
    public bool InSight(Vector2 from, Vector2 to)
    {
        foreach (var (at, keep) in hazards)
        {
            var off = Vector2.Distance(from, at);
            if (off < keep && !noDeeper) continue;
            if (DistanceToSegment(at, from, to) < MathF.Min(keep, off - EdgeSlack)) return false;
        }
        if (alsoBlocks is null) return true;
        var length = Vector2.Distance(from, to);
        var leaving = true;
        for (var walked = 0f; walked <= length + SightStep / 2f; walked += SightStep)
        {
            var shut = alsoBlocks(Vector2.Lerp(from, to, length < 0.01f ? 1f : MathF.Min(walked / length, 1f)));
            if (!shut) leaving = false;
            else if (!leaving || walked > StepsOutWithin) return false;
        }
        return true;
    }

    private bool Clears(Vector2 spot)
    {
        foreach (var (at, keep) in hazards)
            if (Vector2.Distance(spot, at) < keep) return false;
        return true;
    }

    private static Vector2 Centre(int x, int y) => new(x - Half, y - Half);

    private static int Index(Vector2 spot)
    {
        var x = Math.Clamp((int)MathF.Round(spot.X) + Half, 0, Size - 1);
        var y = Math.Clamp((int)MathF.Round(spot.Y) + Half, 0, Size - 1);
        return y * Size + x;
    }

    public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var length = ab.LengthSquared();
        var t = length < 1e-6f ? 0f : Math.Clamp(Vector2.Dot(point - a, ab) / length, 0f, 1f);
        return Vector2.Distance(point, a + t * ab);
    }
}
