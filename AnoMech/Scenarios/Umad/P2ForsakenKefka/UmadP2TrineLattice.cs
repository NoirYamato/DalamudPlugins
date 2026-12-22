using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static AnoMech.Scenarios.Umad.UmadP2Constants;

namespace AnoMech.Scenarios.Umad.P2ForsakenKefka;

// Where Trine's seven triangles can lie: six on a ring round Kefka, numbered clockwise from the north one, and one under
// him. Each bursts at its three corners, one of them due east or due west of its middle.
public static class UmadP2TrineLattice
{
    public const int Ring = 6;
    public const int Middle = Ring;

    private static readonly float CornerRadius = P2Geometry.TrineSide / MathF.Sqrt(3f);
    private static readonly float RingRadius = P2Geometry.TrineSide * MathF.Sqrt(7f / 3f);
    // How far clockwise of north the first of the ring's lies.
    private static readonly float FirstAt = MathF.Atan2(CornerRadius / 2f, P2Geometry.TrineSide * 1.5f);

    public static Vector2 Centre(int slot)
        => slot == Middle ? Vector2.Zero : Towards(FirstAt + slot * MathF.PI / 3f) * RingRadius;

    // The ring's alternate; the middle one's is the run's roll.
    public static bool PointsEast(int slot, bool middlePointsEast) => slot == Middle ? middlePointsEast : slot % 2 == 0;

    public static IReadOnlyList<Vector2> Bursts(int slot, bool middlePointsEast)
    {
        var (centre, side) = (Centre(slot), PointsEast(slot, middlePointsEast) ? 1f : -1f);
        return
        [
            centre + new Vector2(CornerRadius * side, 0f),
            centre + new Vector2(-CornerRadius / 2f * side, P2Geometry.TrineSide / 2f),
            centre + new Vector2(-CornerRadius / 2f * side, -P2Geometry.TrineSide / 2f),
        ];
    }

    // How far `at` is outside every burst of `slots`.
    public static float Clearance(IEnumerable<int> slots, bool middlePointsEast, Vector2 at)
        => slots.SelectMany(slot => Bursts(slot, middlePointsEast)).Select(burst => Vector2.Distance(burst, at) - P2Geometry.BurstRadius)
            .DefaultIfEmpty(float.MaxValue).Min();

    // `clockwise` from north, in radians.
    private static Vector2 Towards(float clockwise) => new(MathF.Sin(clockwise), -MathF.Cos(clockwise));
}
