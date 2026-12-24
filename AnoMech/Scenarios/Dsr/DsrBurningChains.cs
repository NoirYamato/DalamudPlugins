using System.Numerics;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

// The chain between two who share a symbol, in P1 and P5.
internal static class DsrBurningChains
{
    // UNVERIFIED to a yalm: how much farther apart than when it bound them the pair must stand for it to break.
    public const float BreaksAfter = 30f;
    private const float Lasts = 15f;

    public static void Bind(SimWorld world, SimCharacter one, SimCharacter other)
    {
        var breaksPast = Vector3.Distance(one.Position, other.Position) + BreaksAfter;
        world.Tether(one, other, TetherId.BurningChains, Lasts, StatusId.BurningChains).BreaksWhen(chain => chain.StretchGt(breaksPast));
    }
}
