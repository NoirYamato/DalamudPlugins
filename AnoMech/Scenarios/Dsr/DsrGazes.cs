using System;
using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Dsr;

// King Thordan and the eye look at the party together, in P2 and in P5.
public static class DsrGazes
{
    // The rotation as far round from both as it gets for whoever stands at `stands`.
    public static float AwayFromBoth(Vector3 stands, Vector3 one, Vector3 other)
    {
        var first = Vector2.Normalize(one.Flat() - stands.Flat());
        var second = Vector2.Normalize(other.Flat() - stands.Flat());
        var between = first + second;
        var away = between.Length() < 0.05f ? new Vector2(-first.Y, first.X) : -between;
        return MathF.Atan2(away.X, away.Y);
    }
}
