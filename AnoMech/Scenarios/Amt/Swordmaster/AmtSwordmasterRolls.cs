using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Swordmaster.AmtSwordmasterConstants;

namespace AnoMech.Scenarios.Amt.Swordmaster;

// In the order he shuts them.
public enum AmtSide
{
    East,
    West,
    South,
    North,
}

public enum AmtAxis
{
    NorthAndSouth,
    EastAndWest,
}

public enum AmtCorner
{
    NorthWest,
    NorthEast,
    SouthWest,
    SouthEast,
}

public enum AmtMark
{
    First,
    Second,
    Prey,
    Unmarked,
}

public enum AmtEcho
{
    Orbit,
    Eight,
}

public enum AmtBonds
{
    TankWithHealer,
    TankWithMelee,
    TankWithRanged,
}

// Heaven: he jumps on whoever is Prey, then the areas go off on the first and the second, the circle ahead of the ring when near.
public sealed record AmtHeaven(bool IsNear, bool IsShared, IReadOnlyDictionary<PartyRole, AmtMark> Marks)
{
    public PartyRole Holder(AmtMark mark) => Marks.Single(held => held.Value == mark).Key;

    public PartyRole HasTheCircle => Holder(IsNear ? AmtMark.First : AmtMark.Second);
    public PartyRole HasTheRing => Holder(IsNear ? AmtMark.Second : AmtMark.First);
}

// Which sides of a player are shut to an attack that comes from there.
public readonly record struct AmtSides(int Shut)
{
    public static readonly AmtSides All = new(15);

    public static AmtSides Only(AmtSide side) => new(Bit(side));

    public static AmtSides AllBut(params AmtSide[] open) => new(open.Aggregate(All.Shut, (left, side) => left & ~Bit(side)));

    public bool Shuts(AmtSide side) => (Shut & Bit(side)) != 0;
    public AmtSides And(AmtSides more) => new(Shut | more.Shut);
    public AmtSides Without(AmtSides less) => new(Shut & ~less.Shut);
    public ushort StatusId => (ushort)(AmtSwordmasterConstants.StatusId.MaleficWithNoSide + Shut);

    // As the status over its bar says it.
    public static AmtSides Of(SimCharacter member)
    {
        for (var shut = All.Shut; shut > 0; shut--)
            if (member.HasStatus(new AmtSides(shut).StatusId)) return new(shut);
        return default;
    }

    private static int Bit(AmtSide side) => 1 << (int)side;
}

// A line runs in from `From`'s wall along the row or the column `Lane` from the middle, as far as the joint beside its player,
// and from there at the player.
public sealed record AmtBentLine(AmtSide From, float Lane, PartyRole On)
{
    public Vector2 AtTheWall => From.IsEastOrWest() ? new(From.Way().X * Geometry.Wall, Lane) : new(Lane, From.Way().Y * Geometry.Wall);

    public Vector2 JointBeside(Vector2 player) => From.IsEastOrWest() ? new(player.X, Lane) : new(Lane, player.Y);
}

// Four swords at once: one from the west along the row on `West`'s side of the middle and one from the east along the other row,
// one from the north down the column on `North`'s side and one from the south up the other. Each is -1 or 1.
public readonly record struct AmtWave(int West, int North)
{
    public static readonly IReadOnlyList<AmtWave> All = [new(-1, -1), new(-1, 1), new(1, -1), new(1, 1)];

    // The four that run down the lava's cubbies.
    public static readonly AmtWave DownTheCubbies = new(1, -1);

    public IEnumerable<(AmtSide From, Vector2 AtTheWall)> Swords(float standAt) =>
    [
        (AmtSide.West, new(-Geometry.Wall, West * standAt)),
        (AmtSide.East, new(Geometry.Wall, -West * standAt)),
        (AmtSide.North, new(North * standAt, -Geometry.Wall)),
        (AmtSide.South, new(-North * standAt, Geometry.Wall)),
    ];

    // Which of the two sides across from each other the sword over that half comes from.
    public AmtSide AlongTheRow(float z) => MathF.Sign(z) == West ? AmtSide.West : AmtSide.East;
    public AmtSide AlongTheColumn(float x) => MathF.Sign(x) == North ? AmtSide.North : AmtSide.South;
}

// A rock that falls: when its bar starts, on the fight's clock, and where it comes down.
public sealed record AmtPlummet(float Bar, EnemyAction Rock, Vector2 Falls)
{
    public bool IsTheLargest => Rock.ActionId == ActionId.Plummet;

