using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Amt.Pari;

public sealed class AmtPariCornerPuddlesAi : AmtPariPartyFinderAi
{
    public override string Name => "Party finder, corner puddles";

    protected override IReadOnlyList<Walk> WalksPastTheStains =>
    [
        AllTo(188.0f, new(-8f, -18f)),
        Apart(192.63f, ranged: new(-17.5f, -13.4f), melee: new(1.5f, -9f)),
        Apart(194.3f, ranged: new(-17.5f, -13.4f), melee: new(4.5f, -18.5f)),
        Apart(196.0f, ranged: new(-18.6f, -8.9f), melee: new(4.5f, -18.5f)),
        Apart(197.65f, ranged: new(-9.5f, -2f), melee: new(3f, -8f)),
        AllTo(199.4f, new(-9.5f, -2f)),
        AllTo(202.65f, new(0.4f, -6.9f)),
        AllTo(207.66f, new(8f, 5f)),
    ];

    private Walk AllTo(float at, Vector2 spot) => new(at, _ => spot * State.Stains.Way());

    private Walk Apart(float at, Vector2 ranged, Vector2 melee) => new(at, role => (role is RegenHealer or PhysRangedDps ? ranged : melee) * State.Stains.Way());

    private const float AtTheWall = 19.1f, ClearOfTheCorners = 1f;

    protected override IAiMove ApartWithTheChains()
    {
        var way = State.Stains.Way();
        var supportsGoRight = way.X * way.Y < 0f;
        var inner = State.Chained == AmtChained.TankWithMelee ? -7.4f : -1f;
        var meleesSwap = State.Chained == AmtChained.TankWithHealer;
        var order = BesideTheHuman(role =>
        {
            var isSupport = role is MainTank or RegenHealer;
            var isRanged = role is RegenHealer or PhysRangedDps;
            var right = isSupport == supportsGoRight != (meleesSwap && !isRanged);
            var left = new Vector2(AtTheWall, isRanged ? -AtTheWall : inner);
            return (right ? new Vector2(left.Y, left.X) : left) * way;
        }, TheChainsBreak);
        return Gathered(role => HotFootIsOver ? order(role) : HeldWide(order(role) * way) * way);
    }

    private static Vector2 HeldWide(Vector2 spot) => new(HeldWide(spot.X), HeldWide(spot.Y));

    private static float HeldWide(float along) => MathF.Abs(along) < AtTheWall ? ClearOfTheCorners : along;
}
