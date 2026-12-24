using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Moko;

public abstract partial class AmrMokoPartyFinderAi
{
    private const float DeepInTheCorner = 24.5f;
    private const float JustInTheCorner = 16.8f;
    private const float LinesReachIn = 15f;
    private const float RowsReachPastTheMiddle = 5f;

    private void InvocationOfVengeance()
    {
        moves.Move(101.8f, () => Gathered(role => role == state.FleetingAt
            ? InTheCorner(state.FirstCorner, DeepInTheCorner, 0f)
            : InTheCorner(state.FirstCorner, 17f, 0f) + Quarter(role) * 0.7f));
        TurnBots(107.5f, FacingForFleeting);
        TurnBots(108.8f, FacingForFleeting);
        clock.Add(109.13f + AJumperHasLandedAfter, () => looks.Send(Together(OutOfFleeting())));
        OnceTheFirstCutLands(109.13f, () => looks.Send(Gathered(role => DebuffSpot(state.FirstDebuff, state.FirstCorner, role))));
        moves.Move(112.95f, () => Gathered(role => DebuffSpot(Other(state.FirstDebuff), state.FirstCorner.Across(), role)));
    }

    private static AmrDebuff Other(AmrDebuff debuff) => debuff == AmrDebuff.Flame ? AmrDebuff.Pyre : AmrDebuff.Flame;

    private static Vector2 InTheCorner(AmrCorner corner, float outward, float towardTheSideWall)
    {
        var way = corner.Way();
        return (way * outward + new Vector2(way.X, -way.Y) * towardTheSideWall) / MathF.Sqrt(2f);
    }

    private float? FacingForFleeting(PartyRole role) => role != state.FleetingAt ? null
        : Facing(InTheCorner(state.FirstCorner, 1f, 0f)) - (state.FleetingBlade == AmrBlade.Front ? 0f : state.FleetingBlade.Turn());

    private Vector2 OutOfFleeting() => Roomiest(InTheCorner(state.FirstCorner, 18.5f, 0f), 6f, 0.5f, 1.8f, spot => MathF.Min(
        RoomBehindTheBlade(spot, His, state.FleetingBlade), MathF.Min(RoomInTheCorner(spot, state.FirstCorner), RoomToTheWall(spot))));

    private static float RoomInTheCorner(Vector2 spot, AmrCorner corner)
        => MathF.Min(Vector2.Dot(spot, corner.Way()) / MathF.Sqrt(2f) - LinesReachIn, spot.Y * corner.Way().Y - RowsReachPastTheMiddle);

    private Vector2 DebuffSpot(AmrDebuff debuff, AmrCorner corner, PartyRole role) => debuff == AmrDebuff.Pyre
        ? InTheCorner(corner, 19.5f, Supports.Contains(role) ? 4f : -4f) + Quarter(role) * 0.4f
        : SpreadSpot(corner, role);

    private Vector2 SpreadSpot(AmrCorner corner, PartyRole role)
    {
        if (role == state.FleetingAt) return InTheCorner(corner, DeepInTheCorner, 0f);
        var twoOfTheirHalfAreLeft = Supports.Contains(role) != Supports.Contains(state.FleetingAt);
        return twoOfTheirHalfAreLeft && role is (PartyRole.MainTank or PartyRole.MeleeDpsA)
            ? InTheCorner(corner, JustInTheCorner, 0f)
            : InTheCorner(corner, 18f, Supports.Contains(role) ? 5.5f : -5.5f);
    }
}
