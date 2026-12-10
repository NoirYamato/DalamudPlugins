using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The Final Word part as a whole, played with no strat (TeaP4PerfectAlexanderStage, whose header has the timeline):
// everyone is put where the fight asks, and a test moves one seat into one mistake. By the stage's default deal MT is the
// light beacon with OT, H1 and H2 its followers, and M1 the dark beacon with M2, R1 and R2.
public class TeaP4FinalWordScenarioTests
{
    private static readonly Stage TheStage = new();

    private const float FirstOrderResolves = 23.27f;
    private const float SecondOrderResolves = 34.42f;
    private const float PushStarts = 27.85f;
    private const float PushEnds = 31.85f;
    private const float DarkStruck = 31.57f;
    private const float FirstReprobation = 46.7f;
    private const float SecondReprobation = 52.87f;
    private const float TheTimelineEnds = 58.84f;

    [Test]
    public void EveryoneWhereTheFightAsksSurvivesAndTheRunEndsASecondAfterThePartsLastLine()
    {
        var run = TheStage.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(59.74f, 59.94f), "the run ends by itself, a second after the timeline's end");
    }

    [Test]
    public void EveryDealingSurvivesEitherOrderAndEitherOpticalSightFirst(
        [Range(0, 7)] int rotation, [Values] TeaP4Order first, [Values] TeaP4OpticalSightKind sight)
    {
        var run = new Stage { Dealing = Stage.Rotation(rotation), FirstOrder = first, FirstOpticalSight = sight }.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
    }

    // -- The casts --

    [TestCase(TeaP4Order.Motion, TeaP4OpticalSightKind.Spread)]
    [TestCase(TeaP4Order.Stillness, TeaP4OpticalSightKind.Stack)]
    public void EachCastComesAtItsTimeFromItsCasterWithItsBar(TeaP4Order firstOrder, TeaP4OpticalSightKind firstSight)
    {
        var stage = new Stage { FirstOrder = firstOrder, FirstOpticalSight = firstSight };
        var watch = new Scenario.Watch();
        var ordained = new List<(PartyRole Seat, bool On, bool Hidden, bool FinalWordGone)>();
        Vector2 beforeThePush = default, afterThePush = default;
        var pushEndsAt = float.NaN;
        var run = stage.Run(MainTank, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(26.95f))
                foreach (var seat in PerRole.All)
                {
                    var member = p.Member(seat)!;
                    var status = member.ActiveStatuses.SingleOrDefault(s => s.StatusId is >= P4StatusId.ContactProhibitionOrdained and <= P4StatusId.EscapeDetectionOrdained);
                    ordained.Add((seat, status?.StatusId == Ordained(stage.RoleOf(seat)), status?.Hidden ?? false, !member.HasStatus(FinalWordOf(stage.RoleOf(seat)))));
                }
            if (p.Crossed(PushStarts - 0.05f)) beforeThePush = Stage.Flat(p.Member(OffTank)!.Position);
            if (p.Crossed(PushEnds + 0.05f))
            {
                afterThePush = Stage.Flat(p.Member(OffTank)!.Position);
                pushEndsAt = Stage.Fight(p).March.PushEndsAt;
            }
        });

        Assert.That(run.Passed, run.ToString);
        var alexander = watch.Spawned(P4ActorId.PerfectAlexanderBase).Single();
        var helpers = watch.Spawned(TeaReplayData.DutyInitData.HelperPool.BNpcBaseId);
        var (firstOrderId, secondOrderId) = firstOrder == TeaP4Order.Motion
            ? (P4ActionId.OrdainedMotion, P4ActionId.OrdainedStillness)
            : (P4ActionId.OrdainedStillness, P4ActionId.OrdainedMotion);
        var (firstKept, secondKept) = firstOrder == TeaP4Order.Motion
            ? (P4ActionId.OrdainedMotionKept, P4ActionId.OrdainedStillnessKept)
            : (P4ActionId.OrdainedStillnessKept, P4ActionId.OrdainedMotionKept);
        var (firstSightId, secondSightId) = firstSight == TeaP4OpticalSightKind.Spread
            ? (P4ActionId.OpticalSightSpread, P4ActionId.OpticalSightStack)
            : (P4ActionId.OpticalSightStack, P4ActionId.OpticalSightSpread);
        Assert.Multiple(() =>
        {
            Assert.That(watch.Targets(P4ActorId.PerfectAlexanderBase).First(), Is.EqualTo((2.0f, MainTank)).Using<(float, PartyRole)>(TimeAndSeat),
                "he takes the main tank as he turns targetable");
            Assert.That(watch.EnemyListed(alexander), Is.InRange(2.0f, 2.5f), "and joins the enemy list");

            AssertBars(watch.Bars(P4ActionId.FinalWord), [(12.1f, alexander, 3.7f)], "The Final Word");
            foreach (var seat in PerRole.All)
                Assert.That(watch.Gained(seat, FinalWordOf(stage.RoleOf(seat))), Is.EqualTo(new[] { (16.9f, P4Duration.FinalWordStatusesLast) })
                    .Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.1f), $"{seat}'s Final Word status");

            AssertBars(watch.Bars(firstOrderId), [(19.29f, alexander, 3.7f)], "the first order");
            AssertBars(watch.Bars(secondOrderId), [(30.46f, alexander, 3.7f)], "the second order");
            AssertFromHelpers(watch, helpers, alexander, watch.Sent("ability", firstKept), [FirstOrderResolves], [MainTank], "the first order kept");
            AssertFromHelpers(watch, helpers, alexander, watch.Sent("ability", secondKept), [SecondOrderResolves], [MainTank], "the second order kept");
            Assert.That(watch.Sent("ability", P4ActionId.OrdainedMotionFailed, P4ActionId.OrdainedStillnessFailed), Is.Empty, "neither failed");

            Assert.That(ordained, Has.All.Matches<(PartyRole Seat, bool On, bool Hidden, bool FinalWordGone)>(o => o.On && !o.Hidden && o.FinalWordGone),
                "each seat's Ordained status on by 26.95, shown, its Final Word status gone");
            foreach (var seat in PerRole.All)
                Assert.That(watch.Gained(seat, Ordained(stage.RoleOf(seat))), Is.EqualTo(new[] { (26.85f, P4Duration.MarchStandstill + P4Duration.MarchPush) })
                    .Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.1f), $"{seat}'s Ordained status in its client's list");
            Assert.That(beforeThePush, Is.EqualTo(Stage.TheKnot).Using<Vector2>(Near(0.05f)), "a follower stands still to the push");
            Assert.That(afterThePush, Is.EqualTo(Stage.WhereTheMarchEnds).Using<Vector2>(Near(0.1f)), "and is pushed 20 y by its end");
            Assert.That(pushEndsAt, Is.EqualTo(PushEnds).Within(0.01f));

            var spreadMarkersAt = firstSight == TeaP4OpticalSightKind.Spread ? 41.6f : 47.77f;
            var stackMarkersAt = firstSight == TeaP4OpticalSightKind.Spread ? 47.77f : 41.6f;
            var markers = PerRole.All.Select(seat => (spreadMarkersAt, seat, P4LockonId.Spread))
                .Concat(new[] { MainTank, OffTank }.Select(seat => (stackMarkersAt, seat, P4LockonId.Stack)));
            Assert.That(Markers(watch), Is.EquivalentTo(markers).Using<(float, PartyRole, uint)>(
                (a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2 && a.Item3 == b.Item3), "the head markers");
            AssertBars(watch.Bars(firstSightId), [(41.6f, alexander, 2.7f)], "the first Optical Sight");
            AssertBars(watch.Bars(secondSightId), [(47.77f, alexander, 2.7f)], "the second Optical Sight");
            var spreads = watch.Sent("ability", P4ActionId.IndividualReprobation);
            var stacks = watch.Sent("ability", P4ActionId.CollectiveReprobation);
            var (spreadAt, stackAt) = firstSight == TeaP4OpticalSightKind.Spread ? (FirstReprobation, SecondReprobation) : (SecondReprobation, FirstReprobation);
            Assert.That(spreads.Select(s => s.At), Is.EqualTo(Enumerable.Repeat(spreadAt, 8)).Within(0.05f), "eight spreads");
            Assert.That(spreads.SelectMany(s => s.Hits).Distinct(), Is.EquivalentTo(PerRole.All), "one on each seat");
            Assert.That(stacks.Select(s => s.At), Is.EqualTo(Enumerable.Repeat(stackAt, 2)).Within(0.05f), "two stacks");
            Assert.That(spreads.Concat(stacks).Select(s => s.Actor), Is.All.AnyOf(helpers.ToArray()), "from helpers");
            foreach (var seat in PerRole.All)
                Assert.That(watch.Gained(seat, P4StatusId.MagicVulnerabilityUp), Is.EqualTo(new[] { (FirstReprobation, P4Duration.ReprobationVulnerability), (SecondReprobation, P4Duration.ReprobationVulnerability) })
                    .Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.1f), $"{seat}'s Magic Vulnerability Up from each Reprobation");

            Assert.That(watch.Sent("ability", P4ActionId.AheadOfAFateProjection).Select(s => (s.At, s.Actor)), Is.EqualTo(new[] { (58.02f, alexander) })
                .Using<(float, string)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2), "his ability on his own spot before Fate Projection alpha");
        });
    }

    // -- The march --

    // OT, a light follower, is put on the north-south line at 25.0, its beacon 20.9 or 21.1 y north of it: within 21 y it
    // dies as the push brings it within a yalm of its beacon.
    [TestCase(3.0f, true)]
    [TestCase(3.2f, false)]
    public void ALightFollowerStartedWithin21YalmsOfItsBeaconMarchesIntoItAndDies(float z, bool dies)
    {
        var run = TheStage.Run(MainTank, takeovers: new Takeover(25f, new Vector2(0f, z), Bot: OffTank));

        if (dies) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, OffTank, P4ActionId.DivineRetributionLight, PushStarts + TeaP4FinalWordTests.TouchesAfter(17.9f + z), TeaP4March.TouchedItsLightBeacon);
        else Assert.That(run.Passed, run.ToString);
    }

    // M2, a dark follower, is put 4.25 or 4.05 y north of its beacon at 25.0.
    [TestCase(8.65f, true)]
    [TestCase(8.85f, false)]
    public void ADarkFollowerFartherThanItsReachFromItsBeaconAsTheMarchIsOrdainedIsStruck(float z, bool dies)
    {
        var run = TheStage.Run(MainTank, takeovers: new Takeover(25f, new Vector2(0f, z), Bot: MeleeDpsB));

        if (dies) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsB, P4ActionId.DivineRetributionDark, DarkStruck, TeaP4March.TooFarFromItsDarkBeacon);
        else Assert.That(run.Passed, run.ToString);
    }

    // M2 is put 1.5 y south of its beacon at 25.0: pushed 20 y away from it, south, it leaves the arena during the push,
    // and the march's verdict does not kill it again.
    [Test]
    public void ADarkFollowerSouthOfItsBeaconIsMarchedPastTheRim()
    {
        var run = TheStage.Run(MainTank, takeovers: new Takeover(25f, Stage.DarkBeaconsSpot + new Vector2(0f, 1.5f), Bot: MeleeDpsB));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths[0].Role, Is.EqualTo(MeleeDpsB));
            Assert.That(run.Deaths[0].Time, Is.InRange(PushStarts, PushEnds), run.ToString);
            Assert.That(TeaP4OrdainedTests.Reason(run.Deaths[0].Cause), Is.EqualTo(TeaZone.WentPastTheRim));
        });
    }

    // -- The orders --

    // The player, MT, the light beacon, stops following the stage at 22.0 and stands still on its spot under Motion: it
    // dies of the order, and its three followers with it.
    [Test]
    public void TheLightBeaconStandingStillUnderMotionTakesItsFollowersWithIt()
    {
        var run = TheStage.Run(MainTank, takeovers: new Takeover(22f, null));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EquivalentTo(new[]
        {
            (MainTank, (uint?)P4ActionId.OrdainedMotionFailed, FirstOrderResolves, TeaP4Ordained.StoodStillUnderMotion),
            (OffTank, (uint?)P4ActionId.DivineRetributionLight, FirstOrderResolves, TeaP4March.ItsBeaconFell),
            (RegenHealer, (uint?)P4ActionId.DivineRetributionLight, FirstOrderResolves, TeaP4March.ItsBeaconFell),
            (ShieldHealer, (uint?)P4ActionId.DivineRetributionLight, FirstOrderResolves, TeaP4March.ItsBeaconFell),
        }).Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // The player, M1, the dark beacon, holds its movement key under Stillness from 22.5.
    [Test]
    public void TheDarkBeaconMovingUnderStillnessTakesItsFollowersWithIt()
    {
        var run = new Stage { FirstOrder = TeaP4Order.Stillness }.Run(MeleeDpsA, probe: p =>
        {
            if (p.Crossed(22.5f)) p.HoldMovementInput();
        }, takeovers: new Takeover(22f, null));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EquivalentTo(new[]
        {
            (MeleeDpsA, (uint?)P4ActionId.OrdainedStillnessFailed, FirstOrderResolves, TeaP4Ordained.MovedUnderStillness),
            (MeleeDpsB, (uint?)P4ActionId.DivineRetributionDark, FirstOrderResolves, TeaP4March.ItsBeaconFell),
            (PhysRangedDps, (uint?)P4ActionId.DivineRetributionDark, FirstOrderResolves, TeaP4March.ItsBeaconFell),
            (CasterDps, (uint?)P4ActionId.DivineRetributionDark, FirstOrderResolves, TeaP4March.ItsBeaconFell),
        }).Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // Stillness, then Motion: the player, H1, a follower, stops following the stage after the march and stands still.
    [Test]
    public void AFollowerStandingStillUnderTheSecondOrderDiesAlone()
    {
        var run = new Stage { FirstOrder = TeaP4Order.Stillness }.Run(RegenHealer, takeovers: new Takeover(32f, null));

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, RegenHealer, P4ActionId.OrdainedMotionFailed, SecondOrderResolves, TeaP4Ordained.StoodStillUnderMotion);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // -- Optical Sight --

    // H1 steps 1.5 y toward R1 at 42.5, 5.6 y from it.
    [Test]
    public void TwoSpreadsWithinSixYalmsKillBoth()
    {
        var h1 = Stage.SpreadSpots[RegenHealer];
        var r1 = Stage.SpreadSpots[PhysRangedDps];
        var run = TheStage.Run(MainTank, takeovers: new Takeover(42.5f, h1 + 1.5f * Vector2.Normalize(r1 - h1), Bot: RegenHealer));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EquivalentTo(new[]
        {
            (RegenHealer, (uint?)P4ActionId.IndividualReprobation, FirstReprobation, TeaP4OpticalSight.InAnotherSpread),
            (PhysRangedDps, (uint?)P4ActionId.IndividualReprobation, FirstReprobation, TeaP4OpticalSight.InAnotherSpread),
        }).Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    private static readonly Stage StackFirst = new() { FirstOpticalSight = TeaP4OpticalSightKind.Stack };

    // MT, marked, and H2 leave the north stack together at 42.5.
    [Test]
    public void AStackOfTwoKillsBoth()
    {
        var run = StackFirst.Run(PhysRangedDps, takeovers: [new Takeover(42.5f, new Vector2(-6f, -12f), Bot: MainTank), new Takeover(42.5f, new Vector2(-6f, -11f), Bot: ShieldHealer)]);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EquivalentTo(new[]
        {
            (MainTank, (uint?)P4ActionId.CollectiveReprobation, FirstReprobation, TeaP4OpticalSight.TooFewInAStack),
            (ShieldHealer, (uint?)P4ActionId.CollectiveReprobation, FirstReprobation, TeaP4OpticalSight.TooFewInAStack),
        }).Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    [Test]
    public void AStackTakenAloneWipesEveryone()
    {
        var run = StackFirst.Run(PhysRangedDps, takeovers: new Takeover(42.5f, new Vector2(-12f, 0f), Bot: MainTank));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EquivalentTo(PerRole.All.Select(seat => (seat, (uint?)P4ActionId.Faithlessness, FirstReprobation, TeaP4OpticalSight.AStackTakenAlone)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // MT, marked, takes its stack onto OT's: the five there stand in both.
    [Test]
    public void EveryoneInBothStacksDies()
    {
        var run = StackFirst.Run(PhysRangedDps, takeovers: new Takeover(42.5f, Stage.StackSpots[OffTank], Bot: MainTank));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EquivalentTo(new[] { MainTank, OffTank, RegenHealer, MeleeDpsB, PhysRangedDps }
                .Select(seat => (seat, (uint?)P4ActionId.CollectiveReprobation, FirstReprobation, TeaP4OpticalSight.InBothStacks)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // -- The end --

    // Played on past its end, the stage's seats left where they are: H1 and R1 are put 3 y apart at 59.2 for a spread the
    // test calls at 59.7, the player stands still for a Motion it calls at 60.2, and M2 is put past the rim at 61.0. A
    // death freezes the run's clock 5 s on, so the run is stopped 6 s after it.
    [Test]
    public void NothingDecidesOnceTheTimelineHasEnded()
    {
        bool playedBefore = false, playedAfter = true;
        (Vector3 Position, float Rotation, SimCharacter? Target) atTheEnd = default, later = default;
        var framesOn = 0;
        IReadOnlyList<Dictionary<string, string>> rows = [];
        string? alexander = null;
        var run = TheStage.Run(MainTank, stopAt: 80f, runOn: true, probe: p =>
        {
            var fight = Stage.Fight(p);
            rows = p.Fake.Timeline.Rows;
            alexander ??= Watch(p).Spawned(P4ActorId.PerfectAlexanderBase).Single();
            if (p.Crossed(TheTimelineEnds - 0.1f)) playedBefore = fight.Played;
            if (p.Crossed(TheTimelineEnds + 0.05f))
            {
                playedAfter = fight.Played;
                atTheEnd = (fight.Alexander.Enemy!.Position, fight.Alexander.Enemy.Rotation, fight.Alexander.Target);
            }
            PutAfterTheEnd(p, fight);
            if (p.Crossed(61f)) Scenario.Put(p, MeleeDpsB, 0f, 21f);
            if (p.Time >= 61f) later = (fight.Alexander.Enemy!.Position, fight.Alexander.Enemy.Rotation, fight.Alexander.Target);
            if (p.Time >= 61f && ++framesOn >= 360) p.Stop();
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var after = rows.Where(row => Float(row["t"]) > TheTimelineEnds).ToList();
        Assert.Multiple(() =>
        {
            Assert.That((playedBefore, playedAfter), Is.EqualTo((true, false)), "the fight plays until the timeline's end");
            Assert.That(run.Deaths.Select(death => (death.Role, death.Time)), Is.EqualTo(new[] { (MeleeDpsB, 61f) })
                .Using<(PartyRole, float)>((a, b) => a.Item1 == b.Item1 && MathF.Abs(a.Item2 - b.Item2) < 0.1f), run.ToString);
            Assert.That(TeaP4OrdainedTests.Reason(run.Deaths[0].Cause), Is.EqualTo(TeaZone.WentPastTheRim));
            Assert.That(after.Where(row => row["kind"] is "cast" or "ability" && (row["actor"] == alexander || P4Casts.Contains(row["id"]))), Is.Empty,
                "nothing is cast from the timeline's end");
            Assert.That(Vector3.Distance(later.Position, atTheEnd.Position), Is.LessThan(0.01f), "he does not move");
            Assert.That(MathF.Abs(TeaP1LivingLiquidScenarioTests.Turn(later.Rotation, atTheEnd.Rotation)), Is.LessThan(0.01f), "nor turn");
            Assert.That(later.Target, Is.SameAs(atTheEnd.Target), "and keeps his target");
        });
    }

    [Test]
    public void UnderGodmodeNothingIsReportedOnceTheTimelineHasEnded()
    {
        IReadOnlyList<string> chat = [];
        var countAtTheEnd = -1;
        var run = new Stage { GodMode = true }.Run(MainTank, stopAt: 67f, runOn: true, probe: p =>
        {
            PutAfterTheEnd(p, Stage.Fight(p));
            if (p.Crossed(TheTimelineEnds)) countAtTheEnd = p.Chat.Count(line => line.Contains(" died: "));
            chat = p.Chat.ToList();
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(countAtTheEnd, Is.Zero);
        Assert.That(chat.Count(line => line.Contains(" died: ")), Is.Zero, () => string.Join(Environment.NewLine, chat));
    }

    private static void PutAfterTheEnd(ScenarioProbe p, TeaP4PerfectAlexander fight)
    {
        if (p.Crossed(58.94f))
        {
            fight.OpticalSight.Spread(59.7f);
            fight.Ordained.Resolve(60.2f, TeaP4Order.Motion);
        }
        if (p.Crossed(59.2f))
        {
            Scenario.Put(p, RegenHealer, 0f, 0f);
            Scenario.Put(p, PhysRangedDps, 3f, 0f);
        }
    }

    // -- Helpers --

    private static readonly string[] P4Casts = new[]
    {
        P4ActionId.IndividualReprobation, P4ActionId.CollectiveReprobation, P4ActionId.Faithlessness, P4ActionId.OrdainedMotionKept,
        P4ActionId.OrdainedStillnessKept, P4ActionId.OrdainedMotionFailed, P4ActionId.OrdainedStillnessFailed,
        P4ActionId.DivineRetributionLight, P4ActionId.DivineRetributionDark,
    }.Select(id => id.ToString(CultureInfo.InvariantCulture)).ToArray();

    private static Scenario.Watch Watch(ScenarioProbe p)
    {
        var watch = new Scenario.Watch();
        watch.See(p);
        return watch;
    }

    private static IEnumerable<(float At, PartyRole Seat, uint Lockon)> Markers(Scenario.Watch watch)
        => PerRole.All.SelectMany(seat => watch.ActorControls(watch.ActorOf(seat), 0x22).Select(row => (row.At, seat, Convert.ToUInt32(row.Argument, 16))));

    private static void AssertBars(IReadOnlyList<(float At, string Actor, float Bar)> bars, (float At, string Actor, float Bar)[] expected, string what)
        => Assert.That(bars, Is.EqualTo(expected).Using<(float, string, float)>(
            (a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2 && MathF.Abs(a.Item3 - b.Item3) < 0.05f), what);

    private static void AssertFromHelpers(Scenario.Watch watch, IReadOnlyList<string> helpers, string alexander,
        IReadOnlyList<TeaP2BjccScenarioTests.Sent> sent, float[] at, PartyRole[] targets, string what)
    {
        Assert.That(sent.Select(s => s.At), Is.EqualTo(at).Within(0.05f), what);
        Assert.That(sent.Select(s => s.Hits.Single()), Is.EqualTo(targets), $"{what}, at the player");
        Assert.That(sent.Select(s => s.Actor), Is.All.AnyOf(helpers.ToArray()), $"{what}, from a helper");
        Assert.That(sent.Select(s => watch.ShownFor(s.Actor, s.At)), Is.All.EqualTo((P4ActorId.PerfectAlexanderName, Scenario.Watch.EntityId(alexander))),
            $"{what}, under his name");
    }

    private static IEnumerable<(PartyRole Seat, uint? ActionId, float At, string Reason)> Deaths(ScenarioRun run)
        => run.Deaths.Select(death => (death.Role, death.ActionId, death.Time, TeaP4OrdainedTests.Reason(death.Cause)));

    private static bool SameDeath((PartyRole, uint?, float, string) a, (PartyRole, uint?, float, string) b)
        => a.Item1 == b.Item1 && a.Item2 == b.Item2 && MathF.Abs(a.Item3 - b.Item3) < 0.1f && a.Item4 == b.Item4;

    private static bool TimeAndSeat((float At, PartyRole Seat) a, (float At, PartyRole Seat) b) => MathF.Abs(a.At - b.At) < 0.05f && a.Seat == b.Seat;

    private static Func<Vector2, Vector2, bool> Near(float within) => (a, b) => Vector2.Distance(a, b) < within;

    private static float Float(string value) => float.Parse(value, CultureInfo.InvariantCulture);

    private static ushort FinalWordOf(TeaP4MarchRole role) => (role.Colour, role.Beacon) switch
    {
        (TeaP4Colour.Light, false) => P4StatusId.ContactProhibition,
        (TeaP4Colour.Light, true) => P4StatusId.ContactRegulation,
        (TeaP4Colour.Dark, false) => P4StatusId.EscapeProhibition,
        _ => P4StatusId.EscapeDetection,
    };

    private static ushort Ordained(TeaP4MarchRole role) => (role.Colour, role.Beacon) switch
    {
        (TeaP4Colour.Light, false) => P4StatusId.ContactProhibitionOrdained,
        (TeaP4Colour.Light, true) => P4StatusId.ContactRegulationOrdained,
        (TeaP4Colour.Dark, false) => P4StatusId.EscapeProhibitionOrdained,
        _ => P4StatusId.EscapeDetectionOrdained,
    };
}
