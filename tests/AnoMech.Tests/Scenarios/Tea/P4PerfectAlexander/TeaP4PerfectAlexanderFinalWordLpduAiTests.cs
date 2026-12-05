using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The strat's spots are the ones TeaP4PerfectAlexanderStage puts every seat on (its header has the timeline, on the run's
// clock t = P + 2.0), written from the toolbox's steps rather than from the strat's code (x east, z south). Where the strat
// differs from the stage: each bot sets off as its cue fires, the light followers stand on the knot within their 0.3 y
// jitter, everyone waits within 1.5 y of (0, -7.0), the spreads and the stacks hold their 0.15 y and 0.3 y jitters, and
// the uptime layout its 0.3 y; and from 24.25 to 25.5, every 0.25 s, the bot dark followers stand 3.3 y from a human dark
// beacon that has stood still more than 0.3 y and at most 3.5 y off its spot, toward where the march ends. With bots
// alone it never has to.
public class TeaP4PerfectAlexanderFinalWordLpduAiTests
{
    internal const int LpduStrat = 0;

    // A bot arrives exactly; the debug-driven player's seat stops up to a frame's step short, a sprinting one's 0.138 y.
    private const float Exactly = 0.01f;
    private const float AFramesStep = 0.15f;
    private const float TheKnotsJitter = 0.3f;
    private const float TheWaitsJitter = 1.5f;
    private const float ASpreadsJitter = 0.15f;
    private const float AStacksJitter = 0.3f;
    private const float TheUptimeJitter = 0.3f;

    // A dark follower a frame's step off its beacon's line ends its march about seven times that off the middle line.
    private const float ADarkMarchBesideThePlayersStep = 0.8f;

    private const float MotionsStep = 4.2f;
    private const float AFrame = 0.05f;

    private const float OnTheFinalWordSpotsAt = 21.0f;
    private const float OutUnderMotionAt = 23.65f;
    private const float BackUnderMotionAt = 24.57f;
    private const float BeforeThePushAt = 27.8f;
    private const float AfterThePushAt = 31.95f;
    private const float TheSecondOrderIsReadAt = 34.67f;
    private const float OnTheWaitAt = 41.5f;
    private const float TheFirstReprobationIsReadAt = 46.6f;
    private const float TheSecondReprobationIsReadAt = 52.77f;
    private const float OnTheUptimeLayoutAt = 58.79f;
    private const float TheTimelineEnds = 58.84f;

