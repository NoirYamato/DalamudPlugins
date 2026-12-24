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

    // What it costs each spot of the last plan's floor, for the plan after it.
    internal float[]? Measured { get; set; }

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

    private const float Inside = 1000f, Deeper = 100f, Close = 12f, CloseBy = 1.3f, AYalm = 0.12f;
    private const float AsGoodAsThePath = 0.8f;

    private readonly IReadOnlyList<Danger> dangers;
    private readonly float start;
    private readonly int steps;
    private readonly int side;
    private readonly bool[] floor;
    private readonly float[][] cost;
    private readonly List<(int X, int Z, float Far)> ways = [];

    // `wish` is what a spot costs once all is over, and `rather` what each second on it costs meanwhile, both in yalms walked.
    public WalkPlan(IReadOnlyList<Danger> dangers, IArenaShape arena, float reach, float start, Func<Vector2, float> wish, Func<Vector2, float>? rather = null)
    {
        this.dangers = dangers.Where(danger => danger.At >= start).ToList();
        this.start = start;
        side = 2 * (int)MathF.Ceiling(reach / Cell) + 1;
        steps = this.dangers.Count == 0 ? 1 : (int)MathF.Ceiling((this.dangers.Max(danger => danger.At) - start) / StepLasts) + 1;
        floor = new bool[side * side];
        cost = new float[steps + 1][];
        for (var cell = 0; cell < floor.Length; cell++) floor[cell] = OnTheFloor(arena, Spot(cell));
        for (var x = -2; x <= 2; x++)
            for (var z = -2; z <= 2; z++)
                if (new Vector2(x, z).Length() * Cell <= Speed * StepLasts) ways.Add((x, z, new Vector2(x, z).Length() * Cell));
        Work(wish, rather);
    }

    private static bool OnTheFloor(IArenaShape arena, Vector2 spot)
    {
        var further = spot == Vector2.Zero ? spot : spot + Vector2.Normalize(spot) * OffTheEdge;
        return !arena.IsOutside(further.OnTheFloor()) && !arena.IsOutside((spot + new Vector2(MathF.Sign(spot.X), MathF.Sign(spot.Y)) * OffTheEdge / 2f).OnTheFloor());
    }

    private Vector2 Spot(int cell) => new Vector2(cell % side - side / 2, cell / side - side / 2) * Cell;

    private float At(int step) => start + step * StepLasts;

    private void Work(Func<Vector2, float> wish, Func<Vector2, float>? rather)
    {
        var standing = rather is null ? null : Enumerable.Range(0, floor.Length).Select(cell => rather(Spot(cell)) * StepLasts * AYalm).ToArray();
        var after = new float[floor.Length];
        for (var cell = 0; cell < after.Length; cell++) after[cell] = floor[cell] ? wish(Spot(cell)) * AYalm : float.PositiveInfinity;
        cost[steps] = after;
        for (var step = steps; step >= 0; step--)
        {
            var here = step == steps ? after : Walked(cost[step + 1]);
            foreach (var danger in dangers)
                if (MathF.Abs(danger.At - At(step)) < StepLasts) Add(here, danger);
            if (standing is not null)
                for (var cell = 0; cell < here.Length; cell++) here[cell] += standing[cell];
            cost[step] = here;
        }
    }

    private float[] Walked(float[] next)
    {
        var here = new float[next.Length];
        for (var z = 0; z < side; z++)
            for (var x = 0; x < side; x++)
            {
                var cell = z * side + x;
                here[cell] = float.PositiveInfinity;
                if (!floor[cell]) continue;
                foreach (var (dx, dz, far) in ways)
                {
                    int toX = x + dx, toZ = z + dz;
                    if (toX < 0 || toZ < 0 || toX >= side || toZ >= side) continue;
                    here[cell] = MathF.Min(here[cell], next[toZ * side + toX] + far * AYalm);
                }
            }
        return here;
    }

    private void Add(float[] here, Danger danger)
    {
        if (danger.Measured is not { } measured || measured.Length != floor.Length)
            danger.Measured = measured = Enumerable.Range(0, floor.Length).Select(cell => Costs(danger.Distance(Spot(cell)))).ToArray();
        for (var cell = 0; cell < here.Length; cell++) here[cell] += measured[cell];
    }

    private static float Costs(float distance) => distance switch
    {
        < 0f => Inside - Deeper * distance,
        < CloseBy => Close * (1f - distance / CloseBy) * (1f - distance / CloseBy),
        _ => 0f,
    };

    // Where to run at once from `from`. Asked again and again, so that it turns on time.
    public Vector2 Toward(Vector2 from, float now)
    {
        var path = Path(from, now);
        for (var last = path.Count - 1; last > 0; last--)
            if (StraightTo(path, last, from, now)) return path[last].Spot;
        return path.Count > 0 ? path[0].Spot : from;
    }

    private List<(float At, Vector2 Spot)> Path(Vector2 from, float now)
    {
        var path = new List<(float, Vector2)>();
        var step = Math.Clamp((int)MathF.Floor((now - start) / StepLasts) + 1, 0, steps);
        var reach = MathF.Max(Speed * (At(step) - now), Cell);
        var best = -1;
        for (var cell = 0; cell < floor.Length; cell++)
        {
            if (!floor[cell]) continue;
            var far = Vector2.Distance(Spot(cell), from);
            if (far > reach) continue;
            if (best < 0 || cost[step][cell] + far * AYalm < cost[step][best] + Vector2.Distance(Spot(best), from) * AYalm) best = cell;
        }
        if (best < 0) return path;
        path.Add((At(step), Spot(best)));
        for (; step < steps; step++)
        {
            var next = best;
            var least = float.PositiveInfinity;
            foreach (var (dx, dz, far) in ways)
            {
                int toX = best % side + dx, toZ = best / side + dz;
                if (toX < 0 || toZ < 0 || toX >= side || toZ >= side) continue;
                var there = cost[step + 1][toZ * side + toX] + far * AYalm;
                if (there < least) (least, next) = (there, toZ * side + toX);
            }
            best = next;
            path.Add((At(step + 1), Spot(best)));
        }
        return path;
    }

    // Running there at once and waiting is no worse than the path, whatever goes off meanwhile.
    private bool StraightTo(List<(float At, Vector2 Spot)> path, int last, Vector2 from, float now)
    {
        var to = path[last].Spot;
        var far = Vector2.Distance(from, to);
        if (far > Speed * (path[last].At - now)) return false;
        foreach (var danger in dangers)
        {
            if (danger.At <= now || danger.At > path[last].At + StepLasts) continue;
            var gone = far < 0.01f ? to : Vector2.Lerp(from, to, MathF.Min(1f, AiManager.RunSpeed * (danger.At - now) / far));
            var onThePath = path.Where(step => MathF.Abs(step.At - danger.At) < StepLasts).Select(step => Costs(danger.Distance(step.Spot))).DefaultIfEmpty(0f).Max();
            if (Costs(danger.Distance(gone)) > onThePath + AsGoodAsThePath) return false;
        }
        return true;
    }
}
