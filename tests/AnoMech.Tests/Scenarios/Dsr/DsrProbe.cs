using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

internal static class DsrProbe
{
    public static void DownWithBothTanks(this ScenarioProbe p)
    {
        foreach (var tank in new[] { MainTank, OffTank }) p.Member(tank)!.Die(SimCharacterDeathExtensions.Environment, "the test");
    }
}
