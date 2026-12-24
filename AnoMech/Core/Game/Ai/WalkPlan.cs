using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Map;

namespace AnoMech.Core.Game.Ai;

// An area that goes off at `at`, on whatever clock its plan is asked by; `distance` is how far a spot lies outside it, below
// nothing inside.
public sealed class Danger(float at, Func<Vector2, float> distance)
{
    public float At => at;

    // What it costs on each spot of the last plan's floor, and each way of a step from there, for the plan after it.
    internal (int Side, float Into, float[] Near, float[]?[] Hits)? Measured { get; set; }

    public float Distance(Vector2 spot) => distance(spot);

    public static Danger Circle(float at, Vector2 middle, float radius) => new(at, spot => Vector2.Distance(spot, middle) - radius);

    // From one wall to the other through `through`, `wide` across.
    public static Danger Lane(float at, Placement through, float wide)
    {
        var (sin, cos) = MathF.SinCos(through.Rotation);
        var middle = through.Position.Flat();
        return new(at, spot => MathF.Abs((spot.X - middle.X) * cos - (spot.Y - middle.Y) * sin) - wide / 2f);
    }
}

// A way over the floor past areas that go off one after another, for a strat that reads it from what is about to go off. It is
// worked out backwards from the last of them, so every bot that asks, wherever it stands, is told where to run next.
public sealed class WalkPlan
{
    private const float StepLasts = 0.25f;
    private const float Cell = 0.68f;
    // A little less than a bot runs, so that one a step behind still gets there.
    private const float Speed = AiManager.RunSpeed - 0.3f;
    private const float OffTheEdge = 0.8f;

    // Being inside as it goes off costs the most, and next to that being inside on either side of the moment: a bot is a little
    // ahead of its plan or behind it, but through a sweep of lanes there may be no other way.
    private const float Hit = 1000f, Deeper = 100f, Hair = 0.15f;
    private const float Inside = 40f, FurtherIn = 10f, Close = 12f, CloseBy = 1.3f, AYalm = 0.12f;
    private const float AsGoodAsThePath = 0.8f, AsGoodAPlace = 0.2f;
    // A bot asks again within this.
    private const float AsksAgain = 0.1f;
    // The most cells a step crosses, and so how much of the grid's rim is kept off the floor.
    private const int Stride = 2;

    private readonly IReadOnlyList<Danger> dangers;
    private readonly Func<Vector2, float>? rather;
    private readonly float start;
    private readonly int steps;
    private readonly int side;
    private readonly int middle;
    private readonly int[] floor;
    private readonly float[][] cost;
    private readonly (int By, float Far)[] ways;

    // `wish` is what a spot costs once all is over, and `rather` what each second on it costs meanwhile, both in yalms walked.
    public WalkPlan(IReadOnlyList<Danger> dangers, IArenaShape arena, float reach, float start, Func<Vector2, float> wish, Func<Vector2, float>? rather = null)
    {
        this.dangers = dangers.Where(danger => danger.At >= start).ToList();
        this.start = MathF.Floor(start / StepLasts) * StepLasts;
        this.rather = rather;
        side = 2 * ((int)MathF.Ceiling(reach / Cell) + Stride) + 1;
        middle = side / 2 * side + side / 2;
        steps = this.dangers.Count == 0 ? 1 : (int)MathF.Ceiling((this.dangers.Max(danger => danger.At) - this.start) / StepLasts) + 1;
        cost = new float[steps + 1][];
        floor = Enumerable.Range(0, side * side).Where(cell => !OnTheRim(cell) && OnTheFloor(arena, Spot(cell))).ToArray();
        ways =
        [
            .. from x in Enumerable.Range(-Stride, 2 * Stride + 1)
               from z in Enumerable.Range(-Stride, 2 * Stride + 1)
               let far = new Vector2(x, z).Length() * Cell
               where far <= Speed * StepLasts
               select (z * side + x, far),
        ];
        Work(wish);
    }

    private bool OnTheRim(int cell) => cell % side < Stride || cell % side >= side - Stride || cell / side < Stride || cell / side >= side - Stride;

    private static bool OnTheFloor(IArenaShape arena, Vector2 spot)
    {
        var further = spot == Vector2.Zero ? spot : spot + Vector2.Normalize(spot) * OffTheEdge;
        return !arena.IsOutside(further.OnTheFloor()) && !arena.IsOutside((spot + new Vector2(MathF.Sign(spot.X), MathF.Sign(spot.Y)) * OffTheEdge / 2f).OnTheFloor());
    }

    private Vector2 Spot(int cell) => new Vector2(cell % side - side / 2, cell / side - side / 2) * Cell;

    private float At(int step) => start + step * StepLasts;

    private void Work(Func<Vector2, float> wish)
    {
        var standing = rather is null ? null : EachCell(spot => rather(spot) * StepLasts * AYalm);
        var after = EachCell(spot => wish(spot) * AYalm);
        cost[steps] = after;
        for (var step = steps; step >= 0; step--)
        {
            var here = step == steps ? after : Walked(cost[step + 1], dangers.Where(danger => danger.At >= At(step) && danger.At < At(step + 1)).Select(danger => Measure(danger).Hits).ToList());
            foreach (var danger in dangers)
                if (MathF.Abs(danger.At - At(step)) < StepLasts)
                {
                    var near = Measure(danger).Near;
                    foreach (var cell in floor) here[cell] += near[cell];
                }
            if (standing is not null)
                foreach (var cell in floor) here[cell] += standing[cell];
            cost[step] = here;
        }
    }

