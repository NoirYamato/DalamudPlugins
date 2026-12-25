using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Amt.Pari;

public abstract partial class AmtPariPartyFinderAi
{
    private const float IntoTheUncutHalf = 1.9f;

    private static readonly PartyRole[] WhoTakesTheFirstIce = [MainTank, MeleeDpsA, PhysRangedDps, RegenHealer];

    private void ParisCurse()
    {
        moves.Move(151.5f, OnTheirTiles);
        Look(153.0f, 158.6f, OnTheirTiles);
    }

    private IAiMove OnTheirTiles()
    {
        var (firstIce, secondIce, dry) = SafeTiles();
        var pair = state.Curses.Where(held => held.Value is AmtCurse.Stack or AmtCurse.Beside).Select(held => held.Key).ToList();
        var alone = WhoTakesTheFirstIce.Except(pair).ToList();
        IReadOnlyList<PartyRole> first = pair, second = alone.Where(state.Burns).ToList(), rest = alone.Where(role => !state.Burns(role)).ToList();
        if (state.Burning == AmtBurning.BothSolitudes) (first, second, rest) = ([alone[0]], [alone[1]], pair);
        if (World.Party.FirstHuman is { } human && !rest.Contains(human)
            && Vector2.Distance(Spot(human), first.Contains(human) ? secondIce : firstIce) + ClearlyNearer < Vector2.Distance(Spot(human), first.Contains(human) ? firstIce : secondIce))
            (first, second) = (second, first);
        return Gathered(role => (first.Contains(role) ? firstIce : second.Contains(role) ? secondIce : dry) + (pair.Contains(role) ? Quarter(role) * ShoulderToShoulder : Vector2.Zero));
    }

    private (Vector2 FirstIce, Vector2 SecondIce, Vector2 Dry) SafeTiles()
    {
        var shuffle = state.Shuffle;
        var burnt = AmtPariPlaces.BurntCorner(shuffle.CloneArm);
        var clear = AmtPariPlaces.Tiles.Where(tile => !shuffle.Fires.Any(fire => AmtPariPlaces.Crosses(fire, tile)) && Vector2.Dot(tile, burnt) <= 0f).ToList();
        var ice = clear.Where(tile => AmtPariPlaces.Crosses(shuffle.Ice, tile)).OrderBy(tile => Clockwise(burnt, tile)).ToList();
        return (Within(ice[0]), Within(ice[1]), Within(clear.Except(ice).First()));

        Vector2 Within(Vector2 tile) => MathF.Abs(tile.X + tile.Y) < 1f ? tile - burnt * IntoTheUncutHalf : tile;
    }

    private static float Clockwise(Vector2 from, Vector2 to)
    {
        var turn = MathF.Atan2(to.X, -to.Y) - MathF.Atan2(from.X, -from.Y);
        return turn < 0f ? turn + MathF.Tau : turn;
    }
}
