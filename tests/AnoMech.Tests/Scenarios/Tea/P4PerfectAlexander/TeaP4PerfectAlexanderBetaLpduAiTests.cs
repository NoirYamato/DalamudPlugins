using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Tests.TeaP4PerfectAlexanderFinalWordLpduAiTests;
using Plan = AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPlan;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The strat's beta spots are the ones TeaP4PerfectAlexanderStage puts every seat on (its header has the timeline, on the
// part's clock t = P - 131.8), the toolbox's steps 11 to 17 on the sim's waymarks: before the march each role on its spot
// of the plan's table A, the dark followers hung off waymark 2; after it the dark nothing, the dark long and the dark beacon
// on the west, south and east walls; for Reprobation the spreads of table B, a healer that does not bait trading into the
// middle, or the light four and the dark four on their stacks; for Radiant Sacrament a yalm in from where its jumper
// landed; then the uptime layout. Where the strat differs from the stage: each bot sets off as its cue fires and stands
// within its jitter of a spot, and nothing else moves anyone with bots alone.
public class TeaP4PerfectAlexanderBetaLpduAiTests
{
    private const float Exactly = 0.01f;
    private const float AFramesStep = 0.15f;
    private const float ALightFollowersJitter = 0.3f;
    private const float ABaitsJitter = 0.3f;
    private const float ASpreadsJitter = 0.15f;
    private const float AStacksJitter = 0.3f;
    private const float TheRadiantPointsJitter = 1.5f;
    private const float TheUptimeJitter = 0.3f;
    private const float AMarchsEnd = 0.1f;
    private const float AFrame = 0.05f;

    private const float BeforeTheMarchAt = 47.5f;
    private const float TheFollowersAreSentAgain = 47.9f;
    private const float Ordain = 50.19f;
    private const float BeforeThePushAt = 51.1f;
    private const float PushEnds = 55.19f;
    private const float AfterTheMarchAt = 55.3f;
    private const float TheBaitsAreSent = 55.39f;
    private const float OnTheBaitsAt = 57.25f;
    private const float BeforeTheReprobationMoveAt = 58.5f;
    private const float TheReprobationMove = 58.59f;
    private const float TheStackLooksSendFrom = 59.34f;
    private const float TheStackLooksEnd = 63.39f;
    private const float OnReprobationAt = 64.35f;
    private const float TheRadiantMove = 64.61f;
    private const float OnTheRadiantPointAt = 69.25f;
    private const float TheUptimeMove = 69.81f;
    private const float OnTheUptimeLayoutAt = 74.9f;
    private const float TheTimelineEnds = 75.0f;
    private const float HisBodyIsGone = 303.59f + 2.0f + 28.24f + SimEnemy.DefaultCorpseFadeDelay + 1.7f;

    private const float ABotSprintsAWalkOfAtLeast = 20f;
    private const float AStackHolds = 5.4f;

    private static readonly float[] TheCues = [24.8f, TheBaitsAreSent, TheReprobationMove, TheRadiantMove, TheUptimeMove];

    private static readonly Vector2 TheDot = Plan.BetaSpotOf(TeaP4BetaRole.LightBeacon);
    private static readonly Vector2 WaymarkTwo = Plan.BetaSpotOf(TeaP4BetaRole.DarkBeacon);
    private static readonly Vector2 TheEastWall = Plan.BetaBaits[TeaP4BetaRole.DarkBeacon];

    // The toolbox's roll, in the dealing's slot order (light long, dark long, light short, dark short, light Shared
    // Sentence, dark nothing, light beacon, dark beacon).
    private static readonly PartyRole[] TheToolboxsDeal = [MeleeDpsB, MainTank, ShieldHealer, PhysRangedDps, OffTank, CasterDps, MeleeDpsA, RegenHealer];

    internal static IReadOnlyList<PartyRole> TheToolboxsDealShifted(int shift)
        => TheToolboxsDeal.Select(seat => PerRole.All[(Array.IndexOf(PerRole.All, seat) + shift) % PerRole.All.Length]).ToList();

