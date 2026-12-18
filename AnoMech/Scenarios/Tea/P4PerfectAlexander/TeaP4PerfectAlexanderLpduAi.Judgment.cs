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
    private const float TemporalPrisonsBarOnThePrisonsClock = 10.14f;
    private const float IntoItsJailAfterItLights = 0.5f;
    private const float AJailsJitter = 0.15f;
    // The party reads the first wave off its telegraph and walks to its start this long after that telegraph shows.
    private const float AJudgmentsStartIsTakenAfterTheFirstTelegraph = 1.5f;

    // The box: the middle, east, south and south-east squares. Each Judgment's first wave holds one of them beside one of
    // its third wave's, so the party starts on that third-wave square and steps onto the first-wave one once it has gone
    // off (the 3-to-1 dodge), never diagonally: south-east to south, south to the middle, or east to south-east.
    private static readonly Vector2[] TheJudgmentsBox =
        [.. new[] { (2, 2), (3, 2), (2, 3), (3, 3) }.Select(P4Geometry.AlmightyJudgmentCellAt)];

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
        var (first, start) = TheJudgmentsSquares(firstWave);
        ai.Move(at + P4Duration.AlmightyJudgmentTelegraphs[0] + AJudgmentsStartIsTakenAfterTheFirstTelegraph,
            () => Spots(PerRole.All.Select(seat => (seat, start)).ToArray()), AJudgmentsSquareJitter);
        ai.Move(at + P4Duration.AlmightyJudgmentGoesOff[0] + IntoTheFirstWavesSquareAfterItGoesOff,
            () => Spots(PerRole.All.Select(seat => (seat, first)).ToArray()), AJudgmentsSquareJitter);
        ai.Move(at + P4Duration.GraceAfterAJudgment + TeaP4Actions.IrresistibleGrace.ResolvesAfter() + BackToTheUptimeAfterTheGrace,
            EveryoneOnTheUptimeLayout);
    }

    // The box's first-wave square and the third-wave square beside it that the party starts on.
    internal static (Vector2 First, Vector2 Start) TheJudgmentsSquares(int firstWave)
    {
        var firsts = TeaP4Judgment.Squares(firstWave).Where(InTheBox).ToList();
        var thirds = TeaP4Judgment.Squares((firstWave + 2) % 3).Where(InTheBox).ToList();
        return firsts
            .SelectMany(first => thirds.Where(third => Vector2.Distance(first, third) <= P4Geometry.AlmightyJudgmentCell + 0.01f)
                .Select(third => (First: first, Start: third)))
            .Single();
    }

    private static bool InTheBox(Vector2 square) => TheJudgmentsBox.Any(box => Vector2.Distance(box, square) < 0.01f);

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

    private void EachIntoItsJailAsItLights(float start)
    {
        var prison = start + TemporalPrisonsBarOnThePrisonsClock;
        for (var jail = 0; jail < P4Geometry.JailSpots.Length; jail++)
        {
            var seat = TeaP4PerfectAlexanderPlan.JailOrder[jail];
            var spot = P4Geometry.JailSpots[jail];
            ai.Move(prison + P4Duration.FirstJailLightsAfterThePrison + jail * P4Duration.JailsEvery + IntoItsJailAfterItLights,
                () => Spots((seat, spot)), AJailsJitter);
        }
    }

    private static float OnTheJudgmentsClock(float start, float onTheFightsClock)
        => start + onTheFightsClock - TeaP4PerfectAlexanderParts.FightClock(Judgment);
}
