using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

// The arm that glows: a strip of fire runs from that side of whoever raises it, and that side of a carpet's way burns.
public enum AmtArm { Right, Left }

public enum AmtHalf { Front, Rear }

public enum AmtShare { Spread, Stack }

public enum AmtSide { West, East }

public enum AmtCorner { NorthWest, NorthEast, SouthWest, SouthEast }

// The four cuts of a set: the half changes once.
public enum AmtChange { AfterTheFirst, AfterTheSecond, AfterTheThird }

public enum AmtBait { Near, Far }

public enum AmtBaits { NearNearFarFar, NearFarFarNear, FarNearNearFar, FarFarNearNear }

// Pari's Curse deals one of each. The one beside the stack carries nothing to share.
public enum AmtCurse { Stack, Beside, FirstSolitude, SecondSolitude }

public enum AmtBurning { BothSolitudes, TheStackAndASolitude }

// Spurning Flames' stains, by the wall whose middle and the way round that stay clear.
public enum AmtStains { NorthThenEast, NorthThenWest, SouthThenEast, SouthThenWest }

public enum AmtChained { TankWithHealer, TankWithMelee, TankWithRanged }

public enum AmtLetter { Alpha, Beta }

// The two walls whose clones move first, clockwise from the first.
public enum AmtDoubles
{
    NorthAndSouthRight,
    NorthAndSouthLeft,
    EastAndWestRight,
    EastAndWestLeft,
    NorthAndEast,
    EastAndSouth,
    SouthAndWest,
    WestAndNorth,
}

public enum AmtFlame { Marked, Unmarked }

public readonly record struct AmtClone(Vector2 Stands, float Faces, AmtHalf Cuts);

public readonly record struct AmtDouble(AmtWall Wall, AmtArm Arm);

public enum AmtWall { North, East, South, West }

// Where each carpet flies the three times, and what is lit once they are down. The ice is always under the middle one.
public sealed record AmtShuffle(IReadOnlyList<Vector2> West, IReadOnlyList<Vector2> Middle, IReadOnlyList<Vector2> East, IReadOnlyList<Vector2> Fires, AmtArm CloneArm)
{
    public Vector2 Ice => Middle[^1];

    public static readonly Vector2 WestStarts = new(-13f, -2.5f), MiddleStarts = new(0f, 4f), EastStarts = new(14f, -2.5f);

    private static readonly Vector2[] OneWay = [new(-15f, 15f), new(5f, -5f)], TheOther = [new(-5f, 5f), new(15f, -15f)];

    private static AmtShuffle Of(Vector2 west2, Vector2 west3, Vector2 middle2, Vector2 middle3, Vector2 east2, Vector2 east3, Vector2[] fires, AmtArm clone)
        => new([new(-15f, 5f), west2, west3], [new(15f, 5f), middle2, middle3], [new(5f, -15f), east2, east3], fires, clone);

    public static readonly IReadOnlyList<AmtShuffle> All =
    [
        Of(new(-5f, 15f), new(5f, 15f), new(-15f, -5f), new(-15f, 5f), new(15f, -5f), new(-5f, -5f), TheOther, AmtArm.Left),
        Of(new(-15f, -5f), new(-5f, -5f), new(15f, -5f), new(15f, 5f), new(-5f, 15f), new(5f, -15f), OneWay, AmtArm.Left),
        Of(new(-15f, -5f), new(15f, -5f), new(15f, -5f), new(-5f, -15f), new(-5f, 15f), new(5f, 5f), OneWay, AmtArm.Right),
        Of(new(-15f, -5f), new(-5f, 15f), new(15f, -5f), new(-15f, -5f), new(-5f, 15f), new(5f, 5f), TheOther, AmtArm.Right),
        Of(new(-5f, 15f), new(5f, 5f), new(-15f, -5f), new(15f, -5f), new(15f, -5f), new(-5f, -15f), OneWay, AmtArm.Right),
        Of(new(15f, -5f), new(-5f, -5f), new(-5f, 15f), new(5f, 15f), new(-15f, -5f), new(-15f, 5f), TheOther, AmtArm.Left),
        Of(new(-5f, 15f), new(5f, 5f), new(-15f, -5f), new(-5f, 15f), new(15f, -5f), new(-15f, -5f), TheOther, AmtArm.Right),
        Of(new(15f, -5f), new(-5f, -15f), new(-5f, 15f), new(5f, 5f), new(-15f, -5f), new(15f, -5f), OneWay, AmtArm.Right),
        Of(new(-15f, -5f), new(-15f, 5f), new(15f, -5f), new(-5f, -5f), new(-5f, 15f), new(5f, 15f), TheOther, AmtArm.Left),
        Of(new(15f, -5f), new(-15f, -5f), new(-5f, 15f), new(5f, 5f), new(-15f, -5f), new(-5f, 15f), TheOther, AmtArm.Right),
        Of(new(15f, -5f), new(15f, 5f), new(-5f, 15f), new(5f, -15f), new(-15f, -5f), new(-5f, -5f), OneWay, AmtArm.Left),
        Of(new(-5f, 15f), new(5f, -15f), new(-15f, -5f), new(-5f, -5f), new(15f, -5f), new(15f, 5f), OneWay, AmtArm.Left),
    ];
}