    internal static ScenarioRun Play(Stage stage, PartyRole player, int seed, Action<ScenarioProbe>? probe = null, float? stopAt = null,
        bool runOn = false, params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            RunUntilStopped = runOn,
            Takeovers = takeovers,
            Overrides = o => stage.Pin((TeaP4PerfectAlexanderStateOverrides)o),
            Probe = probe,
        });

    internal static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    internal static Vector2 At(ScenarioProbe p, PartyRole seat) => Stage.Flat(p.Member(seat)!.Position);

    // The AI's moves a run logged, in order: when it was cued, for which seat, and whether it was deferred.
    internal static List<(float At, string Seat, bool Deferred)> Moves(TraceLog trace)
        => trace.Lines
            .Select(line => (Line: line, Match: Regex.Match(line, @"\[AiManager\] Move@([\d.]+): (\w+)")))
            .Where(move => move.Match.Success)
            .Select(move => (float.Parse(move.Match.Groups[1].Value, CultureInfo.InvariantCulture), move.Match.Groups[2].Value, move.Line.Contains("leaving in")))
            .ToList();

    private static void Expect(List<string> problems, string what, PartyRole seat, Vector2 at, Vector2 spot, float within)
    {
        var off = Vector2.Distance(at, spot);
        if (off > within) problems.Add($"{what}: {seat} on ({F(at.X)}, {F(at.Y)}), {F(off)} y off ({F(spot.X)}, {F(spot.Y)}), more than {F(within)}");
    }

    private static float Within(PartyRole seat, PartyRole player, float jitter) => jitter + Exactly + (seat == player ? AFramesStep : 0f);

    private static PartyRole[] Followers(Stage stage, TeaP4Colour colour)
        => PerRole.All.Where(seat => stage.RoleOf(seat) is { Beacon: false } role && role.Colour == colour).ToArray();

    // Each seat the player's once in each kind, over the eight dealings.
    private static PartyRole PlayerFor(int rotation) => PerRole.All[2 * rotation % PerRole.All.Length];

    // -- The Final Word and the march --

    [Test]
    public void EverySeatTakesItsSpotsAndMarchesOnEveryDealing([Range(0, 7)] int rotation, [Values] TeaP4Order first)
    {
        var stage = new Stage { Dealing = Stage.Rotation(rotation), FirstOrder = first };
        var player = PlayerFor(rotation);
        var seed = Random.Shared.Next();
        var context = $"dealing {rotation}, {first} first, player {player}, seed {seed}";
        var problems = new List<string>();
        var onTheFinalWordSpots = new Dictionary<PartyRole, Vector2>();
        var beforeThePush = new Dictionary<PartyRole, Vector2>();
        var afterThePush = new Dictionary<PartyRole, Vector2>();
        var marches = new List<(float OrdainedAt, float PushEndsAt)>();
        var playerIsDark = stage.RoleOf(player).Colour == TeaP4Colour.Dark;
        TraceLog? trace = null;
        var read = 0;

        var run = Play(stage, player, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(OnTheFinalWordSpotsAt))
            {
                read++;
                foreach (var seat in PerRole.All)
                {
                    onTheFinalWordSpots[seat] = At(p, seat);
                    var jitter = stage.RoleOf(seat) is { Beacon: false, Colour: TeaP4Colour.Light } ? TheKnotsJitter : 0f;
                    Expect(problems, "on its Final Word spot", seat, At(p, seat), stage.FinalWordSpot(seat), Within(seat, player, jitter));
                }
            }
            if (first == TeaP4Order.Motion && p.Crossed(OutUnderMotionAt))
            {
                read++;
                foreach (var seat in PerRole.All)
                {
                    var aside = new Vector2(Stage.NorthGroup.Contains(seat) ? -MotionsStep : MotionsStep, 0f);
                    Expect(problems, "stepped aside under Motion", seat, At(p, seat), onTheFinalWordSpots[seat] + aside, Within(seat, player, 0f));
                }
            }
            if (first == TeaP4Order.Motion && p.Crossed(BackUnderMotionAt))
            {
                read++;
                foreach (var seat in PerRole.All)
                {
                    var jitter = stage.RoleOf(seat) is { Beacon: false, Colour: TeaP4Colour.Light } ? TheKnotsJitter : 0f;
                    Expect(problems, "back on its Final Word spot", seat, At(p, seat), stage.FinalWordSpot(seat), Within(seat, player, jitter));
                }
            }
            if (p.Crossed(BeforeThePushAt))
            {
                read++;
                foreach (var seat in PerRole.All) beforeThePush[seat] = At(p, seat);
            }
            if (p.Crossed(AfterThePushAt))
            {
                read++;
                foreach (var seat in PerRole.All) afterThePush[seat] = At(p, seat);
                marches.AddRange(Stage.Fight(p).March.Marches);
                TheMarch(stage, player, beforeThePush, afterThePush, problems);
            }
            if (p.Crossed(TheSecondOrderIsReadAt))
            {
                read++;
                TheSecondOrder(stage, first, p, afterThePush, problems);
            }
            if (p.Crossed(OnTheWaitAt))
            {
                read++;
                foreach (var seat in PerRole.All) Expect(problems, "on the wait", seat, At(p, seat), Stage.TheWait, Within(seat, player, TheWaitsJitter));
            }
            if (p.Crossed(TheFirstReprobationIsReadAt) || p.Crossed(TheSecondReprobationIsReadAt))
            {
                read++;
                OnTheOpticalSightSpots(p, stage, player, p.Time < TheSecondReprobationIsReadAt - 1f ? stage.FirstOpticalSight : Other(stage.FirstOpticalSight), problems);
            }
            if (p.Crossed(OnTheUptimeLayoutAt))
            {
                read++;
                foreach (var seat in PerRole.All) Expect(problems, "on the uptime layout", seat, At(p, seat), Stage.UptimeLayout[seat], Within(seat, player, TheUptimeJitter));
            }
        });

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        problems.AddRange(OrdersInAMarchsWindow(trace!, marches));
        Assert.That(problems, Is.Empty, context);
        Assert.That(marches, Has.Count.EqualTo(1), "one march");
        Assert.That(read, Is.EqualTo(first == TeaP4Order.Motion ? 10 : 8), "every cue was read");
        return;

        void TheMarch(Stage s, PartyRole p, Dictionary<PartyRole, Vector2> before, Dictionary<PartyRole, Vector2> after, List<string> found)
        {
            var lightBeacon = before[s.Seat(TeaP4Colour.Light, true)];
            var darkBeacon = before[s.Seat(TeaP4Colour.Dark, true)];
            foreach (var seat in PerRole.All.Where(seat => !s.RoleOf(seat).Beacon))
            {
                var light = s.RoleOf(seat).Colour == TeaP4Colour.Light;
                var way = light ? Vector2.Normalize(lightBeacon - before[seat]) : Vector2.Normalize(before[seat] - darkBeacon);
                Expect(found, "the march's end along its start's heading", seat, after[seat], before[seat] + 20f * way, Exactly);
                var nearTheMiddle = light
                    ? TheKnotsJitter + Exactly + (s.RoleOf(p).Colour == TeaP4Colour.Light ? AFramesStep : 0f)
                    : playerIsDark ? ADarkMarchBesideThePlayersStep : Exactly;
                Expect(found, "the march's end", seat, after[seat], Stage.WhereTheMarchEnds, nearTheMiddle);
            }
            foreach (var beacon in new[] { s.Seat(TeaP4Colour.Light, true), s.Seat(TeaP4Colour.Dark, true) })
                Expect(found, "a beacon stands through the march", beacon, after[beacon], before[beacon], Exactly);
        }
    }

    private static void TheSecondOrder(Stage stage, TeaP4Order first, ScenarioProbe p, Dictionary<PartyRole, Vector2> afterThePush, List<string> problems)
    {
        foreach (var seat in PerRole.All)
        {
            var at = At(p, seat);
            if (first == TeaP4Order.Motion)
                Expect(problems, "standing under Stillness", seat, at, afterThePush[seat], Exactly);
            else if (stage.RoleOf(seat).Beacon)
            {
                var walked = Vector2.Distance(afterThePush[seat], Stage.TheWait) - Vector2.Distance(at, Stage.TheWait);
                if (walked < 3f) problems.Add($"under Motion: the beacon {seat} walked {F(walked)} y toward the wait");
            }
            else
            {
                var walked = at - afterThePush[seat];
                if (MathF.Abs(walked.X) > Exactly + AFramesStep || walked.Y < 3f || walked.Y > MotionsStep + Exactly)
                    problems.Add($"under Motion: {seat} walked ({F(walked.X)}, {F(walked.Y)}) from where the march left it, not south toward 4.2 y");
            }
        }
    }

    // -- Optical Sight --

    private static TeaP4OpticalSightKind Other(TeaP4OpticalSightKind kind)
        => kind == TeaP4OpticalSightKind.Spread ? TeaP4OpticalSightKind.Stack : TeaP4OpticalSightKind.Spread;

    private static void OnTheOpticalSightSpots(ScenarioProbe p, Stage stage, PartyRole player, TeaP4OpticalSightKind kind, List<string> problems)
    {
        var marked = Stage.Fight(p).OpticalSight.StackMarked;
        if (kind == TeaP4OpticalSightKind.Stack && marked != stage.StackMarked)
            problems.Add($"the stack marked {marked}, not {stage.StackMarked}");
        var spots = kind == TeaP4OpticalSightKind.Spread ? Stage.OnTheSpreads() : Stage.OnTheStacks(stage.StackMarked.First, stage.StackMarked.Second);
        var jitter = kind == TeaP4OpticalSightKind.Spread ? ASpreadsJitter : AStacksJitter;
        foreach (var seat in PerRole.All) Expect(problems, $"on its {kind} spot", seat, At(p, seat), spots[seat], Within(seat, player, jitter));
    }

    private static IEnumerable<TestCaseData> MarkedPairs()
    {
        var index = 0;
        foreach (var first in PerRole.All)
        foreach (var second in PerRole.All.Where(second => second > first))
        foreach (var kind in Enum.GetValues<TeaP4OpticalSightKind>())
            yield return new TestCaseData(first, second, kind, PerRole.All[index++ % PerRole.All.Length]);
    }

    [TestCaseSource(nameof(MarkedPairs))]
    public void EverySeatTakesItsOpticalSightSpotsOnEveryMarkedPair(PartyRole first, PartyRole second, TeaP4OpticalSightKind firstSight, PartyRole player)
    {
        var stage = new Stage { StackMarked = (first, second), FirstOpticalSight = firstSight, Dealing = Stage.Rotation((int)first) };
        var seed = Random.Shared.Next();
        var problems = new List<string>();
        var read = 0;
        var run = Play(stage, player, seed, p =>
        {
            if (p.Crossed(TheFirstReprobationIsReadAt))
            {
                read++;
                OnTheOpticalSightSpots(p, stage, player, firstSight, problems);
            }
            if (p.Crossed(TheSecondReprobationIsReadAt))
            {
                read++;
                OnTheOpticalSightSpots(p, stage, player, Other(firstSight), problems);
            }
        }, stopAt: 53f);

        var context = $"{first} and {second} marked, {firstSight} first, player {player}, seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.That(problems, Is.Empty, context);
        Assert.That(read, Is.EqualTo(2), "both Optical Sights were read");
    }

    // -- No order while a march holds --

    // A MoveTo sent under the march's lock is refused, and a deferred one would be lost: from 2 s before each march's
    // Ordained statuses until a frame past its push no move is cued, and nothing is deferred.
    private static IEnumerable<string> OrdersInAMarchsWindow(TraceLog trace, IReadOnlyList<(float OrdainedAt, float PushEndsAt)> marches)
    {
        foreach (var (at, seat, deferred) in Moves(trace))
        {
            if (deferred) yield return $"{seat}'s move cued at {F(at)} is deferred";
            foreach (var (ordainedAt, pushEndsAt) in marches)
                if (at >= ordainedAt - 2f - AFrame && at <= pushEndsAt + AFrame)
                    yield return $"{seat}'s move cued at {F(at)}, inside the march's window {F(ordainedAt - 2f)} to {F(pushEndsAt + AFrame)}";
        }
    }

    // -- Once the timeline has ended --

    [Test]
    public void NoBotWalksOnceTheTimelineHasEnded([Values] PartyRole player)
    {
        var seed = Random.Shared.Next();
        var atTheEnd = new Dictionary<PartyRole, Vector2>();
        var later = new Dictionary<PartyRole, Vector2>();
        TraceLog? trace = null;
        var run = Play(new Stage { Dealing = Stage.Rotation((int)player) }, player, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(TheTimelineEnds))
                foreach (var seat in PerRole.All) atTheEnd[seat] = At(p, seat);
            if (p.Time >= 61.9f)
                foreach (var seat in PerRole.All) later[seat] = At(p, seat);
        }, stopAt: 62f, runOn: true);

        var context = $"player {player}, seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.That(Moves(trace!).Where(move => move.At > TheTimelineEnds), Is.Empty, context);
        Assert.That(later, Has.Count.EqualTo(8), "read at 62.0");
        Assert.Multiple(() =>
        {
            foreach (var seat in PerRole.All)
                Assert.That(Vector2.Distance(later[seat], atTheEnd[seat]), Is.LessThanOrEqualTo(Exactly), $"{seat} from 58.84 to 62.0, {context}");
        });
    }

    // -- Beside a human dark beacon --

    // By the stage's default deal M1 is the dark beacon and M2, R1 and R2 its followers. Stillness first, so the human
    // standing where it is taken over lives through the first order; the run stops before the second.
    private static readonly Stage StillnessFirst = new() { FirstOrder = TeaP4Order.Stillness };
    private static readonly PartyRole[] TheDarkFollowers = [MeleeDpsB, PhysRangedDps, CasterDps];

    private const float TheHumanTakesItsSpotAt = 17.5f;
    private const float TheFollowIsReadAt = 26.35f;
    private const float TheRunStops = 32.5f;

    [TestCase(-0.4f, 16.1f)]
    [TestCase(3f, 12.9f)]
    [TestCase(0f, 9.9f)]
    [TestCase(0f, 15.9f)]
    public void TheBotDarkFollowersStandOffAHumanDarkBeaconThatStandsAwayFromItsSpot(float x, float z)
    {
        var human = new Vector2(x, z);
        var spot = human + 3.3f * Vector2.Normalize(Stage.WhereTheMarchEnds - human);
        var seed = Random.Shared.Next();
        var at = new Dictionary<PartyRole, Vector2>();
        TraceLog? trace = null;
        var run = Play(StillnessFirst, MeleeDpsA, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(TheFollowIsReadAt))
                foreach (var seat in TheDarkFollowers) at[seat] = At(p, seat);
        }, stopAt: TheRunStops, takeovers: new Takeover(TheHumanTakesItsSpotAt, human));

        var context = $"the human dark beacon on ({F(x)}, {F(z)}), seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        var follows = Moves(trace!).Where(move => move.At > 23.85f && move.At < 33f).ToList();
        Assert.Multiple(() =>
        {
            foreach (var seat in TheDarkFollowers)
                Assert.That(Vector2.Distance(at[seat], spot), Is.LessThanOrEqualTo(Exactly), $"{seat} 3.3 y from the human toward the march's end, {context}");
            Assert.That(follows.Select(move => move.Seat), Is.EquivalentTo(TheDarkFollowers.Select(seat => seat.ToString())), $"one order each, {context}");
            Assert.That(follows.Select(move => move.At), Is.All.EqualTo(24.5f).Within(0.06f), "on the first look that sees it standing still");
        });
    }

    // On its spot, within the 0.3 y of it, or more than 3.5 y off, the human dark beacon is not followed: the knot is the
    // spot the strat gives, or the march is the human's own to lose.
    [TestCase(0f, 12.9f)]
    [TestCase(0f, 13.1f)]
    [TestCase(0f, 16.5f)]
    public void NothingFollowsAHumanDarkBeaconOnItsSpotOrTooFarFromIt(float x, float z)
    {
        var seed = Random.Shared.Next();
        TraceLog? trace = null;
        var run = Play(StillnessFirst, MeleeDpsA, seed, p => trace ??= (TraceLog)(object)Plugin.Log, stopAt: 27f,
            takeovers: new Takeover(TheHumanTakesItsSpotAt, new Vector2(x, z)));

        var context = $"the human dark beacon on ({F(x)}, {F(z)}), seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.That(Moves(trace!).Where(move => move.At > 23.85f), Is.Empty, context);
    }

    // A human still walking at every look is never followed: from 24.15 to 26.25 it walks 3.15 y east, 1.5 y a second, to stand
    // 3.86 y from the dark followers on their spot, inside their reach.
    [Test]
    public void NothingFollowsAHumanDarkBeaconStillWalking()
    {
        var seed = Random.Shared.Next();
        var from = new Vector2(-2.5f, 13.4f);
        TraceLog? trace = null;
        var run = Play(StillnessFirst, MeleeDpsA, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Time is < 24.15f or > 26.25f) return;
            var walked = from + new Vector2(1.5f * (p.Time - 24.15f), 0f);
            p.World.Party.Player!.SetPosition(new Vector3(walked.X, 0f, walked.Y));
        }, stopAt: TheRunStops, takeovers: new Takeover(TheHumanTakesItsSpotAt, from));

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(Moves(trace!).Where(move => move.At > 23.85f && move.At < 33f), Is.Empty, $"seed {seed}");
    }
    // A human dark beacon that walks after it was followed: from 24.55 it walks, a straight line at an even pace, to where
    // the path ends, and stands there. The bots are sent off it again on the first look that sees it standing still, and
    // stand 3.3 y from it toward the march's end by 26.35, in time for the march, whether it went back onto its spot,
    // where they join the knot, or a yalm aside.
    private static IEnumerable<TestCaseData> WalksAfterItWasFollowed()
    {
        yield return new TestCaseData(new Vector2(0f, 9.9f), 24.55f, new Vector2(0f, 12.9f), 25.25f, new[] { 24.5f, 25.5f })
            .SetName("{m}(back onto its spot from 3 y north)");
        yield return new TestCaseData(new Vector2(-0.4f, 16.1f), 24.55f, new Vector2(0f, 12.9f), 25.25f, new[] { 24.5f, 25.5f })
            .SetName("{m}(back onto its spot from 3.2 y south)");
        yield return new TestCaseData(new Vector2(3f, 12.9f), 24.65f, new Vector2(3f, 13.9f), 24.85f, new[] { 24.5f, 25.25f })
            .SetName("{m}(a yalm on, standing again by 24.85)");
    }

    [TestCaseSource(nameof(WalksAfterItWasFollowed))]
    public void TheBotDarkFollowersAreSentAgainOffAHumanDarkBeaconThatMovesAfterTheyWereSent(Vector2 from, float setsOff, Vector2 to, float stops,
        float[] sentAt)
    {
        var spot = to + 3.3f * Vector2.Normalize(Stage.WhereTheMarchEnds - to);
        var (run, follows, at, context) = Followed(from, (setsOff, stops, to));

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.Multiple(() =>
        {
            foreach (var seat in TheDarkFollowers)
            {
                Assert.That(Vector2.Distance(at[seat], spot), Is.LessThanOrEqualTo(Exactly), $"{seat} 3.3 y from the human toward the march's end, {context}");
                Assert.That(follows.Where(move => move.Seat == seat.ToString()).Select(move => move.At), Is.EqualTo(sentAt).Within(0.06f),
                    $"{seat}'s orders, {context}");
            }
        });
    }

    // One that first stands still at 25.0, off its spot, walking from 24.15: the looks at 25.25 and 25.5 see it standing,
    // and the first sends the bots, who reach their spot by 26.35.
    [Test]
    public void TheBotDarkFollowersStandOffAHumanDarkBeaconThatFirstStandsStillLate()
    {
        var to = new Vector2(2f, 14.4f);
        var spot = to + 3.3f * Vector2.Normalize(Stage.WhereTheMarchEnds - to);
        var (run, follows, at, context) = Followed(new Vector2(-1.5f, 15.4f), (24.15f, 25.0f, to));

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.Multiple(() =>
        {
            foreach (var seat in TheDarkFollowers)
                Assert.That(Vector2.Distance(at[seat], spot), Is.LessThanOrEqualTo(Exactly), $"{seat} 3.3 y from the human toward the march's end, {context}");
            Assert.That(follows.Select(move => move.Seat), Is.EquivalentTo(TheDarkFollowers.Select(seat => seat.ToString())), $"one order each, {context}");
            Assert.That(follows.Select(move => move.At), Is.All.EqualTo(25.25f).Within(0.06f), context);
        });
    }

    // The human dark beacon taken over on `from` at 17.5, walking to `to` from `setsOff` until `stops`; the bots' orders
    // from 23.85 and where each dark follower stands at 26.35.
    private static (ScenarioRun Run, List<(float At, string Seat, bool Deferred)> Follows, Dictionary<PartyRole, Vector2> At, string Context) Followed(
        Vector2 from, (float SetsOff, float Stops, Vector2 To) walk)
    {
        var seed = Random.Shared.Next();
        var at = new Dictionary<PartyRole, Vector2>();
        TraceLog? trace = null;
        var run = Play(StillnessFirst, MeleeDpsA, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(TheFollowIsReadAt))
                foreach (var seat in TheDarkFollowers) at[seat] = At(p, seat);
            if (p.Time < walk.SetsOff || p.Time > walk.Stops + 0.1f) return;
            var walked = Vector2.Lerp(from, walk.To, Math.Clamp((p.Time - walk.SetsOff) / (walk.Stops - walk.SetsOff), 0f, 1f));
            p.World.Party.Player!.SetPosition(new Vector3(walked.X, 0f, walked.Y));
        }, stopAt: TheRunStops, takeovers: new Takeover(TheHumanTakesItsSpotAt, from));

        var context = $"the human dark beacon from ({F(from.X)}, {F(from.Y)}) to ({F(walk.To.X)}, {F(walk.To.Y)}), seed {seed}";
        return (run, Moves(trace!).Where(move => move.At > 23.85f && move.At < 33f).ToList(), at, context);
    }
}
