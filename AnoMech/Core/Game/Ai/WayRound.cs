using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Map;

namespace AnoMech.Core.Game.Ai;

// A round spot of the floor nobody may walk through.
public readonly record struct Hole(Vector2 Middle, float Radius);

// The shortest way over a floor with corners that stick into it and holes in it, for bots whose straight line would cut one.
// A floor's corners are where it bends (JoinedRectanglesArena.Bends).
public sealed class WayRound
{
    private const float Step = 0.4f;
    private const int SidesOfAHole = 8;
    // Whoever stands near an edge, or goes to a spot near one, has less than the margin to spare there.
    private const float NearAnEnd = 1.5f, SpareNearAnEnd = 0.05f;
    // The most that is asked for where there is no way with the whole margin.
    private const float ASliver = 0.1f;
    private const float StandsOnATurn = 0.35f;

    private static readonly Vector2[] Around = [.. Enumerable.Range(0, SidesOfAHole).Select(side => MathF.Tau * side / SidesOfAHole).Select(turn => new Vector2(MathF.Sin(turn), MathF.Cos(turn)))];

    private readonly IArenaShape floor;
    private readonly IReadOnlyList<Hole> holes;
    private readonly float margin;
    private readonly List<Vector2> turns;
    private readonly bool[,] sees;

    public WayRound(IArenaShape floor, IReadOnlyList<Vector2> bends, IReadOnlyList<Hole> holes, float margin)
    {
        this.floor = floor;
        this.holes = holes;
        this.margin = margin;
        var outward = 1f / MathF.Cos(MathF.PI / SidesOfAHole);
        turns = bends.Concat(holes.SelectMany(hole => Around.Select(way => hole.Middle + way * ((hole.Radius + margin) * outward + SpareNearAnEnd))))
            .Where(spot => HasToSpare(spot, SpareNearAnEnd)).ToList();
        sees = new bool[turns.Count, turns.Count];
        for (var one = 0; one < turns.Count; one++)
            for (var other = 0; other < one; other++) sees[one, other] = sees[other, one] = IsClear(turns[one], turns[other], margin);
    }

    // Where to walk to next, in a straight line: `to` itself when nothing is in the way, or when there is no way at all.
    public Vector2 Next(Vector2 from, Vector2 to)
    {
        if (IsClear(from, to, margin)) return to;
        return FirstTurn(from, to, margin) ?? FirstTurn(from, to, ASliver) ?? to;
    }

    // Worked out from the end back, so that the nearest turn the start sees is the first one of the way.
    private Vector2? FirstTurn(Vector2 from, Vector2 to, float spare)
    {
        var far = turns.Select(turn => IsClear(turn, to, spare) ? Vector2.Distance(turn, to) : float.PositiveInfinity).ToArray();
        var settled = new bool[turns.Count];
        for (var left = turns.Count; left > 0; left--)
        {
            var next = -1;
            for (var turn = 0; turn < turns.Count; turn++)
                if (!settled[turn] && !float.IsPositiveInfinity(far[turn]) && (next < 0 || far[turn] < far[next])) next = turn;
            if (next < 0) break;
            settled[next] = true;
            for (var turn = 0; turn < turns.Count; turn++)
                if (!settled[turn] && sees[next, turn]) far[turn] = MathF.Min(far[turn], far[next] + Vector2.Distance(turns[next], turns[turn]));
        }
        Vector2? first = null;
        var shortest = float.PositiveInfinity;
        for (var turn = 0; turn < turns.Count; turn++)
        {
            var away = Vector2.Distance(from, turns[turn]);
            var whole = far[turn] + away;
            if (away < StandsOnATurn || whole >= shortest || !IsClear(from, turns[turn], spare)) continue;
            (first, shortest) = (turns[turn], whole);
        }
        return first;
    }

    private bool IsClear(Vector2 from, Vector2 to, float spare)
    {
        var length = Vector2.Distance(from, to);
        var steps = (int)MathF.Ceiling(length / Step);
        for (var step = 1; step < steps; step++)
        {
            var gone = length * step / steps;
            var needs = MathF.Min(gone, length - gone) < NearAnEnd ? MathF.Min(spare, SpareNearAnEnd) : spare;
            if (!HasToSpare(Vector2.Lerp(from, to, (float)step / steps), needs)) return false;
        }
        return true;
    }

    private bool HasToSpare(Vector2 spot, float spare)
    {
        foreach (var hole in holes)
            if (Vector2.Distance(spot, hole.Middle) < hole.Radius + spare) return false;
        foreach (var way in Around)
            if (floor.IsOutside((spot + way * spare).OnTheFloor())) return false;
        return true;
    }
}
