using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Ketuduke.AaiKetudukeConstants;

namespace AnoMech.Scenarios.Aai.Ketuduke;

// The four snakes on the cardinals, two of them in bubbles, and the crystals that go off among them.
public sealed class AaiSnakes(AaiSnakeCrystals crystals, IReadOnlyList<AaiCardinal> bubbled)
{
    public static readonly AaiCardinal[] Clockwise = [AaiCardinal.North, AaiCardinal.East, AaiCardinal.South, AaiCardinal.West];

    public AaiSnakeCrystals Crystals => crystals;
    public IReadOnlyList<AaiCardinal> Bubbled => bubbled;

    public IReadOnlyList<AaiBlock> Blocks { get; } = crystals switch
    {
        AaiSnakeCrystals.LeaveEastAndWest => [Upright(5f, 15f), Lying(-15f, 15f), Lying(15f, -15f), Upright(-5f, -15f)],
        AaiSnakeCrystals.LeaveTheCorners => [Upright(-5f, 15f), Lying(15f, 5f), Lying(-15f, -5f), Upright(5f, -15f)],
        _ => [Upright(15f, -15f), Upright(-15f, 15f), Lying(15f, 5f), Lying(-15f, -5f)],
    };

    private static AaiBlock Upright(float x, float z) => new(new(x, z), true);
    private static AaiBlock Lying(float x, float z) => new(new(x, z), false);

    public static Vector2 Way(AaiCardinal cardinal) => cardinal switch
    {
        AaiCardinal.North => new(0f, -1f),
        AaiCardinal.East => new(1f, 0f),
        AaiCardinal.South => new(0f, 1f),
        _ => new(-1f, 0f),
    };

    // Outward.
    public static float Heading(AaiCardinal cardinal) => cardinal switch
    {
        AaiCardinal.North => Geometry.North,
        AaiCardinal.East => Geometry.East,
        AaiCardinal.South => Geometry.South,
        _ => Geometry.West,
    };

    public static Placement StandsAt(AaiCardinal cardinal) => new((Way(cardinal) * Geometry.SnakesStandOut).OnTheFloor(), Heading(cardinal));
}
