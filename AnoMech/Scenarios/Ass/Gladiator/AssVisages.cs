using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AnoMech.Scenarios.Ass.Gladiator;

public enum AssFlame { Gold, Silver }

// One Hateful Visage: where it stands, and which way its flame runs over a row or a column of the floor's ten-yalm cells.
public sealed record AssVisage(AssFlame Flame, Vector2 Stands, Vector2 Fires)
{
    // Gold burns out of the face, silver out of the back of the head.
    public float Rotation
    {
        get
        {
            var faces = Flame == AssFlame.Gold ? Fires : -Fires;
            return MathF.Atan2(faces.X, faces.Y);
        }
    }

    public bool Burns(Vector2 cell)
    {
        var off = cell - Stands;
        return Vector2.Dot(off, Fires) > 0f && MathF.Abs(off.X * Fires.Y - off.Y * Fires.X) < 5f;
    }
}

// The eight Hateful Visages of one cast: four down the middle column, four along the middle row. In each of the four ways they
// come, every quarter of the floor has one cell no flame crosses and one that two do.
public sealed class AssVisages
{
    private static readonly Vector2 North = new(0f, -1f), East = new(1f, 0f), South = new(0f, 1f), West = new(-1f, 0f);
    private static readonly float[] Along = [-15f, -5f, 5f, 15f];

    // UNVERIFIED: that no other way exists.
    public static readonly IReadOnlyList<AssVisages> All =
    [
        new([Silver(East), Gold(West), Gold(East), Silver(West)], [Silver(South), Gold(North), Gold(North), Silver(South)]),
        new([Gold(West), Gold(East), Silver(West), Silver(East)], [Gold(North), Gold(South), Silver(South), Silver(North)]),
        new([Silver(West), Silver(East), Gold(East), Gold(West)], [Gold(North), Gold(South), Silver(South), Silver(North)]),
        new([Gold(East), Silver(West), Silver(West), Gold(East)], [Gold(North), Silver(South), Gold(North), Silver(South)]),
    ];

    public IReadOnlyList<AssVisage> Heads { get; }

    // North to south, then west to east.
    private AssVisages((AssFlame Flame, Vector2 Fires)[] column, (AssFlame Flame, Vector2 Fires)[] row)
    {
        Heads =
        [
            .. column.Select((head, i) => new AssVisage(head.Flame, new Vector2(0f, Along[i]), head.Fires)),
            .. row.Select((head, i) => new AssVisage(head.Flame, new Vector2(Along[i], 0f), head.Fires)),
        ];
    }

    // The middles of the four cells of the quarter `side` points into, by its signs.
    public static IEnumerable<Vector2> CellsOf(Vector2 side) =>
        from x in new[] { 5f, 15f }
        from z in new[] { 5f, 15f }
        select new Vector2(MathF.CopySign(x, side.X), MathF.CopySign(z, side.Y));

    public IReadOnlyList<AssFlame> FlamesOver(Vector2 cell) => Heads.Where(head => head.Burns(cell)).Select(head => head.Flame).ToList();

    public Vector2 SafeCell(Vector2 side) => CellsOf(side).Single(cell => FlamesOver(cell).Count == 0);

    public Vector2 DoubleCell(Vector2 side) => CellsOf(side).Single(cell => FlamesOver(cell).Count == 2);

    private static (AssFlame, Vector2) Gold(Vector2 fires) => (AssFlame.Gold, fires);

    private static (AssFlame, Vector2) Silver(Vector2 fires) => (AssFlame.Silver, fires);
}
