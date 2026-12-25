using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// A limit break holds its user through its cast bar and the animation lock after it: they neither walk nor act, and a
// walk they were sent on waits. How long depends on the action alone. The off-tank is the local player.
public class LimitBreakLockTests
{
    private const float PressedAt = 1f;
    private const float WalkSpeed = 6f;

    private static uint LimitBreak(PartyRole seat, int level = 3) => LimitBreakHandler.ActionId(Job(seat), level);

    private static uint Job(PartyRole seat) => PartyPresets.Standard[(int)seat].ClassJob;

    [SetUp]
    public void InstallGame() => FakeGame.Install();

    [TestCase(new uint[] { 19, 21, 32, 37 }, 1.93f, 3.86f, 3.86f, TestName = "Tanks")]
    [TestCase(new uint[] { 24, 28, 33, 40 }, 2.1f, 5.13f, 8.1f, TestName = "Healers")]
    [TestCase(new uint[] { 20, 22, 30, 34, 39, 41 }, 3.86f, 3.86f, 3.7f, TestName = "Melees")]
    [TestCase(new uint[] { 23, 31, 38 }, 3.1f, 3.1f, 3.7f, TestName = "Physical ranged")]
    [TestCase(new uint[] { 25, 27, 35, 42 }, 3.1f, 5.1f, 8.1f, TestName = "Casters")]
    public void EveryJobsLockAtEveryLevel(uint[] jobs, float level1, float level2, float level3)
        => Assert.That(jobs.Select(job => Enumerable.Range(1, 3).Select(level => LimitBreakLock.Seconds(LimitBreakHandler.ActionId(job, level))).ToArray()),
                       Is.All.EqualTo(new float?[] { level1, level2, level3 }));

    [Test]
    public void AnyOtherActionHasNone() => Assert.That(LimitBreakLock.Seconds(JobActions.Provoke), Is.Null);

    // Sent on half a second after the press, a bot stands where it pressed until its bar and its lock are over.
    [TestCase(MainTank, 0f, 3.86f)]
    [TestCase(RegenHealer, 2f, 8.1f)]
    [TestCase(MeleeDpsA, 4.5f, 3.7f)]
    [TestCase(PhysRangedDps, 4.5f, 3.7f)]
    [TestCase(CasterDps, 4.5f, 8.1f)]
    public void ABotStandsThroughItsBarAndItsLock(PartyRole seat, float castSeconds, float lockSeconds)
    {
        var freeAt = PressedAt + castSeconds + lockSeconds;
        var spots = new Dictionary<string, Vector3>();
        var run = TimelineRun.Execute(world =>
        {
            var party = world.Party;
            world.Events.Add(0.5f, () => TimelineRun.Place(world, seat, 0f, 0f));
            world.Events.Add(PressedAt, () => Start(party, seat, castSeconds));
            world.Events.Add(PressedAt + castSeconds, () => PartyLimitBreakCast.Resolve(party, party.Get(seat)!, LimitBreak(seat), party.Get(OffTank)!));
            world.Events.Add(PressedAt + 0.5f, () => party.Get(seat)!.MoveTo(new Vector3(0f, 0f, 15f), WalkSpeed));
            world.Events.Add(freeAt - 0.05f, () => spots["held"] = party.Get(seat)!.Position);
            world.Events.Add(freeAt + 1f, () => spots["free"] = party.Get(seat)!.Position);
        }, new TimelineRunOptions { PlayerRole = OffTank });

        Assert.That(run.Passed, run.ToString);
        Assert.That(spots["held"].Z, Is.EqualTo(0f).Within(0.01f), "held");
        Assert.That(spots["free"].Z, Is.EqualTo(WalkSpeed).Within(3 * ScenarioRun.FrameSeconds * WalkSpeed), "a second's walk after");
        Assert.That(run.Rows.Single(r => r["kind"] == "ability" && r["id"] == $"{LimitBreak(seat)}")["anim_lock"], Is.EqualTo(SimTimeline.F(lockSeconds)));
    }

