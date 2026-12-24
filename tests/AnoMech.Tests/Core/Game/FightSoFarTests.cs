using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.IntermissionRewind;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using AnoMech.Scenarios.Dsr.P4Eyes;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using AnoMech.Scenarios.Dsr.P7DragonKing;
using AnoMech.Scenarios.Fru.P1Fatebreaker;
using AnoMech.Scenarios.Fru.P2Usurper;
using AnoMech.Scenarios.Fru.P3Oracle;
using AnoMech.Scenarios.Fru.P5Pandora;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P2OmegaMF;
using AnoMech.Scenarios.Top.P3OmegaReconfigured;
using AnoMech.Scenarios.Top.P4BlueScreen;
using AnoMech.Scenarios.Top.P5RunDynamis;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Ucob.P2Nael;
using AnoMech.Scenarios.Ucob.P3BahamutPrime;
using AnoMech.Scenarios.Ucob.P5GoldenBahamut;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P2ForsakenKefka;
using AnoMech.Scenarios.Umad.P3ExdeathChaos;
using AnoMech.Scenarios.Umad.P4KefkaSaysPhase;
using AnoMech.Scenarios.Umad.P5UltimaKefka;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.Uwu.P2Ifrit;
using AnoMech.Scenarios.Uwu.P3Titan;
using AnoMech.Scenarios.Uwu.P4Ultima;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Tests;

// What a later phase's start shows of the phases before it, on a client that has each spawn some frames after its packet.
public class FightSoFarTests
{
    private const uint Opener = P1BNpcBaseId.LivingLiquid;
    private const uint Next = P1BNpcBaseId.LiquidHand;
    private const uint Throughout = BNpcBaseId.OpticalUnit;
    private const uint Boss = TeaP3Constants.P3ActorId.AlexanderPrimeBase;
    private const uint Barred = DsrP6Constants.P6ActionId.DreadWyrmsbreath;
    private const uint Performed = 9961;
    private const float Shown = 1f;
    private const int LandsAfter = 8;

    // The stand-ins and the boss land 8 frames on, and the opener stands from then for 0.5 s.
    private const float Landed = Shown + LandsAfter * ScenarioRun.FrameSeconds;
    private const float OpenerLeaves = Landed + 0.5f;
    private const float Late = 0.1f;

    private sealed record Look(float Time, uint BNpcBaseId, uint EntityId, bool Targetable, uint Health, bool Dead, bool Listed, uint Casting, Vector3 Position);

    private sealed record Played(List<Look> Looks, TimelineRunResult Run, float Over)
    {
        public List<Look> Of(uint bnpcBaseId) => Looks.Where(look => look.BNpcBaseId == bnpcBaseId).ToList();

        // From the first frame each stands targetable to the last.
        public (float From, float To) Stands(uint bnpcBaseId)
        {
            var times = Of(bnpcBaseId).Where(look => look.Targetable).Select(look => look.Time).ToList();
            return times.Count == 0 ? (float.NaN, float.NaN) : (times.Min(), times.Max());
        }
    }

    [Test]
    public void TheOpenerStandsForAMomentAndIsGone()
    {
        var opener = Play(new PhaseBefore(Opener)).Of(Opener);

        Assert.That(opener.Where(look => look.Targetable).Select(look => look.Time), Is.Not.Empty.And.All.InRange(Landed - 0.05f, OpenerLeaves + Late));
        Assert.That(opener.Where(look => look.Time > OpenerLeaves + Late / 2).Select(look => look.Health), Is.Not.Empty.And.All.EqualTo(1));
        Assert.That(opener.Max(look => look.Time), Is.LessThan(OpenerLeaves + 0.1f + Late));
    }

    [Test]
    public void EachPhaseStandsOnceTheOneBeforeHasLeft()
    {
        var played = Play(new PhaseBefore(Opener), new PhaseBefore(Next));

        Assert.That(played.Stands(Next).From, Is.GreaterThan(played.Of(Opener).Max(look => look.Time)));
        Assert.That(played.Of(Next).Max(look => look.Time), Is.LessThan(played.Over + Late));
    }

