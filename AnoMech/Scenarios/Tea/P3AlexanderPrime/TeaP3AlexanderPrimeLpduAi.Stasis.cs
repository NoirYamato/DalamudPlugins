using System.Linq;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

public partial class TeaP3AlexanderPrimeLpduAi
{
    private const float AStasisSpotsJitter = 0.3f;

    private void TemporalStasisIntoTheFirstHeat(float start)
    {
        ai.Move(start + 4.5f, EachTakesItsStasisSpotByItsFutureAndTheRobotsSides, AStasisSpotsJitter);
        ai.Move(start + 20.35f, EveryoneOnTheUptimeLayoutOnceTimeMovesAgain);
        world.Events.Add(OnThePartsClock(start, TeaP3AlexanderPrimePlan.FirstHeatsInvulnerabilityAt, Stasis), TheMainTankTakesTheFirstHeatUnderItsInvulnerability);
    }

    private IAiMove EachTakesItsStasisSpotByItsFutureAndTheRobotsSides()
        => Spots(PerRole.All.Select(seat => (seat, TeaP3AlexanderPrimePlan.StasisSpot(state.StasisDebuffs[seat], seat.IsDps(), state.BruteJusticeWest))).ToArray());

    private static IAiMove EveryoneOnTheUptimeLayoutOnceTimeMovesAgain() => EveryoneOnTheUptimeLayout();

    private void TheMainTankTakesTheFirstHeatUnderItsInvulnerability()
    {
        var tank = TeaP3AlexanderPrimePlan.TakesTheFirstHeat;
        if (!NobodyPressesFor(tank) || world.Party.Get(tank) is not { } member || !member.IsAlive()) return;
        fight.Presses.Invulnerability(member);
    }
}
