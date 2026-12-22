using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;

namespace AnoMech.Scenarios.Umad;

// Whether an orb over Kefka tells the truth: a true element goes off where its telegraph shows, a fake one everywhere
// its telegraph doesn't.
public enum UmadOrb { True, Fake }

// Blizzard III Blowout: two quarters facing each other go off, the north-west and south-east ones or the others.
public readonly record struct IceRoll(bool NorthWestAndSouthEast, UmadOrb Orb)
{
    // The two quarters that go off, or the two that don't.
    public Placement[] Quarters(bool real)
        => real == NorthWestAndSouthEast
            ? [new(Vector3.Zero, -3f * MathF.PI / 4f), new(Vector3.Zero, MathF.PI / 4f)]
            : [new(Vector3.Zero, -MathF.PI / 4f), new(Vector3.Zero, 3f * MathF.PI / 4f)];

    // How far a spot is from the nearest quarter that goes off, below zero inside one.
    public float Clearance(Vector2 spot)
    {
        var edge = MathF.Min(MathF.Abs(spot.X), MathF.Abs(spot.Y));
        return spot.X * spot.Y >= 0f == NorthWestAndSouthEast ? -edge : edge;
    }
}

// Thrumming Thunder III: four strips side by side on a diagonal, every other one of which goes off.
public readonly record struct ThunderRoll(bool Flipped, int RealOffset, UmadOrb Orb)
{
    private const float HalfWidth = 5f;

    public bool IsReal(int strip) => (strip + RealOffset) % 2 == 0;

    public Placement Strip(int strip)
    {
        var side = Flipped ? -1f : 1f;
        return UmadP1TeleTrouncingScenario.ThunderAnchors[strip].MulX(side).MulRot(side);
    }

    public float Clearance(Vector2 spot)
    {
        var nearest = float.PositiveInfinity;
        for (var i = 0; i < UmadP1TeleTrouncingScenario.ThunderAnchors.Length; i++)
        {
            if (!IsReal(i)) continue;
            var strip = Strip(i);
            var across = new Vector2(MathF.Cos(strip.Rotation), -MathF.Sin(strip.Rotation));
            var from = spot - new Vector2(strip.Position.X, strip.Position.Z);
            nearest = MathF.Min(nearest, MathF.Abs(Vector2.Dot(from, across)) - HalfWidth);
        }
        return nearest;
    }
}