    [Test]
    public void OneThatDiesIsDeadBeforeItIsGone()
    {
        var opener = Play(new PhaseBefore(Opener) { Leaving = Leaving.Dies }).Of(Opener);

        Assert.That(opener.Any(look => look.Dead && !look.Targetable), Is.True);
        Assert.That(opener.Any(look => look.Dead && look.Targetable), Is.False);
        Assert.That(opener.Max(look => look.Time), Is.LessThan(OpenerLeaves + 0.1f + Late));
    }

    [Test]
    public void OneThatStaysIsThereToTheEndAndStandsAgainInItsLaterPhase()
    {
        var played = Play(new PhaseBefore(Opener) { Leaving = Leaving.Stays }, new PhaseBefore(Next), new PhaseBefore(Opener) { Leaving = Leaving.Stays });

        var opener = played.Of(Opener);
        Assert.That(opener.Select(look => look.EntityId).Distinct().Count(), Is.EqualTo(1));
        Assert.That(opener.Max(look => look.Time), Is.GreaterThan(3.9f));
        Assert.That(opener.Any(look => look.Targetable && look.Time < played.Stands(Next).From), Is.True);
        Assert.That(opener.Any(look => look.Targetable && look.Time > played.Stands(Next).To), Is.True);
        Assert.That(opener.Last().Targetable, Is.False);
    }

    [Test]
    public void AnActComesAMomentAfterTheOneBefore()
    {
        var times = new List<float>();
        SimWorld? world = null;
        void Notes(IReadOnlyList<SimEnemy> bosses) => times.Add(world!.Events.Elapsed);

        var played = Play(it => world = it, null, new PhaseBefore(Opener) { Acts = [Notes, Notes, Notes] });

        Assert.That(times, Has.Count.EqualTo(3));
        Assert.That(times[1] - times[0], Is.EqualTo(0.1f).Within(0.05f));
        Assert.That(times[2] - times[1], Is.EqualTo(0.1f).Within(0.05f));
        Assert.That(played.Stands(Opener).To, Is.GreaterThan(times[2]));
    }

    // Whatever follows the fight looks once a frame, so a hitch must not hide a step from it.
    [Test]
    public void NoFrameTakesTwoStepsHoweverLongItIs()
    {
        var frames = new List<int>();
        var frame = 0;
        void Notes(IReadOnlyList<SimEnemy> bosses) => frames.Add(frame);

        Play(_ => { }, new TimelineRunOptions { LongFrames = [(OpenerLeaves - 0.05f, 0.9f)], EachFrame = _ => frame++ },
            new PhaseBefore(Opener) { Acts = [Notes, Notes, Notes] }, new PhaseBefore(Next) { Acts = [Notes] });

        Assert.That(frames, Has.Count.EqualTo(4).And.Unique);
    }

    [Test]
    public void ABarShowsForAMomentAndIsCalledOff()
    {
        var played = Play(new PhaseBefore(Opener) { Acts = Acts.Bar(Barred) });

        var bar = played.Of(Opener).Where(look => look.Casting == Barred).Select(look => look.Time).ToList();
        Assert.That(bar, Is.Not.Empty);
        Assert.That(bar.Max() - bar.Min(), Is.LessThan(0.15f));
        Assert.That(played.Of(Opener).Any(look => look.Casting == 0 && look.Time > bar.Max() && look.Targetable), Is.True);
        Assert.That(played.Run.Sent("ability", Barred), Is.Empty);
    }

    [Test]
    public void AnActionPerformedHitsNobody()
    {
        var sent = Play(new PhaseBefore(Opener) { Acts = [Acts.Performs(Performed)] }).Run.Sent("ability", Performed);

        Assert.That(sent, Has.Count.EqualTo(1));
        Assert.That(sent[0].Hits, Is.Empty);
    }

