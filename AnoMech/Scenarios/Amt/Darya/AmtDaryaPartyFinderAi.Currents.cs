using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

public sealed partial class AmtDaryaPartyFinderAi
{
    private void CeaselessCurrent()
    {
        moves.Move(109.7f, () => AlongTheDiagonal(healer: new(-10f, -10f), tank: new(-2f, -2f), melee: new(5.6f, 5.6f), ranged: new(13.7f, 13.7f)));
        moves.Move(113.9f, () => AlongTheDiagonal(healer: new(-14f, -17f), tank: new(-2.2f, -3.2f), melee: new(5.4f, 8.2f), ranged: new(13.6f, 16.6f)));
        moves.Move(116.0f, () => AlongTheDiagonal(healer: null, tank: new(-5.4f, -8.4f), melee: null, ranged: null));
        moves.Move(118.05f, () => AlongTheDiagonal(healer: new(-17f, -14f), tank: new(-8.6f, -5.4f), melee: new(3f, 0.6f), ranged: new(15.3f, 13f)));
        moves.Move(120.1f, () => AlongTheDiagonal(healer: null, tank: null, melee: null, ranged: new(10f, 7.4f)));
    }

    private IAiMove AlongTheDiagonal(Vector2? healer, Vector2? tank, Vector2? melee, Vector2? ranged) =>
        AiMove.Light(FromTheirCorner(tank), FromTheirCorner(healer), FromTheirCorner(melee), FromTheirCorner(ranged));

    private Vector2? FromTheirCorner(Vector2? spot)
    {
        if (spot is not { } fromTheNorthWest) return null;
        if (state.WallsCones == AmtDaryaAxis.NorthSouth) fromTheNorthWest = Mirrored(fromTheNorthWest);
        return -fromTheNorthWest * state.WallsStartAt.Way();
    }
}