    private static Stage AtBeta(int shift, TeaP4OpticalSightKind kind, float northClone, int jumper) => new()
    {
        First = Beta, Last = Beta, BetaDealing = TheToolboxsDealShifted(shift), BetaOpticalSight = kind, NorthClone = northClone,
        RadiantJumper = TeaP4Clones.Jumpers(northClone)[jumper],
    };

    private static float Within(PartyRole seat, PartyRole player, float jitter) => jitter + Exactly + (seat == player ? AFramesStep : 0f);

    private static void Expect(List<string> problems, string what, PartyRole seat, Vector2 at, Vector2 spot, float within)
    {
        var off = Vector2.Distance(at, spot);
        if (off > within) problems.Add($"{what}: {seat} on ({F(at.X)}, {F(at.Y)}), {F(off)} y off ({F(spot.X)}, {F(spot.Y)}), more than {F(within)}");
    }

    private static float BeforeTheMarchJitter(TeaP4BetaRole role) => role.IsLight() && role != TeaP4BetaRole.LightBeacon ? ALightFollowersJitter : 0f;

    // The AI's moves a run logged: when each was cued, for which seat, and whether it sprinted or was deferred.
    internal static List<(float At, string Seat, bool Sprinting, bool Deferred)> SprintingMoves(TraceLog trace)
        => trace.Lines
            .Select(line => (Line: line, Match: Regex.Match(line, @"\[AiManager\] Move@([\d.]+): (\w+)")))
            .Where(move => move.Match.Success)
            .Select(move => (float.Parse(move.Match.Groups[1].Value, CultureInfo.InvariantCulture), move.Match.Groups[2].Value,
                move.Line.Contains(" sprinting"), move.Line.Contains("leaving in")))
            .ToList();

    // A MoveTo sent under the march's lock is refused: from 2 s before the Ordained statuses until a frame past the push no
    // move is cued, and nothing is deferred.
    internal static IEnumerable<string> OrdersInTheMarchsWindow(TraceLog trace)
    {
        foreach (var (at, seat, deferred) in Moves(trace))
        {
            if (deferred) yield return $"{seat}'s move cued at {F(at)} is deferred";
            if (at >= Ordain - 2f - AFrame && at <= PushEnds + AFrame)
                yield return $"{seat}'s move cued at {F(at)}, inside the march's window {F(Ordain - 2f)} to {F(PushEnds + AFrame)}";
        }
    }

    // Each seat the player's by turns over the rolls.
    private static PartyRole PlayerFor(int shift, int jumper, TeaP4OpticalSightKind kind, float northClone)
        => PerRole.All[(shift + 3 * jumper + 2 * (int)kind + (northClone == 22.5f ? 5 : 0)) % PerRole.All.Length];

    // Where the march leaves a follower that stood on `from` as the push set off, its beacon on `beacon`.
    private static Vector2 WhereTheMarchLeaves(Vector2 from, Vector2 beacon, bool light)
        => from + TeaP4Constants.P4Geometry.MarchLength * Vector2.Normalize(light ? beacon - from : from - beacon);

    // -- Every seat on its spots, on every roll --

