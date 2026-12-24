using System.Globalization;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P2OmegaMF;
using AnoMech.Scenarios.Top.P3OmegaReconfigured;
using AnoMech.Scenarios.Top.P4BlueScreen;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Tests;

// What a later phase's start shows of the phases before it, on a client that has each spawn some frames after its packet.
public class FightSoFarTests
{
    private const uint Opener = P1BNpcBaseId.LivingLiquid;
    private const uint Fallen = P1BNpcBaseId.LiquidHand;
    private const uint Throughout = BNpcBaseId.OpticalUnit;
    private const uint Boss = TeaP3Constants.P3ActorId.AlexanderPrimeBase;
    private const float Shown = 1f;

    // The stand-ins and the boss land 8 frames on, the opener stands from then for 0.5 s, and 0.2 s later it is over.
    private const float Landed = Shown + 8 * ScenarioRun.FrameSeconds;
    private const float OpenerGone = Landed + 0.5f;
    private const float Over = OpenerGone + 0.2f;

    private sealed record Look(float Time, uint BNpcBaseId, bool Targetable, uint Health, bool Listed, float Height);

    [Test]
    public void TheOpenerStandsForAMomentAndIsGone()
    {
        var looks = Play(out _);

        var opener = looks.Where(look => look.BNpcBaseId == Opener).ToList();
        Assert.That(opener.Where(look => look.Targetable).Select(look => look.Time), Is.Not.Empty.And.All.InRange(Landed - 0.05f, OpenerGone + 0.1f));
        Assert.That(opener.Select(look => look.Time), Is.All.LessThan(OpenerGone + 0.1f));
    }

    [Test]
    public void WhoeverFellIsOnItsLastPointOfHealthAndGoesAfterTheOpener()
    {
        var fallen = Play(out _).Where(look => look.BNpcBaseId == Fallen).ToList();

        Assert.That(fallen.Where(look => look.Time > Landed + 0.1f).Select(look => look.Health), Is.Not.Empty.And.All.EqualTo(1));
        Assert.That(fallen.Max(look => look.Time), Is.InRange(OpenerGone + 0.1f, Over + 0.1f));
        Assert.That(fallen.Any(look => look.Targetable), Is.False);
    }

    [Test]
    public void TheOneThereThroughoutStays()
        => Assert.That(Play(out _).Where(look => look.BNpcBaseId == Throughout).Max(look => look.Time), Is.GreaterThan(2.9f));

    [Test]
    public void ThePhasesOwnBossIsOnItsLastPointAndThenWhole()
    {
        var boss = Play(out var over).Where(look => look.BNpcBaseId == Boss).ToList();

        Assert.That(boss.Where(look => look.Time > Landed + 0.1f && look.Time < over).Select(look => look.Health), Is.Not.Empty.And.All.EqualTo(1));
        Assert.That(boss.Where(look => look.Time > over).Select(look => look.Health), Is.Not.Empty.And.All.EqualTo(1_000_000));
        Assert.That(over, Is.EqualTo(Over).Within(0.1f));
    }

    [Test]
    public void TheStandInsAreBeneathTheFloorAndOnNoList()
    {
        var standIns = Play(out _).Where(look => look.BNpcBaseId is Opener or Fallen or Throughout).ToList();

        Assert.That(standIns.Select(look => look.Height), Is.Not.Empty.And.All.EqualTo(-60f).Within(0.01f));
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
            world.Events.Add(Shown, () => new FightSoFar(world, Opener).Show([world.SpawnEnemy(new EnemySpawnConfig(Boss))], then: () => over = world.Events.Elapsed));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(over, Is.InRange(Shown, Shown + 3f));
    }

    [TestCaseSource(nameof(PhasesThatShowThem))]
    public void ThePhasesStartShowsTheOpener(Type scenarioType, uint opener)
        => Assert.That(OpenersOf(scenarioType, opener, null), Is.EqualTo(1));

    // A later part can't take up a phase that has gone on for a while.
    [TestCaseSource(nameof(TheirLaterStarts))]
    public void ALaterStartDoesNot(Type scenarioType, uint opener, string part)
        => Assert.That(OpenersOf(scenarioType, opener, part), Is.Zero);

    private static IEnumerable<TestCaseData> PhasesThatShowThem()
        => Openers.Select(phase => new TestCaseData(phase.Key, phase.Value).SetName($"{phase.Key.Name} shows the opener"));

    private static IEnumerable<TestCaseData> TheirLaterStarts()
        => from start in StartFromTests.LaterStarts()
           let scenarioType = (Type)start.Arguments[0]!
           where Openers.ContainsKey(scenarioType)
           select new TestCaseData(scenarioType, Openers[scenarioType], start.Arguments[1]).SetName($"{scenarioType.Name} from {start.Arguments[1]} does not");

    private static readonly Dictionary<Type, uint> Openers = new()
    {
        [typeof(TeaP3AlexanderPrimeScenario)] = P1BNpcBaseId.LivingLiquid,
        [typeof(TeaP4PerfectAlexanderScenario)] = P1BNpcBaseId.LivingLiquid,
        [typeof(TopP2OmegaMFScenario)] = TopP1Constants.OmegaBase,
        [typeof(TopP3OmegaReconfiguredScenario)] = TopP1Constants.OmegaBase,
        [typeof(TopP4BlueScreenScenario)] = TopP1Constants.OmegaBase,
    };

    private static int OpenersOf(Type scenarioType, uint opener, string? part)
    {
        var seen = new HashSet<uint>();
        ScenarioRun.Execute(scenarioType, 0, 1, new ScenarioRunOptions
        {
            Overrides = part is null ? null : StartFromTests.From(part),
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.World.Events.Elapsed > 2f) p.Stop();
                foreach (var enemy in p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == opener)) seen.Add(enemy.EntityId);
            },
        });
        return seen.Count;
    }

    private static List<Look> Play(out float over)
    {
        var looks = new List<Look>();
        var done = 0f;
        SimWorld? played = null;
        var run = TimelineRun.Execute(world =>
        {
            played = world;
            world.Events.Add(0.5f, () => ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (8, 8));
            world.Events.Add(Shown, () =>
            {
                var boss = world.SpawnEnemy(new EnemySpawnConfig(Boss));
                new FightSoFar(world, Opener) { Fallen = [Fallen], Throughout = Throughout }.Show([boss], spent: [boss], then: () => done = world.Events.Elapsed);
            });
            world.Events.Add(3f, () => { });
        }, new TimelineRunOptions
        {
            Phase = TeaZone.P1,
            Tick = () =>
            {
                foreach (var enemy in played!.Children.OfType<SimEnemy>().Where(enemy => enemy is { PacketSpawnPending: false, Proxy.Exists: true }))
                    looks.Add(new Look(played.Events.Elapsed, enemy.BNpcBaseId, (enemy.Proxy!.TargetableStatus & 0x01) != 0, enemy.Proxy.Health,
                        enemy.InEnemyList, enemy.Position.Y));
            },
        });
        Assert.That(run.Passed, run.ToString);
        over = done;
        return looks;
    }
}
