using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Where whoever a Flameborn is after has to stand for it to go where it should. It walks straight at them, so it is led by
// standing beyond the next turn of its way, further off than its ring is wide, and every pool but the one it is led to is walked
// round.
internal sealed class TfvFlameLeads
{
    private const float ClearOfAPool = 0.45f, TurnsAt = 0.8f;
    public const float ClearOfARing = 1.2f;
    private const float ApproachesFrom = 4f;
    private const float NearlyThere = 5f, Beyond = 7f, FromTheWall = 0.7f;
    private const int Turns = 8, Approaches = 24;

    // Nowhere to stand is null.
    public readonly record struct Lead(Vector2? Stand, float Way);

    private sealed record Way(IReadOnlyList<Vector2> Nodes, float[] Left);

    private readonly Dictionary<(TfvPuddle Pool, float Ring), Way> ways = [];
    private readonly List<Vector2> turns;

    public TfvFlameLeads()
    {
        turns = [.. TfvPuddle.All.SelectMany(pool => Enumerable.Range(0, Turns).Select(i => pool.At + Heading(i * MathF.Tau / Turns) * (pool.Radius + TurnsAt)))
            .Where(turn => InTheRoom(turn, 1f) && TfvPuddle.All.All(pool => Vector2.Distance(pool.At, turn) > pool.Radius + ClearOfAPool))];
    }

    // Into a pool, or as far toward it as one stand takes it.
    public Lead Into(TfvPuddle pool, Vector2 flame, float ring, Func<Vector2, bool> clear)
    {
        if (Straight(pool, flame, ring, clear) is { } straight) return straight;
        if (!ways.TryGetValue((pool, ring), out var way))
        {
            var ends = Enumerable.Range(0, Approaches).Select(i => pool.At + Heading(i * MathF.Tau / Approaches) * (pool.Radius + ApproachesFrom))
                .Where(from => InTheRoom(from, 1f) && Straight(pool, from, ring, _ => true) is not null).ToList();
            ways[(pool, ring)] = way = WaysTo(ends, ApproachesFrom, pool);
        }
        return Along(way, flame, ring, pool, clear) ?? new(Toward(flame, pool.At, ring, clear), Vector2.Distance(flame, pool.At));
    }

    // To a spot on the floor.
    public Lead To(Vector2 spot, Vector2 flame, float ring, Func<Vector2, bool> clear) =>
        IsFree(flame, spot, null)
            ? new(Toward(flame, spot, ring, clear), Vector2.Distance(flame, spot))
            : Along(WaysTo([spot], 0f, null), flame, ring, null, clear) ?? new(Toward(flame, spot, ring, clear), Vector2.Distance(flame, spot));

    public static bool LeadsStraight(TfvPuddle pool, Vector2 flame, float ring) => Straight(pool, flame, ring, _ => true) is not null;

    // About to walk into it before its ring gets to whoever stands there.
    public static bool EntersOnItsWayTo(TfvPuddle pool, Vector2 flame, Vector2 leader, float ring)
    {
        var to = leader - flame;
        if (to.Length() < ring || pool.Holds(flame)) return false;
        var way = Vector2.Normalize(to);
        var along = Vector2.Dot(pool.At - flame, way);
        var off = Vector2.Distance(flame + way * along, pool.At);
        if (along < 0f || off > pool.Radius * 0.85f) return false;
        var enters = MathF.Max(0f, along - MathF.Sqrt(pool.Radius * pool.Radius - off * off));
        return enters < NearlyThere && to.Length() - enters > ring + 0.6f && IsFree(flame, flame + way * enters, pool);
    }

    private static Lead? Straight(TfvPuddle pool, Vector2 flame, float ring, Func<Vector2, bool> clear)
    {
        var to = pool.At - flame;
        if (to.Length() < pool.Radius) return null;
        var side = Vector2.Normalize(new Vector2(-to.Y, to.X)) * (pool.Radius * 0.5f);
        foreach (var aim in (Vector2[])[pool.At, pool.At + side, pool.At - side])
        {
            if (!IsFree(flame, aim, pool)) continue;
            var way = Vector2.Normalize(aim - flame);
            var enters = MathF.Max(0f, Vector2.Distance(flame, aim) - pool.Radius * 0.85f);
            for (var beyond = ring + ClearOfARing + 2f; beyond >= ring + ClearOfARing; beyond -= 0.4f)
                if (flame + way * (enters + beyond) is var stand && CanStand(stand) && clear(stand)) return new(stand, enters);
        }
        return null;
    }

