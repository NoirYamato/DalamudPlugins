using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// Ordained Motion and Stillness on a real Perfect Alexander, the piece without a scenario: everyone stands 12 y south of
// him from 0.1, the player's seat the main tank's, and each order's bar goes out at 1.0 and resolves at 5.0, as a test
// schedules it. The player's input is FakePlayerPresses from the first frame.
public class TeaP4OrdainedTests
{
    private const float BarAt = 1f;
    private const float ResolvesAt = 5f;
    private const float Frame = ScenarioRun.FrameSeconds;

    // -- Motion --

    [Test]
    public void UnderMotionThePlayerStandingStillDiesWithTheFailedRowAtIt()
    {
        var result = Judged(TeaP4Order.Motion, _ => { });

        Assert.That(result.Run.Deaths.Select(death => (death.Role, Reason(death.Cause))), Is.EqualTo(new[] { (MainTank, TeaP4Ordained.StoodStillUnderMotion) }),
            result.Run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(result.Run.Deaths[0].Time, Is.EqualTo(ResolvesAt).Within(TimelineRun.FrameLate));
            Assert.That(result.At(P4ActionId.OrdainedMotionFailed), Is.EqualTo(new[] { MainTank }), "the failed row at the player");
            Assert.That(result.At(P4ActionId.OrdainedMotionKept), Is.Empty);
        });
    }

    [Test]
    public void UnderMotionAMovementKeyHeldKeepsItWithTheKeptRowAtThePlayer()
    {
        var result = Judged(TeaP4Order.Motion, input => input.Hold(ResolvesAt - 0.8f, ResolvesAt + 0.3f, presses => presses.MovementInputActive = true,
            presses => presses.MovementInputActive = false));

        Assert.That(result.Run.Passed, result.Run.ToString);
        Assert.That(result.At(P4ActionId.OrdainedMotionKept), Is.EqualTo(new[] { MainTank }));
        Assert.That(result.At(P4ActionId.OrdainedMotionFailed), Is.Empty);
    }

    [Test]
    public void UnderMotionACastGoingKeepsIt()
    {
        var result = Judged(TeaP4Order.Motion, input => input.CastFrom(ResolvesAt - 1.5f, 2.5f));

        Assert.That(result.Run.Passed, result.Run.ToString);
        Assert.That(result.At(P4ActionId.OrdainedMotionKept), Is.EqualTo(new[] { MainTank }));
    }

    [Test]
    public void UnderMotionAJumpKeepsIt()
    {
        var result = Judged(TeaP4Order.Motion, input => input.Hold(ResolvesAt - 0.3f, ResolvesAt + 0.3f, presses => presses.IsJumping = true,
            presses => presses.IsJumping = false));

        Assert.That(result.Run.Passed, result.Run.ToString);
    }

    // The press is made after a frame's sample and read on the next: on the frame the resolve reads, it keeps Motion; a
    // frame earlier, that frame's poll has drained it by then.
    [TestCase(1, true)]
    [TestCase(2, false)]
    public void UnderMotionAnActionPressedOnTheSampledFrameKeepsItAndOneAFrameEarlierDoesNot(int framesBefore, bool kept)
    {
        var result = Judged(TeaP4Order.Motion, input => input.PressOnTheFrame(ResolvesAt, framesBefore));

        Assert.That(result.Run.Deaths.Count, Is.EqualTo(kept ? 0 : 1), result.Run.ToString);
        Assert.That(result.At(kept ? P4ActionId.OrdainedMotionKept : P4ActionId.OrdainedMotionFailed), Is.EqualTo(new[] { MainTank }));
    }

    [Test]
    public void UnderMotionAnAutoAttackAloneIsStandingStill()
    {
        var result = Judged(TeaP4Order.Motion, input => input.Hold(ResolvesAt - 1f, ResolvesAt + 1f, presses => presses.IsAutoAttacking = true,
            presses => presses.IsAutoAttacking = false));

        Assert.That(result.Run.Deaths.Select(death => Reason(death.Cause)), Is.EqualTo(new[] { TeaP4Ordained.StoodStillUnderMotion }), result.Run.ToString);
    }

    // The debug driver walks the player's seat: a yalm from 4.5 ends by 4.66, before the frame the resolve reads; 4.2 y from
    // 4.7, the strat's step, is still going at 5.0, and with a 0.3 s frame anywhere round the resolve too.
    [Test]
    public void UnderMotionAWalkThatEndedBeforeTheResolveIsStandingStill()
    {
        var result = Judged(TeaP4Order.Motion, input => input.WalkEast(ResolvesAt - 0.5f, 1f), human: false);

        Assert.That(result.Run.Deaths.Select(death => Reason(death.Cause)), Is.EqualTo(new[] { TeaP4Ordained.StoodStillUnderMotion }), result.Run.ToString);
    }

    [TestCase(float.NaN)]
    [TestCase(-0.6f)]
    [TestCase(-0.45f)]
    [TestCase(-0.3f)]
    [TestCase(-0.15f)]
    [TestCase(0f)]
    public void UnderMotionTheStratsStepKeepsItForTheDebugDrivenSeatWithALongFrameRoundTheResolve(float longFrameFrom)
    {
        var result = Judged(TeaP4Order.Motion, input => input.WalkEast(ResolvesAt - 0.3f, 4.2f), human: false,
            longFrames: float.IsNaN(longFrameFrom) ? [] : [(ResolvesAt + longFrameFrom, 0.3f)]);

        Assert.That(result.Run.Passed, result.Run.ToString);
        Assert.That(result.At(P4ActionId.OrdainedMotionKept), Is.EqualTo(new[] { MainTank }));
    }

    // -- Stillness --

    [Test]
    public void UnderStillnessThePlayerStandingStillKeepsItWithTheKeptRow()
    {
        var result = Judged(TeaP4Order.Stillness, _ => { });

        Assert.That(result.Run.Passed, result.Run.ToString);
        Assert.That(result.At(P4ActionId.OrdainedStillnessKept), Is.EqualTo(new[] { MainTank }));
        Assert.That(result.At(P4ActionId.OrdainedStillnessFailed), Is.Empty);
    }

    // The client turns its player in place every frame from half a second before the resolve: no input, no action.
    [Test]
    public void UnderStillnessATurnAloneKeepsIt()
    {
        var facings = new List<float>();
        var result = Judged(TeaP4Order.Stillness, _ => { }, eachFrame: (input, _) =>
        {
            var elapsed = input.World.Events.Elapsed;
            if (elapsed < ResolvesAt - 0.5f || elapsed > ResolvesAt + 0.3f) return;
            ((FakeBattleCharas)Natives.BattleCharas).Player.Rotation += 0.3f;
            facings.Add(input.World.Party.Player!.Rotation);
        });

        Assert.That(result.Run.Passed, result.Run.ToString);
        Assert.That(facings.Distinct().Count(), Is.GreaterThan(3), "the player turned");
        Assert.That(result.At(P4ActionId.OrdainedStillnessKept), Is.EqualTo(new[] { MainTank }));
        Assert.That(result.At(P4ActionId.OrdainedStillnessFailed), Is.Empty);
    }

    private static IEnumerable<TestCaseData> EveryWayToMove()
    {
        yield return new TestCaseData((Action<Input>)(input => input.Hold(ResolvesAt - 0.5f, ResolvesAt + 0.5f, presses => presses.MovementInputActive = true,
            presses => presses.MovementInputActive = false))).SetArgDisplayNames("a key held");
        yield return new TestCaseData((Action<Input>)(input => input.CastFrom(ResolvesAt - 1.5f, 2.5f))).SetArgDisplayNames("a cast going");
        yield return new TestCaseData((Action<Input>)(input => input.PressOnTheFrame(ResolvesAt, 1))).SetArgDisplayNames("an action on the sampled frame");
        yield return new TestCaseData((Action<Input>)(input => input.Hold(ResolvesAt - 0.3f, ResolvesAt + 0.3f, presses => presses.IsJumping = true,
            presses => presses.IsJumping = false))).SetArgDisplayNames("a jump");
        yield return new TestCaseData((Action<Input>)(input => input.Hold(ResolvesAt - 1f, ResolvesAt + 1f, presses => presses.IsAutoAttacking = true,
            presses => presses.IsAutoAttacking = false))).SetArgDisplayNames("an auto-attack");
    }

    [TestCaseSource(nameof(EveryWayToMove))]
    public void UnderStillnessEachWayToMoveActOrAttackKillsThePlayerWithTheFailedRow(Action<Input> moves)
    {
        var result = Judged(TeaP4Order.Stillness, moves);

        Assert.That(result.Run.Deaths.Select(death => (death.Role, Reason(death.Cause))), Is.EqualTo(new[] { (MainTank, TeaP4Ordained.MovedUnderStillness) }),
            result.Run.ToString);
        Assert.That(result.At(P4ActionId.OrdainedStillnessFailed), Is.EqualTo(new[] { MainTank }));
    }

    [Test]
    public void UnderStillnessTheDebugDrivenSeatsWalkKillsIt()
    {
        var result = Judged(TeaP4Order.Stillness, input => input.WalkEast(ResolvesAt - 0.3f, 4.2f), human: false);

        Assert.That(result.Run.Deaths.Select(death => Reason(death.Cause)), Is.EqualTo(new[] { TeaP4Ordained.MovedUnderStillness }), result.Run.ToString);
    }

    // -- A pause round the resolve --

    // The player walks from 4.2 and is paused 0.2 s or two frames before the resolve, for 20 frames; ten frames in it keeps
    // its key down or lets go. The halt holds the clock and the resolve, and the activity is sampled again as the run
    // resumes: what the player does on resuming is what each order reads, not what it did as the pause began.
    [TestCase(TeaP4Order.Motion, true, true, 0.2f)]
    [TestCase(TeaP4Order.Motion, true, true, 2 * Frame)]
    [TestCase(TeaP4Order.Motion, false, false, 0.2f)]
    [TestCase(TeaP4Order.Motion, false, false, 2 * Frame)]
    [TestCase(TeaP4Order.Stillness, false, true, 0.2f)]
    [TestCase(TeaP4Order.Stillness, false, true, 2 * Frame)]
    [TestCase(TeaP4Order.Stillness, true, false, 0.2f)]
    [TestCase(TeaP4Order.Stillness, true, false, 2 * Frame)]
    public void APauseJustBeforeTheResolveJudgesWhatThePlayerDoesAsItResumes(TeaP4Order order, bool heldThrough, bool kept, float pausedBefore)
    {
        var halted = new List<float>();
        var result = Judged(order,
            input => input.Hold(ResolvesAt - 0.8f, ResolvesAt + 0.3f, presses => presses.MovementInputActive = true, presses => presses.MovementInputActive = false),
            eachFrame: PausedRoundTheResolve(pausedBefore, heldThrough, halted));

        Assert.Multiple(() =>
        {
            Assert.That(halted, Has.Count.EqualTo(20), "halted for 20 frames");
            Assert.That(halted, Has.All.EqualTo(halted[0]).And.All.LessThan(ResolvesAt), "the clock held short of the resolve");
            Assert.That(result.Run.Deaths.Count, Is.EqualTo(kept ? 0 : 1), result.Run.ToString);
            var row = (order, kept) switch
            {
                (TeaP4Order.Motion, true) => P4ActionId.OrdainedMotionKept,
                (TeaP4Order.Motion, false) => P4ActionId.OrdainedMotionFailed,
                (_, true) => P4ActionId.OrdainedStillnessKept,
                _ => P4ActionId.OrdainedStillnessFailed,
            };
            Assert.That(result.At(row), Is.EqualTo(new[] { MainTank }));
        });
    }

    private static Action<Input, Game> PausedRoundTheResolve(float pausedBefore, bool heldThrough, List<float> halted)
    {
        var asked = false;
        var frames = 0;
        return (input, game) =>
        {
            if (!asked && game.World.Events.Elapsed >= ResolvesAt - pausedBefore - Frame / 2f)
            {
                game.Pause();
                asked = true;
                return;
            }
            if (!game.UserPaused) return;
            halted.Add(game.World.Events.Elapsed);
            if (++frames == 10) input.Presses!.MovementInputActive = heldThrough;
            if (frames == 20) game.Resume();
        };
    }

    // -- Who is judged --

    // The bots stand still under Motion and walk under Stillness, from 4.0 to past the resolve: only the player's seat is
    // judged, and it keeps both orders.
    [TestCase(TeaP4Order.Motion)]
    [TestCase(TeaP4Order.Stillness)]
    public void ABotIsNeverJudged(TeaP4Order order)
    {
        var result = Judged(order, input =>
        {
            if (order == TeaP4Order.Motion)
                input.Hold(ResolvesAt - 0.5f, ResolvesAt + 0.5f, presses => presses.MovementInputActive = true, presses => presses.MovementInputActive = false);
            else input.World.Events.Add(ResolvesAt - 1f, () =>
            {
                foreach (var member in input.World.Party.ActiveMembers().Where(member => member is not SimPlayer))
                    member.MoveTo(member.Position + new Vector3(0f, 0f, 6f), 6f);
            });
        });

        Assert.That(result.Run.Passed, result.Run.ToString);
        Assert.That(result.At(order == TeaP4Order.Motion ? P4ActionId.OrdainedMotionKept : P4ActionId.OrdainedStillnessKept), Is.EqualTo(new[] { MainTank }));
    }

    [Test]
    public void ADeadPlayerIsNotJudged()
    {
        var result = Judged(TeaP4Order.Motion, input => input.World.Events.Add(2f,
            () => input.World.Party.Player!.Die(SimCharacterDeathExtensions.Environment, "the test")));

        Assert.That(result.Run.Deaths.Select(death => Reason(death.Cause)), Is.EqualTo(new[] { "the test" }), result.Run.ToString);
        Assert.That(result.At(P4ActionId.OrdainedMotionFailed).Concat(result.At(P4ActionId.OrdainedMotionKept)), Is.Empty);
    }

    // Hallowed Ground from 2.0 for 10 s: the order is no damage, and kills it all the same.
    [Test]
    public void AnInvulnerabilitySparesNobody()
    {
        var result = Judged(TeaP4Order.Motion, input => input.World.Events.Add(2f, () => input.World.Party.Player!.AddStatus(82, 10f)));

        Assert.That(result.Run.Deaths.Select(death => Reason(death.Cause)), Is.EqualTo(new[] { TeaP4Ordained.StoodStillUnderMotion }), result.Run.ToString);
    }

    [Test]
    public void UnderGodmodeTheBrokenOrderIsReportedOnce()
    {
        var result = Judged(TeaP4Order.Motion, _ => { }, godMode: true);

        Assert.That(result.Run.Deaths, Is.Empty, result.Run.ToString);
        Assert.That(result.Run.Chat.Count(line => line.Contains(TeaP4Ordained.StoodStillUnderMotion)), Is.EqualTo(1), () => string.Join(Environment.NewLine, result.Run.Chat));
    }

    // His bar shows the order: 18558 or 18559 on himself, at 1.0.
    [TestCase(TeaP4Order.Motion, P4ActionId.OrdainedMotion)]
    [TestCase(TeaP4Order.Stillness, P4ActionId.OrdainedStillness)]
    public void HisBarShowsTheOrder(TeaP4Order order, uint bar)
    {
        var result = Judged(order, input => input.Hold(ResolvesAt - 0.5f, ResolvesAt + 0.5f,
            presses => presses.MovementInputActive = order == TeaP4Order.Motion, presses => presses.MovementInputActive = false));

        var alexander = result.Run.Spawned(P4ActorId.PerfectAlexanderBase).Single();
        var casts = result.Run.Sent("cast", P4ActionId.OrdainedMotion, P4ActionId.OrdainedStillness);
        Assert.That(casts.Select(cast => (cast.ActionId, cast.Actor, cast.Target)), Is.EqualTo(new[] { (bar, alexander, alexander) }));
        Assert.That(casts[0].Time, Is.EqualTo(BarAt).Within(TimelineRun.FrameLate));
    }

    // Over at 4.0: neither the resolve nor his bar after it does anything.
    [Test]
    public void NothingIsJudgedOnceTheTimelineHasEnded()
    {
        var result = Judged(TeaP4Order.Motion, input =>
        {
            input.Fight.EndsHere(4f);
            input.Fight.OrdainedMotionOrStillness(4.5f, TeaP4Order.Stillness);
        });

        Assert.That(result.Run.Passed, result.Run.ToString);
        Assert.That(result.Run.Sent("ability", P4ActionId.OrdainedMotionFailed, P4ActionId.OrdainedMotionKept), Is.Empty);
        Assert.That(result.Run.Sent("cast", P4ActionId.OrdainedStillness), Is.Empty);
    }

    // A run reports a death's cause as the action's name with the reason in brackets.
    internal static string Reason(string cause)
        => cause.EndsWith(')') && cause.IndexOf(" (", StringComparison.Ordinal) is var open and >= 0 ? cause[(open + 2)..^1] : cause;

    // What a test does with the player's input and the world, on the run's clock.
    public sealed class Input(SimWorld world, TeaP4PerfectAlexander fight)
    {
        internal SimWorld World => world;
        internal TeaP4PerfectAlexander Fight => fight;
        internal FakePlayerPresses? Presses { get; set; }
        internal List<(float Before, int FramesBefore)> PressesOnFrames { get; } = [];

        internal void Hold(float from, float until, Action<FakePlayerPresses> on, Action<FakePlayerPresses> off)
        {
            world.Events.Add(from, () => on(Presses!));
            world.Events.Add(until, () => off(Presses!));
        }

        internal void CastFrom(float at, float seconds) => world.Events.Add(at, () =>
        {
            var player = ((FakeBattleCharas)Natives.BattleCharas).Player;
            (player.IsCasting, player.CurrentCastTime, player.TotalCastTime) = (true, 0f, seconds);
        });

        // Pressed after the sample of the frame `framesBefore` frames before the one `at` falls due on, so the frame
        // `framesBefore` - 1 before it samples it.
        internal void PressOnTheFrame(float at, int framesBefore) => PressesOnFrames.Add((at, framesBefore));

        internal void WalkEast(float at, float distance) => world.Events.Add(at, () =>
        {
            var player = world.Party.Player!;
            player.MoveTo(player.Position + new Vector3(distance, 0f, 0f), 6.5f);
        });
    }

    private sealed record Judgment(TimelineRunResult Run, Func<uint, IReadOnlyList<PartyRole>> At);

    // Spawned targetable as a later start spawns him; the order's bar at 1.0 and its resolve at 5.0, and a trailing event
    // keeps the run going to 7.0.
    private static Judgment Judged(TeaP4Order order, Action<Input> schedule, bool human = true, bool godMode = false,
        IReadOnlyList<(float At, float Seconds)>? longFrames = null, Action<Input, Game>? eachFrame = null)
    {
        TeaP4PerfectAlexander? piece = null;
        TeaPresses? presses = null;
        Input? input = null;
        Dictionary<string, PartyRole> seats = [];
        var run = TimelineRun.Execute(world =>
        {
            presses = new TeaPresses(world);
            var fight = piece = new TeaP4PerfectAlexander(world, presses);
            fight.Spawn(targetable: true);
            input = new Input(world, fight);
            world.Events.Add(0f, () => input.Presses = FakePlayerPresses.Install());
            world.Events.Add(0.1f, () => TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => new Vector2(0f, 12f))));
            world.Events.Add(0.4f, () => seats = TimelineRun.Seats(world));
            fight.OrdainedMotionOrStillness(BarAt, order);
            fight.Ordained.Resolve(ResolvesAt, order);
            schedule(input);
            world.Events.Add(7f, () => { });
        }, new TimelineRunOptions
        {
            Phase = TeaZone.P4,
            HumanPlayer = human,
            PlayerRole = MainTank,
            GodMode = godMode,
            LongFrames = longFrames ?? [],
            EachFrame = eachFrame is null ? null : game => eachFrame(input!, game),
            Tick = () =>
            {
                piece?.Tick();
                if (input is not { Presses: { } fake }) return;
                // The scheduler's own float sums: the frame after this one is k + 1, and it samples a press made now.
                var elapsed = input.World.Events.Elapsed;
                foreach (var (at, framesBefore) in input.PressesOnFrames)
                {
                    var next = elapsed + Frame;
                    var sampled = next;
                    for (var i = 1; i < framesBefore; i++) sampled += Frame;
                    if (sampled < at && sampled + Frame >= at) fake.Press();
                }
            },
        });
        presses?.Dispose();
        return new Judgment(run, actionId => run.Sent("ability", actionId).Select(cast => seats[cast.Target]).ToList());
    }
}