    // Its other actions do nothing meanwhile: a tank's Rampart waits.
    [Test]
    public void ABotActsAgainOnlyOnceItsLockIsOver()
    {
        const uint rampart = 7531;
        const ushort rampartStatus = 1191;
        var up = new Dictionary<float, bool>();
        var run = TimelineRun.Execute(world =>
        {
            var party = world.Party;
            world.Events.Add(PressedAt, () => PartyLimitBreakCast.Resolve(party, party.Get(MainTank)!, LimitBreak(MainTank), party.Get(MainTank)!));
            foreach (var at in new[] { PressedAt + 3.8f, PressedAt + 3.95f })
                world.Events.Add(at, () =>
                {
                    ((ISimPartyMember)party.Get(MainTank)!).UseAction(rampart);
                    up[at] = party.Get(MainTank)!.HasStatus(rampartStatus);
                });
        }, new TimelineRunOptions { PlayerRole = OffTank, UserActionsEnabled = true });

        Assert.That(run.Passed, run.ToString);
        Assert.That(up.Values, Is.EqualTo(new[] { false, true }));
    }

    // Sent off at a sprint meanwhile, it presses Sprint as the walk sets off.
    [Test]
    public void ASprintOrderedInTheLockIsPressedAsItEnds()
    {
        const float lockSeconds = 3.86f;
        var sprints = new Dictionary<float, bool>();
        var run = TimelineRun.Execute(world =>
        {
            var party = world.Party;
            var tank = party.Get(MainTank)!;
            world.Events.Add(0.5f, () => TimelineRun.Place(world, MainTank, 0f, 0f));
            world.Events.Add(PressedAt, () => PartyLimitBreakCast.Resolve(party, tank, LimitBreak(MainTank), tank));
            world.Events.Add(PressedAt + 0.5f, () =>
            {
                ((ISimPartyMember)tank).UseAction(JobActions.Sprint);
                tank.MoveTo(new Vector3(0f, 0f, 15f), WalkSpeed);
            });
            foreach (var at in new[] { PressedAt + lockSeconds - 0.05f, PressedAt + lockSeconds + 0.1f })
                world.Events.Add(at, () => sprints[at] = tank.HasStatus(JobActions.SprintStatus));
        }, new TimelineRunOptions { PlayerRole = OffTank });

        Assert.That(run.Passed, run.ToString);
        Assert.That(sprints.Values, Is.EqualTo(new[] { false, true }));
    }

