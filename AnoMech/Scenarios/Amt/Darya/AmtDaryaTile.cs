using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

// In this order clockwise.
public enum AmtDaryaWall { North, East, South, West }

// In this order clockwise.
public enum AmtDaryaCorner { NorthWest, NorthEast, SouthEast, SouthWest }

public static class AmtDaryaCompass
{
    public static float Facing(this AmtDaryaWall wall) => wall switch
    {
        AmtDaryaWall.North => Geometry.North,
        AmtDaryaWall.East => Geometry.East,
        AmtDaryaWall.South => Geometry.South,
        _ => Geometry.West,
    };

    public static Vector2 Way(this AmtDaryaWall wall) => wall switch
    {
        AmtDaryaWall.North => new(0f, -1f),
        AmtDaryaWall.East => new(1f, 0f),
        AmtDaryaWall.South => new(0f, 1f),
        _ => new(-1f, 0f),
    };

    // One yalm east or west and one north or south.
    public static Vector2 Way(this AmtDaryaCorner corner) => corner switch
    {
        AmtDaryaCorner.NorthWest => new(-1f, -1f),
        AmtDaryaCorner.NorthEast => new(1f, -1f),
        AmtDaryaCorner.SouthEast => new(1f, 1f),
        _ => new(-1f, 1f),
    };
}

// One of the floor's 25 tiles, by how many it lies east and south of the middle one.
public readonly record struct AmtDaryaTile(int East, int South)
{
    public static IReadOnlyList<AmtDaryaTile> All { get; } = Enumerable.Range(-Geometry.LastTile, 5)
        .SelectMany(south => Enumerable.Range(-Geometry.LastTile, 5).Select(east => new AmtDaryaTile(east, south))).ToList();

    public Vector2 Middle => new(East * Geometry.TileWide, South * Geometry.TileWide);
    public Placement Placement => new(Middle.OnTheFloor(), Geometry.South);
    public Placement NorthEdge => Placement.MoveForward(-Geometry.HalfATile);

    public static AmtDaryaTile Under(Vector2 spot) => new(Along(spot.X), Along(spot.Y));

    public bool Holds(Vector2 spot) => Under(spot) == this;

    private static int Along(float at) => Math.Clamp((int)MathF.Round(at / Geometry.TileWide), -Geometry.LastTile, Geometry.LastTile);
}

// A place on a wall, so many tiles east or south of its middle, looking in.
public readonly record struct AmtDaryaStand(AmtDaryaWall Wall, int Along)
{
    public Placement Placement
    {
        get
        {
            var along = Wall is AmtDaryaWall.North or AmtDaryaWall.South ? new Vector2(1f, 0f) : new Vector2(0f, 1f);
            return new((Wall.Way() * Geometry.Wall + along * Along * Geometry.TileWide).OnTheFloor(), Wall.Facing() + MathF.PI);
        }
    }
}
