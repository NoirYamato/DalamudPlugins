using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePlan;
using static AnoMech.Scenarios.Tea.TeaP3Constants;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;
using Watch = AnoMech.Tests.TeaP2BjccScenarioTests.Watch;

namespace AnoMech.Tests;

// The LPDU strat through Judgment, from a start there: the main tank takes him back for Mega Holy, everyone stacks by
// Cruise Chaser, by Brute Justice once Cruise Chaser has fallen and under him once both have, and the main tank's limit
// break 3 carries the party through the last blow. A human on a tank's job in the main tank's seat presses its own; on
// another job the run presses for its seat, at the bot's time, as it does with bots alone.
public class TeaP3AlexanderPrimeJudgmentLpduAiTests
{
    private const int Lpdu = 0;
    private const float TheLastBlow = 119.81f;
    private const float TheMainTanksLimitBreak3 = 115.0f;
    private const float AtMost = 0.35f;

    private static readonly (float At, Vector2 Centre, string Name)[] Stacks =
    [
        (50.0f, AddStackByCruiseChaser, "by Cruise Chaser"),
        (65.0f, AddStackByBruteJustice, "by Brute Justice"),
        (100.0f, AddStackUnderHim, "under him"),
    ];

    [Test]
    public void BotsAloneTakeEachStackAndTheMainTanksLimitBreak3([Range(0, 7)] int roll)
    {
        var watch = new Watch();
        PartyRole? hisTargetForMegaHoly = null;
        var farthest = new float[Stacks.Length];
        var run = Run(8_100 + roll, (PartyRole)roll, p =>
        {
            watch.See(p);
            if (p.Crossed(9.0f) && Stage.Fight(p).Alexander.Target is { } his) hisTargetForMegaHoly = SeatOf(p, his);
            for (var i = 0; i < Stacks.Length; i++)
                if (p.Crossed(Stacks[i].At))
                    farthest[i] = PerRole.All.Max(seat => Vector2.Distance(Flat(p.Member(seat)!.Position), AddStackSpot(seat, Stacks[i].Centre)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(hisTargetForMegaHoly, Is.EqualTo(MainTank), "his target for Mega Holy");
            for (var i = 0; i < Stacks.Length; i++) Assert.That(farthest[i], Is.LessThanOrEqualTo(AtMost), $"the stack {Stacks[i].Name}");
            var cover = P3PlayerActionId.TankLimitBreak3[LimitBreakOf(MainTank)];
            foreach (var seat in PerRole.All)
                Assert.That(watch.Gained(seat, cover).Select(gain => gain.At), Is.EqualTo(new[] { TheMainTanksLimitBreak3 }).Within(0.05f), seat.ToString());
        });
    }

    [Test]
    public void AHumanMainTankPressingItsOwnLimitBreak3LosesNobody()
    {
        var watch = new Watch();
        var run = Run(8_200, MainTank, p =>
        {
            watch.See(p);
            if (p.Crossed(113.5f)) Press(LimitBreakOf(MainTank));
        }, human: true);

        Assert.That(run.Passed, run.ToString);
        Assert.That(watch.Gained(RegenHealer, P3PlayerActionId.TankLimitBreak3[LimitBreakOf(MainTank)]).Select(gain => gain.At),
            Is.EqualTo(new[] { 113.5f }).Within(0.05f), "the human's own, and no other");
    }

    [Test]
    public void AHumanMainTankThatNeverPressesItsLimitBreak3LosesEveryone()
    {
        var run = Run(8_300, MainTank, _ => { }, human: true);

        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
        Assert.That(run.Deaths.Select(Why), Is.All.EqualTo(TeaP3DivineJudgment.NoTankLimitBreak3));
        Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(TheLastBlow + P3Duration.LastBlowDeathShowsAfter).Within(0.05f));
    }

    // Pressed 8 s or more before the last blow its cover runs out first, and the bot can't press again on a spent gauge.
    [Test]
    public void AHumanMainTankPressingTooEarlyLosesEveryone()
    {
        var run = Run(8_400, MainTank, p =>
        {
            if (p.Crossed(110.0f)) Press(LimitBreakOf(MainTank));
        }, human: true);

        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
        Assert.That(run.Deaths.Select(Why), Is.All.EqualTo(TeaP3DivineJudgment.NoTankLimitBreak3));
    }

    [Test]
    public void AHumanOnAnotherJobInTheMainTanksSeatHasTheRunPressForIt()
    {
        var watch = new Watch();
        var run = Run(8_500, MainTank, p =>
        {
            watch.See(p);
            if (p.Crossed(0.01f)) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)JobId.WhiteMage;
        }, human: true);

        Assert.That(run.Passed, run.ToString);
        Assert.That(watch.Gained(RegenHealer, P3PlayerActionId.TankLimitBreak3[LimitBreakOf(MainTank)]).Select(gain => gain.At),
            Is.EqualTo(new[] { TheMainTanksLimitBreak3 }).Within(0.05f), "the main tank's job's, at the bot's time");
    }

    // The gauge is spent on the first: the main tank's bot finds it empty and presses nothing.
    [Test]
    public void AHumanOffTankPressingItsLimitBreak3FirstLosesNobody()
    {
        var watch = new Watch();
        var run = Run(8_600, OffTank, p =>
        {
            watch.See(p);
            if (p.Crossed(113.0f)) Press(LimitBreakOf(OffTank));
        }, human: true);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(watch.Gained(RegenHealer, P3PlayerActionId.TankLimitBreak3[LimitBreakOf(OffTank)]).Select(gain => gain.At),
                Is.EqualTo(new[] { 113.0f }).Within(0.05f), "the off tank's");
            Assert.That(watch.Gained(RegenHealer, P3PlayerActionId.TankLimitBreak3[LimitBreakOf(MainTank)]), Is.Empty, "the main tank's bot's");
        });
    }

    private static ScenarioRun Run(int seed, PartyRole player, Action<ScenarioProbe> probe, bool human = false)
        => ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Lpdu, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = true,
            Overrides = o => ((TeaP3AlexanderPrimeStateOverrides)o).Parts = (Judgment, Judgment),
            Takeovers = human ? [new Takeover(0f, null)] : [],
            Probe = probe,
        });

    private static void Press(uint actionId)
        => ((FakeUserActions)Natives.UserActions).Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, actionId, 0));

    private static uint LimitBreakOf(PartyRole seat) => LimitBreakHandler.ActionId(PartyPresets.Standard[(int)seat].ClassJob, 3);

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    private static PartyRole SeatOf(ScenarioProbe p, SimCharacter member) => PerRole.All.Single(seat => ReferenceEquals(p.Member(seat), member));

    private static string Why(Death death) => death.Cause[(death.Cause.IndexOf('(') + 1)..^1];
}