    // UNVERIFIED: every one of their places, as they lie with the largest to the north-west.
    private static readonly AmtPlummet[] FromTheNorthWest =
    [
        new(226.19f, AmtSwordmasterActions.Plummet, new(-12f, -13f)),
        .. All(226.19f, AmtSwordmasterActions.SmallPlummet, new(6.5f, -1.5f), new(-4f, 6f), new(-14f, 0f), new(3f, -14f)),
        .. All(227.21f, AmtSwordmasterActions.LargePlummet, new(-3f, -12f), new(-12f, 3f), new(-2f, 14f)),
        .. All(230.24f, AmtSwordmasterActions.SmallPlummet, new(8f, -12f), new(-9f, 13f), new(0f, 0f), new(-15f, -15f)),
        .. All(231.26f, AmtSwordmasterActions.LargePlummet, new(0f, 2f), new(10f, -14f), new(-12f, 8f)),
    ];

    // The smaller ones can lie the other way round the way to the safe corner.
    public static IReadOnlyList<AmtPlummet> From(AmtCorner corner, bool mirrored) => FromTheNorthWest.Select(plummet => plummet with
    {
        Falls = (mirrored && !plummet.IsTheLargest ? new Vector2(plummet.Falls.Y, plummet.Falls.X) : plummet.Falls) * -corner.Way(),
    }).ToList();

    private static IEnumerable<AmtPlummet> All(float bar, EnemyAction rock, params Vector2[] falls) => falls.Select(at => new AmtPlummet(bar, rock, at));
}

public static class AmtSideExtensions
{
    public static readonly IReadOnlyList<AmtSide> All = Enum.GetValues<AmtSide>();
    public static readonly IReadOnlyList<AmtSide> EastAndWest = [AmtSide.East, AmtSide.West], NorthAndSouth = [AmtSide.North, AmtSide.South];

    public static Vector2 Way(this AmtSide side) => side switch
    {
        AmtSide.East => new(1f, 0f),
        AmtSide.West => new(-1f, 0f),
        AmtSide.South => new(0f, 1f),
        _ => new(0f, -1f),
    };

    public static AmtSide Across(this AmtSide side) => (AmtSide)((int)side ^ 1);

    public static bool IsEastOrWest(this AmtSide side) => side is AmtSide.East or AmtSide.West;

    // The facing of what runs in from that side.
    public static float Inward(this AmtSide side) => MathF.Atan2(-side.Way().X, -side.Way().Y);

    // The side a shot that goes along `way` comes from.
    public static AmtSide ComesFrom(Vector2 way) => All.MaxBy(side => Vector2.Dot(side.Way(), -way));

    public static IReadOnlyList<AmtSide> Sides(this AmtAxis axis) => axis == AmtAxis.EastAndWest ? EastAndWest : NorthAndSouth;

    public static AmtAxis Other(this AmtAxis axis) => axis == AmtAxis.EastAndWest ? AmtAxis.NorthAndSouth : AmtAxis.EastAndWest;

    public static Vector2 Way(this AmtCorner corner) => new(
        corner is AmtCorner.NorthWest or AmtCorner.SouthWest ? -1f : 1f,
        corner is AmtCorner.NorthWest or AmtCorner.NorthEast ? -1f : 1f);

    public static AmtCorner Across(this AmtCorner corner) => (AmtCorner)(3 - (int)corner);

    public static IReadOnlyList<AmtSide> Sides(this AmtCorner corner) =>
        [corner.Way().Y < 0f ? AmtSide.North : AmtSide.South, corner.Way().X < 0f ? AmtSide.West : AmtSide.East];
}

public static class AmtFloors
{
    public static readonly SquareArena Whole = new(Geometry.Wall);

    // What the lava leaves: the middle and a cubby at each wall.
    public static readonly JoinedRectanglesArena InTheLava = new(
        new FloorPiece(West: -10f, East: 10f, North: -10f, South: 10f),
        new FloorPiece(West: -10f, East: 0f, North: -20f, South: -10f),
        new FloorPiece(West: 10f, East: 20f, North: -10f, South: 0f),
        new FloorPiece(West: 0f, East: 10f, North: 10f, South: 20f),
        new FloorPiece(West: -20f, East: -10f, North: 0f, South: 10f));

    private const float CubbiesLieOff = 5f;

    // How a point `along` out toward a cubby's wall lies.
    public static Vector2 InTheCubby(this AmtSide side, float along) => side.Way() * along + side.Way() switch
    {
        { X: 0f, Y: < 0f } => new Vector2(-CubbiesLieOff, 0f),
        { X: 0f } => new Vector2(CubbiesLieOff, 0f),
        { X: > 0f } => new Vector2(0f, -CubbiesLieOff),
        _ => new Vector2(0f, CubbiesLieOff),
    };
}