// Three baubles light up at once and one tile stays clear of all their crosses in the middle of the floor.
public sealed record AmtKindled(IReadOnlyList<Vector2> Fires, Vector2 Clear)
{
    public static readonly IReadOnlyList<AmtKindled> All =
    [
        new([new(-15f, 15f), new(-5f, -5f), new(15f, 15f)], new(5f, 5f)),
        new([new(-15f, -15f), new(-15f, 15f), new(5f, 5f)], new(-5f, -5f)),
        new([new(-15f, -15f), new(5f, 5f), new(15f, -15f)], new(-5f, -5f)),
        new([new(-5f, -5f), new(15f, -15f), new(15f, 15f)], new(5f, 5f)),
    ];
}

internal static class AmtPariPlaces
{
    public const float South = 0f, East = MathF.PI / 2f, North = MathF.PI, West = -MathF.PI / 2f;

    public static readonly IReadOnlyList<AmtWall> Walls = Enum.GetValues<AmtWall>();

    public static AmtHalf Other(this AmtHalf half) => half == AmtHalf.Front ? AmtHalf.Rear : AmtHalf.Front;
    public static AmtArm Other(this AmtArm arm) => arm == AmtArm.Right ? AmtArm.Left : AmtArm.Right;
    public static AmtSide Other(this AmtSide side) => side == AmtSide.West ? AmtSide.East : AmtSide.West;

    public static Vector2 Way(this AmtSide side) => new(side == AmtSide.West ? -1f : 1f, 0f);

    public static Vector2 Way(this AmtWall wall) => wall switch
    {
        AmtWall.North => new(0f, -1f),
        AmtWall.East => new(1f, 0f),
        AmtWall.South => new(0f, 1f),
        _ => new(-1f, 0f),
    };

    public static Vector2 Way(this AmtCorner corner) => new(corner is AmtCorner.NorthWest or AmtCorner.SouthWest ? -1f : 1f, corner is AmtCorner.NorthWest or AmtCorner.NorthEast ? -1f : 1f);

    public static Vector2 Way(this AmtStains stains) => new(stains is AmtStains.NorthThenEast or AmtStains.SouthThenEast ? 1f : -1f,
        stains is AmtStains.NorthThenEast or AmtStains.NorthThenWest ? 1f : -1f);

    public static AmtWall Next(this AmtWall wall) => (AmtWall)(((int)wall + 1) % 4);

    public static Vector2 Way(float rotation) => new(MathF.Sin(rotation), MathF.Cos(rotation));

    public static float Facing(this Vector2 way) => MathF.Atan2(way.X, way.Y);

    public static Vector2 RightOf(this Vector2 way) => new(-way.Y, way.X);

    public static Vector2 Of(this AmtArm arm, Vector2 way) => arm == AmtArm.Right ? way.RightOf() : -way.RightOf();

    public static Placement FacingTheMiddle(Vector2 stands) => new(stands.OnTheFloor(), Facing(-stands));

    // The way each of the four cuts of a set faces.
    public static float FacesAtCut(int cut) => cut % 2 == 0 ? North : South;

    // -- Fireflight's carpet rides --

    public static IReadOnlyList<Vector2> Ride(AmtSide first) =>
        [new(0f, -Geometry.WallsStandOut), new(0f, Geometry.WallsStandOut), first.Way() * Geometry.WallsStandOut, first.Other().Way() * Geometry.WallsStandOut];

    // -- The Wheel --

    private static readonly IReadOnlyList<AmtHalf[]> WheelsHalves =
    [
        [AmtHalf.Rear, AmtHalf.Front, AmtHalf.Rear, AmtHalf.Front],
        [AmtHalf.Front, AmtHalf.Rear, AmtHalf.Front, AmtHalf.Rear],
        [AmtHalf.Rear, AmtHalf.Rear, AmtHalf.Front, AmtHalf.Front],
        [AmtHalf.Front, AmtHalf.Front, AmtHalf.Rear, AmtHalf.Rear],
    ];

