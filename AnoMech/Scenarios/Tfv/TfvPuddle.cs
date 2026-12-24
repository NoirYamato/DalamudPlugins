using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AnoMech.Scenarios.Tfv;

public enum TfvColour { Light, Dark }

// One of the ten pools on the floor. Its colour is taken, or renewed, by stepping in and not by standing there.
public sealed record TfvPuddle(TfvColour Colour, Vector2 At, float Radius)
{
    private const float Large = 1.73f, AtTheWall = 1.68f, Small = 1.30f;

    public static readonly TfvPuddle LightSouth = new(TfvColour.Light, new(-4.4f, 12.5f), Large);
    public static readonly TfvPuddle LightEast = new(TfvColour.Light, new(18.6f, 7.5f), AtTheWall);
    public static readonly TfvPuddle LightWest = new(TfvColour.Light, new(-10.4f, -3.5f), Small);
    public static readonly TfvPuddle LightMiddle = new(TfvColour.Light, new(3.5f, -3.4f), Small);
    public static readonly TfvPuddle LightNorth = new(TfvColour.Light, new(12.0f, -9.6f), Large);
    public static readonly TfvPuddle DarkSouth = new(TfvColour.Dark, new(-12.0f, 9.6f), Large);
    public static readonly TfvPuddle DarkEast = new(TfvColour.Dark, new(10.4f, 3.5f), Small);
    public static readonly TfvPuddle DarkMiddle = new(TfvColour.Dark, new(-3.5f, 3.4f), Small);
    public static readonly TfvPuddle DarkWest = new(TfvColour.Dark, new(-18.6f, -7.5f), AtTheWall);
    public static readonly TfvPuddle DarkNorth = new(TfvColour.Dark, new(4.4f, -12.5f), Large);

    public static readonly IReadOnlyList<TfvPuddle> All =
        [LightSouth, LightEast, LightWest, LightMiddle, LightNorth, DarkSouth, DarkEast, DarkMiddle, DarkWest, DarkNorth];

    public static IEnumerable<TfvPuddle> Of(TfvColour colour) => All.Where(puddle => puddle.Colour == colour);

    public bool Holds(Vector2 spot) => Vector2.Distance(spot, At) < Radius;
}
