using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Amr.Gorai.AmrGoraiConstants;

namespace AnoMech.Scenarios.Amr.Gorai;

// Flickering Flame: four lines 5 y wide from each wall, two walls at a time, the second two where the first leave the floor.
// The north wall's come with the east's or with the west's.
public readonly record struct AmrFlicker(bool NorthWithEast, bool NorthFirst)
{
    private static readonly float[] Even = [-12.5f, -2.5f, 7.5f, 17.5f];
    private static readonly float[] Odd = [-17.5f, -7.5f, 2.5f, 12.5f];

    public IReadOnlyList<Placement> FirstLines => NorthFirst ? NorthernLines : SouthernLines;
    public IReadOnlyList<Placement> SecondLines => NorthFirst ? SouthernLines : NorthernLines;

    private IReadOnlyList<Placement> NorthernLines => NorthWithEast
        ? [.. From(AmrSide.North, Even), .. From(AmrSide.East, Even)]
        : [.. From(AmrSide.North, Odd), .. From(AmrSide.West, Even)];

    private IReadOnlyList<Placement> SouthernLines => NorthWithEast
        ? [.. From(AmrSide.South, Odd), .. From(AmrSide.West, Odd)]
        : [.. From(AmrSide.South, Even), .. From(AmrSide.East, Odd)];

    private static IEnumerable<Placement> From(AmrSide wall, float[] offsets) => offsets.Select(offset => wall switch
    {
        AmrSide.North => At(offset, -Geometry.LinesStartAt, Geometry.South),
        AmrSide.East => At(Geometry.LinesStartAt, offset, Geometry.West),
        AmrSide.South => At(offset, Geometry.LinesStartAt, Geometry.North),
        _ => At(-Geometry.LinesStartAt, offset, Geometry.East),
    });

    private static Placement At(float x, float z, float facing) => new(new Vector3(x, 0f, z), facing);
}
