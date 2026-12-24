using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Moko;

// The side of his facing a cut covers, with half of each side next to it: the blade over his head is on that side.
public enum AmrBlade { Front, Right, Back, Left }

// An orange cut goes off round his feet as well, a blue one everywhere but round them.
public enum AmrForm { Orange, Blue }

public readonly record struct AmrCut(AmrForm Form, AmrBlade Blade);

public enum AmrCorner { NorthWest, NorthEast, SouthWest, SouthEast }

// The four lines on the floor: the two rows and the two diagonals, falling from the north-west and rising to the north-east.
public enum AmrLine { NorthRow, Falling, Rising, SouthRow }

public enum AmrDebuff { Flame, Pyre }

public enum AmrEdge { Near, Far }

// The walls Oni's Claws reach in from.
public enum AmrClaws { EastAndWest, NorthAndSouth }

// Which of the four shadows of the first Shadow-twin is tethered to a player: two sets of two.
public enum AmrTwinPlace { FirstWest, FirstEast, SecondWest, SecondEast }

// A shadow, the player it goes at and its second blade; its first is always in front.
public readonly record struct AmrTwin(Vector2 Stands, PartyRole On, AmrBlade SecondBlade);

public sealed record AmrTwins(IReadOnlyList<AmrTwin> Shadows, AmrClaws Claws, AmrEdge Edge);

// An archer at the wall and what it shoots at.
public readonly record struct AmrArcher(Vector2 Stands, Vector2 Shoots, AmrForm Form);

internal static class AmrMokoPlaces
{
    public const float North = MathF.PI;

    // As a rotation, which goes round the other way than the compass.
    public static float Turn(this AmrBlade blade) => (int)blade * -MathF.PI / 2f;

    public static Vector2 Way(this AmrCorner corner) => new(corner is AmrCorner.NorthWest or AmrCorner.SouthWest ? -1f : 1f, corner.IsNorth() ? -1f : 1f);

    public static bool IsNorth(this AmrCorner corner) => corner is AmrCorner.NorthWest or AmrCorner.NorthEast;

    public static AmrCorner Across(this AmrCorner corner) => corner switch
    {
        AmrCorner.NorthWest => AmrCorner.SouthWest,
        AmrCorner.NorthEast => AmrCorner.SouthEast,
        AmrCorner.SouthWest => AmrCorner.NorthWest,
        _ => AmrCorner.NorthEast,
    };

    // The middle of a line, facing along it.
    public static Placement Along(this AmrLine line) => line switch
    {
        AmrLine.NorthRow => new(new Vector3(0f, 0f, -10f), MathF.PI / 2f),
        AmrLine.SouthRow => new(new Vector3(0f, 0f, 10f), MathF.PI / 2f),
        AmrLine.Falling => new(Vector3.Zero, MathF.PI * 5f / 4f),
        _ => new(Vector3.Zero, MathF.PI * 3f / 4f),
    };
}
