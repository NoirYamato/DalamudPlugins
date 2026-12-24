using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Amr.Gorai.AmrGoraiConstants;

namespace AnoMech.Scenarios.Amr.Gorai;

// Where the six rocks lie. The last two are the first two mirrored west to east.
public enum AmrRocks { First, Second, FirstMirrored, SecondMirrored }

// A Seal of Scurrying Sparks: the rocks and the flames round the floor, what the ballad makes of them and who carries a stack.
public sealed record AmrSeal(AmrRocks Rocks, AmrBallad Ballad, IReadOnlyList<PartyRole> Stacks)
{
    private static readonly Vector2[] First = [new(-15f, 10f), new(-10f, 0f), new(-5f, -15f), new(5f, 15f), new(10f, 0f), new(15f, -10f)];
    private static readonly Vector2[] Second = [new(-15f, -5f), new(-10f, 15f), new(0f, -10f), new(0f, 10f), new(10f, -15f), new(15f, 5f)];

    // Two at the north wall, one at the west and one at the east.
    public static IReadOnlyList<Placement> Flames { get; } =
    [
        new(new Vector3(-Geometry.FlameAxis, 0f, -Geometry.LinesStartAt), Geometry.South),
        new(new Vector3(Geometry.FlameAxis, 0f, -Geometry.LinesStartAt), Geometry.South),
        new(new Vector3(-Geometry.LinesStartAt, 0f, -Geometry.FlameAxis), Geometry.East),
        new(new Vector3(Geometry.LinesStartAt, 0f, Geometry.FlameAxis), Geometry.West),
    ];

    private static readonly IReadOnlyList<Placement> SplitFlames =
        Flames.SelectMany(flame => new[] { flame.MoveRight(Geometry.SplitFlamesGoAside), flame.MoveRight(-Geometry.SplitFlamesGoAside) }).ToList();

    public IReadOnlyList<Vector2> RockSpots { get; } = Rocks switch
    {
        AmrRocks.First => First,
        AmrRocks.Second => Second,
        AmrRocks.FirstMirrored => First.Select(Mirrored).ToList(),
        _ => Second.Select(Mirrored).ToList(),
    };

    // Where the lines the flames burn start.
    public IReadOnlyList<Placement> Lines => Ballad == AmrBallad.Red ? Flames : SplitFlames;

    private static Vector2 Mirrored(Vector2 spot) => spot with { X = -spot.X };
}
