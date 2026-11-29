using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using FFXIVClientStructs.FFXIV.Client.Game;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Fight = AnoMech.Scenarios.Tea.TeaP2BruteJusticeAndCruiseChaser;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The phase's tornadoes: the first one's rise, on the stage (TeaP2BjccStage), where the water's old carrier stands
// half a second after its wave at 53.2; and every tornado's checks, on the piece alone, which no part of the Chakrams
// part reaches: a tornado raised at 0.5 checks first at 4.19, its wave's 4.69 s on, then 0.76 s after each tether and,
// with nobody in its reach then, as a seat comes in, each Drainage 0.3 s after its tether.
public class TeaP2BjccTornadoTests
{
    private static readonly Stage TheStage = TeaP2BjccChakramsScenarioTests.TheStage;

    private const float Rises = 0.5f;
    private const float FirstCheck = Rises + 3.69f;
    private const float FirstDrainage = FirstCheck + 0.3f;

    // -- Its rise, on the stage --

    // H2 carries the water on D: it holds its spot, or steps 3 y east at 53.4, before the tornado takes its spot at 53.7,
    // or 5 y east at 53.8, after it.
    [TestCase(null, 0f)]
    [TestCase(53.4f, 3f)]
    [TestCase(53.8f, 0f)]
    public void ItRisesWhereTheWatersOldCarrierStoodHalfASecondAfterTheWave(float? stepsAt, float eastOfD)
    {
        var watch = new Scenario.Watch();
        var standing = new List<int>();
        Vector3? centre = null;
        var takeovers = stepsAt is { } at ? new[] { new Takeover(at, Stage.D + new Vector2(at < 53.7f ? 3f : 5f, 0f)) } : [];
        var run = TheStage.Run(ShieldHealer, stopAt: 55f, probe: p =>
        {
            watch.See(p);
            var fight = Stage.Fight(p);
            foreach (var time in new[] { 54.15f, 54.25f })
                if (p.Crossed(time)) standing.Add(fight.Tornadoes.Count);
            if (p.Crossed(54.25f)) centre = fight.Tornadoes[0].Centre;
        }, takeovers: takeovers);

        Assert.That(run.Passed, run.ToString);
        var expected = Stage.D + new Vector2(eastOfD, 0f);
        Assert.Multiple(() =>
        {
            Assert.That(standing, Is.EqualTo(new[] { 0, 1 }), "it rises at 54.2");
            Assert.That(Vector2.Distance(Stage.Flat(centre!.Value), expected), Is.LessThan(0.01f), $"on {centre}");
            Assert.That(watch.Spawned(TeaP1Constants.P1BNpcBaseId.LiquidRage), Has.Count.EqualTo(1));
            Assert.That(watch.EventObjects(TeaP1Constants.P1EObjId.LiquidRagePuddle), Is.Zero, "on no water");
        });
    }

