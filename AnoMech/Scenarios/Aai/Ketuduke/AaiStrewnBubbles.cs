using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Ketuduke.AaiKetudukeConstants;

namespace AnoMech.Scenarios.Aai.Ketuduke;

// Four rows of bubbles from the walls, each going off over a strip to the middle of the room, then the other four of the eight.
public readonly record struct AaiStrewnBubbles(AaiRowWalls Walls, bool TheOthersFirst)
{
    private const float HalfAsWide = 5f;

    public IReadOnlyList<Placement> First => Rows(TheOthersFirst);
    public IReadOnlyList<Placement> Second => Rows(!TheOthersFirst);

    private static readonly float[] Inner = [5f, -15f], Outer = [15f, -5f];

    private IReadOnlyList<Placement> Rows(bool theOthers)
    {
        var walls = Walls;
        return (theOthers ? Outer : Inner).Select(along => FromTheWall(walls, along, nearWall: true))
            .Concat((theOthers ? Inner : Outer).Select(along => FromTheWall(walls, along, nearWall: false))).ToList();
    }

    // South or east, and north or west.
    private static Placement FromTheWall(AaiRowWalls walls, float along, bool nearWall)
    {
        var wall = nearWall ? Geometry.Wall : -Geometry.Wall;
        return walls == AaiRowWalls.NorthAndSouth
            ? new Placement(new Vector3(along, 0f, wall), nearWall ? Geometry.North : Geometry.South)
            : new Placement(new Vector3(wall, 0f, along), nearWall ? Geometry.West : Geometry.East);
    }

    public static bool GoesOffOver(Placement row, Vector2 spot)
    {
        var from = row.Position.Flat();
        var alongX = MathF.Abs(from.X) > MathF.Abs(from.Y);
        var (wall, across) = alongX ? (from.X, spot.Y - from.Y) : (from.Y, spot.X - from.X);
        return MathF.Abs(across) < HalfAsWide && (alongX ? spot.X : spot.Y) * wall > 0f;
    }
}