    [Test]
    public void TheScenariosOwnActorComesBackToItsPlaceWhole()
    {
        var place = new Placement(new Vector3(3f, 0f, 4f), 1f);
        SimEnemy? own = null;
        var played = Play(world => own = world.SpawnEnemy(new EnemySpawnConfig(Next, Placement: place)), null, () => [new PhaseBefore(Opener), new PhaseBefore { Again = own }]);

        var looks = played.Of(Next);
        Assert.That(looks.Any(look => look.Targetable && look.Position.Y < -50f), Is.True);
        Assert.That(looks.Last().Position, Is.EqualTo(place.Position));
        Assert.That(looks.Last().Health, Is.GreaterThan(1));
    }

    [Test]
    public void OneThatKeepsThePlaceOfALaterActorIsBeneathIt()
    {
        SimEnemy? later = null;
        var played = Play(world =>
        {
            later = world.SpawnEnemy(new EnemySpawnConfig(Next, Placement: new Placement(new Vector3(5f, 0f, 0f), 0f)));
            world.Events.Add(2.5f, () => later?.SetPosition(new Placement(new Vector3(-7f, 0f, 2f), 0f)));
        }, null, new PhaseBefore(Opener) { Leaving = Leaving.Stays, Beneath = () => later });

        Assert.That(played.Of(Opener).Last().Position, Is.EqualTo(new Vector3(-7f, -60f, 2f)));
    }

    [Test]
    public void ASecondActorOfABossComesOnceTheClientHasTheStandIn()
    {
        var second = 0f;
        Play(world => world.Events.Add(Shown + 0.01f, () => { }), null, () => [new PhaseBefore(Opener)], world => () => second = world.Events.Elapsed);

        Assert.That(second, Is.InRange(Landed - 0.05f, Landed + Late));
    }

    [Test]
    public void TheOneThereThroughoutStays()
        => Assert.That(Play(new PhaseBefore(Opener)).Of(Throughout).Max(look => look.Time), Is.GreaterThan(3.9f));

    // Whatever follows the fight takes the first of them for the scenario's own.
    [Test]
    public void TheOneThereThroughoutKeepsBeneathTheScenariosOwn()
    {
        var there = Play(world => world.Events.Add(2.5f, () => world.SpawnEnemy(new EnemySpawnConfig(Throughout, Placement: new Placement(new Vector3(-7f, 0f, 2f), 0f)))),
            null, new PhaseBefore(Opener)).Of(Throughout);

        Assert.That(there.Where(look => look.Time < 2.5f).Select(look => look.Position), Is.Not.Empty.And.All.EqualTo(new Vector3(0f, -60f, 0f)));
        Assert.That(there.Where(look => look.Time > 3.9f && look.Position.Y < 0f).Select(look => look.Position), Is.Not.Empty.And.All.EqualTo(new Vector3(-7f, -60f, 2f)));
    }

    [Test]
    public void ThePhasesOwnBossIsOnItsLastPointAndThenWhole()
    {
        var played = Play(new PhaseBefore(Opener), new PhaseBefore(Next));
        var boss = played.Of(Boss);

        Assert.That(boss.Where(look => look.Time > Landed + Late && look.Time < played.Over).Select(look => look.Health), Is.Not.Empty.And.All.EqualTo(1));
        Assert.That(boss.Where(look => look.Time > played.Over + 0.05f).Select(look => look.Health), Is.Not.Empty.And.All.EqualTo(1_000_000));
    }

    [Test]
    public void TheStandInsAreBeneathTheFloorAndOnNoList()
    {
        var standIns = Play(new PhaseBefore(Opener), new PhaseBefore(Next)).Looks.Where(look => look.BNpcBaseId is Opener or Next or Throughout).ToList();

        Assert.That(standIns.Select(look => look.Position.Y), Is.Not.Empty.And.All.EqualTo(-60f).Within(0.01f));
        Assert.That(standIns.Any(look => look.Listed), Is.False);
    }

