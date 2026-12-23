using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

// One line of eruptions rolling out of an exaflare, Rotation its heading.
public sealed record ExaflareLine(float Rotation, IReadOnlyList<Vector3> Steps);

// Erupts once where it starts, then rolls out forward and to both sides, never back.
public sealed record Exaflare(Placement Start, IReadOnlyList<ExaflareLine> Lines)
{
    // Turned clockwise about the arena's middle, seen from above.
    public Exaflare Turned(float radians)
        => new(Start.RotateAroundOrigin(radians), [.. Lines.Select(line => new ExaflareLine(line.Rotation - radians,
            [.. line.Steps.Select(step => new Placement(step, 0f).RotateAroundOrigin(radians).Position)]))]);
}

// The three places round Thordan that all his Edges use, seen from him.
public enum DsrP7Corner
{
    Rear,
    FrontLeft,
    FrontRight,
}

public static class DsrP7Corners
{
    public static IReadOnlyList<DsrP7Corner> All { get; } = Enum.GetValues<DsrP7Corner>();

    // Clockwise from his facing, seen from above.
    public static float Bearing(this DsrP7Corner corner) => MathF.PI + (int)corner * 2f * MathF.PI / 3f;

    public static Vector3 At(this DsrP7Corner corner, float radius, float thordansRotation)
        => Compass.AtBearing(MathF.PI - thordansRotation + corner.Bearing(), radius);
}

// Thordan's sword glows red (Flames of Ascalon, get out) or blue (Ice of Ascalon, get in). Three exaflares sit on an 8y
// triangle with one corner behind Thordan, each heading one of the eight ways from his facing, and their lines roll 7y a
// step until they're past the arena. Exactly one start is never reached by another exaflare's lines, and never do all
// three head square to him: 212 layouts of the 512.
public sealed class DsrP7ExaflaresEdgeState
{
    public const float StartRadius = 8f;
    private const float StepLength = 7f;
    // Nothing erupts further from the middle than this, give or take 0.5.
    private const float LastStepRadius = 32.3f;
    private const float SafeClearance = 7f;

    public static readonly Direction ThordanFacing = Direction.N;

    private sealed record Layout(IReadOnlyList<Exaflare> Exaflares, DsrP7Corner Safe, float Weight);

    private static readonly IReadOnlyList<Layout> Layouts =
        [.. Direction.All.SelectMany(rear => Direction.All.SelectMany(left => Direction.All.Select(right => BuildLayout([rear, left, right]))))
            .OfType<Layout>()];

    internal static int LayoutCount => Layouts.Count;

    public bool FlamesOfAscalon { get; }
    // As they lie with Thordan facing north.
    public IReadOnlyList<Exaflare> Exaflares { get; }
    public DsrP7Corner SafeCorner { get; }
    public Exaflare SafeExaflare => Exaflares[(int)SafeCorner];

    public DsrP7ExaflaresEdgeState(Rng rng, DsrP7ExaflaresEdgeStateOverrides overrides)
    {
        FlamesOfAscalon = overrides.FlamesOfAscalon ?? rng.NextBool();
        var layout = overrides.LayoutPin is { } pin ? Layouts[pin] : Draw(rng, [.. Layouts.Where(l => overrides.SafeCorner is not { } safe || l.Safe == safe)]);
        Exaflares = layout.Exaflares;
        SafeCorner = layout.Safe;
    }

    // As they lie with Thordan turned to `rotation`.
    public IReadOnlyList<Exaflare> ExaflaresFacing(float rotation) => [.. Exaflares.Select(e => e.Turned(MathF.PI - rotation))];

    private static Layout Draw(Rng rng, IReadOnlyList<Layout> layouts)
    {
        var at = rng.NextSingle() * layouts.Sum(l => l.Weight);
        foreach (var layout in layouts)
            if ((at -= layout.Weight) < 0f) return layout;
        return layouts[^1];
    }

    // Null for one the fight never deals.
    private static Layout? BuildLayout(Direction[] headings)
    {
        if (headings.All(IsSquare)) return null;
        IReadOnlyList<Exaflare> exaflares = [.. DsrP7Corners.All.Select(corner => BuildExaflare(corner, headings[(int)corner]))];
        var safe = Enumerable.Range(0, exaflares.Count).Where(i => IsSafe(exaflares, exaflares[i])).ToList();
        return safe is [var only] ? new Layout(exaflares, (DsrP7Corner)only, Weight((DsrP7Corner)only, IsSquare(headings[0]))) : null;
    }

    // UNVERIFIED: how the fight deals them. A flat draw deals too many with a front one safe and the rear one heading
    // askew.
    private static float Weight(DsrP7Corner safe, bool rearIsSquare)
        => safe == DsrP7Corner.Rear ? 0.86f : rearIsSquare ? 1f : 0.32f;

    private static bool IsSquare(Direction heading) => ThordanFacing.ClockwiseSteps(heading) % 2 == 0;

    private static bool IsSafe(IReadOnlyList<Exaflare> layout, Exaflare exaflare) =>
        !layout.Any(other => other != exaflare && Reaches(other, exaflare));

    private static bool Reaches(Exaflare from, Exaflare to) =>
        from.Lines.SelectMany(line => line.Steps).Any(step => Vector3.Distance(step, to.Start.Position) <= SafeClearance);

    private static Exaflare BuildExaflare(DsrP7Corner corner, Direction heading)
    {
        var start = corner.At(StartRadius, RotationOf(ThordanFacing));
        var lines = new[] { heading, heading.Rotate(-2), heading.Rotate(2) }.Select(line => BuildLine(start, line));
        return new Exaflare(new Placement(start, RotationOf(heading)), [.. lines]);
    }

    private static ExaflareLine BuildLine(Vector3 start, Direction heading)
    {
        var step = heading.Apply(new Vector3(0f, 0f, -StepLength));
        var steps = new List<Vector3>();
        for (var at = start + step; at.Length() <= LastStepRadius; at += step) steps.Add(at);
        return new ExaflareLine(RotationOf(heading), steps);
    }

    public static float RotationOf(Direction heading) => MathF.PI - heading.RadiansFromNorth;
}