    private static Lead? Along(Way way, Vector2 flame, float ring, TfvPuddle? into, Func<Vector2, bool> clear)
    {
        var best = -1;
        var least = float.PositiveInfinity;
        for (var i = 0; i < way.Nodes.Count; i++)
        {
            var far = Vector2.Distance(flame, way.Nodes[i]);
            if (far < 0.4f || far + way.Left[i] >= least || !IsFree(flame, way.Nodes[i], into)) continue;
            (best, least) = (i, far + way.Left[i]);
        }
        return best < 0 ? null : new(Toward(flame, way.Nodes[best], ring, clear), least);
    }

    private static Vector2? Toward(Vector2 flame, Vector2 spot, float ring, Func<Vector2, bool> clear)
    {
        var to = spot - flame;
        if (to.LengthSquared() < 0.01f) to = Vector2.UnitY;
        var angle = MathF.Atan2(to.Y, to.X);
        for (var off = 0; off <= 26; off++)
            foreach (var side in off == 0 ? (int[])[1] : [1, -1])
            {
                var way = Heading(angle + side * off * 0.12f);
                if (off > 0 && !IsFree(flame, flame + way * MathF.Min(3f, to.Length()), null)) continue;
                if (Along(flame, way, to.Length(), ring, clear) is { } stand) return stand;
            }
        return null;
    }

    private static Vector2? Along(Vector2 flame, Vector2 way, float turnsAfter, float ring, Func<Vector2, bool> clear)
    {
        for (var far = turnsAfter + ring + Beyond; far >= ring + ClearOfARing + 0.5f; far -= 0.5f)
            if (flame + way * far is var stand && CanStand(stand) && clear(stand)) return stand;
        return null;
    }

    private Way WaysTo(IReadOnlyList<Vector2> ends, float leftThere, TfvPuddle? into)
    {
        List<Vector2> nodes = [.. ends, .. turns];
        var left = Enumerable.Range(0, nodes.Count).Select(i => i < ends.Count ? leftThere : float.PositiveInfinity).ToArray();
        var done = new bool[nodes.Count];
        for (var round = 0; round < nodes.Count; round++)
        {
            var nearest = -1;
            for (var i = 0; i < nodes.Count; i++)
                if (!done[i] && left[i] < float.PositiveInfinity && (nearest < 0 || left[i] < left[nearest])) nearest = i;
            if (nearest < 0) break;
            done[nearest] = true;
            for (var i = 0; i < nodes.Count; i++)
            {
                var through = left[nearest] + Vector2.Distance(nodes[i], nodes[nearest]);
                if (!done[i] && through < left[i] && IsFree(nodes[i], nodes[nearest], into)) left[i] = through;
            }
        }
        return new(nodes, left);
    }

    // Whether a Flameborn walks from one to the other past every pool but the one it is led into.
    public static bool IsFree(Vector2 from, Vector2 to, TfvPuddle? into) =>
        !TfvPuddle.All.Any(pool => pool != into && !pool.Holds(from) && Off(pool.At, from, to) < MathF.Min(pool.Radius + ClearOfAPool, Vector2.Distance(pool.At, from) - 0.01f));

    public static float Off(Vector2 spot, Vector2 from, Vector2 to)
    {
        var way = to - from;
        var along = way.LengthSquared() < 1e-4f ? 0f : Math.Clamp(Vector2.Dot(spot - from, way) / way.LengthSquared(), 0f, 1f);
        return Vector2.Distance(from + way * along, spot);
    }

    private static Vector2 Heading(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));

    private static bool InTheRoom(Vector2 spot, float fromTheWall) =>
        MathF.Abs(spot.X) <= Geometry.EastWall - fromTheWall && MathF.Abs(spot.Y) <= Geometry.SouthWall - fromTheWall;

    // The owner keeps its Light Vengeance.
    private static bool CanStand(Vector2 spot) =>
        InTheRoom(spot, FromTheWall) && TfvPuddle.Of(TfvColour.Dark).All(pool => Vector2.Distance(pool.At, spot) > pool.Radius + 0.4f);
}
