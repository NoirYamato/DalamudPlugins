using System.Linq;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea;

// The phases before a later start, as `FightSoFar` shows them.
internal static class TeaFightSoFar
{
    public static PhaseBefore LivingLiquid { get; } = new(TeaP1Constants.P1BNpcBaseId.LivingLiquid);

    // Limit Cut as far as its last pair's blade.
    public static PhaseBefore LimitCut { get; } = new(TeaP1Constants.P1BNpcBaseId.Helper)
    {
        Acts = [Acts.Performs(ActionId.HawkBlaster), Acts.Performs([.. Enumerable.Repeat(ActionId.AlphaSword, 7)])],
    };

    public static PhaseBefore AlexanderPrime { get; } = new(TeaP3Constants.P3ActorId.AlexanderPrimeBase);
}
