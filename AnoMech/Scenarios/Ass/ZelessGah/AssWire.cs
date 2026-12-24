using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ass.ZelessGah.AssZelessGahConstants;

namespace AnoMech.Scenarios.Ass.ZelessGah;

public enum AssNumber { First, Second, Third, Fourth }

// An orange wire runs north to south and a blue one west to east.
public enum AssWireColour { Orange, Blue }

// One of eight, `At` its x when orange and its z when blue.
public sealed class AssWire(AssWireColour colour, float at, AssNumber number)
{
    public AssWireColour Colour => colour;
    public float At => at;
    public AssNumber Number => number;
    public bool IsCut { get; set; }
    public SimEnemy? Enemy { get; set; }

    public Placement EmitterStands => colour == AssWireColour.Orange
        ? new(new Vector3(at, 0f, Geometry.SouthWall), AssPortal.North)
        : new(new Vector3(Geometry.EastWall, 0f, at), AssPortal.West);

    public ushort Param => (ushort)((colour == AssWireColour.Orange ? StatusParam.FirstOrangeWire : StatusParam.FirstBlueWire) + (int)number);

    private float Across(Vector2 spot) => (colour == AssWireColour.Orange ? spot.X : spot.Y) - at;

    public bool Touches(Vector2 before, Vector2 now) => Crossing.Touches(Across(before), Across(now));
}

// Whether a step from one side of a line to the other, or up to it, touches it.
internal static class Crossing
{
    public static bool Touches(float before, float now) => MathF.Abs(now) < Geometry.TouchesWithin || before * now < 0f;
}
