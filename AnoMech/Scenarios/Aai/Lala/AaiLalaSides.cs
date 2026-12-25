using System;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Lala.AaiLalaConstants;

namespace AnoMech.Scenarios.Aai.Lala;

// In the order a clockwise quarter turn takes them.
public enum AaiLalaSide { Front, Right, Back, Left }

public enum AaiLalaTurn { Clockwise, CounterClockwise }

// A turning sign. Five quarters end one on with its arrow, three end one back.
public readonly record struct AaiLalaSign(bool IsFive, AaiLalaTurn Arrow)
{
    public AaiLalaTurn Turn => IsFive == (Arrow == AaiLalaTurn.Clockwise) ? AaiLalaTurn.Clockwise : AaiLalaTurn.CounterClockwise;

    public static AaiLalaSign That(AaiLalaTurn turns, bool isFive) =>
        new(isFive, isFive == (turns == AaiLalaTurn.Clockwise) ? AaiLalaTurn.Clockwise : AaiLalaTurn.CounterClockwise);
}

public static class AaiLalaSides
{
    private const float Reaches = MathF.PI / 4f;

    public static AaiLalaSide Turned(this AaiLalaSide side, AaiLalaTurn turn) =>
        (AaiLalaSide)(((int)side + (turn == AaiLalaTurn.Clockwise ? 1 : 3)) % 4);

    // From a facing to where that side points.
    public static float FromTheFacing(this AaiLalaSide side) => -(int)side * Geometry.Quarter;

    public static float Way(this AaiLalaTurn turn) => turn == AaiLalaTurn.Clockwise ? -Geometry.Quarter : Geometry.Quarter;

    public static ushort Unseen(this AaiLalaSide side) => side switch
    {
        AaiLalaSide.Front => StatusId.FrontUnseen,
        AaiLalaSide.Right => StatusId.RightUnseen,
        AaiLalaSide.Back => StatusId.BackUnseen,
        _ => StatusId.LeftUnseen,
    };

    public static void HideTheSide(this SimCharacter member, AaiLalaSide side) => member.AddStatus(side.Unseen(), statusParam: side switch
    {
        AaiLalaSide.Front => StatusParam.FrontUnseen,
        AaiLalaSide.Right => StatusParam.RightUnseen,
        AaiLalaSide.Back => StatusParam.BackUnseen,
        _ => StatusParam.LeftUnseen,
    });

    // The facing that turns `side` from `stands` to `source`.
    public static float FacingThatTurns(AaiLalaSide side, Vector3 stands, Vector3 source) =>
        MathUtil.NormalizeRotation(MathF.Atan2(source.X - stands.X, source.Z - stands.Z) - side.FromTheFacing());

    public static bool HidesFrom(SimCharacter member, Vector3 source)
    {
        foreach (var side in Enum.GetValues<AaiLalaSide>())
            if (member.HasStatus(side.Unseen()))
                return MathF.Abs(MathUtil.NormalizeRotation(member.Rotation - FacingThatTurns(side, member.Position, source))) <= Reaches;
        return false;
    }
}
