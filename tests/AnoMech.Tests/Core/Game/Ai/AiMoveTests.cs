using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

public class AiMoveTests
{
    [Test]
    public void ALightMoveSendsEachOfTheFourAndNobodyElse()
    {
        IAiMove move = AiMove.Light(tank: new(1f, 0f), healer: new(2f, 0f), melee: new(3f, 0f), ranged: null);

        Assert.That(PerRole.All.Select(role => move[(int)role]?.X), Is.EqualTo(new float?[] { 1f, null, 2f, null, 3f, null, null, null }));
    }

    // A pair trades spots by role, as an eight-player strat's does.
    [Test]
    public void ALightMoveTakesSwaps()
    {
        IAiMove move = AiMove.Light(tank: new(1f, 0f), healer: new(2f, 0f), melee: new(3f, 0f), ranged: new(4f, 0f))
            .ApplySwaps(roles => roles.ByRole(PartyRole.MeleeDpsA, PartyRole.PhysRangedDps));

        Assert.That(move[(int)PartyRole.MeleeDpsA], Is.EqualTo(new Vector2(4f, 0f)));
        Assert.That(move[(int)PartyRole.PhysRangedDps], Is.EqualTo(new Vector2(3f, 0f)));
    }
}