    // Each faces so that the strip off its arm runs outward to the wall, the four of them like a pinwheel.
    public static IReadOnlyList<AmtClone> Wheel(AmtArm arm, AmtCorner clear)
    {
        var faces = arm == AmtArm.Right ? new[] { South, East, West, North } : [East, North, South, West];
        return WheelsHalves
            .Select(halves => WheelsCorners.Select((corner, at) => new AmtClone(corner.Way() * Geometry.WheelStandsOut, faces[at], halves[at])).ToList())
            .First(wheel => wheel.All(clone => !Cuts(clone, clear.Way() * 15f)));
    }

    private static readonly AmtCorner[] WheelsCorners = [AmtCorner.NorthWest, AmtCorner.SouthWest, AmtCorner.NorthEast, AmtCorner.SouthEast];

    public static bool Cuts(AmtClone clone, Vector2 spot) => Vector2.Dot(spot - clone.Stands, Way(clone.Faces)) > 0f == (clone.Cuts == AmtHalf.Front);

    // -- Doubling --

    public static IReadOnlyList<AmtDouble> Clones(this AmtDoubles doubles)
    {
        if (doubles is >= AmtDoubles.NorthAndEast)
        {
            var first = (AmtWall)(doubles - AmtDoubles.NorthAndEast);
            return Walls.Select((_, on) => new AmtDouble((AmtWall)(((int)first + on) % 4), on % 2 == 0 ? AmtArm.Right : AmtArm.Left)).ToList();
        }
        var firstWall = doubles is AmtDoubles.NorthAndSouthRight or AmtDoubles.NorthAndSouthLeft ? AmtWall.North : AmtWall.East;
        var arm = doubles is AmtDoubles.NorthAndSouthRight or AmtDoubles.EastAndWestRight ? AmtArm.Right : AmtArm.Left;
        return
        [
            new(firstWall, arm), new(firstWall.Next().Next(), arm),
            new(firstWall.Next(), arm.Other()), new(firstWall.Next().Next().Next(), arm.Other()),
        ];
    }

    public static Vector2 Stands(this AmtWall wall) => wall.Way() * Geometry.ClonesStandOut;

    // The quarter of the floor on that arm's side of the clone.
    public static Vector2 QuarterOnItsArm(this AmtDouble clone) => clone.Wall.Way() + clone.Arm.Of(-clone.Wall.Way());

    public static Vector2 Tower(Vector2 quarter, bool byTheSideWall) => quarter * (byTheSideWall ? new Vector2(15f, 6f) : new Vector2(6f, 15f));

    // A clone's ride at that spot goes as far as hers from wall to wall (UNVERIFIED), and so past the floor on a slanting way.
    public static Vector2 RidesTo(this AmtWall wall, Vector2 at)
    {
        var stands = wall.Stands();
        var way = at - stands;
        return stands + (way.Length() > 0.1f ? Vector2.Normalize(way) : -wall.Way()) * Geometry.ClonesRideFor;
    }

    // Where that way leaves the floor.
    public static Vector2 LeavesTheFloor(this AmtWall wall, Vector2 to)
    {
        var stands = wall.Stands();
        var way = Vector2.Normalize(to - stands);
        return stands + way * MathF.Min(UntilAWall(stands.X, way.X), UntilAWall(stands.Y, way.Y));

        static float UntilAWall(float at, float way) => MathF.Abs(way) < 0.001f ? float.PositiveInfinity : (MathF.CopySign(Geometry.ClonesStandOut, way) - at) / way;
    }

    // Whether a ride from one spot to another burns that spot, by the arm that glows.
    public static bool Burns(Vector2 from, Vector2 to, AmtArm arm, Vector2 spot)
    {
        var way = Vector2.Normalize(to - from);
        var along = Vector2.Dot(spot - from, way);
        return along >= 0f && along <= Vector2.Distance(from, to) && Vector2.Dot(spot - from, arm.Of(way)) > 0f;
    }

    // -- Tiles and crosses --

    public static readonly IReadOnlyList<Vector2> Tiles =
        [.. new[] { -15f, -5f, 5f, 15f }.SelectMany(z => new[] { -15f, -5f, 5f, 15f }.Select(x => new Vector2(x, z)))];

    // A cross runs from wall to wall both ways, a tile wide.
    public static bool Crosses(Vector2 bauble, Vector2 spot, float spare = 0f)
        => MathF.Min(MathF.Abs(spot.X - bauble.X), MathF.Abs(spot.Y - bauble.Y)) < Geometry.ATileIsWide / 2f + spare;

    // Which side of the way from the north-east corner to the south-west one the clone at Pari's Curse burns.
    public static Vector2 BurntCorner(AmtArm clone) => clone == AmtArm.Right ? new(-1f, -1f) : new(1f, 1f);
}
