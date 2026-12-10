using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

public partial class TeaP4PerfectAlexanderLpduAi
{
    private const float AJudgmentsSquareJitter = 0.3f;
    private const float IntoTheFirstWavesSquareAfterItGoesOff = 0.05f;
    private const float BackToTheUptimeAfterTheGrace = 0.3f;
    private const float AJudgmentsSquareIsTakenAfterItsBar = 0.5f;

    private static readonly Vector2 TheJudgmentsHome = new(0f, 4f);

    private static readonly TeaP4BusterDuty TheSecondBusters = TeaP4PerfectAlexanderPlan.BusterDuty(2);
    private static readonly TeaP4BusterDuty TheThirdBusters = TeaP4PerfectAlexanderPlan.BusterDuty(3);

    private void TheBustersAndBothJudgments(float start)
    {
        TheBusters(start, TheSecondBusters);
        TheBusters(start, TheThirdBusters);
        AnAlmightyJudgment(start + 24.06f, state.FirstWaves[0]);
        AnAlmightyJudgment(start + 69.83f, state.FirstWaves[1]);
    }

    private void TheBusters(float start, TeaP4BusterDuty duty)
    {
        if (duty.HolderStepsOutAt is { } stepsOut)
            ai.Move(OnTheJudgmentsClock(start, stepsOut), () => Spots((duty.Holds, duty.HolderSpot)), TheBustersJitter);
        if (duty is { Invulnerable: { } invulnerable, InvulnerableAt: { } invulnerableAt })
            world.Events.Add(OnTheJudgmentsClock(start, invulnerableAt), () => PressesItsInvulnerability(invulnerable));
        world.Events.Add(OnTheJudgmentsClock(start, duty.ProvokesAt), () => Provokes(duty.Provokes));
        if (duty is { HolderStepsBackAt: { } stepsBack, BackTo: { } backTo })
            ai.Move(OnTheJudgmentsClock(start, stepsBack), () => Spots((duty.Holds, backTo)), TheBustersJitter);
    }

    private void AnAlmightyJudgment(float at, int firstWave)
    {
        var (first, second) = TheJudgmentsSquares(firstWave);
        ai.Move(at + AJudgmentsSquareIsTakenAfterItsBar, () => Spots(PerRole.All.Select(seat => (seat, second)).ToArray()), AJudgmentsSquareJitter);
        ai.Move(at + P4Duration.AlmightyJudgmentGoesOff[0] + IntoTheFirstWavesSquareAfterItGoesOff,
            () => Spots(PerRole.All.Select(seat => (seat, first)).ToArray()), AJudgmentsSquareJitter);
        ai.Move(at + P4Duration.GraceAfterAJudgment + TeaP4Actions.IrresistibleGrace.ResolvesAfter() + BackToTheUptimeAfterTheGrace,
            EveryoneOnTheUptimeLayout);
    }

    internal static (Vector2 First, Vector2 Second) TheJudgmentsSquares(int firstWave)
    {
        var firsts = TeaP4Judgment.Squares(firstWave).ToList();
        var seconds = TeaP4Judgment.Squares((firstWave + 1) % 3).ToList();
        return firsts
            .SelectMany(first => seconds.Where(second => Vector2.Distance(first, second) <= P4Geometry.AlmightyJudgmentCell + 0.01f)
                .Select(second => (First: first, Second: second)))
            .OrderBy(pair => Vector2.Distance(pair.First, TheJudgmentsHome) + Vector2.Distance(pair.Second, TheJudgmentsHome))
            .First();
    }

    private void PressesItsInvulnerability(PartyRole seat)
    {
        if (!NobodyPressesFor(seat) || world.Party.Get(seat) is not { } member || !member.IsAlive()) return;
        fight.Presses.Invulnerability(member);
    }

    private void Provokes(PartyRole seat)
    {
        if (!NobodyPressesFor(seat) || world.Party.Get(seat) is not { } member || !member.IsAlive() || fight.Alexander.Enemy is not { } alexander) return;
        fight.Presses.Provoke(member, alexander);
    }

    private static float OnTheJudgmentsClock(float start, float onTheFightsClock)
        => start + onTheFightsClock - TeaP4PerfectAlexanderParts.FightClock(Judgment);
}
