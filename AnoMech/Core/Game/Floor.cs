using System.Numerics;

namespace AnoMech.Core.Game;

// Spots on the floor, their height left out.
public static class Floor
{
    public static Vector2 Flat(this Vector3 at) => new(at.X, at.Z);

    public static Vector3 OnTheFloor(this Vector2 at) => new(at.X, 0f, at.Y);

    public static float FlatDistance(this Vector3 one, Vector3 other) => Vector2.Distance(one.Flat(), other.Flat());
}
