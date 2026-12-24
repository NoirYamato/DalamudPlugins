using AnoMech.Core.Game;
using AnoMech.Scenarios.Fru.P1Fatebreaker;
using AnoMech.Scenarios.Fru.P2Usurper;
using AnoMech.Scenarios.Fru.P3Oracle;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Scenarios.Fru;

// The phases before a later start, as `FightSoFar` shows them.
internal static class FruFightSoFar
{
    public static PhaseBefore[] ThroughTheFatebreaker { get; } = [new(FruP1Constants.P1BNpcBaseId.Fatebreaker) { Leaving = Leaving.Dies }];

    // Her phase ends with the ice she leaves behind, and the next opens on Junction. She goes at that one's end.
    public static PhaseBefore[] ThroughTheUsurper { get; } =
    [
        .. ThroughTheFatebreaker,
        new(BNpcBaseId.UsurperP2) { Leaving = Leaving.Stays },
        new(FruP2Constants.P2BNpcBaseId.IceVeil),
        new(BNpcBaseId.UsurperP2) { Leaving = Leaving.Stays, Acts = [Acts.Performs(FruP3Constants.P3ActionId.Junction)] },
    ];

    // The Oracle outlasts her.
    public static PhaseBefore[] ThroughTheOracle { get; } =
        [.. ThroughTheUsurper, new(BNpcBaseId.OracleP4) { Leaving = Leaving.Stays }, new(BNpcBaseId.UsurperP2), new(BNpcBaseId.OracleP4)];
}
