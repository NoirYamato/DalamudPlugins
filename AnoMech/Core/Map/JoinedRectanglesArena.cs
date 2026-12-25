using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Core.Map;

// An axis-aligned rectangle of floor, by its four sides: X runs from West to East and Z from North to South.
public readonly record struct FloorPiece(float West, float East, float North, float South)
{
    public bool Holds(float x, float z) => x >= West && x <= East && z >= North && z <= South;
}

// A floor put together from rectangles that touch or overlap.
public sealed class JoinedRectanglesArena(params FloorPiece[] pieces) : IArenaShape
{
    private const float JustOff = 0.01f;

    public bool IsOutside(Vector3 local) => !Holds(local.X, local.Z);

    // Where a corner of what is no floor sticks into it, `off` along both its sides from it: whoever walks past one has to
    // go round there.
    public IReadOnlyList<Vector2> Bends(float off)
    {
        var bends = new HashSet<Vector2>();
        foreach (var one in pieces)
        foreach (var other in pieces)
        foreach (var x in (float[])[one.West, one.East])
        foreach (var z in (float[])[other.North, other.South])
            if (TheOneQuarterOffTheFloor(x, z) is { } missing) bends.Add(new Vector2(x, z) - missing * off);
        return [.. bends];
    }

    private Vector2? TheOneQuarterOffTheFloor(float x, float z)
    {
        Vector2? missing = null;
        foreach (var east in (float[])[-1f, 1f])
        foreach (var south in (float[])[-1f, 1f])
        {
            if (Holds(x + east * JustOff, z + south * JustOff)) continue;
            if (missing is not null) return null;
            missing = new Vector2(east, south);
        }
        return missing;
    }

    private bool Holds(float x, float z)
    {
        foreach (var piece in pieces)
            if (piece.Holds(x, z)) return true;
        return false;
    }
}
