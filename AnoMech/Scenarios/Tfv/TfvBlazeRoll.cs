using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// One Scourging Blaze: twelve crystals, six and then the same six turned round the middle. The first six run out one way
// and the second six the other.
public readonly record struct TfvBlazeRoll(bool FirstRunsAlongTheRoom, bool Mirrored)
{
    public const float StepEvery = 4f, BlastRadius = 5f;

    private static readonly Vector2[] FirstSix = [new(-18f, 12f), new(-12f, 6f), new(-6f, 0f), new(0f, -6f), new(12f, -3f), new(18f, 9f)];

    public TfvWall SafeWall => FirstRunsAlongTheRoom ? TfvWall.North : TfvWall.South;

    // The one spot no blast reaches.
    public Vector2 Safe => new(FirstRunsAlongTheRoom == Mirrored ? 6.15f : -6.15f, SafeWall == TfvWall.North ? -14f : 14f);

    public IReadOnlyList<Vector2> Crystals(bool first)
    {
        var turned = first ? 1f : -1f;
        var side = Mirrored ? -turned : turned;
        return [.. FirstSix.Select(at => new Vector2(at.X * side, at.Y * turned))];
    }

    public Vector2 Way(bool first) => FirstRunsAlongTheRoom == first ? Vector2.UnitX : Vector2.UnitY;

    public static bool IsInTheRoom(Vector2 spot) => spot.X is > -Geometry.EastWall and < Geometry.EastWall && spot.Y is > -Geometry.SouthWall and < Geometry.SouthWall;

    // Where each blast after the crystals' own goes off, by how many steps out it is, from one, and which way its row runs.
    public IEnumerable<(Vector2 Spot, int Step, Vector2 Way)> Blasts()
    {
        foreach (var first in (bool[])[true, false])
        {
            var way = Way(first) * StepEvery;
            foreach (var crystal in Crystals(first))
            foreach (var step in (Vector2[])[way, -way])
                for (var i = 1; IsInTheRoom(crystal + step * i); i++) yield return (crystal + step * i, i, step);
        }
    }
}
