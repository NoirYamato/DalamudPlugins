using System.Numerics;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

public enum AaiTrap { Stack, Spread }

// Trigger Happy's six slices, clockwise from the north.
public enum AaiSlice { One, Two, Three, Four, Five, Six }

// One Trick Reload: two of its eight rounds misload, the first or the last and one in between.
public sealed record AaiGun(AaiTrap FirstTrap, AaiSlice Blank)
{
    public const int Rounds = 8;

    public AaiTrap LastTrap => FirstTrap == AaiTrap.Stack ? AaiTrap.Spread : AaiTrap.Stack;

    // `round` from 1. A trap whose round misloads is a stack, and the one in between leaves the slice before its own number blank.
    public bool Misloads(int round) => round == (FirstTrap == AaiTrap.Stack ? 1 : Rounds) || round == (int)Blank + 2;

    public static float Bearing(AaiSlice slice) => 60f * (int)slice;

    public static Placement Aim(AaiSlice slice) => new(Vector3.Zero, Geometry.Facing(Bearing(slice)));
}