    private float[] EachCell(Func<Vector2, float> value)
    {
        var each = new float[side * side];
        Array.Fill(each, float.PositiveInfinity);
        foreach (var cell in floor) each[cell] = value(Spot(cell));
        return each;
    }

    private float[] Walked(float[] next, List<float[]?[]> hits)
    {
        var here = new float[next.Length];
        Array.Fill(here, float.PositiveInfinity);
        var met = new List<float[]>();
        foreach (var cell in floor)
        {
            met.Clear();
            foreach (var hit in hits)
                if (hit[cell] is { } onTheWay) met.Add(onTheWay);
            var least = float.PositiveInfinity;
            for (var way = 0; way < ways.Length; way++)
            {
                var there = next[cell + ways[way].By] + ways[way].Far * AYalm;
                foreach (var hit in met) there += hit[way];
                if (there < least) least = there;
            }
            here[cell] = least;
        }
        return here;
    }

    // Where a step has got to as the danger goes off is what counts for a hit.
    private (float[] Near, float[]?[] Hits) Measure(Danger danger)
    {
        var into = (danger.At - start) / StepLasts;
        into -= MathF.Floor(into);
        if (danger.Measured is { } known && known.Side == side && MathF.Abs(known.Into - into) < 0.01f) return (known.Near, known.Hits);
        var near = new float[side * side];
        var hits = new float[side * side][];
        foreach (var cell in floor)
        {
            var spot = Spot(cell);
            var distance = danger.Distance(spot);
            near[cell] = Near(distance);
            if (distance < Hair + Stride * Cell) hits[cell] = ways.Select(way => Hits(danger.Distance(spot + into * (Spot(middle + way.By) - Spot(middle))))).ToArray();
        }
        danger.Measured = (side, into, near, hits);
        return (near, hits);
    }

    private static float Hits(float distance) => distance < Hair ? Hit - Deeper * (distance - Hair) : 0f;

    private static float Near(float distance) => distance switch
    {
        < 0f => Inside - FurtherIn * distance,
        < CloseBy => Close * (1f - distance / CloseBy) * (1f - distance / CloseBy),
        _ => 0f,
    };

    // Where to run at once from `from`. Asked again and again, so that it turns on time.
    public Vector2 Toward(Vector2 from, float now)
    {
        var path = Path(from, now);
        for (var last = path.Count - 1; last > 0; last--)
            if (StraightTo(path, last, from, now)) return path[last].Spot;
        return path.Count == 0 ? from : path[path.Count > 1 && path[0].At < now + AsksAgain ? 1 : 0].Spot;
    }

    private List<(float At, Vector2 Spot)> Path(Vector2 from, float now)
    {
        var path = new List<(float, Vector2)>();
        var step = Math.Clamp((int)MathF.Floor((now - start) / StepLasts) + 1, 0, steps);
        var reach = now > At(steps) ? 1.5f * Cell : MathF.Max(Speed * (At(step) - now), Cell);
        var best = -1;
        var least = float.PositiveInfinity;
        foreach (var cell in floor)
        {
            var far = Vector2.Distance(Spot(cell), from);
            if (far > reach) continue;
            var there = cost[step][cell] + far * AYalm + Met(from, now, Spot(cell), At(step));
            if (best < 0 || there < least) (least, best) = (there, cell);
        }
        if (best < 0) return path;
        path.Add((At(step), Spot(best)));
        for (; step < steps; step++)
        {
            var next = best;
            least = float.PositiveInfinity;
            foreach (var (by, far) in ways)
            {
                var there = cost[step + 1][best + by] + far * AYalm;
                if (there < least) there += Met(Spot(best), At(step), Spot(best + by), At(step + 1));
                if (there < least) (least, next) = (there, best + by);
            }
            best = next;
            path.Add((At(step + 1), Spot(best)));
        }
        return path;
    }

    // What goes off on the way from one spot to the next.
    private float Met(Vector2 from, float since, Vector2 to, float until)
    {
        var met = 0f;
        foreach (var danger in dangers)
            if (danger.At >= since && danger.At < until) met += Hits(danger.Distance(Vector2.Lerp(from, to, (danger.At - since) / (until - since))));
        return met;
    }

    // Running there at once and waiting is no worse than the path, whatever goes off meanwhile and wherever the path waits.
    private bool StraightTo(List<(float At, Vector2 Spot)> path, int last, Vector2 from, float now)
    {
        var to = path[last].Spot;
        var far = Vector2.Distance(from, to);
        if (far > Speed * (path[last].At - now)) return false;
        if (rather is not null && path.Take(last).Sum(step => rather(GoneBy(step.At)) - rather(step.Spot)) * StepLasts * AYalm > AsGoodAPlace) return false;
        foreach (var danger in dangers)
        {
            if (danger.At < now || danger.At > path[last].At + StepLasts) continue;
            var there = danger.Distance(GoneBy(danger.At));
            var nearThePath = path.Where(step => MathF.Abs(step.At - danger.At) < StepLasts).Select(step => Near(danger.Distance(step.Spot))).DefaultIfEmpty(0f).Max();
            if (Hits(there) + Near(there) > Hits(danger.Distance(OnThePath(danger.At))) + nearThePath + AsGoodAsThePath) return false;
        }
        return true;

        Vector2 GoneBy(float then) => far < 0.01f ? to : Vector2.Lerp(from, to, MathF.Min(1f, AiManager.RunSpeed * (then - now) / far));

        Vector2 OnThePath(float then)
        {
            var (at, spot) = (now, from);
            foreach (var step in path)
            {
                if (then < step.At) return Vector2.Lerp(spot, step.Spot, (then - at) / (step.At - at));
                (at, spot) = step;
            }
            return spot;
        }
    }
}
