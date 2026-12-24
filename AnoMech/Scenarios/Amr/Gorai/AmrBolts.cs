using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AnoMech.Scenarios.Amr.Gorai;

// One lane of Cloud to Ground: circles 6 y apart from one spot on.
public readonly record struct AmrBoltLane(Vector2 From, Vector2 Way, int Bolts);

// The eight lanes of Cloud to Ground, one of four ways: four from alternating walls and four from beside the middle outward.
public readonly record struct AmrBolts(AmrLanes Walls, bool Mirrored)
{
    public const float Advance = 6f;

    private static readonly AmrBoltLane[] AsWritten =
    [
        new(new(20f, -15f), new(-1f, 0f), 7), new(new(-20f, -5f), new(1f, 0f), 7),
        new(new(20f, 5f), new(-1f, 0f), 7), new(new(-20f, 15f), new(1f, 0f), 7),
        new(new(0f, -6f), new(0f, -1f), 3), new(new(0f, 6f), new(0f, 1f), 3),
        new(new(-6f, 0f), new(-1f, 0f), 3), new(new(6f, 0f), new(1f, 0f), 3),
    ];

    public IReadOnlyList<AmrBoltLane> Lanes
    {
        get
        {
            var bolts = this;
            return AsWritten.Select(lane => new AmrBoltLane(bolts.Turned(lane.From), bolts.Turned(lane.Way), lane.Bolts)).ToList();
        }
    }

    // A spot among the lanes as written, among these.
    public Vector2 Turned(Vector2 asWritten)
    {
        var spot = Walls == AmrLanes.WestAndEast ? asWritten : new Vector2(asWritten.Y, -asWritten.X);
        return Mirrored ? spot with { X = -spot.X } : spot;
    }
}
