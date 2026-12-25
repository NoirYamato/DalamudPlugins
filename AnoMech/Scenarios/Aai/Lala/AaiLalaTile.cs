using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Aai.Lala.AaiLalaConstants;

namespace AnoMech.Scenarios.Aai.Lala;

// One of the floor's 25 tiles, by how many it lies east and south of the middle one.
public readonly record struct AaiLalaTile(int East, int South)
{
    public static IReadOnlyList<AaiLalaTile> All { get; } = Block(-Geometry.LastTile, Geometry.LastTile);
    public static IReadOnlyList<AaiLalaTile> Inner { get; } = Block(-1, 1);

    public Vector2 Middle => new(East * Geometry.TileWide, South * Geometry.TileWide);
    public Placement Placement => new(Middle.OnTheFloor(), Geometry.South);
    public Placement NorthEdge => Placement.MoveForward(-Geometry.HalfATile);
    public byte MapSlot => (byte)(MapEffect.FirstTile + (South + Geometry.LastTile) * 5 + East + Geometry.LastTile);

    public static AaiLalaTile Under(Vector2 spot) => new(Along(spot.X), Along(spot.Y));

    public bool Holds(Vector2 spot) => Under(spot) == this;

    // So many quarters clockwise round the middle.
    public AaiLalaTile Turned(int quarters)
    {
        var tile = this;
        for (var turn = 0; turn < quarters; turn++) tile = new(-tile.South, tile.East);
        return tile;
    }

    private static int Along(float at) => Math.Clamp((int)MathF.Round(at / Geometry.TileWide), -Geometry.LastTile, Geometry.LastTile);

    private static List<AaiLalaTile> Block(int from, int to) =>
        Enumerable.Range(from, to - from + 1).SelectMany(south => Enumerable.Range(from, to - from + 1).Select(east => new AaiLalaTile(east, south))).ToList();
}

// An arrow of light on a tile, bright where a run of pulses starts and dim where one turns.
public readonly record struct AaiLalaArrow(AaiLalaTile Stands, float Points, bool Bright)
{
    public AaiLalaArrow Turned(int quarters) => this with { Stands = Stands.Turned(quarters), Points = Points - quarters * Geometry.Quarter };
}

// Two runs of pulses that go on together, one tile a beat.
public abstract record AaiLalaRuns(int Quarters)
{
    protected abstract IReadOnlyList<IReadOnlyList<AaiLalaTile>> UnturnedRuns { get; }
    protected abstract IReadOnlyList<AaiLalaArrow> UnturnedArrows { get; }

    public IReadOnlyList<AaiLalaTile> Run(int which) => UnturnedRuns[which].Select(tile => tile.Turned(Quarters)).ToList();
    public IReadOnlyList<AaiLalaArrow> Arrows => UnturnedArrows.Select(arrow => arrow.Turned(Quarters)).ToList();

    public int Beats => UnturnedRuns.Max(run => run.Count);

    public IReadOnlyList<AaiLalaTile> At(int beat) =>
        UnturnedRuns.Where(run => beat < run.Count).Select(run => run[beat].Turned(Quarters)).ToList();
}

// An Arcane Array: from two corners across from each other along the wall, and back one tile in. The middle tiles are left.
public sealed record AaiLalaArray(int Quarters) : AaiLalaRuns(Quarters)
{
    private static readonly IReadOnlyList<AaiLalaTile> FromTheNorthWest =
    [
        new(-2, -2), new(-1, -2), new(0, -2), new(1, -2), new(2, -2),
        new(2, -1), new(1, -1), new(0, -1), new(-1, -1), new(-2, -1),
    ];

    private static readonly IReadOnlyList<IReadOnlyList<AaiLalaTile>> Runs = [FromTheNorthWest, FromTheNorthWest.Select(tile => tile.Turned(2)).ToList()];

    protected override IReadOnlyList<IReadOnlyList<AaiLalaTile>> UnturnedRuns => Runs;

    private static readonly IReadOnlyList<AaiLalaArrow> OnTheRunFromTheNorthWest =
    [
        new(new(-2, -2), Geometry.East, Bright: true),
        new(new(2, -2), Geometry.South, Bright: false),
        new(new(2, -1), Geometry.West, Bright: false),
    ];

    private static readonly IReadOnlyList<AaiLalaArrow> OnBoth = [.. OnTheRunFromTheNorthWest, .. OnTheRunFromTheNorthWest.Select(arrow => arrow.Turned(2))];

    // UNVERIFIED: the dim ones of Spatial Tactics.
    protected override IReadOnlyList<AaiLalaArrow> UnturnedArrows => OnBoth;
}

// Arcane Plot, with the bright corner in the north-east: it leaves two columns of four tiles between its runs.
public sealed record AaiLalaPlot(int Quarters) : AaiLalaRuns(Quarters)
{
    private static readonly IReadOnlyList<IReadOnlyList<AaiLalaTile>> Runs =
    [
        [new(2, -2), new(2, -1), new(2, 0), new(2, 1), new(2, 2)],
        [new(1, -2), new(0, -2), new(-1, -2), new(-1, -1), new(-1, 0), new(-1, 1), new(-1, 2)],
    ];

    protected override IReadOnlyList<IReadOnlyList<AaiLalaTile>> UnturnedRuns => Runs;
    protected override IReadOnlyList<AaiLalaArrow> UnturnedArrows =>
    [
        new(new(2, -2), Geometry.South, Bright: true),
        new(new(1, -2), Geometry.West, Bright: true),
        new(new(-1, -2), Geometry.South, Bright: false),
    ];
}
