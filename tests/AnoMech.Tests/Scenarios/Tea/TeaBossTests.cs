using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Tests;

// One boss on its own: the Liquid Hand (hitbox 1.6) on the centre facing south, everyone far north unless a test puts
// them elsewhere, ticked as an owner ticks it. Its walks are the tests' own, so every distance and speed here is the
// record's, with the Hand's hitbox and a player's (0.5) added, centre to centre.
public class TeaBossTests
{
    private static readonly TeaBossWalk Slow = new(Speed: 4f, StopsPastTheHitboxes: 1f, SetsOffPastTheHitboxes: 5f);
    private static readonly TeaBossWalk Brisk = new(Speed: 12f, StopsPastTheHitboxes: 3f, SetsOffPastTheHitboxes: 4f);

    private const float Hitboxes = 2.1f;
    private const float East = MathF.PI / 2f;
    private const float North = MathF.PI;
    private const float West = -MathF.PI / 2f;

    // Its target just inside its set-off distance from 0.5, then 16 y east from 3.0.
    [Test]
    public void ItStandsStillWhileItsTargetIsInReachAndBeyondItWalksAtItsSpeedToWhereItStops([Values] bool brisk)
    {
        var walk = brisk ? Brisk : Slow;
        var reach = 0f;
        (float At, Vector3 Position) early = default, later = default;
        (Vector3 Position, float Off) stood = (default, float.NaN);
        var rests = float.NaN;
        var run = OneBoss(walk, (world, boss) =>
        {
            world.Events.Add(0.5f, () =>
            {
                var tank = world.Party.Get(MainTank)!;
                reach = boss.Enemy!.HitboxRadius + tank.HitboxRadius;
                TimelineRun.Place(world, MainTank, reach + walk.SetsOffPastTheHitboxes - 0.2f, 0f);
                boss.SetTarget(tank);
            });
            world.Events.Add(2.9f, () => stood = (boss.Position(), OffItsTarget(boss)));
            world.Events.Add(3f, () => TimelineRun.Place(world, MainTank, 16f, 0f));
            world.Events.Add(3.2f, () => early = (world.Events.Elapsed, boss.Position()));
            world.Events.Add(3.5f, () => later = (world.Events.Elapsed, boss.Position()));
            world.Events.Add(8f, () => rests = TeaParty.Apart(boss.Position(), world.Party.Get(MainTank)!.Position));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(reach, Is.EqualTo(Hitboxes).Within(0.01f));
        Assert.That(stood.Position, Is.EqualTo(Vector3.Zero), "inside its set-off distance it stands");
        Assert.That(stood.Off, Is.Zero.Within(0.02f), "turned to its target");
        Assert.That(TeaParty.Apart(early.Position, later.Position) / (later.At - early.At), Is.EqualTo(walk.Speed).Within(0.01f), "its speed");
        Assert.That(rests, RestsWithinItsStop(walk), "where it comes to rest");
    }

    [Test]
    public void ABossWithNoTargetStaysWhereItIs()
    {
        var stands = new Vector3(1f, 0f, 1f);
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.5f, () => TimelineRun.Place(world, MainTank, 16f, 0f));
            world.Events.Add(3f, () => stands = boss.Position());
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(stands, Is.EqualTo(Vector3.Zero));
    }

    // Given the main tank, 12 y east, at 0.5; spawned from an event at 1.0.
    [Test]
    public void ATargetGivenBeforeItIsSpawnedIsTakenUpAsItSpawns()
    {
        Dictionary<string, PartyRole> seats = [];
        var rests = float.NaN;
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.4f, () => seats = TimelineRun.Seats(world));
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 12f, 0f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(1f, () => boss.Spawn(TheHand(new Placement(Vector3.Zero, 0f))));
            world.Events.Add(8f, () => rests = TeaParty.Apart(boss.Position(), world.Party.Get(MainTank)!.Position));
        }, spawned: false);

        Assert.That(run.Passed, run.ToString);
        var shown = Shown(run, seats);
        Assert.That(shown.Select(s => s.Target), Is.EqualTo(new[] { MainTank }));
        Assert.That(shown[0].At, Is.EqualTo(1f).Within(TimelineRun.FrameLate), "as it spawns");
        Assert.That(rests, RestsWithinItsStop(Slow), "and walks after it");
    }

    // The client has the actor 8 frames after its spawn at 1.0 and drops what is written to it before. Its target, given
    // at 0.6, stands 12 y east.
    [Test]
    public void TurnedBeforeTheClientHasItItIsShownItsTargetOnceItIsThereAndDoesNotWalkMeanwhile()
    {
        Dictionary<string, PartyRole> seats = [];
        var positions = new List<Vector3>();
        var rests = float.NaN;
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.4f, () => seats = TimelineRun.Seats(world));
            world.Events.Add(0.5f, () => ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (8, 8));
            world.Events.Add(0.6f, () =>
            {
                TimelineRun.Place(world, MainTank, 12f, 0f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(1f, () => boss.Spawn(TheHand(new Placement(Vector3.Zero, 0f))));
            foreach (var at in new[] { 1.05f, 1.12f })
                world.Events.Add(at, () => positions.Add(boss.Position()));
            world.Events.Add(8f, () => rests = TeaParty.Apart(boss.Position(), world.Party.Get(MainTank)!.Position));
        }, spawned: false);

        Assert.That(run.Passed, run.ToString);
        Assert.That(positions, Is.All.EqualTo(Vector3.Zero), "it did not walk before the client had it");
        var shown = Shown(run, seats);
        Assert.That(shown.Select(s => s.Target), Is.EqualTo(new[] { MainTank }));
        Assert.That(shown[0].At, Is.EqualTo(1f + 8 * ScenarioRun.FrameSeconds).Within(0.05f), "on the first frame the client had it");
        Assert.That(rests, RestsWithinItsStop(Slow), "and walks after it from then on");
    }

    // Walking after the main tank, 14 y east, it is held at 1.5. The main tank goes 14 y south at 2.0, the boss is given
    // the off tank, 14 y west, at 2.5, and it is let go at 3.5.
    [Test]
    public void HeldItKeepsItsSpotAndFacingAndOnceLetGoTakesUpTheTargetItWasGivenMeanwhile()
    {
        Dictionary<string, PartyRole> seats = [];
        var seen = new List<(Vector3 Position, float Rotation, PartyRole? Target, bool Held)>();
        var rests = float.NaN;
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.4f, () => seats = TimelineRun.Seats(world));
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 14f, 0f);
                TimelineRun.Place(world, OffTank, -14f, 0f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(1.5f, boss.KeepItsFacing);
            world.Events.Add(2f, () => TimelineRun.Place(world, MainTank, 0f, 14f));
            world.Events.Add(2.5f, () => boss.SetTarget(world.Party.Get(OffTank)!));
            world.Events.Add(3.5f, boss.TurnBackToItsTarget);
            foreach (var at in new[] { 1.6f, 3.4f, 3.6f })
                world.Events.Add(at, () => seen.Add((boss.Position(), boss.Enemy!.Rotation, Seat(boss.Target), boss.KeepsItsFacing)));
            world.Events.Add(9f, () => rests = TeaParty.Apart(boss.Position(), world.Party.Get(OffTank)!.Position));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen[0].Position.X, Is.InRange(2f, 6f), "it had walked a second east");
            Assert.That(seen[1].Position, Is.EqualTo(seen[0].Position), "held, it stays");
            Assert.That(Turn(seen[0].Rotation, East), Is.Zero.Within(0.02f), "facing east");
            Assert.That(seen[1].Rotation, Is.EqualTo(seen[0].Rotation), "and keeps that facing");
            Assert.That(seen.Select(s => (s.Target, s.Held)), Is.EqualTo(new[] { ((PartyRole?)MainTank, true), (OffTank, true), (OffTank, false) }));
            var shown = Shown(run, seats);
            Assert.That(shown.Select(s => s.Target), Is.EqualTo(new[] { MainTank, OffTank }), "shown the off tank only once let go");
            Assert.That(shown[1].At, Is.EqualTo(3.5f).Within(TimelineRun.FrameLate));
            Assert.That(rests, RestsWithinItsStop(Slow), "then it walks after the off tank");
        });
    }

    // The client has the actor 8 frames after its spawn at 1.0 and drops what is written to it before. Its target, given
    // at 0.6, stands 12 y east, and it is spawned facing it. It is held at 0.7, before it is spawned, or at 1.05, before
    // the client has it; its target goes 12 y north at 1.5, and it is let go at 2.0.
    [Test]
    public void HeldBeforeTheClientHasItItKeepsItsFacingAndIsShownItsTargetOnlyOnceLetGo([Values(0.7f, 1.05f)] float heldAt)
    {
        Dictionary<string, PartyRole> seats = [];
        var facing = new List<float>();
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.4f, () => seats = TimelineRun.Seats(world));
            world.Events.Add(0.5f, () => ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (8, 8));
            world.Events.Add(0.6f, () =>
            {
                TimelineRun.Place(world, MainTank, 12f, 0f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(heldAt, boss.KeepItsFacing);
            world.Events.Add(1f, () => boss.Spawn(TheHand(new Placement(Vector3.Zero, East))));
            world.Events.Add(1.5f, () => TimelineRun.Place(world, MainTank, 0f, -12f));
            world.Events.Add(2f, boss.TurnBackToItsTarget);
            foreach (var at in new[] { 1.9f, 2.5f })
                world.Events.Add(at, () => facing.Add(boss.Enemy!.Rotation));
        }, spawned: false);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Turn(facing[0], East), Is.Zero.Within(0.01f), "held, it keeps its facing whatever its target does");
            Assert.That(Turn(facing[1], North), Is.Zero.Within(0.02f), "let go, it turns to its target");
            var shown = Shown(run, seats);
            Assert.That(shown.Select(s => s.Target), Is.EqualTo(new[] { MainTank }), "shown its target once");
            Assert.That(shown[0].At, Is.EqualTo(2f).Within(TimelineRun.FrameLate), "as it is let go");
        });
    }

    // Held at 1.0 and stood on (5, 5) facing west at 2.0, with its target 14 y east.
    [Test]
    public void StoodWhileHeldItStaysThereAsItWasPut()
    {
        var seen = new List<(Vector3 Position, float Rotation)>();
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 14f, 0f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(1f, boss.KeepItsFacing);
            world.Events.Add(2f, () =>
            {
                boss.Stand(new Placement(new Vector3(5f, 0f, 5f), West));
                seen.Add((boss.Position(), boss.Enemy!.Rotation));
            });
            world.Events.Add(4f, () => seen.Add((boss.Position(), boss.Enemy!.Rotation)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(seen.Select(s => s.Position), Is.All.EqualTo(new Vector3(5f, 0f, 5f)));
        Assert.That(seen.Select(s => Turn(s.Rotation, West)), Is.All.Zero.Within(0.01f));
    }

    // Walking after the main tank, 14 y east, it is stood at 1.5 on (12, 3), 3.6 y from its target and so within reach,
    // facing north.
    [Test]
    public void StoodWithinReachOfItsTargetItStopsThereAndTurnsToIt()
    {
        var seen = new List<Vector3>();
        var off = float.NaN;
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 14f, 0f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(1.5f, () => boss.Stand(new Placement(new Vector3(12f, 0f, 3f), North)));
            foreach (var at in new[] { 1.55f, 4f })
                world.Events.Add(at, () => seen.Add(boss.Position()));
            world.Events.Add(4f, () => off = OffItsTarget(boss));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.All.EqualTo(new Vector3(12f, 0f, 3f)));
        Assert.That(off, Is.Zero.Within(0.02f), "turned to its target");
    }

    // It comes to rest 3.1 y short of the main tank, 14 y east, and leaves at 4.0: defeated, its corpse gone 2.7 s
    // later, or faded out, gone 1.3 s later.
    [Test]
    public void WhereItStoodIsStillKnownOnceItHasLeft([Values] bool defeated)
    {
        var (atRest, gone) = (new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, 1f));
        var active = true;
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 14f, 0f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(3.9f, () => atRest = boss.Position());
            world.Events.Add(4f, () =>
            {
                if (defeated) boss.Enemy!.Defeat(corpseFadeDelay: 1f);
                else boss.Enemy!.FadeOut();
            });
            world.Events.Add(8f, () => (gone, active) = (boss.Position(), boss.Enemy!.IsActive));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(atRest.Z, Is.Zero.Within(0.01f), $"at rest on {atRest}");
        Assert.That(14f - atRest.X, RestsWithinItsStop(Slow), $"at rest on {atRest}");
        Assert.That(active, Is.False, "it has left");
        Assert.That(gone, Is.EqualTo(atRest));
    }

    // Listed by hand, it stands with the main tank 4 y east, in reach, until the main tank goes 16 y east at 3.0; it
    // leaves at 3.3, walking after it.
    [Test]
    public void LeavingItStopsTurnsUntargetableAndLeavesTheEnemyListWithoutDyingAndFadesOut()
    {
        var seen = new List<(Vector3 Position, bool Dead, bool Targetable, bool Listed, bool There)>();
        var run = OneBoss(Slow, (world, boss) =>
        {
            boss.Spawn(TheHand(new Placement(Vector3.Zero, 0f), listed: EnemyListMode.Manual));
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 4f, 0f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(3f, () => TimelineRun.Place(world, MainTank, 16f, 0f));
            world.Events.Add(3.3f, boss.Leave);
            foreach (var at in new[] { 3.25f, 3.35f, 4.5f, 4.7f })
                world.Events.Add(at, () =>
                {
                    var enemy = boss.Enemy!;
                    seen.Add((boss.Position(), enemy.Dead, enemy.Targetable, enemy.InEnemyList, enemy.IsActive));
                });
        }, spawned: false);

        Assert.That(run.Passed, run.ToString);
        var actor = run.Spawned(P1BNpcBaseId.LiquidHand).Single();
        Assert.Multiple(() =>
        {
            Assert.That(seen[0].Position.X, Is.GreaterThan(0.5f), "walking after the main tank");
            Assert.That(seen.Select(s => (s.Dead, s.Targetable, s.Listed, s.There)),
                Is.EqualTo(new[] { (false, true, true, true), (false, false, false, true), (false, false, false, true), (false, false, false, false) }));
            Assert.That(seen.Skip(2).Select(s => s.Position), Is.All.EqualTo(seen[1].Position), "it stays where it stopped, and that is known once it has gone");
            Assert.That(At(run, "ac", actor, "0x25F"), Is.EqualTo(new[] { 3.3f }).Within(TimelineRun.FrameLate), "it fades out as it leaves");
            Assert.That(At(run, "ac", actor, "0xE"), Is.Empty, "no death");
            Assert.That(At(run, "despawn", actor), Is.EqualTo(new[] { 4.6f }).Within(TimelineRun.FrameLate), "gone once faded");
        });
    }

    // Its target 4 y east, in reach. It starts a 4 s bar at 1.0, which shows and does nothing else, and its target goes
    // 14 y south at 1.5.
    [Test]
    public void ItNeitherTurnsNorWalksThroughACast()
    {
        var seen = new List<(Vector3 Position, float Rotation)>();
        var (off, rests) = (float.NaN, float.NaN);
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 4f, 0f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(1f, () => boss.Enemy!.Cast(P1ActionId.Cascade));
            world.Events.Add(1.5f, () => TimelineRun.Place(world, MainTank, 0f, 14f));
            foreach (var at in new[] { 1.4f, 1.6f, 4.5f })
                world.Events.Add(at, () => seen.Add((boss.Position(), boss.Enemy!.Rotation)));
            world.Events.Add(10f, () => (off, rests) = (OffItsTarget(boss), TeaParty.Apart(boss.Position(), world.Party.Get(MainTank)!.Position)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen.Select(s => s.Position), Is.All.EqualTo(Vector3.Zero), "it stands through the bar");
            Assert.That(seen.Select(s => Turn(s.Rotation, East)), Is.All.Zero.Within(0.02f), "still facing where its target stood as the bar began");
            Assert.That(off, Is.Zero.Within(0.02f), "after it, it turns");
            Assert.That(rests, RestsWithinItsStop(Slow), "and walks");
        });
    }

    // Walking after the main tank, 14 y east, when the main tank dies at 1.5.
    [Test]
    public void ADeadTargetStopsItWhereItIs()
    {
        var seen = new List<Vector3>();
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 14f, 0f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(1.5f, () => world.Party.Get(MainTank)!.Die(P1ActionId.Splash));
            foreach (var at in new[] { 1.55f, 4f })
                world.Events.Add(at, () => seen.Add(boss.Position()));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MainTank }), run.ToString);
        Assert.That(seen[0].X, Is.InRange(2f, 6f), "it had walked a second east");
        Assert.That(seen[1], Is.EqualTo(seen[0]), "and stopped there");
    }

    // Spawned as the run starts: one unseen and untargetable, listed by hand; one seen and targetable, listed by hand;
    // one always listed. The unseen one turns targetable at 1.0, and so does the always listed one.
    [Test]
    public void ListedByHandABossIsOnTheEnemyListWhileItCanBeTargeted()
    {
        var seen = new List<(bool Listed, bool Targetable)[]>();
        var run = OneBoss(Slow, (world, unseen) =>
        {
            var shown = new TeaBoss(world, Slow);
            var always = new TeaBoss(world, Slow);
            unseen.Spawn(TheHand(new Placement(Vector3.Zero, 0f), targetable: false, listed: EnemyListMode.Manual, visibility: SpawnVisibility.HiddenUntilShown));
            shown.Spawn(TheHand(new Placement(new Vector3(5f, 0f, 0f), 0f), listed: EnemyListMode.Manual));
            always.Spawn(TheHand(new Placement(new Vector3(-5f, 0f, 0f), 0f)));
            TeaBoss[] bosses = [unseen, shown, always];
            foreach (var at in new[] { 0.5f, 1.5f })
                world.Events.Add(at, () => seen.Add(bosses.Select(boss => (boss.Enemy!.InEnemyList, boss.Enemy.Targetable)).ToArray()));
            world.Events.Add(1f, () =>
            {
                unseen.TurnTargetable();
                always.TurnTargetable();
            });
        }, spawned: false);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings, Has.None.Contains("SetInEnemyList"), "nothing asked of the list of a boss always on it");
        Assert.That(seen[0], Is.EqualTo(new[] { (false, false), (true, true), (true, true) }), "as spawned");
        Assert.That(seen[1], Is.EqualTo(new[] { (true, true), (true, true), (true, true) }), "the unseen one turned targetable");
        Assert.That(run.Rows.Where(row => row["kind"] == "spawn" && row["id"] == P1BNpcBaseId.LiquidHand.ToString()).Select(row => row["detail"].Contains("visibility=HiddenUntilShown")),
            Is.EqualTo(new[] { true, false, false }), "drawn only once shown");
    }

    // -- Provoke --
    // The main tank holds it from 0.5, 4 y east, and the off tank stands 4 y west, both in its reach. A Provoke is the
    // record the run's listener reports, handed to it as its owner hands one.

    // The off tank's, heard at 1.0 `heardLate` after its press.
    [Test]
    public void AProvokeGivesItToWhoeverPressedItTakesHoldAfterThePressAndNotSooner([Values(0.38f, 0.67f)] float takesHold, [Values(0f, 0.2f)] float heardLate)
    {
        Dictionary<string, PartyRole> seats = [];
        var targets = new List<PartyRole?>();
        var takesHoldAt = 1f - heardLate + takesHold;
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.4f, () => seats = TimelineRun.Seats(world));
            world.Events.Add(0.5f, () => TheTanksBeside(world, boss));
            world.Events.Add(1f, () => boss.Hear(Provoke(world, boss, OffTank, pressedAt: 1f - heardLate), takesHold, () => true));
            foreach (var at in new[] { takesHoldAt - 0.05f, takesHoldAt + 0.05f })
                world.Events.Add(at, () => targets.Add(Seat(boss.Target)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(targets, Is.EqualTo(new PartyRole?[] { MainTank, OffTank }), "counted from the press");
        var shown = Shown(run, seats);
        Assert.That(shown.Select(s => s.Target), Is.EqualTo(new[] { MainTank, OffTank }));
        Assert.That(shown[1].At, Is.EqualTo(takesHoldAt).Within(TimelineRun.FrameLate), "shown its new target as it takes hold");
    }

    // A second boss 5 y south, also on the main tank; the off tank's Provoke at 1.0 is aimed at it, and both hear it.
    [Test]
    public void AProvokeGoesToTheBossItWasAimedAtAndToNoOther()
    {
        var targets = new List<(PartyRole? It, PartyRole? TheOther)>();
        var run = OneBoss(Slow, (world, boss) =>
        {
            var other = new TeaBoss(world, Slow);
            other.Spawn(TheHand(new Placement(new Vector3(0f, 0f, 5f), 0f)));
            world.Events.Add(0.5f, () =>
            {
                TheTanksBeside(world, boss);
                other.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(1f, () =>
            {
                var provoke = Provoke(world, other, OffTank);
                boss.Hear(provoke, 0.5f, () => true);
                other.Hear(provoke, 0.5f, () => true);
            });
            world.Events.Add(2f, () => targets.Add((Seat(boss.Target), Seat(other.Target))));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(targets, Is.EqualTo(new[] { ((PartyRole?)MainTank, (PartyRole?)OffTank) }));
    }

    // Its target 4 y east, in reach, and the off tank 14 y south. It starts a 4 s bar at 1.0, and the off tank's Provoke
    // at 1.5 takes hold at 2.0, inside it.
    [Test]
    public void AProvokeThatTakesHoldInsideACastChangesItsTargetAtOnceAndMovesItOnlyAfter()
    {
        var seen = new List<(PartyRole? Target, Vector3 Position, float Rotation)>();
        var (off, rests) = (float.NaN, float.NaN);
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 4f, 0f);
                TimelineRun.Place(world, OffTank, 0f, 14f);
                boss.SetTarget(world.Party.Get(MainTank)!);
            });
            world.Events.Add(1f, () => boss.Enemy!.Cast(P1ActionId.Cascade));
            world.Events.Add(1.5f, () => boss.Hear(Provoke(world, boss, OffTank), 0.5f, () => true));
            foreach (var at in new[] { 1.9f, 2.1f, 4.5f })
                world.Events.Add(at, () => seen.Add((Seat(boss.Target), boss.Position(), boss.Enemy!.Rotation)));
            world.Events.Add(12f, () => (off, rests) = (OffItsTarget(boss), TeaParty.Apart(boss.Position(), world.Party.Get(OffTank)!.Position)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen.Select(s => s.Target), Is.EqualTo(new PartyRole?[] { MainTank, OffTank, OffTank }), "its target changes as the Provoke takes hold");
            Assert.That(seen.Select(s => s.Position), Is.All.EqualTo(Vector3.Zero), "it stands through the bar");
            Assert.That(seen.Select(s => Turn(s.Rotation, East)), Is.All.Zero.Within(0.02f), "still facing where its old target stood");
            Assert.That(off, Is.Zero.Within(0.02f), "after the bar it turns to its new target");
            Assert.That(rests, RestsWithinItsStop(Slow), "and walks after it");
        });
    }

    // The off tank presses at 1.0; the fight stops playing at `stopsAt`, before the press or between it and its taking
    // hold at 1.5.
    [TestCase(0.9f)]
    [TestCase(1.2f)]
    public void NoProvokeTakesHoldOnceTheFightNoLongerPlays(float stopsAt)
    {
        var played = true;
        var targets = new List<PartyRole?>();
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.5f, () => TheTanksBeside(world, boss));
            world.Events.Add(stopsAt, () => played = false);
            world.Events.Add(1f, () => boss.Hear(Provoke(world, boss, OffTank), 0.5f, () => played));
            world.Events.Add(2f, () => targets.Add(Seat(boss.Target)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(targets, Is.EqualTo(new PartyRole?[] { MainTank }));
    }

    // Spawned untargetable: the off tank's Provoke at 1.0 is none; it turns targetable at 2.0, and the off tank's
    // Provoke at 2.5 takes hold.
    [Test]
    public void ABossThatCannotBeTargetedHearsNoProvoke()
    {
        var targets = new List<PartyRole?>();
        var run = OneBoss(Slow, (world, boss) =>
        {
            boss.Spawn(TheHand(new Placement(Vector3.Zero, 0f), targetable: false));
            world.Events.Add(0.5f, () => TheTanksBeside(world, boss));
            world.Events.Add(1f, () => boss.Hear(Provoke(world, boss, OffTank), 0.5f, () => true));
            world.Events.Add(2f, boss.TurnTargetable);
            world.Events.Add(2.5f, () => boss.Hear(Provoke(world, boss, OffTank), 0.5f, () => true));
            foreach (var at in new[] { 1.9f, 3.1f })
                world.Events.Add(at, () => targets.Add(Seat(boss.Target)));
        }, spawned: false);

        Assert.That(run.Passed, run.ToString);
        Assert.That(targets, Is.EqualTo(new PartyRole?[] { MainTank, OffTank }));
    }

    // The off tank presses at 1.0 and dies at 1.2, before its Provoke would take hold at 1.5.
    [Test]
    public void AProvokeWhosePresserHasDiedTakesNoHold()
    {
        var targets = new List<PartyRole?>();
        var run = OneBoss(Slow, (world, boss) =>
        {
            world.Events.Add(0.5f, () => TheTanksBeside(world, boss));
            world.Events.Add(1f, () => boss.Hear(Provoke(world, boss, OffTank), 0.5f, () => true));
            world.Events.Add(1.2f, () => world.Party.Get(OffTank)!.Die(P1ActionId.Splash));
            world.Events.Add(2f, () => targets.Add(Seat(boss.Target)));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { OffTank }), run.ToString);
        Assert.That(targets, Is.EqualTo(new PartyRole?[] { MainTank }));
    }

    private static void TheTanksBeside(SimWorld world, TeaBoss boss)
    {
        TimelineRun.Place(world, MainTank, 4f, 0f);
        TimelineRun.Place(world, OffTank, -4f, 0f);
        boss.SetTarget(world.Party.Get(MainTank)!);
    }

    // `by`'s Provoke aimed at `boss`, pressed at `pressedAt`, now unless given.
    private static TeaProvoke Provoke(SimWorld world, TeaBoss boss, PartyRole by, float? pressedAt = null)
        => new(world.Party.Get(by)!, (ulong)boss.Enemy!.GameObjectId, pressedAt ?? world.Events.Elapsed, ByHuman: true);

    // It stops on the first frame its target is within its stop and 0.05 y more, so a slow walk can end up to that much
    // short of its stop.
    private static NUnit.Framework.Constraints.IResolveConstraint RestsWithinItsStop(TeaBossWalk walk)
        => Is.InRange(Hitboxes + walk.StopsPastTheHitboxes - 0.001f, Hitboxes + walk.StopsPastTheHitboxes + 0.051f);

    private static TimelineRunResult OneBoss(TeaBossWalk walk, Action<SimWorld, TeaBoss> schedule, bool spawned = true)
    {
        TeaBoss? piece = null;
        return TimelineRun.Execute(world =>
        {
            var boss = piece = new TeaBoss(world, walk);
            if (spawned) boss.Spawn(TheHand(new Placement(Vector3.Zero, 0f)));
            world.Events.Add(0.1f, () => TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => new Vector2(0f, -18f))));
            schedule(world, boss);
        }, new TimelineRunOptions
        {
            Phase = TeaZone.P1,
            Tick = () =>
            {
                piece?.Position();
                piece?.Tick();
            },
        });
    }

    private static EnemySpawnConfig TheHand(Placement at, bool targetable = true, EnemyListMode listed = EnemyListMode.Always,
        SpawnVisibility visibility = SpawnVisibility.Visible)
        => new(BNpcBaseId: P1BNpcBaseId.LiquidHand, NameId: P1BNpcNameId.LiquidHand, Level: Level, Targetable: targetable, EnemyList: listed,
            Visibility: visibility, Placement: at);

    // Each target the Liquid Hand was shown turning to, and when.
    private static IReadOnlyList<(float At, PartyRole Target)> Shown(TimelineRunResult run, IReadOnlyDictionary<string, PartyRole> seats)
    {
        var actor = run.Spawned(P1BNpcBaseId.LiquidHand).First();
        return run.Rows.Where(row => row["kind"] == "ac_target" && row["actor"] == actor && row["id"] == "0x32")
            .Select(row => (float.Parse(row["t"], CultureInfo.InvariantCulture), seats[row["target"]]))
            .ToList();
    }

    // When each row of `kind` (and `id`) the actor's client was sent went out.
    private static IReadOnlyList<float> At(TimelineRunResult run, string kind, string actor, string? id = null)
        => run.Rows.Where(row => row["kind"] == kind && row["actor"] == actor && (id is null || row["id"] == id))
            .Select(row => float.Parse(row["t"], CultureInfo.InvariantCulture)).ToList();

    private static float OffItsTarget(TeaBoss boss) => Turn(boss.Enemy!.Rotation, boss.Enemy.Placement().Face(boss.Target!.Position).Rotation);

    // The signed turn from `to` to `rotation`, in radians.
    private static float Turn(float rotation, float to)
    {
        var turn = (rotation - to) % MathF.Tau;
        return turn > MathF.PI ? turn - MathF.Tau : turn < -MathF.PI ? turn + MathF.Tau : turn;
    }

    private static PartyRole? Seat(SimCharacter? member) => (member as ISimPartyMember)?.Role;
}
