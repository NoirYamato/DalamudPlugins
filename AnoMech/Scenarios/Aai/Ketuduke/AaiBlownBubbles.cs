using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AnoMech.Scenarios.Aai.Ketuduke;

public readonly record struct AaiBubbleRow(Vector2 From, Vector2 Way)
{
    public Vector2 At(float along) => From + Way * along;
}

// The sixteen bubbles Blowing Bubbles sends over the floor, four from each wall, in one of two patterns that mirror each other.
public static class AaiBlownBubbles
{
    // UNVERIFIED: how fast they go.
    public const float Speed = 3.05f;
    public const float SetOff = 91.9f, AreOver = SetOff + 2f * Wall / Speed;

    private const float Wall = 20f;
    private static readonly float[] AlongAWall = [17.5f, 12.5f, -2.5f, -7.5f];

    public static IReadOnlyList<AaiBubbleRow> Rows(AaiBlowers blowers) => AlongAWall.SelectMany(along =>
    {
        var at = blowers == AaiBlowers.Clockwise ? along : -along;
        return new AaiBubbleRow[]
        {
            new(new(Wall, at), new(-1f, 0f)), new(new(-Wall, -at), new(1f, 0f)),
            new(new(at, -Wall), new(0f, 1f)), new(new(-at, Wall), new(0f, -1f)),
        };
    }).ToList();

    public static bool AreOut(float at) => at >= SetOff && at <= AreOver;

    public static float Along(float at) => (at - SetOff) * Speed;
}
