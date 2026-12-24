using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AnoMech.Scenarios.Tfv;

// One Bounds of Sin: twelve icicles on a ring round the middle, by twos across from each other or one by one, each leaving
// a wall. The last of them is what is left to leave by.
public readonly record struct TfvBoundsRoll(bool ByTwos, int LastWall, bool Clockwise, TfvWallArrows Arrows)
{
    public const int Walls = 12;
    public const float Ring = 7f, IcicleRadius = 3f, Middle = 8f;

    public bool GetOut => Arrows == TfvWallArrows.Inward;

    // The walls in the order they land, by twos or one by one, each counted clockwise from the north.
    public IReadOnlyList<IReadOnlyList<int>> Landings
    {
        get
        {
            var (last, turn) = (LastWall, Clockwise ? 1 : -1);
            return ByTwos
                ? [.. Enumerable.Range(1, Walls / 2).Select(i => (IReadOnlyList<int>)[Wall(last + turn * i), Wall(last + turn * i + Walls / 2)])]
                : [.. Enumerable.Range(1, Walls).Select(i => (IReadOnlyList<int>)[Wall(last + turn * i)])];
        }
    }

    // Where the last to land are, one or two.
    public IReadOnlyList<Vector2> LastGaps => [.. Landings[^1].Select(WayOf)];

    private static int Wall(int index) => ((index % Walls) + Walls) % Walls;

    public static Vector2 WayOf(int wall)
    {
        var angle = wall * MathF.Tau / Walls;
        return new(MathF.Sin(angle), -MathF.Cos(angle));
    }

    // The wall that stands, or will, between the middle and `spot`.
    public static int WallToward(Vector2 spot) => Wall((int)MathF.Round(MathF.Atan2(spot.X, -spot.Y) / MathF.Tau * Walls));
}
