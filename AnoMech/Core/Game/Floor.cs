using System;
using System.Numerics;

namespace AnoMech.Core.Game;

// Spots on the floor, their height left out.
public static class Floor
{
    public static Vector2 Flat(this Vector3 at) => new(at.X, at.Z);

    public static Vector3 OnTheFloor(this Vector2 at) => new(at.X, 0f, at.Y);

    // How far `way` (of length 1) goes from here to a wall of the rectangle that stands so far out from the middle.
    public static float ToTheWall(this Vector2 from, Vector2 way, float eastWall, float southWall)
        => MathF.Max(0f, MathF.Min(ToTheWall(from.X, way.X, eastWall), ToTheWall(from.Y, way.Y, southWall)));

    private static float ToTheWall(float from, float way, float wall)
        => MathF.Abs(way) < 0.001f ? float.PositiveInfinity : (wall - from * MathF.Sign(way)) / MathF.Abs(way);

    public static float FlatDistance(this Vector3 one, Vector3 other) => Vector2.Distance(one.Flat(), other.Flat());
}
