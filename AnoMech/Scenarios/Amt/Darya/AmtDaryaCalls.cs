using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Scenarios.Amt.Darya;

public enum AmtDaryaAnimal { Horse, Crab, Turtle, Bomb, Chicken }

// What goes off at once: the animals of one kind, each at its place on a wall.
public sealed record AmtDaryaWave(AmtDaryaAnimal Animal, IReadOnlyList<AmtDaryaStand> Stands)
{
    public bool IsLanes => Animal is AmtDaryaAnimal.Horse or AmtDaryaAnimal.Crab or AmtDaryaAnimal.Turtle;
}

public enum AmtDaryaWaveKind { Lanes, Cones }

// The first Familiar Call: two kinds of lanes, which between them leave each row and column of tiles once, and two of cones, each
// kind on one axis of the room.
public static class AmtDaryaFirstCall
{
    public static IReadOnlyList<AmtDaryaWave> Roll(Rng rng, AmtDaryaWaveKind? startsWith)
    {
        var kind = rng.NextValue(startsWith);
        var conesSplitTheLanes = rng.NextBool();
        var horseHasTheOuterColumns = rng.NextBool();
        var outerRowsAreNorth = rng.NextBool();
        var horseIsFirst = rng.NextBool();
        var bombsAreEastAndWest = rng.NextBool();
        var bombIsFirst = rng.NextBool();

        var horse = new AmtDaryaWave(AmtDaryaAnimal.Horse, Lanes(horseHasTheOuterColumns, outerRowsAreNorth));
        var crab = new AmtDaryaWave(AmtDaryaAnimal.Crab, Lanes(!horseHasTheOuterColumns, !outerRowsAreNorth));
        var bomb = new AmtDaryaWave(AmtDaryaAnimal.Bomb, Cones(bombsAreEastAndWest));
        var chicken = new AmtDaryaWave(AmtDaryaAnimal.Chicken, Cones(!bombsAreEastAndWest));
        var (lane, nextLane) = horseIsFirst ? (horse, crab) : (crab, horse);
        var (cone, nextCone) = bombIsFirst ? (bomb, chicken) : (chicken, bomb);
        if (kind == AmtDaryaWaveKind.Lanes) return [lane, cone, nextLane, nextCone];
        return conesSplitTheLanes ? [cone, lane, nextCone, nextLane] : [cone, lane, nextLane, nextCone];
    }

    // The outer columns' rows come from the west, the inner columns' from the east.
    private static List<AmtDaryaStand> Lanes(bool outerColumns, bool outerRowIsNorth)
    {
        var column = outerColumns ? 2 : 1;
        var rowsFrom = outerColumns ? AmtDaryaWall.West : AmtDaryaWall.East;
        int[] rows = outerRowIsNorth ? [-2, 1] : [-1, 2];
        return [new(AmtDaryaWall.North, -column), new(AmtDaryaWall.North, column), .. rows.Select(row => new AmtDaryaStand(rowsFrom, row))];
    }

    private static List<AmtDaryaStand> Cones(bool eastAndWest) => eastAndWest
        ? [new(AmtDaryaWall.East, 0), new(AmtDaryaWall.West, 0)]
        : [new(AmtDaryaWall.North, 0), new(AmtDaryaWall.South, 0)];
}

// Which rows and columns of tiles a wave of a later call goes along. They always come in this order, from any of them on.
public enum AmtDaryaLanes { Outer, Inner, Middle }

public static class AmtDaryaLaneCalls
{
    public const int Waves = 4;
    private const int Kinds = 3;

    private static readonly AmtDaryaAnimal[] Animals = [AmtDaryaAnimal.Horse, AmtDaryaAnimal.Crab, AmtDaryaAnimal.Turtle];

    public static AmtDaryaLanes Later(this AmtDaryaLanes lanes, int waves) => (AmtDaryaLanes)(((int)lanes + waves) % Kinds);

    // The fourth wave is the first again.
    public static IReadOnlyList<AmtDaryaWave> From(int animal, AmtDaryaLanes lanes) => Enumerable.Range(0, Waves)
        .Select(wave => new AmtDaryaWave(Animals[(animal + wave) % Kinds], lanes.Later(wave).Stands())).ToList();

    public static IReadOnlyList<AmtDaryaStand> Stands(this AmtDaryaLanes lanes) => lanes switch
    {
        AmtDaryaLanes.Outer => [new(AmtDaryaWall.West, -2), new(AmtDaryaWall.West, 2), new(AmtDaryaWall.North, -2), new(AmtDaryaWall.North, 2)],
        AmtDaryaLanes.Inner => [new(AmtDaryaWall.East, -1), new(AmtDaryaWall.East, 1), new(AmtDaryaWall.South, -1), new(AmtDaryaWall.South, 1)],
        AmtDaryaLanes.Middle => [new(AmtDaryaWall.West, 0), new(AmtDaryaWall.North, 0)],
        _ => throw new ArgumentOutOfRangeException(nameof(lanes), lanes, "no such lanes"),
    };
}
