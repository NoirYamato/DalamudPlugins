using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Ketuduke.AaiKetudukeConstants;

namespace AnoMech.Scenarios.Aai.Ketuduke;

// Fluke Typhoon's four orbs, the free bubble beside them and the towers that follow, in one of four ways.
public readonly record struct AaiOrbs(AaiSide Side, bool Mirrored)
{
    // As they stand on the east side: two that stay and two in bubbles that cross the room.
    private static readonly Vector2[] Staying = [new(15f, 5f), new(15f, -15f)];
    private static readonly Vector2[] Crossing = [new(10f, 15f), new(10f, 0f)];

    public IReadOnlyList<Vector2> Stay => Staying.Select(Turned).ToList();
    public IReadOnlyList<Vector2> Cross => Crossing.Select(Turned).ToList();
    public Vector2 FreeBubble => Turned(new(7.5f, -12.5f));

    // Which way the orbs are from the middle.
    public float Way => Side == AaiSide.East ? 1f : -1f;

    public Placement Wind => new(new Vector3(Way * Geometry.Wall, 0f, 0f), Side == AaiSide.East ? Geometry.West : Geometry.East);

    // The one beside the orbs that stay, then the far side's, the rider's corner last.
    public IReadOnlyList<Vector2> Towers => [new(Way * 14f, 0f), new(-Way * 14f, 0f), Turned(new(-10f, 15f)), Turned(new(-10f, -15f))];

    public Vector2 Turned(Vector2 onTheEast) => new(onTheEast.X * Way, Mirrored ? -onTheEast.Y : onTheEast.Y);
}
