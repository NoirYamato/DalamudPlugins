using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.TeaP3Constants;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;
using Watch = AnoMech.Tests.TeaP2BjccScenarioTests.Watch;

namespace AnoMech.Tests;

// The Judgment part, played with no strat (TeaP3AlexanderPrimeStage, whose header has the timeline): Mega Holy, Summon
// Alexander's robots, his fall and Divine Judgment's last blow, which only a tank's limit break 3 carries the party
// through. The stage presses the main tank's at 78.37 unless a test says otherwise.
public class TeaP3AlexanderPrimeJudgmentTests
{
    private static readonly Stage AtJudgment = new() { First = Judgment, Last = Judgment };

    private static readonly float[] MegaHolies = [2.00f, 9.14f];
    private const float SummonAlexander = 19.65f;
    private const float HisWarpStarts = 26.64f;
    private const float TheAddPhaseLayout = 28.84f;
    private const float JStorm = 28.96f;
    private const float HeAndCruiseChaserTurnTargetable = 30.00f;
    private const float DivineJudgmentsBar = 30.09f;
    private const float BruteJusticeTurnsTargetable = 31.00f;
    private static readonly float[] JWaves = Enumerable.Range(0, 5).Select(k => 34.09f + 3.03f * k).ToArray();
    private const float CruiseChaserFalls = 42.59f;
    private const float BruteJusticeFalls = 48.49f;
    private const float HeFalls = 67.59f;
    private const float Success = 67.72f;
    private const float TheCountdown = 68.47f;
    private const float HeVanishes = 69.72f;
    private const float TheLastBlow = 83.18f;
    private const float ItsDeathsShowAfter = 0.18f;

    // -- Nobody dead --

