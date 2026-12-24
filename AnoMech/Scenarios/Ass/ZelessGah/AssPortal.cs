using System;
using System.Numerics;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Ass.ZelessGah.AssZelessGahConstants;

namespace AnoMech.Scenarios.Ass.ZelessGah;

// A pair of portals ten yalms apart: `Pivot` stays, and its other end, first where `Faces` points, turns a quarter by the
// arrows before the pair carries what stands on it.
public readonly record struct AssPortal(Vector2 Pivot, float Faces, bool Clockwise)
{
    public const float North = MathF.PI, East = MathF.PI / 2f, South = 0f, West = -MathF.PI / 2f;

    public Placement Stands => new(Pivot.OnTheFloor(), Faces);

    public Vector2 CarriesTo => Pivot + Way(Faces + (Clockwise ? -MathF.PI / 2f : MathF.PI / 2f)) * Geometry.PortalIsLong;

    public static Vector2 Way(float faces) => new(MathF.Round(MathF.Sin(faces)), MathF.Round(MathF.Cos(faces)));
}