    // What a scenario leaves to the end of it, its boss turning targetable, comes even when the client takes none of the spawns.
    [Test]
    public void SpawnsThatNeverLandDoNotHoldTheRestUp()
    {
        var over = 0f;
        var run = TimelineRun.Execute(world =>
        {
            world.Events.Add(0.5f, () => ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (100_000, 100_000));
            world.Events.Add(Shown, () => new FightSoFar(world, new PhaseBefore(Opener))
                .Show([world.SpawnEnemy(new EnemySpawnConfig(Boss))], then: () => over = world.Events.Elapsed));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(over, Is.InRange(Shown, Shown + 3.2f));
    }

    [TestCaseSource(nameof(PhasesThatShowThem))]
    public void ThePhasesStartShowsTheOpener(Type scenarioType, uint opener)
    {
        var seen = OpenersOf(scenarioType, opener, null);

        Assert.That(seen.Count, Is.EqualTo(1));
    }

    // A later part can't take up a phase that has gone on for a while.
    [TestCaseSource(nameof(TheirLaterStarts))]
    public void ALaterStartDoesNot(Type scenarioType, uint opener, string part)
        => Assert.That(OpenersOf(scenarioType, opener, part), Is.Empty);

    // Ultima wakes his primals in Suppression as at the phase's start, and whatever follows the fight waits there for him.
    [Test]
    public void SuppressionShowsTheOpenerToo()
        => Assert.That(OpenersOf(typeof(UwuP4UltimaScenario), UwuConstants.BNpcBaseId.Garuda, nameof(UwuP4Part.Suppression)), Has.Count.EqualTo(1));

    private static IEnumerable<TestCaseData> PhasesThatShowThem()
        => Openers.Select(phase => new TestCaseData(phase.Key, phase.Value).SetName($"{phase.Key.Name} shows the opener"));

    private static IEnumerable<TestCaseData> TheirLaterStarts()
        => from start in StartFromTests.LaterStarts()
           let scenarioType = (Type)start.Arguments[0]!
           let part = (string)start.Arguments[1]!
           where Openers.ContainsKey(scenarioType) && (scenarioType, part) != (typeof(UwuP4UltimaScenario), nameof(UwuP4Part.Suppression))
           select new TestCaseData(scenarioType, Openers[scenarioType], part).SetName($"{scenarioType.Name} from {part} does not");

    private static readonly Dictionary<Type, uint> Openers = new()
    {
        [typeof(TeaP2BjccScenario)] = P1BNpcBaseId.LivingLiquid,
        [typeof(TeaP3AlexanderPrimeScenario)] = P1BNpcBaseId.LivingLiquid,
        [typeof(TeaP4PerfectAlexanderScenario)] = P1BNpcBaseId.LivingLiquid,
        [typeof(TopP2OmegaMFScenario)] = TopP1Constants.OmegaBase,
        [typeof(TopP3OmegaReconfiguredScenario)] = TopP1Constants.OmegaBase,
        [typeof(TopP4BlueScreenScenario)] = TopP1Constants.OmegaBase,
        [typeof(TopP5RunDynamisScenario)] = TopP1Constants.OmegaBase,
        [typeof(UwuP2IfritScenario)] = UwuConstants.BNpcBaseId.Garuda,
        [typeof(UwuP3TitanScenario)] = UwuConstants.BNpcBaseId.Garuda,
        [typeof(UwuP4UltimaScenario)] = UwuConstants.BNpcBaseId.Garuda,
        [typeof(UcobP2NaelScenario)] = UcobConstants.BNpcBaseId.Twintania,
        [typeof(UcobP3BahamutPrimeScenario)] = UcobConstants.BNpcBaseId.Twintania,
        [typeof(UcobP5GoldenBahamutScenario)] = UcobConstants.BNpcBaseId.Twintania,
        [typeof(DsrP3NidhoggScenario)] = DsrKnights.KingThordan.BNpcBaseId,
        [typeof(DsrP4EyesScenario)] = DsrKnights.KingThordan.BNpcBaseId,
        [typeof(DsrRewindScenario)] = DsrKnights.KingThordan.BNpcBaseId,
        [typeof(DsrP5KingThordanScenario)] = DsrKnights.KingThordan.BNpcBaseId,
        [typeof(DsrP6NidhoggHraesvelgrScenario)] = DsrKnights.KingThordan.BNpcBaseId,
        [typeof(DsrP7DragonKingScenario)] = DsrKnights.KingThordan.BNpcBaseId,
        [typeof(FruP2UsurperScenario)] = FruP1Constants.P1BNpcBaseId.Fatebreaker,
        [typeof(FruP3OracleScenario)] = FruP1Constants.P1BNpcBaseId.Fatebreaker,
        [typeof(FruP5PandoraScenario)] = FruP1Constants.P1BNpcBaseId.Fatebreaker,
        [typeof(UmadP2ForsakenKefkaScenario)] = UmadConstants.BNpcBaseId.KefkaP3,
        [typeof(UmadP3ExdeathChaosScenario)] = UmadConstants.BNpcBaseId.KefkaP3,
        [typeof(UmadP4KefkaSaysPhaseScenario)] = UmadConstants.BNpcBaseId.KefkaP3,
        [typeof(UmadP5UltimaKefkaScenario)] = UmadConstants.BNpcBaseId.KefkaP3,
    };

    // Told by the floor from an actor of the phase's own of the same boss.
    private static HashSet<uint> OpenersOf(Type scenarioType, uint opener, string? part)
    {
        var seen = new HashSet<uint>();
        ScenarioRun.Execute(scenarioType, 0, 1, new ScenarioRunOptions
        {
            Overrides = part is null ? null : StartFromTests.From(part),
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.World.Events.Elapsed > 2f) p.Stop();
                foreach (var enemy in p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == opener && enemy.Position.Y < -50f)) seen.Add(enemy.EntityId);
            },
        });
        return seen;
    }

    private static Played Play(params PhaseBefore[] before) => Play(_ => { }, null, before);

    private static Played Play(Action<SimWorld> beside, TimelineRunOptions? options, params PhaseBefore[] before) => Play(beside, options, () => before);

    private static Played Play(Action<SimWorld> beside, TimelineRunOptions? options, Func<PhaseBefore[]> before, Func<SimWorld, Action>? second = null)
    {
        var looks = new List<Look>();
        var over = 0f;
        SimWorld? played = null;
        FightSoFar? soFar = null;
        var run = TimelineRun.Execute(world =>
        {
            played = world;
            world.Events.Add(0.5f, () => ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (LandsAfter, LandsAfter));
            world.Events.Add(Shown, () =>
            {
                beside(world);
                var boss = world.SpawnEnemy(new EnemySpawnConfig(Boss));
                soFar = new FightSoFar(world, before()) { Throughout = Throughout, Second = second?.Invoke(world) };
                soFar.Show([boss], spent: [boss], then: () => over = world.Events.Elapsed);
            });
            world.Events.Add(4f, () => { });
        }, (options ?? new TimelineRunOptions()) with
        {
            Phase = TeaZone.P1,
            Tick = () =>
            {
                soFar?.Tick();
                foreach (var enemy in played!.Children.OfType<SimEnemy>().Where(enemy => enemy is { PacketSpawnPending: false, Proxy.Exists: true }))
                    looks.Add(new Look(played.Events.Elapsed, enemy.BNpcBaseId, enemy.EntityId, (enemy.Proxy!.TargetableStatus & 0x01) != 0, enemy.Proxy.Health,
                        !enemy.IsAlive(), enemy.InEnemyList, enemy.Proxy.IsCasting ? enemy.Proxy.CastActionId : 0, enemy.Position));
            },
        });
        Assert.That(run.Passed, run.ToString);
        return new Played(looks, run, over);
    }
}
