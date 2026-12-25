using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Ketuduke.AaiKetudukeConstants;

namespace AnoMech.Scenarios.Aai.Ketuduke;

// A crystal lying from north to south or from west to east: the way its line goes off.
public readonly record struct AaiBlock(Vector2 Spot, bool LiesNorthToSouth)
{
    public const float HalfAsWideAsItsLine = 5f;

    // One alone of those lying from west to east does.
    public bool FacesEast { get; init; }

    public Placement Placement => new(Spot.OnTheFloor(), LiesNorthToSouth ? Geometry.South : FacesEast ? Geometry.East : Geometry.West);

    public bool GoesOffOver(Vector2 spot) => MathF.Abs(LiesNorthToSouth ? spot.X - Spot.X : spot.Y - Spot.Y) < HalfAsWideAsItsLine;
}

// Four crystals in bubbles and the two winds of a Fluke Gale. The first wind blows from west and east over two quarters across from
// each other, the second from north and south over the other two, each to the far side of the room. The crystals lying north to south
// always stand in the first wind and so go with both.
public sealed class AaiGale(AaiWinds winds, int layout, AaiPair bubbled, AaiHydro hydro)
{
    public const int Layouts = 4;

    private static readonly AaiBlock[][] WithTheFirstNorthEast =
    [
        [Lying(-15f, -15f), Upright(-15f, 5f), Upright(5f, -5f), Lying(5f, 15f)],
        [Lying(-5f, -15f), Upright(-5f, 5f), Upright(15f, -5f), Lying(15f, 15f)],
        [Upright(-15f, 15f), Lying(-5f, -15f), Lying(5f, 5f), Upright(15f, -5f)],
        [Upright(-15f, 5f), Lying(-5f, -5f), Lying(5f, 15f), Upright(15f, -15f)],
    ];

    private static readonly AaiBlock[][] WithTheFirstNorthWest =
    [
        [Upright(-15f, -5f), Lying(-15f, 15f), Lying(5f, -15f), Upright(5f, 5f)],
        [Upright(-5f, -5f), Lying(-5f, 15f), Lying(15f, -15f), Upright(15f, 5f)],
        [Upright(-15f, -5f), Lying(-5f, 5f), Lying(5f, -15f), Upright(15f, 15f)],
        [Upright(-15f, -15f), Lying(-5f, 15f) with { FacesEast = true }, Lying(5f, -5f), Upright(15f, 5f)],
    ];

    private static AaiBlock Upright(float x, float z) => new(new(x, z), true);
    private static AaiBlock Lying(float x, float z) => new(new(x, z), false);

    public AaiWinds Winds => winds;
    // Two of a kind are in bubbles and carry the stacks, if it is stacks.
    public AaiPair Bubbled => bubbled;
    public AaiHydro Hydro => hydro;

    public IReadOnlyList<AaiBlock> Blocks { get; } = (winds == AaiWinds.FirstNorthEastAndSouthWest ? WithTheFirstNorthEast : WithTheFirstNorthWest)[layout];

    public bool IsInTheFirstWind(Vector2 spot) => spot.X * spot.Y < 0f == (winds == AaiWinds.FirstNorthEastAndSouthWest);

    // Each from the wall it blows from.
    public IReadOnlyList<Placement> FirstWind => winds == AaiWinds.FirstNorthEastAndSouthWest
        ? [new(new(-20f, 0f, 10f), Geometry.East), new(new(20f, 0f, -10f), Geometry.West)]
        : [new(new(-20f, 0f, -10f), Geometry.East), new(new(20f, 0f, 10f), Geometry.West)];

    public IReadOnlyList<Placement> SecondWind => winds == AaiWinds.FirstNorthEastAndSouthWest
        ? [new(new(-10f, 0f, -20f), Geometry.South), new(new(10f, 0f, 20f), Geometry.North)]
        : [new(new(10f, 0f, -20f), Geometry.South), new(new(-10f, 0f, 20f), Geometry.North)];

    public IReadOnlyList<Vector2> MiddlesOf(IReadOnlyList<Placement> wind) =>
        wind.Select(from => from.Position.Flat() + new Vector2(MathF.Sin(from.Rotation), MathF.Cos(from.Rotation)) * Geometry.AWindBlows / 2f).ToList();

    // Where both winds leave whatever is afloat at `spot`.
    public Vector2 BlownFrom(Vector2 spot)
    {
        if (IsInTheFirstWind(spot)) spot.X -= MathF.Sign(spot.X) * Geometry.AWindBlows;
        return spot with { Y = spot.Y - MathF.Sign(spot.Y) * Geometry.AWindBlows };
    }

    public IReadOnlyList<AaiBlock> OnceBlown => Blocks.Select(block => block with { Spot = BlownFrom(block.Spot) }).ToList();

    private static readonly float[] Tiles = [-15f, -5f, 5f, 15f];

    // Four, two to a half of the room: the middles of the tiles no line crosses.
    public IReadOnlyList<Vector2> SafeTiles
    {
        get
        {
            var lines = OnceBlown;
            return Tiles.SelectMany(x => Tiles.Select(z => new Vector2(x, z))).Where(tile => !lines.Any(line => line.GoesOffOver(tile))).ToList();
        }
    }
}
