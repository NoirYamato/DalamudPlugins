using System;
using System.Numerics;

namespace AnoMech.Core.Map;

// Axis-aligned rectangle, `HalfWidth` from the center along X and `HalfDepth` along Z.
public sealed record RectangleArena(float HalfWidth, float HalfDepth) : IArenaShape
{
    public bool IsOutside(Vector3 local) => MathF.Abs(local.X) > HalfWidth || MathF.Abs(local.Z) > HalfDepth;
}