    [Test]
    public void AJudgmentRunPlaysThePartWithNobodyDeadAndEndsASecondAfterTheLastBlow()
    {
        var run = AtJudgment.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(TheLastBlow + ItsDeathsShowAfter + 0.9f, TheLastBlow + ItsDeathsShowAfter + 1.1f), "a second after the last blow");
    }

    // -- The timeline --

    // A bar shows 0.3 s short of its cast.
    [Test]
    public void EachCastGoesOutOnTheFightsTimeline()
    {
        var watch = new Watch();
        var run = AtJudgment.Run(MainTank, probe: watch.See);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(watch.Bars(P3ActionId.MegaHoly).Select(bar => bar.At), Is.EqualTo(MegaHolies).Within(0.05f), "Mega Holy");
            Assert.That(watch.Bars(P3ActionId.SummonAlexander).Select(bar => (bar.At, bar.Bar)), Is.EqualTo(new[] { (SummonAlexander, 2.7f) }).Using<(float, float)>(Near), "Summon Alexander");
            Assert.That(watch.Sent("ability", P3ActionId.JStorm).Select(sent => sent.At), Is.EqualTo(new[] { JStorm }).Within(0.05f), "J Storm");
            Assert.That(watch.Bars(P3ActionId.DivineJudgment).Select(bar => (bar.At, bar.Bar)), Is.EqualTo(new[] { (DivineJudgmentsBar, 74.7f) }).Using<(float, float)>(Near), "Divine Judgment");
            Assert.That(watch.Bars(P3ActionId.EternalDarkness).Select(bar => (bar.At, bar.Bar)), Is.EqualTo(new[] { (DivineJudgmentsBar, 24.7f) }).Using<(float, float)>(Near), "Eternal Darkness");
            Assert.That(watch.Sent("ability", P3ActionId.JWave).Select(sent => sent.At), Is.EqualTo(JWaves).Within(0.05f), "the J Waves");
            Assert.That(watch.Sent("ability", P3ActionId.DivineJudgmentSuccess).Select(sent => sent.At), Is.EqualTo(new[] { Success }).Within(0.05f), "the success");
            Assert.That(watch.Bars(P3ActionId.DivineJudgmentCountdown).Select(bar => (bar.At, bar.Bar)), Is.EqualTo(new[] { (TheCountdown, 4.7f) }).Using<(float, float)>(Near), "the countdown");
            Assert.That(watch.Sent("ability", P3ActionId.DivineJudgmentsLastBlow).Select(sent => sent.At), Is.EqualTo(new[] { TheLastBlow }).Within(0.05f), "the last blow");
            Assert.That(watch.MapEffects().Where(effect => effect.At > 1f), Is.EqualTo(new[] { (HeAndCruiseChaserTurnTargetable, P3MapEffect.DivineJudgmentSlot, P3MapEffect.DivineJudgment) })
                .Using<(float At, byte Slot, uint Flags)>((a, b) => MathF.Abs(a.At - b.At) < 0.05f && a.Slot == b.Slot && a.Flags == b.Flags), "the floor");
        });

        static bool Near((float At, float Bar) a, (float At, float Bar) b) => MathF.Abs(a.At - b.At) < 0.05f && MathF.Abs(a.Bar - b.Bar) < 0.05f;
    }

    [Test]
    public void TheLinesAreSpokenOnTheFightsTimeline()
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = AtJudgment.Run(MainTank, probe: p => rows = p.Fake.Timeline.Rows);

        Assert.That(run.Passed, run.ToString);
        var lines = rows.Where(row => row["kind"] == "battle_talk").Select(row => (At: Float(row["t"]), Id: uint.Parse(row["id"]), Speaker: row["detail"].Split(' ')[0])).ToList();
        Assert.That(lines.Select(line => (line.Id, line.Speaker)), Is.EqualTo(new[]
        {
            (P3BattleTalkId.TimeOfJudgment, $"speaker={P3ActorId.AlexanderPrimeName}"),
            (P3BattleTalkId.ExecutingJudgment, $"speaker={P3ActorId.CountdownSpeaker}"),
            (P3BattleTalkId.FiveSeconds, $"speaker={P3ActorId.CountdownSpeaker}"),
            (P3BattleTalkId.FourSeconds, $"speaker={P3ActorId.CountdownSpeaker}"),
            (P3BattleTalkId.ThreeSeconds, $"speaker={P3ActorId.CountdownSpeaker}"),
            (P3BattleTalkId.TwoSeconds, $"speaker={P3ActorId.CountdownSpeaker}"),
            (P3BattleTalkId.OneSecond, $"speaker={P3ActorId.CountdownSpeaker}"),
        }));
        Assert.That(lines.Select(line => line.At), Is.EqualTo(new[] { 19.53f, TheCountdown, 73.41f, 74.42f, 75.32f, 76.41f, 77.34f }).Within(0.05f));
    }

    // -- The add phase --

    [Test]
    public void TheRobotsAndHeShowOnTheAddPhasesSpotsAndTurnTargetableInTurn()
    {
        var read = new Dictionary<float, (Vector2 Him, Vector2 BruteJustice, Vector2 CruiseChaser, bool HisUp, bool BruteJusticesUp, bool CruiseChasersUp, bool Invincible)>();
        var run = AtJudgment.Run(MainTank, stopAt: 32f, probe: p =>
        {
            var fight = Stage.Fight(p);
            foreach (var at in new[] { HisWarpStarts - 0.1f, HisWarpStarts + 0.1f, TheAddPhaseLayout + 0.05f, HeAndCruiseChaserTurnTargetable + 0.05f, BruteJusticeTurnsTargetable + 0.05f })
                if (p.Crossed(at))
                    read[at] = (Stage.Flat(fight.Alexander.Enemy!.Position), Stage.Flat(fight.BruteJustice.Enemy!.Position), Stage.Flat(fight.CruiseChaser.Enemy!.Position),
                        Up(fight.Alexander.Enemy), Up(fight.BruteJustice.Enemy), Up(fight.CruiseChaser.Enemy), fight.Alexander.Enemy.HasStatus(P3StatusId.Invincibility));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var up = read.OrderBy(pair => pair.Key).Select(pair => (pair.Value.HisUp, pair.Value.BruteJusticesUp, pair.Value.CruiseChasersUp)).ToList();
        Assert.That(up, Is.EqualTo(new[]
        {
            (true, false, false), (true, false, false), (false, false, false), (true, false, true), (true, true, true),
        }), "targetable and listed: he, Brute Justice, Cruise Chaser; he stays so through his warp's start");
        var layout = read[TheAddPhaseLayout + 0.05f];
        Assert.Multiple(() =>
        {
            Assert.That(read[HisWarpStarts - 0.1f].Him, Is.EqualTo(Vector2.Zero));
            Assert.That(layout.Him, Is.EqualTo(new Vector2(0f, -12f)));
            Assert.That(layout.BruteJustice, Is.EqualTo(new Vector2(-9f, 6f)));
            Assert.That(layout.CruiseChaser, Is.EqualTo(new Vector2(9f, 6f)));
            Assert.That(layout.Invincible, Is.True, "invincible from the layout on");
        });

        static bool Up(SimEnemy enemy) => enemy is { Targetable: true, InEnemyList: true };
    }

    // Both robots tethered to him from his bar on, each tether going with its robot; Cruise Chaser's Eternal Darkness cut
    // as he falls, and his invincibility with Brute Justice's fall.
    [Test]
    public void EachRobotFallsInTurnTakingItsTetherAndBruteJusticeHisInvincibility()
    {
        var read = new Dictionary<float, (int Tethers, bool CruiseChaserUp, bool CruiseChaserCasts, bool BruteJusticeUp, bool Invincible, bool BruteJusticesDamageUp)>();
        var run = AtJudgment.Run(MainTank, stopAt: 50f, probe: p =>
        {
            var fight = Stage.Fight(p);
            foreach (var at in new[] { DivineJudgmentsBar + 0.05f, CruiseChaserFalls + 0.05f, BruteJusticeFalls + 0.05f })
                if (p.Crossed(at))
                    read[at] = (
                        p.World.Children.OfType<SimTether>().Count(tether => tether.IsActive && tether.TetherId == P3TetherId.Plasmasphere && ReferenceEquals(tether.B, fight.Alexander.Enemy)),
                        fight.CruiseChaser.Enemy!.Targetable, fight.CruiseChaser.Enemy.IsCasting, fight.BruteJustice.Enemy!.Targetable,
                        fight.Alexander.Enemy!.HasStatus(P3StatusId.Invincibility), fight.BruteJustice.Enemy.HasStatus(P3StatusId.DamageUpStacking));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(read.OrderBy(pair => pair.Key).Select(pair => pair.Value), Is.EqualTo(new[]
        {
            (2, true, true, false, true, false),
            (1, false, false, true, true, true),
            (0, false, false, false, false, true),
        }));
    }

    // He falls with his bar cut, and from then on takes no Provoke; he warps out after the success.
    [Test]
    public void HeFallsWithHisBarCutAndWarpsOutAfterTheSuccess()
    {
        var read = new Dictionary<float, (bool Casting, bool Up, bool Fallen)>();
        var run = AtJudgment.Run(MainTank, stopAt: 70.5f, probe: p =>
        {
            var fight = Stage.Fight(p);
            foreach (var at in new[] { HeFalls - 0.05f, HeFalls + 0.05f, HeVanishes + 0.05f })
                if (p.Crossed(at)) read[at] = (fight.Alexander.Enemy!.IsCasting, fight.Alexander.Enemy is { Targetable: true, InEnemyList: true }, fight.Fallen);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(read.OrderBy(pair => pair.Key).Select(pair => pair.Value), Is.EqualTo(new[] { (true, true, false), (false, true, true), (false, false, true) }));
    }

    // -- The last blow --

    [Test]
    public void TheGaugeStandsFullFromThePartsStartAndThePressSpendsIt()
    {
        var bars = new List<int>();
        var secondPress = true;
        var run = AtJudgment.Run(MainTank, probe: p =>
        {
            if (p.Crossed(0.1f) || p.Crossed(78.27f) || p.Crossed(78.47f)) bars.Add(p.World.Party.LimitBreak.FilledBars);
            if (p.Crossed(79.37f)) secondPress = Stage.Scenario(p).Presses!.TankLimitBreak3(p.Member(OffTank)!);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(bars, Is.EqualTo(new[] { 3, 3, 0 }));
        Assert.That(secondPress, Is.False, "a second press finds the gauge spent");
    }

    // Everyone takes the main tank's limit break's status, for its 8 s.
    [Test]
    public void TheMainTanksLimitBreak3CoversEveryoneFor8Seconds()
    {
        var watch = new Watch();
        var run = AtJudgment.Run(MainTank, probe: watch.See);

        Assert.That(run.Passed, run.ToString);
        var status = P3PlayerActionId.TankLimitBreak3[LimitBreakOf(MainTank)];
        foreach (var seat in PerRole.All)
            Assert.That(watch.Gained(seat, status).Select(gain => (gain.At, gain.Seconds)), Is.EqualTo(new[] { (78.37f, 8f) })
                .Using<(float At, float Seconds)>((a, b) => MathF.Abs(a.At - b.At) < 0.05f && MathF.Abs(a.Seconds - b.Seconds) < 0.05f), seat.ToString());
    }

    [Test]
    public void WithNoTankLimitBreak3TheLastBlowKillsEveryone()
    {
        var run = new Stage { First = Judgment, Last = Judgment, TankLimitBreak3By = null }.Run(MainTank);

        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
        Assert.That(run.Deaths.Select(Why), Is.All.EqualTo(TeaP3DivineJudgment.NoTankLimitBreak3));
        Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(TheLastBlow + ItsDeathsShowAfter).Within(0.05f));
    }

    // Its status must have been up a second as the blow lands, and still be: pressed 8 s or more before it, it has run out.
    [TestCase(74.87f, TeaP3DivineJudgment.NoTankLimitBreak3)]
    [TestCase(82.67f, TeaP3DivineJudgment.TankLimitBreak3TooLate)]
    public void ALimitBreak3PressedOutsideItsWindowCarriesNobody(float pressedAt, string why)
    {
        var run = new Stage { First = Judgment, Last = Judgment, TankLimitBreak3At = pressedAt }.Run(MainTank);

        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
        Assert.That(run.Deaths.Select(Why), Is.All.EqualTo(why));
    }

    [TestCase(75.37f)]
    [TestCase(82.07f)]
    public void ALimitBreak3PressedJustInsideItsWindowCarriesEveryone(float pressedAt)
    {
        var run = new Stage { First = Judgment, Last = Judgment, TankLimitBreak3At = pressedAt }.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheOffTanksLimitBreak3CarriesEveryoneToo()
    {
        var run = new Stage { First = Judgment, Last = Judgment, TankLimitBreak3By = OffTank }.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
    }

    // With no limit break, a tank under its invulnerability lives through the blow and everyone else dies.
    [Test]
    public void ATankUnderItsInvulnerabilityLivesThroughTheLastBlowAlone()
    {
        var run = new Stage { First = Judgment, Last = Judgment, TankLimitBreak3By = null }.Run(OffTank, probe: p =>
        {
            if (p.Crossed(75.37f)) Stage.Scenario(p).Presses!.Invulnerability(p.Member(MainTank)!);
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All.Where(seat => seat != MainTank)), run.ToString);
    }

    // The human's own press, heard with "Resolve your own actions" on or off, for each tank job's limit break 3.
    [Test]
    public void AHumanTanksOwnLimitBreak3CarriesEveryone([Values(199u, 4240u, 4241u, 17105u)] uint limitBreak, [Values] bool userActions)
    {
        var watch = new Watch();
        var run = new Stage { First = Judgment, Last = Judgment, TankLimitBreak3By = null, UserActionsEnabled = userActions }.Run(MainTank, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(77.37f)) Press(limitBreak);
        }, takeovers: new Takeover(0f, null));

        Assert.That(run.Passed, run.ToString);
        Assert.That(watch.Gained(RegenHealer, P3PlayerActionId.TankLimitBreak3[limitBreak]).Select(gain => gain.At), Is.EqualTo(new[] { 77.37f }).Within(0.05f));
    }

    // A human's press empties the gauge as the sim's does, so a second press of either kind goes nowhere.
    [Test]
    public void AHumansPressSpendsTheGauge()
    {
        var bars = -1;
        var run = new Stage { First = Judgment, Last = Judgment, TankLimitBreak3By = null }.Run(MainTank, probe: p =>
        {
            if (p.Crossed(77.37f)) Press(4240);
            if (p.Crossed(77.47f)) bars = p.World.Party.LimitBreak.FilledBars;
        }, takeovers: new Takeover(0f, null));

        Assert.That(run.Passed, run.ToString);
        Assert.That(bars, Is.Zero);
    }

    private static void Press(uint actionId)
        => ((FakeUserActions)Natives.UserActions).Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, actionId, 0));

    private static uint LimitBreakOf(PartyRole seat)
        => Core.UserActions.LimitBreakHandler.ActionId(PartyPresets.Standard[(int)seat].ClassJob, 3);

    private static string Why(Death death) => death.Cause[(death.Cause.IndexOf('(') + 1)..^1];

    private static float Float(string value) => float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