    // The player's own, heard as it resolves: the server's conditions hold them for the lock, and so does a driver's walk.
    [Test]
    public void ThePlayerIsHeldFromTheResolveOfTheirOwn([Values] bool resolveYourOwnActions)
    {
        const float resolvedAt = 2f, lockSeconds = 3.86f;
        var held = new List<(float At, bool On)>();
        var spots = new Dictionary<string, float>();
        var run = TimelineRun.Execute(world =>
        {
            world.Events.Add(0.5f, () => TimelineRun.Place(world, OffTank, 0f, 0f));
            world.Events.Add(resolvedAt, () => ((FakeUserActions)Natives.UserActions).Act(
                new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, LimitBreak(OffTank), 0)));
            world.Events.Add(resolvedAt + 0.5f, () => world.Party.Player!.MoveTo(new Vector3(0f, 0f, 15f), WalkSpeed));
            world.Events.Add(resolvedAt + lockSeconds - 0.05f, () => spots["held"] = world.Party.Player!.Position.Z);
            world.Events.Add(resolvedAt + lockSeconds + 1f, () => spots["free"] = world.Party.Player!.Position.Z);
        }, new TimelineRunOptions
        {
            PlayerRole = OffTank,
            UserActionsEnabled = resolveYourOwnActions,
            EachFrame = game =>
            {
                var on = Natives.PlayerConditions.StatusAffliction;
                if (held.Count == 0 ? on : held[^1].On != on) held.Add((game.World.Events.Elapsed, on));
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(held.Select(h => h.On), Is.EqualTo(new[] { true, false }));
        Assert.That(held[0].At, Is.EqualTo(resolvedAt).Within(TimelineRun.FrameLate));
        Assert.That(held[1].At, Is.EqualTo(resolvedAt + lockSeconds).Within(TimelineRun.FrameLate));
        Assert.That(spots["held"], Is.EqualTo(0f).Within(0.01f), "held");
        Assert.That(spots["free"], Is.GreaterThan(WalkSpeed / 2f), "walks on after");
    }

    // A pause lets the player walk, and what is left of their lock waits for the resume.
    [Test]
    public void APauseLetsThePlayerWalkAndKeepsTheRestOfTheLock()
    {
        const float resolvedAt = 2f, lockSeconds = 3.86f, pausedAt = 3f;
        var whilePaused = new List<bool>();
        float? resumedAt = null, freeAt = null;
        var run = TimelineRun.Execute(world =>
        {
            world.Events.Add(resolvedAt, () => ((FakeUserActions)Natives.UserActions).Act(
                new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, LimitBreak(OffTank), 0)));
            world.Events.Add(resolvedAt + lockSeconds + 1f, () => { });
        }, new TimelineRunOptions
        {
            PlayerRole = OffTank,
            EachFrame = game =>
            {
                var now = game.World.Events.Elapsed;
                var held = Natives.PlayerConditions.StatusAffliction;
                if (game.UserPaused) whilePaused.Add(held);
                if (now >= pausedAt && whilePaused.Count == 0 && !game.UserPaused) game.Pause();
                if (whilePaused.Count == 30 && game.UserPaused)
                {
                    game.Resume();
                    resumedAt = now;
                }
                if (resumedAt is not null && now > resumedAt + 0.1f && !held) freeAt ??= now;
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(whilePaused.Skip(1), Is.Not.Empty.And.All.False, "rooted while paused");
        Assert.That(resumedAt, Is.EqualTo(pausedAt).Within(TimelineRun.FrameLate));
        Assert.That(freeAt, Is.EqualTo(resolvedAt + lockSeconds).Within(TimelineRun.FrameLate), "the lock's end on the run's clock");
    }

    // The freeze after a death stops the clock for good, and leaves nobody rooted.
    [Test]
    public void TheFreezeAfterADeathLetsThePlayerGo()
    {
        const float resolvedAt = 6f;
        var held = new List<bool>();
        TimelineRun.Execute(world =>
        {
            world.Events.Add(1.5f, () => world.Party.Get(MeleeDpsA)!.Die(0, "the test's"));
            world.Events.Add(resolvedAt, () => ((FakeUserActions)Natives.UserActions).Act(
                new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, LimitBreak(OffTank), 0)));
            world.Events.Add(20f, () => { });
        }, new TimelineRunOptions { PlayerRole = OffTank, HumanPlayer = true, EachFrame = _ => held.Add(Natives.PlayerConditions.StatusAffliction) });

        Assert.That(held, Does.Contain(true), "held before the freeze");
        Assert.That(held[^1], Is.False);
    }

    // The others' clients play on through the freeze, and a limit break heard from one then would root its player for good.
    [Test]
    public void ALimitBreakHeardInTheFreezeHoldsNobody()
    {
        var held = new List<bool>();
        TimelineRun.Execute(world =>
        {
            world.Events.Add(1.5f, () => world.Party.Get(MeleeDpsA)!.Die(0, "the test's"));
            world.Events.Add(3f, () => world.Party.HearActing(world.Party.Get(RegenHealer)!, LimitBreak(RegenHealer)));
            world.Events.Add(3.1f, () => held.Add(world.Party.Get(RegenHealer)!.HeldByLimitBreak));
            world.Events.Add(20f, () => { });
        }, new TimelineRunOptions
        {
            PlayerRole = OffTank,
            HumanPlayer = true,
            EachFrame = game =>
            {
                if (!game.Paused || held.Count > 1) return;
                game.World.Party.HearActing(game.World.Party.Get(MainTank)!, LimitBreak(MainTank));
                held.Add(game.World.Party.Get(MainTank)!.HeldByLimitBreak);
            },
        });

        Assert.That(held, Is.EqualTo(new[] { true, false }));
    }

    // The resolve tells every client the lock, in tenths and one short.
    [TestCase(MainTank, 1, 18u)]
    [TestCase(MainTank, 3, 37u)]
    [TestCase(RegenHealer, 3, 80u)]
    [TestCase(MeleeDpsA, 3, 36u)]
    [TestCase(PhysRangedDps, 3, 36u)]
    [TestCase(CasterDps, 3, 80u)]
    public void TheResolveCarriesTheLock(PartyRole seat, int level, uint expected)
    {
        var run = TimelineRun.Execute(world => world.Events.Add(PressedAt, () =>
            PartyLimitBreakCast.Resolve(world.Party, world.Party.Get(seat)!, LimitBreak(seat, level), world.Party.Get(OffTank)!)),
            new TimelineRunOptions { PlayerRole = OffTank });

        Assert.That(run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x48").Select(r => r["p"].Split(',')[2]).ToList(),
                    Has.Count.EqualTo(8).And.All.EqualTo($"0x{expected:X}"));
    }

    private static void Start(SimParty party, PartyRole seat, float castSeconds)
        => PartyLimitBreakCast.Start(party, party.Get(seat)!, LimitBreak(seat), party.Get(OffTank)!, castSeconds);
}
