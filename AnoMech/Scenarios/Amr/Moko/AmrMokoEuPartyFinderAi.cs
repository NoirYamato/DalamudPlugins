using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Moko;

public sealed class AmrMokoEuPartyFinderAi : AmrMokoPartyFinderAi
{
    public override string? Group => "EU";

    protected override Vector2 SafeWall(AmrTwins twins, PartyRole role)
    {
        var tankAndMeleeSwap = Supports.Count(support => IsTethered(twins, support)) != 1 && role is PartyRole.MainTank or PartyRole.MeleeDpsA;
        var westOrNorth = Supports.Contains(role) != tankAndMeleeSwap;
        return (twins.Claws == AmrClaws.EastAndWest ? new Vector2(0f, -1f) : new Vector2(-1f, 0f)) * (westOrNorth ? 1f : -1f);
    }

    protected override Vector2 SupportsWall(AmrArcher blue) => new(0f, -MathF.Sign(blue.Shoots.Y));
}
