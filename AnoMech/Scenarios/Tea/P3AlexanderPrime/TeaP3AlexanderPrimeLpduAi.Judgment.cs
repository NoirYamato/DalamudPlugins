using System.Linq;
using System.Numerics;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePlan;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

public partial class TeaP3AlexanderPrimeLpduAi
{
    private void MegaHolyIntoDivineJudgment(float start)
    {
        world.Events.Add(OnThePartsClock(start, JudgmentProvokeAt, TeaP3AlexanderPrimePart.Judgment), TheMainTankProvokesHimBackForMegaHoly);
        ai.Move(start + 26.88f, () => EveryoneStacksRound(AddStackByCruiseChaser));
        ai.Move(start + 43.09f, () => EveryoneStacksRound(AddStackByBruteJustice));
        ai.Move(start + 48.99f, () => EveryoneStacksRound(AddStackUnderHim));
        world.Events.Add(OnThePartsClock(start, TankLimitBreak3At, TeaP3AlexanderPrimePart.Judgment), TheMainTankPressesItsLimitBreak3);
    }

    private static IAiMove EveryoneStacksRound(Vector2 centre)
        => Spots(PerRole.All.Select(seat => (seat, AddStackSpot(seat, centre))).ToArray());

    private void TheMainTankProvokesHimBackForMegaHoly()
    {
        var provoker = TakesHimForMegaHoly;
        if (!NobodyPressesFor(provoker) || world.Party.Get(provoker) is not { } member || !member.IsAlive() || fight.Alexander.Enemy is not { } alexander) return;
        fight.Presses.Provoke(member, alexander);
    }

    private void TheMainTankPressesItsLimitBreak3()
    {
        var tank = PressesTheTankLimitBreak3;
        if (!NobodyPressesFor(tank) || world.Party.Get(tank) is not { } member || !member.IsAlive()) return;
        fight.Presses.TankLimitBreak3(member);
    }
}