    // Its checks are timed from its wave at 53.2, the first 4.69 s on at 57.89, the part's end 2.39 s on; and so they are
    // with one frame carrying the run's clock 0.3 s from 54.1, as a hitch does, over its rise at 54.2.
    [TestCase(false)]
    [TestCase(true)]
    public void ItsChecksAreTimedFromItsWaveWhateverFrameItRisesIn(bool longFrame)
    {
        (float First, float Next)? checks = null;
        var risenAt = float.NaN;
        var run = TheStage.Run(MainTank, stopAt: 55f, probe: p =>
        {
            if (longFrame && p.Crossed(54.1f)) p.Fake.Frame(0.3f, p.Game.Tick);
            if (checks is null && Stage.Fight(p).Tornadoes is [var tornado]) (checks, risenAt) = ((tornado.FirstChecksAt, tornado.NextCheckAt), p.Time);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            if (longFrame) Assert.That(risenAt, Is.GreaterThan(54.35f), "it rose in the long frame");
            Assert.That(checks, Is.EqualTo((57.89f, 57.89f)).Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.001f && MathF.Abs(a.Item2 - b.Item2) < 0.001f));
        });
    }

    // M1 walks onto it at 54.3, and stays there to the part's end.
    [Test]
    public void NobodyWhoWalksOntoItDiesInTheChakramsPart()
    {
        (int Count, float Radius) obstacle = default;
        var run = TheStage.Run(MainTank, probe: p =>
        {
            if (p.Crossed(54.3f)) Scenario.Put(p, MeleeDpsA, Stage.D.X, Stage.D.Y);
            if (p.Crossed(54.35f))
                obstacle = (p.World.Obstacles.All.OfType<CircleObstacle>().Count(), p.World.Obstacles.All.OfType<CircleObstacle>().Single().Radius);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(obstacle, Is.EqualTo((1, 7.8f)).Using<(int, float)>((a, b) => a.Item1 == b.Item1 && MathF.Abs(a.Item2 - b.Item2) < 0.001f),
            "the bots walk round 7.8 y of it");
    }

    // -- Its checks, on the piece alone --
    // A tornado rises at 0.5 on the middle; everyone stands in a row 15 y north but whom the test puts.

    // M1 stands the given distance from its centre.
    [TestCase(7.5f, true)]
    [TestCase(7.7f, false)]
    public void ItTethersTheNearestLivingSeatWithinItsReachAndDrainageKillsIt(float fromIt, bool tethers)
    {
        SimCharacter? tethered = null;
        var run = Tornado((world, fight, tornado) =>
        {
            world.Events.Add(1f, () => TimelineRun.Place(world, MeleeDpsA, fromIt, 0f));
            world.Events.Add(FirstCheck + 0.05f, () => tethered = tornado().Tethered);
        });

        if (!tethers)
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(tethered, Is.Null);
            return;
        }
        Assert.That(Scenario.Seat(tethered), Is.EqualTo(MeleeDpsA));
        Assert.That(run.Sent("ability", P2ActionId.Drainage).Select(drainage => drainage.Time), Is.EqualTo(new[] { FirstDrainage }).Within(TimelineRun.FrameLate));
        Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId, death.Cause.Contains(TeaP2Tornado.DrainedByATornado))),
            Is.EqualTo(new[] { (MeleeDpsA, (uint?)P2ActionId.Drainage, true) }), run.ToString);
        Assert.That(run.Deaths[0].Time, Is.EqualTo(FirstDrainage).Within(0.05f));
    }

    // M1, 5 y east of it, is tethered; M2 stands the given distance beyond M1, out of the tornado's reach, and dying, is
    // told the reach it died within.
    [TestCase(6.4f, true)]
    [TestCase(6.6f, false)]
    public void DrainageKillsEveryoneWithinSixPointFiveYalmsOfTheSeatItTethered(float fromM1, bool kills)
    {
        var run = Tornado((world, _, _) => world.Events.Add(1f, () =>
        {
            TimelineRun.Place(world, MeleeDpsA, 5f, 0f);
            TimelineRun.Place(world, MeleeDpsB, 5f + fromM1, 0f);
        }));

        Assert.That(run.Failure, Is.Null, run.ToString);
        var expected = kills ? new[] { (MeleeDpsA, TeaP2Tornado.DrainedByATornado), (MeleeDpsB, TeaP2Tornado.InATornadosDrainage) } : [(MeleeDpsA, TeaP2Tornado.DrainedByATornado)];
        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Tornado.InATornadosDrainage) ? TeaP2Tornado.InATornadosDrainage : TeaP2Tornado.DrainedByATornado)),
            Is.EqualTo(expected), run.ToString);
        if (kills) Assert.That(run.Deaths.Single(death => death.Role == MeleeDpsB).Cause, Does.Contain($"within {P2Geometry.DrainageReach.ToString(System.Globalization.CultureInfo.InvariantCulture)} y of"), "its reason names the reach");
    }

    // The main tank, under Holmgang, stands 5 y east, and M1 2 y beyond it.
    [Test]
    public void ATankUnderItsInvulnerabilityLivesItsOwnDrainageButNotOthersNearIt()
    {
        var run = Tornado((world, _, _) => world.Events.Add(1f, () =>
        {
            TimelineRun.Place(world, MainTank, 5f, 0f);
            TimelineRun.Place(world, MeleeDpsA, 7.5f + 0.5f, 0f);
            world.Party.Get(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
        }));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MeleeDpsA }), run.ToString);
        Assert.That(run.Deaths[0].Cause, Does.Contain(TeaP2Tornado.InATornadosDrainage));
    }

    // The human main tank, under Holmgang from 1.0, stands 5 y east of it and is tethered at 4.19: Drainage at 4.49
    // spares it and throws it 10 y straight away from the tornado, out of its reach, unless its Arm's Length was pressed
    // at 3.0. Held, it is tethered again at the next check, 4.95.
    [TestCase(false)]
    [TestCase(true)]
    public void AHumanTankItSparesIsThrownStraightAwayUnlessItsAntiKnockbackIsUp(bool armsLength)
    {
        var east = new Vector2(5f, 0f);
        Vector2? at5p5 = null;
        var tetheredAgain = false;
        var run = Tornado((world, _, tornado) =>
        {
            world.Events.Add(1f, () =>
            {
                TimelineRun.Place(world, MainTank, east.X, east.Y);
                world.Party.Get(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
            });
            if (armsLength) world.Events.Add(3f, () => Press(TeaP1Constants.P1PlayerActionId.ArmsLength));
            world.Events.Add(FirstCheck + 0.76f + 0.05f, () => tetheredAgain = Scenario.Seat(tornado().Tethered) == MainTank);
            world.Events.Add(5.5f, () => at5p5 = Stage.Flat(world.Party.Get(MainTank)!.Position));
        }, human: MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            if (armsLength)
            {
                Assert.That(at5p5, Is.EqualTo(east).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.05f), "it holds its spot");
                Assert.That(tetheredAgain, Is.True, "and is tethered again");
                return;
            }
            Assert.That(at5p5, Is.EqualTo(new Vector2(15f, 0f)).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.1f), "thrown 10 y east");
            Assert.That(tetheredAgain, Is.False, "out of its reach");
        });
    }

    private static void Press(uint actionId)
        => ((FakeUserActions)Natives.UserActions).Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, actionId, 0));

    // M1 stands 5 y from it and M2 6 y.
    [Test]
    public void OfTwoWithinItsReachTheNearerIsTethered()
    {
        SimCharacter? tethered = null;
        var run = Tornado((world, _, tornado) =>
        {
            world.Events.Add(1f, () =>
            {
                TimelineRun.Place(world, MeleeDpsA, 0f, 5f);
                TimelineRun.Place(world, MeleeDpsB, -6f, 0f);
            });
            world.Events.Add(FirstCheck + 0.05f, () => tethered = tornado().Tethered);
        });

        Assert.That(Scenario.Seat(tethered), Is.EqualTo(MeleeDpsA), run.ToString);
    }

    // Under godmode M1 stands 5 y from it from 1.0 until it leaves at 6.2: three checks, each with its Drainage.
    [Test]
    public void ItChecksAgainEveryPointSevenSixSecondsWhileItStandsAndGodmodeHearsOfEachDrainageOnce()
    {
        var tetheredAt = new List<float>();
        var run = Tornado((world, _, tornado) =>
        {
            world.Events.Add(1f, () => TimelineRun.Place(world, MeleeDpsA, 5f, 0f));
            world.Events.Add(6.2f, () => tornado().Leave());
        }, godMode: true, everyFrame: (world, fight) =>
        {
            if (fight.Tornadoes is [{ Tethered: not null }] && (tetheredAt.Count == 0 || world.Events.Elapsed - tetheredAt[^1] > 0.5f))
                tetheredAt.Add(world.Events.Elapsed);
        });

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(tetheredAt, Is.EqualTo(new[] { FirstCheck, FirstCheck + 0.76f, FirstCheck + 1.52f }).Within(TimelineRun.FrameLate));
        Assert.That(run.Sent("ability", P2ActionId.Drainage).Select(drainage => drainage.Time),
            Is.EqualTo(new[] { FirstDrainage, FirstDrainage + 0.76f, FirstDrainage + 1.52f }).Within(TimelineRun.FrameLate));
        Assert.That(run.Chat.Count(line => line.Contains(TeaP2Tornado.DrainedByATornado)), Is.EqualTo(3), () => string.Join(Environment.NewLine, run.Chat));
    }

    // Under godmode nobody is in its reach at its first check, 4.19; M1 comes in to 5 y from it the given time after, and
    // is tethered at once, its Drainage 0.3 s on; staying there, it is tethered again 0.76 s after that tether, at 5.25 or
    // 6.15, off the 0.76 s beat from the first check (4.95, 5.71, 6.47).
    [TestCase(0.3f)]
    [TestCase(1.2f)]
    public void ASeatThatComesIntoItsReachAfterACheckFoundNobodyIsTetheredAtOnceAndAgainPointSevenSixSecondsOn(float after)
    {
        var tetheredAt = new List<float>();
        var run = Tornado((world, _, _) => world.Events.Add(FirstCheck + after, () => TimelineRun.Place(world, MeleeDpsA, 5f, 0f)),
            godMode: true, everyFrame: (world, fight) =>
            {
                if (fight.Tornadoes is [{ Tethered: not null }] && (tetheredAt.Count == 0 || world.Events.Elapsed - tetheredAt[^1] > 0.5f))
                    tetheredAt.Add(world.Events.Elapsed);
            });

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(tetheredAt.Take(2), Is.EqualTo(new[] { FirstCheck + after, FirstCheck + after + 0.76f }).Within(TimelineRun.FrameLate));
        Assert.That(run.Sent("ability", P2ActionId.Drainage).Select(drainage => drainage.Time).Take(2),
            Is.EqualTo(new[] { FirstCheck + after + 0.3f, FirstCheck + after + 1.06f }).Within(TimelineRun.FrameLate));
    }

    // Under godmode M1 stands 5 y from it from 1.0 and is tethered at 4.19; at 4.59 M1 steps back into the row and M2
    // comes in to 5 y: M2 is tethered only at 4.95, 0.76 s after M1 was.
    [Test]
    public void AfterATetherItTethersNobodyUntilPointSevenSixSecondsOn()
    {
        var tethers = new List<(float At, PartyRole? Seat)>();
        var run = Tornado((world, _, _) =>
        {
            world.Events.Add(1f, () => TimelineRun.Place(world, MeleeDpsA, 5f, 0f));
            world.Events.Add(FirstCheck + 0.4f, () =>
            {
                TimelineRun.Place(world, MeleeDpsA, -7f + 2f * (int)MeleeDpsA, -15f);
                TimelineRun.Place(world, MeleeDpsB, 5f, 0f);
            });
        }, godMode: true, everyFrame: (world, fight) =>
        {
            if (fight.Tornadoes is not [{ Tethered: { } held }]) return;
            var seat = Scenario.Seat(held);
            if (tethers.Count == 0 || tethers[^1].Seat != seat || world.Events.Elapsed - tethers[^1].At > 0.5f) tethers.Add((world.Events.Elapsed, seat));
        });

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(tethers.Take(2).Select(tether => tether.Seat), Is.EqualTo(new PartyRole?[] { MeleeDpsA, MeleeDpsB }), run.ToString);
        Assert.That(tethers.Take(2).Select(tether => tether.At), Is.EqualTo(new[] { FirstCheck, FirstCheck + 0.76f }).Within(TimelineRun.FrameLate));
    }

    // M1 is tethered at 4.19 and dies in its place at 4.3, before its Drainage; M2 stands 4 y from it, beyond the tornado's reach.
    [Test]
    public void ASeatThatDiesBeforeItsDrainageTakesNobodyWithIt()
    {
        var run = Tornado((world, _, _) =>
        {
            world.Events.Add(1f, () =>
            {
                TimelineRun.Place(world, MeleeDpsA, 5f, 0f);
                TimelineRun.Place(world, MeleeDpsB, 9f, 0f);
            });
            world.Events.Add(4.3f, () => world.Party.Get(MeleeDpsA)!.Die(SimCharacterDeathExtensions.Environment, "the test"));
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MeleeDpsA }), run.ToString);
        Assert.That(run.Sent("ability", P2ActionId.Drainage), Is.Empty);
    }

    // M1 stands 5 y from it; at 3.0 it is frozen, or it leaves.
    [TestCase(false)]
    [TestCase(true)]
    public void FrozenOrGoneItChecksNoMore(bool leaves)
    {
        (bool Active, int Obstacles) after = default;
        var run = Tornado((world, _, tornado) =>
        {
            world.Events.Add(1f, () => TimelineRun.Place(world, MeleeDpsA, 5f, 0f));
            world.Events.Add(3f, () =>
            {
                if (leaves) tornado().Leave();
                else tornado().Freeze();
            });
            world.Events.Add(6f, () => after = (tornado().Rage.Enemy!.IsActive, world.Obstacles.All.Count));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(after, Is.EqualTo(leaves ? (false, 0) : (true, 1)), leaves ? "gone, and the bots no longer walk round it" : "it stands");
    }

    // M1 stands 5 y from it and is tethered at 4.19; at 4.3, before its Drainage at 4.49, the tornado is frozen, or
    // leaves: the tether goes with it, and no Drainage follows.
    [TestCase(false)]
    [TestCase(true)]
    public void FrozenOrGoneAfterItsTetherItDrainsNobody(bool leaves)
    {
        var tetherSpawned = 0;
        (PartyRole? Before, PartyRole? After, int TethersStanding) seen = default;
        var run = Tornado((world, _, tornado) =>
        {
            world.Events.Add(1f, () => TimelineRun.Place(world, MeleeDpsA, 5f, 0f));
            world.Events.Add(4.25f, () => (seen.Before, tetherSpawned) = (Scenario.Seat(tornado().Tethered), world.Children.OfType<SimTether>().Count(tether => tether.IsActive)));
            world.Events.Add(4.3f, () =>
            {
                if (leaves) tornado().Leave();
                else tornado().Freeze();
            });
            world.Events.Add(4.35f, () => seen = seen with { After = Scenario.Seat(tornado().Tethered), TethersStanding = world.Children.OfType<SimTether>().Count(tether => tether.IsActive) });
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That((seen.Before, tetherSpawned), Is.EqualTo(((PartyRole?)MeleeDpsA, 1)), "tethered at 4.19");
            Assert.That((seen.After, seen.TethersStanding), Is.EqualTo(((PartyRole?)null, 0)), "the tether gone with it");
            Assert.That(run.Sent("ability", P2ActionId.Drainage), Is.Empty);
        });
    }

    // Raised at 0.5 as one that rose 1.3 s ago, as a start at Missile Command has it: M1 stands 5 y from it. Frozen at
    // 1.0, before then, it says when its checks were to begin all the same.
    [TestCase(false)]
    [TestCase(true)]
    public void OneRaisedAsThoughItRoseEarlierChecksFirstItsWavesFourPointSixNineSecondsOn(bool frozen)
    {
        var tetheredAt = float.NaN;
        float? firstChecksAt = null;
        var run = Tornado((world, _, tornado) =>
        {
            world.Events.Add(1f, () =>
            {
                TimelineRun.Place(world, MeleeDpsA, 5f, 0f);
                if (frozen) tornado().Freeze();
            });
            world.Events.Add(4f, () => firstChecksAt = tornado().FirstChecksAt);
        }, stoodFor: 1.3f, everyFrame: (world, fight) =>
        {
            if (float.IsNaN(tetheredAt) && fight.Tornadoes is [{ Tethered: not null }]) tetheredAt = world.Events.Elapsed;
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(firstChecksAt, Is.EqualTo(Rises + 2.39f).Within(0.001f));
            if (frozen) Assert.That(tetheredAt, Is.NaN, "frozen, it tethers nobody");
            else Assert.That(tetheredAt, Is.EqualTo(Rises + 2.39f).Within(TimelineRun.FrameLate));
        });
    }

    // Nobody within its reach: it goes on checking, and the run ends a second after its last event, at 3.0.
    [Test]
    public void ItsChecksKeepNoRunGoing()
    {
        var run = Tornado((world, _, _) => world.Events.Add(3f, () => { }), keepGoingUntil: null);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.EqualTo(4f).Within(0.1f));
    }

    // The bosses spawned, everyone in a row 15 y north but whom the timeline puts, a tornado raised on the middle at 0.5; the piece
    // ticks as the scenario ticks it. Its checks keep no run going, so the run is kept going to `keepGoingUntil`. With
    // `human`, that seat is the player's, a human pressing its own buttons.
    private static TimelineRunResult Tornado(Action<SimWorld, Fight, Func<TeaP2Tornado>> schedule, bool godMode = false, float stoodFor = 0f,
        Action<SimWorld, Fight>? everyFrame = null, float? keepGoingUntil = 7f, PartyRole? human = null)
    {
        Fight? piece = null;
        SimWorld? played = null;
        TeaPresses? presses = null;
        TeaP2Tornado? raised = null;
        var run = TimelineRun.Execute(world =>
        {
            played = world;
            presses = new TeaPresses(world);
            var fight = piece = new Fight(world, presses);
            fight.Spawn(new Placement(new Vector3(0f, 0f, -30f), 0f), new Placement(new Vector3(10f, 0f, -30f), 0f));
            world.Events.Add(0.2f, () => TimelineRun.Place(world, PerRole.All.ToDictionary(seat => seat, seat => new Vector2(-7f + 2f * (int)seat, -15f))));
            world.Events.Add(Rises, () => raised = fight.TornadoRises(Vector3.Zero, roseAt: Rises - stoodFor));
            schedule(world, fight, () => raised!);
            if (keepGoingUntil is { } until) world.Events.Add(until, () => { });
        }, new TimelineRunOptions
        {
            Phase = TeaZone.P2,
            GodMode = godMode,
            PlayerRole = human ?? MainTank,
            HumanPlayer = human is not null,
            Tick = () =>
            {
                piece?.Tick();
                if (played is not null && piece is not null) everyFrame?.Invoke(played, piece);
            },
        });
        presses?.Dispose();
        return run;
    }
}