    [Test]
    public void EverySeatTakesItsBetaSpots([Range(0, 7)] int shift, [Range(0, 2)] int jumper, [Values] TeaP4OpticalSightKind kind,
        [Values(337.5f, 22.5f)] float northClone)
    {
        var stage = AtBeta(shift, kind, northClone, jumper);
        var player = PlayerFor(shift, jumper, kind, northClone);
        var roles = stage.BetaRoles;
        var seed = Random.Shared.Next();
        var context = $"shift {shift}, {kind}, north clone {F(northClone)}, Radiant jumper {F(stage.RadiantJumper)}, player {player}, seed {seed}";
        var problems = new List<string>();
        var stood = new Dictionary<PartyRole, Vector2>();
        var afterTheMarch = new Dictionary<PartyRole, Vector2>();
        TraceLog? trace = null;
        var read = 0;

        var run = Play(stage, player, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(BeforeTheMarchAt))
            {
                read++;
                foreach (var seat in PerRole.All)
                    Expect(problems, "on its spot before the march", seat, At(p, seat), Plan.BetaSpotOf(roles[seat]), Within(seat, player, BeforeTheMarchJitter(roles[seat])));
            }
            if (p.Crossed(BeforeThePushAt))
                foreach (var seat in PerRole.All) stood[seat] = At(p, seat);
            if (p.Crossed(AfterTheMarchAt))
            {
                read++;
                var lightBeacon = stood[stage.BetaSeat(TeaP4BetaRole.LightBeacon)];
                var darkBeacon = stood[stage.BetaSeat(TeaP4BetaRole.DarkBeacon)];
                foreach (var seat in PerRole.All)
                {
                    afterTheMarch[seat] = At(p, seat);
                    var role = roles[seat];
                    var end = role is TeaP4BetaRole.LightBeacon or TeaP4BetaRole.DarkBeacon
                        ? stood[seat]
                        : WhereTheMarchLeaves(stood[seat], role.IsLight() ? lightBeacon : darkBeacon, role.IsLight());
                    Expect(problems, "where the march leaves it", seat, At(p, seat), end, AMarchsEnd);
                }
            }
            if (p.Crossed(OnTheBaitsAt))
            {
                read++;
                foreach (var seat in PerRole.All)
                    if (Plan.BetaBaits.TryGetValue(roles[seat], out var bait)) Expect(problems, "on its bait", seat, At(p, seat), bait, Within(seat, player, ABaitsJitter));
                    else Expect(problems, "still where the march left it", seat, At(p, seat), afterTheMarch[seat], Exactly);
            }
            if (p.Crossed(BeforeTheReprobationMoveAt))
                foreach (var seat in PerRole.All.Where(seat => !Plan.BetaBaits.ContainsKey(roles[seat])))
                    Expect(problems, "still where the march left it", seat, At(p, seat), afterTheMarch[seat], Exactly);
            if (p.Crossed(OnReprobationAt))
            {
                read++;
                foreach (var seat in PerRole.All)
                    Expect(problems, $"on its {kind} spot", seat, At(p, seat), Plan.BetaSpotOf(seat, roles, kind),
                        Within(seat, player, kind == TeaP4OpticalSightKind.Spread ? ASpreadsJitter : AStacksJitter));
            }
            if (p.Crossed(OnTheRadiantPointAt))
            {
                read++;
                var point = stage.RadiantPoint(p);
                foreach (var seat in PerRole.All) Expect(problems, "on the Radiant point", seat, At(p, seat), point, Within(seat, player, TheRadiantPointsJitter));
            }
            if (p.Crossed(OnTheUptimeLayoutAt))
            {
                read++;
                foreach (var seat in PerRole.All) Expect(problems, "back on the uptime layout", seat, At(p, seat), Stage.UptimeLayout[seat], Within(seat, player, TheUptimeJitter));
            }
        });

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.That(read, Is.EqualTo(6), "every cue was read");
        var moves = SprintingMoves(trace!);
        Assert.Multiple(() =>
        {
            Assert.That(problems, Is.Empty, context);
            Assert.That(OrdersInTheMarchsWindow(trace!), Is.Empty, context);
            Assert.That(moves.Where(move => move.At > 0.5f && !TheCues.Any(cue => MathF.Abs(move.At - cue) <= 0.06f)).Select(move => $"{move.Seat} at {F(move.At)}"),
                Is.Empty, $"with bots alone no look moves anyone, {context}");
            Assert.That(moves.Where(move => MathF.Abs(move.At - TheBaitsAreSent) <= 0.06f).Select(move => move.Seat),
                Is.EquivalentTo(Plan.BetaBaits.Keys.Select(role => stage.BetaSeat(role).ToString())), $"the three baiters at 55.39, {context}");
            foreach (var cue in TheCues.Where(cue => cue != TheBaitsAreSent))
                Assert.That(moves.Where(move => MathF.Abs(move.At - cue) <= 0.06f).Select(move => move.Seat),
                    Is.EquivalentTo(PerRole.All.Select(seat => seat.ToString())), $"every seat at {F(cue)}, {context}");
            Assert.That(moves.Where(move => move.Sprinting && MathF.Abs(move.At - TheRadiantMove) > 0.06f).Select(move => $"{move.Seat} at {F(move.At)}"),
                Is.Empty, $"nobody sprints but to the Radiant point, {context}");
        });
    }

    // -- A run of the whole fight --

    [Test]
    public void ARunOfTheWholeFightPlaysFromTheFinalWordToHisFall()
    {
        var seed = Random.Shared.Next();
        TraceLog? trace = null;
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            Probe = p => trace ??= (TraceLog)(object)Plugin.Log,
        });

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(run.Elapsed, Is.InRange(HisBodyIsGone + 0.9f, HisBodyIsGone + 1.1f), $"a second after his body fades, seed {seed}");
        Assert.That(Moves(trace!).Where(move => move.Deferred).Select(move => $"{move.Seat} at {F(move.At)}"), Is.Empty, $"seed {seed}");
    }

    // -- Beside a human beacon before the march --

    // By the stage's default deal MT, H1 and M1 are the light long, short and Shared Sentence, R1 the light beacon; OT, H2
    // and M2 the dark long, short and nothing, R2 the dark beacon. The human beacon takes its stand at 40.0; the run stops
    // once the Plaints' deaths would show.
    private static readonly Stage TheDefaultDeal = new() { First = Beta, Last = Beta };
    private static readonly PartyRole[] TheLightThree = [MainTank, RegenHealer, MeleeDpsA];
    private static readonly PartyRole[] TheDarkThree = [OffTank, ShieldHealer, MeleeDpsB];
    private const float TheHumanBeaconStandsAt = 40.0f;
    private const float ThePlaintsDeathsHaveShown = 58.2f;
    private const float TheFollowIsReadAt = 50.1f;

    private static (ScenarioRun Run, List<(float At, string Seat, bool Sprinting, bool Deferred)> Moves, Dictionary<PartyRole, Vector2> At, List<string> Window, string Context)
        BesideAHumanBeacon(Stage stage, PartyRole beacon, Vector2 standsOn, float stopAt, float readAt = TheFollowIsReadAt, float takesItsStandAt = TheHumanBeaconStandsAt)
    {
        var seed = Random.Shared.Next();
        var at = new Dictionary<PartyRole, Vector2>();
        TraceLog? trace = null;
        var run = Play(stage, beacon, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(readAt))
                foreach (var seat in PerRole.All) at[seat] = At(p, seat);
        }, stopAt: stopAt, takeovers: new Takeover(takesItsStandAt, standsOn));
        var context = $"the human {beacon} on ({F(standsOn.X)}, {F(standsOn.Y)}), seed {seed}";
        return (run, SprintingMoves(trace!), at, OrdersInTheMarchsWindow(trace!).ToList(), context);
    }

    [Test]
    public void TheLightThreeHangOffAHumanLightBeaconAYalmOffTheDot([Values(0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f)] float bearing)
    {
        var off = Stage.OnBearing(1f, bearing);
        var (run, moves, at, window, context) = BesideAHumanBeacon(TheDefaultDeal, PhysRangedDps, TheDot + off, ThePlaintsDeathsHaveShown);

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.Multiple(() =>
        {
            foreach (var seat in TheLightThree)
                Assert.That(Vector2.Distance(at[seat], Plan.BetaSpotOf(TheDefaultDeal.BetaRoles[seat]) + off), Is.LessThanOrEqualTo(ALightFollowersJitter + Exactly),
                    $"{seat} on its spot moved with its beacon, {context}");
            Assert.That(moves.Where(move => MathF.Abs(move.At - TheFollowersAreSentAgain) <= 0.06f).Select(move => move.Seat),
                Is.EquivalentTo(TheLightThree.Select(seat => seat.ToString())), $"the light three sent again at 47.9, {context}");
            Assert.That(window, Is.Empty, context);
        });
    }

    // On A the light beacon is 2.5 y from the dot: its mistake, which the three do not follow.
    [Test]
    public void NothingFollowsAHumanLightBeaconOnA()
    {
        var (run, moves, at, window, context) = BesideAHumanBeacon(TheDefaultDeal, PhysRangedDps, new Vector2(0f, -13.3f), 48.5f);

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.That(moves.Where(move => MathF.Abs(move.At - TheFollowersAreSentAgain) <= 0.06f), Is.Empty, context);
        Assert.That(window, Is.Empty, context);
    }

    [TestCase(0f)]
    [TestCase(90f)]
    [TestCase(180f)]
    [TestCase(270f)]
    public void TheDarkThreeHangOffAHumanDarkBeaconAYalmOffWaymarkTwo(float bearing)
    {
        var standsOn = WaymarkTwo + Stage.OnBearing(1f, bearing);
        TheDarkThreeHangOff(standsOn);
    }

    [Test]
    public void TheDarkThreeHangOffAHumanDarkBeaconAtTheEastWall() => TheDarkThreeHangOff(TheEastWall);

    private static void TheDarkThreeHangOff(Vector2 standsOn)
    {
        var (run, moves, at, window, context) = BesideAHumanBeacon(TheDefaultDeal, CasterDps, standsOn, ThePlaintsDeathsHaveShown);

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.Multiple(() =>
        {
            foreach (var seat in TheDarkThree)
                Assert.That(Vector2.Distance(at[seat], standsOn + Plan.BetaSpotOf(TheDefaultDeal.BetaRoles[seat]) - WaymarkTwo), Is.LessThanOrEqualTo(Exactly),
                    $"{seat} at its offset from its beacon, exactly, {context}");
            Assert.That(moves.Where(move => MathF.Abs(move.At - TheFollowersAreSentAgain) <= 0.06f).Select(move => move.Seat),
                Is.EquivalentTo(TheDarkThree.Select(seat => seat.ToString())), $"the dark three sent again at 47.9, {context}");
            Assert.That(window, Is.Empty, context);
        });
    }

    // -- A stack beside a human beacon --

    private const float TheFirstSendingLook = TheStackLooksSendFrom;
    private const float EveryBotInTheStackBy = 63.04f;
    private const float EveryBotOnTheBeaconBy = 63.44f;
    private const float TheLightStackOnTheDotBy = 60.15f;
    private const float AfterReprobation = 65.5f;

    // A human dark beacon held at the east wall from 56.0, its bait: on every shift of the toolbox's deal and every Radiant
    // jumper the dark nothing's bot, on the west wall, is 20 y and more from it and sprints. The first look that sends
    // goes at 59.34; every dark bot is within the stack's 5.4 y by 63.04 and on the beacon by 63.44, 0.95 s and more before
    // Reprobation at 64.41.
    [Test]
    public void TheDarkStackFollowsAHumanDarkBeaconHeldAtTheEastWall([Range(0, 7)] int shift, [Range(0, 2)] int jumper)
    {
        var stage = AtBeta(shift, TeaP4OpticalSightKind.Stack, 337.5f, jumper);
        var beacon = stage.BetaSeat(TeaP4BetaRole.DarkBeacon);
        var bots = PerRole.All.Where(seat => seat != beacon && !stage.BetaRoles[seat].IsLight()).ToArray();
        var seed = Random.Shared.Next();
        var inTheStack = new Dictionary<PartyRole, Vector2>();
        var onTheBeacon = new Dictionary<PartyRole, Vector2>();
        var setOff = new Dictionary<PartyRole, Vector2>();
        TraceLog? trace = null;
        var run = Play(stage, beacon, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(TheFirstSendingLook - 0.02f))
                foreach (var seat in bots) setOff[seat] = At(p, seat);
            if (p.Crossed(EveryBotInTheStackBy))
                foreach (var seat in bots) inTheStack[seat] = At(p, seat);
            if (p.Crossed(EveryBotOnTheBeaconBy))
                foreach (var seat in bots) onTheBeacon[seat] = At(p, seat);
        }, stopAt: AfterReprobation, takeovers: new Takeover(56.0f, TheEastWall));

        var context = $"shift {shift}, Radiant jumper {F(stage.RadiantJumper)}, the human dark beacon {beacon} at the east wall, seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        var follows = SprintingMoves(trace!).Where(move => move.At > TheReprobationMove + 0.06f && move.At < TheStackLooksEnd + 0.06f).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(follows.Select(move => move.Seat), Is.EquivalentTo(bots.Select(seat => seat.ToString())), $"one order each, {context}");
            Assert.That(follows.Select(move => move.At), Is.All.EqualTo(TheFirstSendingLook).Within(0.06f), $"on the first look that sends, {context}");
            foreach (var seat in bots)
            {
                var far = Vector2.Distance(setOff[seat], TheEastWall) >= ABotSprintsAWalkOfAtLeast;
                Assert.That(follows.Single(move => move.Seat == seat.ToString()).Sprinting, Is.EqualTo(far), $"{seat} sprints a walk of 20 y and more, {context}");
                Assert.That(Vector2.Distance(inTheStack[seat], TheEastWall), Is.LessThanOrEqualTo(AStackHolds), $"{seat} in the stack by 63.04, {context}");
                Assert.That(Vector2.Distance(onTheBeacon[seat], TheEastWall), Is.LessThanOrEqualTo(AStacksJitter + Exactly), $"{seat} on the beacon by 63.44, {context}");
            }
            Assert.That(bots.Any(seat => Vector2.Distance(setOff[seat], TheEastWall) >= ABotSprintsAWalkOfAtLeast), $"a bot 20 y and more from it, {context}");
        });
    }

    // A human light beacon that stays on the dot: the light stack is taken there by 60.15, its 4.1 y walk and both ends' jitter.
    [Test]
    public void TheLightStackFollowsAHumanLightBeaconOnTheDot([Range(0, 7)] int shift)
    {
        var stage = AtBeta(shift, TeaP4OpticalSightKind.Stack, 22.5f, shift % 3);
        var beacon = stage.BetaSeat(TeaP4BetaRole.LightBeacon);
        var bots = PerRole.All.Where(seat => seat != beacon && stage.BetaRoles[seat].IsLight()).ToArray();
        var (run, moves, at, window, context) = BesideAHumanBeacon(stage, beacon, TheDot, AfterReprobation, TheLightStackOnTheDotBy);

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        var follows = moves.Where(move => move.At > TheReprobationMove + 0.06f && move.At < TheStackLooksEnd + 0.06f).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(follows.Select(move => move.Seat), Is.EquivalentTo(bots.Select(seat => seat.ToString())), $"one order each, {context}");
            Assert.That(follows.Select(move => move.At), Is.All.EqualTo(TheFirstSendingLook).Within(0.06f), $"on the first look that sends, {context}");
            foreach (var seat in bots)
                Assert.That(Vector2.Distance(at[seat], TheDot), Is.LessThanOrEqualTo(AStacksJitter + Exactly), $"{seat} on the dot by 60.15, {context}");
            Assert.That(window, Is.Empty, context);
        });
    }

    private const float TheBeaconStepsOffAt = 59.6f;
    private const float TheStackIsSentOntoItAt = 60.34f;
    private const float OnTheSteppedOffBeaconBy = 62.45f;
    private const float TheBeaconIsBackAt = 62.5f;
    private const float TheStackIsSentHomeAt = 62.59f;

    // A human dark beacon on its stack that steps 4 y off it, away from the light stack, at 59.6 and is back on it at 62.5:
    // the dark bots are sent onto it on the look that finds it has stood still half a second there (60.34) and stand on it
    // by 62.45, then are sent home on the first look that finds it back (62.59), each within its jitter of its own stack
    // spot by 64.35. One order each for both, and no other.
    [Test]
    public void TheDarkStackFollowsAHumanDarkBeaconThatStepsOffItsStackAndComesHomeWithIt([Range(0, 7)] int shift)
    {
        var stage = AtBeta(shift, TeaP4OpticalSightKind.Stack, 337.5f, shift % 3);
        var beacon = stage.BetaSeat(TeaP4BetaRole.DarkBeacon);
        var bots = PerRole.All.Where(seat => seat != beacon && !stage.BetaRoles[seat].IsLight()).ToArray();
        var home = Plan.BetaSpotOf(TeaP4BetaRole.DarkBeacon, TeaP4OpticalSightKind.Stack);
        var off = home + 4f * Vector2.Normalize(home - Plan.BetaSpotOf(TeaP4BetaRole.LightBeacon, TeaP4OpticalSightKind.Stack));
        var seed = Random.Shared.Next();
        var onTheSteppedOff = new Dictionary<PartyRole, Vector2>();
        var onReprobation = new Dictionary<PartyRole, Vector2>();
        TraceLog? trace = null;
        var run = Play(stage, beacon, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(OnTheSteppedOffBeaconBy))
                foreach (var seat in bots) onTheSteppedOff[seat] = At(p, seat);
            if (p.Crossed(OnReprobationAt))
                foreach (var seat in bots) onReprobation[seat] = At(p, seat);
        }, stopAt: AfterReprobation, takeovers: [new Takeover(TheReprobationMove + 0.01f, home), new Takeover(TheBeaconStepsOffAt, off), new Takeover(TheBeaconIsBackAt, home)]);

        var context = $"shift {shift}, the human dark beacon {beacon} off its stack on ({F(off.X)}, {F(off.Y)}), seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        var follows = SprintingMoves(trace!).Where(move => move.At > TheReprobationMove + 0.06f && move.At < TheStackLooksEnd + 0.06f).ToList();
        Assert.Multiple(() =>
        {
            foreach (var seat in bots)
            {
                Assert.That(follows.Where(move => move.Seat == seat.ToString()).Select(move => move.At),
                    Is.EqualTo(new[] { TheStackIsSentOntoItAt, TheStackIsSentHomeAt }).Within(0.06f), $"{seat} sent onto it, then home, {context}");
                Assert.That(Vector2.Distance(onTheSteppedOff[seat], off), Is.LessThanOrEqualTo(AStacksJitter + Exactly), $"{seat} on the stepped-off beacon by 62.45, {context}");
                var spot = Plan.BetaSpotOf(seat, stage.BetaRoles, TeaP4OpticalSightKind.Stack);
                Assert.That(Vector2.Distance(onReprobation[seat], spot), Is.LessThanOrEqualTo(AStacksJitter + Exactly), $"{seat} back on its stack spot by 64.35, {context}");
            }
            Assert.That(follows.Select(move => move.Seat).Distinct(), Is.EquivalentTo(bots.Select(seat => seat.ToString())), $"no other seat sent, {context}");
        });
    }

    // -- The Radiant point beside a human --

    // The north-north-west clone stays and the east-north-east one leaps onto the dark nothing, M2 by the default deal,
    // which a human holds 2 y south of its bait: the point moves with where the clone landed.
    [Test]
    public void TheRadiantPointMovesWithAHumanDarkNothingTwoYalmsSouthAlongTheWall()
    {
        var bait = Plan.BetaBaits[TeaP4BetaRole.DarkNothing];
        var standsOn = bait + new Vector2(0f, 2f);
        var stage = new Stage { First = Beta, Last = Beta, NorthClone = 337.5f, RadiantJumper = 67.5f };
        var seed = Random.Shared.Next();
        var problems = new List<string>();
        Vector2? point = null;
        var run = Play(stage, MeleeDpsB, seed, p =>
        {
            if (!p.Crossed(OnTheRadiantPointAt)) return;
            point = stage.RadiantPoint(p);
            foreach (var seat in PerRole.All.Where(seat => seat != MeleeDpsB))
                Expect(problems, "on the Radiant point", seat, At(p, seat), point.Value, TheRadiantPointsJitter + Exactly);
        }, stopAt: TheRadiantMove + 6.0f, takeovers: new Takeover(56.0f, standsOn));

        var context = $"the human dark nothing on ({F(standsOn.X)}, {F(standsOn.Y)}), seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        var nominal = (bait.Length() - Stage.RadiantPointIn) * Vector2.Normalize(bait);
        Assert.Multiple(() =>
        {
            Assert.That(problems, Is.Empty, context);
            Assert.That(point, Is.Not.Null, "read at 69.25");
            Assert.That(Vector2.Distance(point!.Value, nominal), Is.GreaterThan(1.8f), $"a point off the bait's, {context}");
            Assert.That(Vector2.Distance(point.Value, standsOn), Is.EqualTo(Stage.RadiantPointIn).Within(0.05f), $"a yalm in from the human, {context}");
        });
    }
}
