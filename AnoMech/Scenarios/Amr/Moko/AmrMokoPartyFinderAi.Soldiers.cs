using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Moko;

public abstract partial class AmrMokoPartyFinderAi
{
    private const float AtTheWall = 19.3f;
    private const float ApartAtTheWall = 4f;

    protected abstract Vector2 SupportsWall(AmrArcher blue);

    private static Vector2[] WallsTheBlueOneLeaves(AmrArcher blue) => [new(-MathF.Sign(blue.Shoots.X), 0f), new(0f, -MathF.Sign(blue.Shoots.Y))];

    private Vector2 WallAtTheSoldiers(PartyRole role)
    {
        var blue = state.Archers.Single(archer => archer.Form == AmrForm.Blue);
        var supports = SupportsWall(blue);
        return Supports.Contains(role) ? supports : WallsTheBlueOneLeaves(blue).Single(wall => wall != supports);
    }

    private void SoldiersOfDeath()
    {
        moves.Move(269.6f, () => Gathered(role => WallAtTheSoldiers(role) * 17f + AlongTheWall(role) * 1.5f));
        moves.Move(283.0f, () => Gathered(role => WallAtTheSoldiers(role) * AtTheWall + AlongTheWall(role) * ApartAtTheWall), jitter: 0f);
        TurnBots(285.5f, role => Facing(AlongTheWall(role)));
        TurnBots(287.6f, role => Facing(AlongTheWall(role)));
        moves.Move(288.45f, () => Gathered(role => WallAtTheSoldiers(role) * 18.9f + AlongTheWall(role) * 0.3f), jitter: 0f);
        moves.Move(290.7f, () => Gathered(role => WallAtTheSoldiers(role) * 12.7f + AlongTheWall(role) * 0.5f), jitter: 0f);
    }

    private Vector2 AlongTheWall(PartyRole role)
    {
        var outward = WallAtTheSoldiers(role);
        var left = new Vector2(outward.Y, -outward.X);
        return state.Soldiers.Single(twin => twin.On == role).SecondBlade == AmrBlade.Right ? left : -left;
    }
}
