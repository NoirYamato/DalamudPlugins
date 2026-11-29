using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Steam Chakrams and the Hawk Blasters, on the stage (TeaP2BjccStage, whose header has the timeline): the chakrams
// spawn at 24.1 aimed as they spawn, pop in at 25.1, start their bars at 26.2, are decided at 31.9 and go out at 32.2,
// a death they deal coming at 33.05; Optical Sight goes out at 31.3, when each seat's spot is read, the blasters are
// cast at 31.5 and decided at 36.2, a death coming at 37.2.
public class TeaP2BjccChakramTests
{
    private static readonly Stage TheStage = TeaP2BjccChakramsScenarioTests.TheStage;

    // The east chakram aimed at the main tank's clock spot, the west one at the off tank's: neither lane holds the middle.
    private static readonly Stage EastAndWest = new()
    {
        First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, Axis = TeaP2ChakramAxis.EastWest,
        Aims = [Stage.Order(MainTank), Stage.Order(OffTank)],
    };

    [TestCase(TeaP2ChakramAxis.NorthSouth, 0f)]
    [TestCase(TeaP2ChakramAxis.NortheastSouthwest, 45f)]
    [TestCase(TeaP2ChakramAxis.EastWest, 90f)]
    [TestCase(TeaP2ChakramAxis.SoutheastNorthwest, 135f)]
    public void TheyStandTwentyOnePointFiveYalmsOutOnTheAxisUntargetableAndHiddenUntilTheyPopIn(TeaP2ChakramAxis axis, float bearing)
    {
        var watch = new Scenario.Watch();
        var seen = new List<(Vector2 At, bool Hidden, bool Targetable, bool Listed)>();
        TeaP2ChakramAxis? laid = null;
        var run = new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, Axis = axis }.Run(MainTank, stopAt: 35f, probe: p =>
        {
            watch.See(p);
            var chakrams = p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == P2BNpcBaseId.SteamChakram).ToList();
            foreach (var at in new[] { 24.2f, 25.2f })
                if (p.Crossed(at))
                    seen.AddRange(chakrams.Select(chakram => (Stage.Flat(chakram.Position), chakram.SpawnConfig.Visibility == SpawnVisibility.HiddenUntilPopIn,
                        chakram.Targetable, chakram.InEnemyList)));
            if (p.Crossed(24.2f)) laid = Stage.Fight(p).ChakramAxis;
        });

        Assert.That(run.Passed, run.ToString);
        var actors = watch.Spawned(P2BNpcBaseId.SteamChakram);
        var ends = new[] { Stage.Off(Vector2.Zero, 21.5f, bearing), Stage.Off(Vector2.Zero, 21.5f, bearing + 180f) };
        Assert.Multiple(() =>
        {
            Assert.That(laid, Is.EqualTo(axis));
            Assert.That(actors, Has.Count.EqualTo(2));
            Assert.That(seen.Select(chakram => chakram.At), Is.EqualTo(ends.Concat(ends)).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f));
            Assert.That(seen.Select(chakram => (chakram.Hidden, chakram.Targetable, chakram.Listed)),
                Is.EqualTo(new[] { (true, false, false), (true, false, false), (true, false, true), (true, false, true) }), "listed once they pop in");
            foreach (var actor in actors)
            {
                Assert.That(watch.ActorControls(actor, 0x24).Select(pop => pop.At), Is.EqualTo(new[] { 25.1f }).Within(0.05f), "popped in");
                Assert.That(watch.EnemyListed(actor), Is.InRange(25.1f, 26.1f), "in the client's enemy list within a second");
            }
            Assert.That(watch.Bars(P2ActionId.EyeOfTheChakram).Select(bar => bar.Actor), Is.EquivalentTo(actors), "their bars, which the enemy list shows");
        });
    }

    // The main tank, at whose clock spot the first is aimed, stands there at 24.1; the second chakram's order is pinned
    // from H1, who walked past the rim at 20.0.
    [Test]
    public void EachSpawnsFacingTheFirstLivingSeatOfItsOrder()
    {
        float[] facings = [];
        IReadOnlyList<TeaP2ChakramLane> lanes = [];
        var stage = new Stage
        {
            First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams,
            Aims = [Stage.Order(MainTank), [RegenHealer, MeleeDpsB, MainTank, OffTank, ShieldHealer, MeleeDpsA, PhysRangedDps, CasterDps]],
        };
        var run = stage.Run(RegenHealer, stopAt: 24.5f, takeovers: new Takeover(20f, new Vector2(-21f, 0f)), probe: p =>
        {
            if (!p.Crossed(24.2f)) return;
            facings = Chakrams(p).Select(chakram => chakram.Rotation).ToArray();
            lanes = Stage.Fight(p).ChakramLanes.ToList();
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { RegenHealer }), run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Scenario.Turn(facings[0], Scenario.Facing(North, Stage.Clock[MainTank])), Is.Zero.Within(0.01f), "the first at the main tank");
            Assert.That(Scenario.Turn(facings[1], Scenario.Facing(South, Stage.Clock[MeleeDpsB])), Is.Zero.Within(0.01f), "the second at M2, H1 being dead");
            Assert.That(lanes.Select(lane => (Stage.Flat(lane.From), Stage.Flat(lane.Through))),
                Is.EqualTo(new[] { (North, Stage.Clock[MainTank]), (South, Stage.Clock[MeleeDpsB]) })
                    .Using<(Vector2, Vector2)>((a, b) => Vector2.Distance(a.Item1, b.Item1) < 0.01f && Vector2.Distance(a.Item2, b.Item2) < 0.01f));
        });
    }

    // Both aimed at the main tank, which goes to the wall at 26.2 and back to the clock at 32.0.
    [Test]
    public void NeitherTurnsOnceSpawnedWhereverItsSeatGoes()
    {
        var facings = new List<float[]>();
        var run = TheStage.Run(MainTank, stopAt: 33f, probe: p =>
        {
            foreach (var at in new[] { 24.2f, 26.3f, 29f, 31.8f, 32.1f })
                if (p.Crossed(at)) facings.Add(Chakrams(p).Select(chakram => chakram.Rotation).ToArray());
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(facings.Skip(1).SelectMany(each => each.Select((facing, k) => Scenario.Turn(facing, facings[0][k]))), Is.All.EqualTo(0f).Within(0.001f));
    }

    // Their hit goes out at 32.2; a second later, at 33.2, they fade, and their lanes and axis go; they are gone from the
    // world by 34.5.
    [Test]
    public void TheyFadeASecondAfterTheirHitAndTheirLanesGoWithThem()
    {
        var watch = new Scenario.Watch();
        (int Lanes, TeaP2ChakramAxis? Axis, int Standing) before = default, after = default;
        var standingAt34p6 = -1;
        var run = TheStage.Run(MainTank, stopAt: 35f, probe: p =>
        {
            watch.See(p);
            var fight = Stage.Fight(p);
            if (p.Crossed(33.15f)) before = (fight.ChakramLanes.Count, fight.ChakramAxis, Chakrams(p).Count(chakram => chakram.IsActive));
            if (p.Crossed(33.25f)) after = (fight.ChakramLanes.Count, fight.ChakramAxis, Chakrams(p).Count(chakram => chakram.IsActive));
            if (p.Crossed(34.6f)) standingAt34p6 = Chakrams(p).Count(chakram => chakram.IsActive);
        });

        Assert.That(run.Passed, run.ToString);
        var actors = watch.Spawned(P2BNpcBaseId.SteamChakram);
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo((2, (TeaP2ChakramAxis?)TeaP2ChakramAxis.NorthSouth, 2)), "until their fade");
            Assert.That(after, Is.EqualTo((0, (TeaP2ChakramAxis?)null, 2)), "fading, their lanes gone");
            Assert.That(standingAt34p6, Is.Zero, "gone by 34.5");
            Assert.That(actors, Has.Count.EqualTo(2));
            foreach (var actor in actors)
                Assert.That(watch.ActorControls(actor, 0x25F).Select(fade => fade.At), Is.EqualTo(new[] { 33.2f }).Within(0.05f), $"{actor} fades");
        });
    }

    private static readonly Vector2 North = new(0f, -21.5f);
    private static readonly Vector2 South = new(0f, 21.5f);

    private static List<SimEnemy> Chakrams(ScenarioProbe p)
        => p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == P2BNpcBaseId.SteamChakram).ToList();

    // The main tank, at whose clock spot both are aimed, steps 5 y east at 25.0, before their bars; M1 stands where it
    // stood from 31.0.
    [Test]
    public void TheLaneIsLaidAsTheChakramsSpawnNotWhereItsTargetGoes()
    {
        var run = TheStage.Run(MainTank, stopAt: 34f, takeovers: new Takeover(25f, Stage.Clock[MainTank] + new Vector2(5f, 0f)), probe: p =>
        {
            if (p.Crossed(31f)) Scenario.Put(p, MeleeDpsA, Stage.Clock[MainTank].X, Stage.Clock[MainTank].Y);
        });

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.EyeOfTheChakram, 33.05f, TeaP2Actions.CaughtInAChakramsLane);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // M1 stands 10 y south of the middle from 31.0, the given distance east of both lanes' centre line.
    [TestCase(2.9f, true)]
    [TestCase(3.1f, false)]
    public void TheLaneIsSixYalmsWide(float offItsLine, bool kills)
    {
        var run = TheStage.Run(MainTank, stopAt: 34f, probe: p =>
        {
            if (p.Crossed(31f)) Scenario.Put(p, MeleeDpsA, offItsLine, 10f);
        });

        if (kills) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.EyeOfTheChakram, 33.05f, TeaP2Actions.CaughtInAChakramsLane);
        else Assert.That(run.Passed, run.ToString);
    }

    // M1 stands 40 y down the east chakram's lane from 31.0, beyond the middle and outside the west chakram's lane.
    [Test]
    public void TheLaneRunsAcrossTheArena()
    {
        var east = new Vector2(21.5f, 0f);
        var spot = east + 40f * Vector2.Normalize(Stage.Clock[MainTank] - east);
        var run = EastAndWest.Run(MainTank, stopAt: 34f, probe: p =>
        {
            if (p.Crossed(31f)) Scenario.Put(p, MeleeDpsA, spot.X, spot.Y);
        });

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.EyeOfTheChakram, 33.05f, TeaP2Actions.CaughtInAChakramsLane);
    }

    // M1 stands in both lanes from 31.0 and steps out at the given time; M2 steps in at 32.0.
    [TestCase(31.85f)]
    public void ItCatchesWhoeverStandsInItAsItsBarEnds(float leavesAt)
    {
        var run = TheStage.Run(MainTank, stopAt: 34f, probe: p =>
        {
            if (p.Crossed(31f)) Scenario.Put(p, MeleeDpsA, 0f, 8f);
            if (p.Crossed(leavesAt)) Scenario.Put(p, MeleeDpsA, 8f, 8f);
            if (p.Crossed(32.05f)) Scenario.Put(p, MeleeDpsB, 0f, -8f);
        });

        Assert.That(run.Passed, run.ToString);
    }

    // The human main tank, a warrior, stands on its clock spot, in the east chakram's lane alone, from 30.0: under
    // Holmgang, pressed at 30.0, it lives, and is thrown 30 y straight away from the chakram unless its Arm's Length was
    // pressed in the 6 s before. Thrown from there it goes past the rim.
    [TestCase(false)]
    [TestCase(true)]
    public void AHumanTankItLeavesAliveIsThrownUnlessItsAntiKnockbackIsUp(bool armsLength)
    {
        var at = Stage.Clock[MainTank];
        Vector2? stood = null, thrownTo = null;
        var stage = new Stage
        {
            First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, Axis = TeaP2ChakramAxis.EastWest,
            Aims = [Stage.Order(MainTank), Stage.Order(OffTank)], HumanUntil = 29f,
        };
        var run = stage.Run(MainTank, stopAt: 34f, takeovers: new Takeover(30f, at), probe: p =>
        {
            if (armsLength && p.Crossed(28.5f)) Press(p, P1PlayerActionId.ArmsLength);
            if (p.Crossed(30.05f)) Press(p, P1PlayerActionId.Holmgang);
            if (p.Crossed(32.1f)) stood = Stage.Flat(p.Member(MainTank)!.Position);
            if (p.Crossed(32.5f)) thrownTo = Stage.Flat(p.Member(MainTank)!.Position);
        });

        Assert.That(stood, Is.EqualTo(at).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f), "where it stood as the bar ended");
        if (armsLength)
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(thrownTo, Is.EqualTo(at).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f), "it holds its spot");
            return;
        }
        var away = Vector2.Normalize(at - new Vector2(21.5f, 0f));
        Assert.That(Vector2.Dot(thrownTo!.Value - at, away), Is.GreaterThan(5f), "thrown straight away from the chakram");
        // The client's slide eases out: 19 y to the rim takes it 0.4 s from 32.2.
        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MainTank, SimCharacterDeathExtensions.Environment, 32.6f, TeaZone.WentPastTheRim);
    }

    // The off tank, a bot under Hallowed Ground from 30.0, stands in the east chakram's lane: it lives and stays. The stage
    // puts it back where it stood as the lane was decided at 32.05, after its clock cue, before the throw would start.
    [Test]
    public void ABotItLeavesAliveIsNotThrown()
    {
        var at = Stage.Clock[MainTank] + new Vector2(5f, 0.9f);
        Vector2? after = null;
        var run = EastAndWest.Run(MainTank, stopAt: 34f, probe: p =>
        {
            if (p.Crossed(30f)) p.Member(OffTank)!.AddStatus(P1StatusId.HallowedGround, 10f);
            if (p.Crossed(30f) || p.Crossed(32.05f)) Scenario.Put(p, OffTank, at.X, at.Y);
            if (p.Crossed(33.5f)) after = Stage.Flat(p.Member(OffTank)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(after, Is.EqualTo(at).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f));
    }

    // -- The Hawk Blasters --

    // Every seat stands at the wall from 26.2 and back on the clock from 32.0. M1 walks past the rim at 30.0, before
    // Optical Sight goes out; M2 at 31.4, after it.
    [Test]
    public void ABlasterGoesUnderEverySeatLivingAsOpticalSightGoesOut()
    {
        var watch = new Scenario.Watch();
        var wall = Stage.Wall(TeaP2ChakramAxis.NorthSouth);
        IReadOnlyList<Vector3> read = [];
        var run = TheStage.Run(MainTank, stopAt: 32f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(30f)) Scenario.Put(p, MeleeDpsA, 0f, -21f);
            if (p.Crossed(31.4f)) Scenario.Put(p, MeleeDpsB, 0f, 21f);
            if (p.Crossed(31.35f)) read = Stage.Fight(p).HawkBlasterSpots.ToList();
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MeleeDpsA, MeleeDpsB }), run.ToString);
        var blasters = watch.Sent("cast", P2ActionId.HawkBlaster);
        var living = PerRole.All.Where(seat => seat != MeleeDpsA).Select(seat => wall[seat]).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(read.Select(Stage.Flat), Is.EquivalentTo(living).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f));
            Assert.That(blasters.Select(blaster => blaster.At), Is.All.EqualTo(31.5f).Within(0.05f));
            Assert.That(blasters.Select(blaster => blaster.Position), Is.EquivalentTo(living).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f),
                "one on each, M2's included, none on M1's");
        });
    }

    // One frame carries the run's clock 0.3 s from 29.25, as a hitch does, so Optical Sight's cast goes out with the clock
    // at about 29.55: the spots are still read at 31.3 on the run's clock, and the eight blasters are cast at 31.5 on them.
    [Test]
    public void ALongFrameOverOpticalSightsCastStillHasTheSpotsReadBeforeTheBlastersAreCast()
    {
        var watch = new Scenario.Watch();
        IReadOnlyList<Vector3> read = [];
        var readAt = float.NaN;
        var run = TheStage.Run(MainTank, stopAt: 32f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(29.25f)) p.Fake.Frame(0.3f, p.Game.Tick);
            if (float.IsNaN(readAt) && Stage.Fight(p).HawkBlasterSpots.Count > 0) (readAt, read) = (p.Time, Stage.Fight(p).HawkBlasterSpots.ToList());
        });

        Assert.That(run.Passed, run.ToString);
        var blasters = watch.Sent("cast", P2ActionId.HawkBlaster);
        Assert.Multiple(() =>
        {
            Assert.That(watch.Bars(P2ActionId.OpticalSight).Single().At, Is.GreaterThan(29.5f), "Optical Sight's cast went out late");
            Assert.That(readAt, Is.EqualTo(31.3f).Within(0.05f), "the spots read on the run's clock");
            Assert.That(blasters.Select(blaster => blaster.At), Is.EqualTo(Enumerable.Repeat(31.5f, 8)).Within(0.05f));
            Assert.That(blasters.Select(blaster => blaster.Position), Is.EquivalentTo(read.Select(Stage.Flat)).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f),
                "on the spots read");
        });
    }

    // M1 stands the given distance from where R1's blaster lies from 33.0.
    [TestCase(9.9f, true)]
    [TestCase(10.1f, false)]
    public void ABlasterCatchesWhoeverStandsWithinTenYalmsAsItsBarEnds(float fromIt, bool kills)
    {
        var blaster = Stage.Wall(TeaP2ChakramAxis.NorthSouth)[PhysRangedDps];
        var spot = blaster + fromIt * Vector2.Normalize(-blaster);
        var run = TheStage.Run(MainTank, stopAt: 38f, probe: p =>
        {
            if (p.Crossed(33f)) Scenario.Put(p, MeleeDpsA, spot.X, spot.Y);
        });

        if (kills) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.HawkBlaster, 37.17f, TeaP2Actions.CaughtInAHawkBlaster);
        else Assert.That(run.Passed, run.ToString);
    }

    // M1 walks in from its wall spot toward the middle at 6.5 y/s from 30.7, as the strat's run-in would: its blaster lies
    // where it stood at 31.3, not where it stood at 31.0, as Optical Sight's bar ended on screen, nor at 31.5.
    [Test]
    public void TheBlastersSpotIsReadAsOpticalSightGoesOut()
    {
        var watch = new Scenario.Watch();
        var wall = Stage.Wall(TeaP2ChakramAxis.NorthSouth)[MeleeDpsA];
        var inward = Vector2.Normalize(-wall);
        var stood = new Dictionary<float, Vector2>();
        var run = TheStage.Run(MeleeDpsA, stopAt: 32f, takeovers: new Takeover(26.25f, wall), probe: p =>
        {
            watch.See(p);
            var walked = MathF.Max(0f, p.Time - 30.7f) * 6.5f;
            if (p.Time >= 26.25f) Scenario.Put(p, MeleeDpsA, wall.X + inward.X * walked, wall.Y + inward.Y * walked);
            foreach (var at in new[] { 31.0f, 31.3f, 31.5f })
                if (p.Crossed(at)) stood[at] = Stage.Flat(p.Member(MeleeDpsA)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        var others = Stage.Wall(TeaP2ChakramAxis.NorthSouth).Where(pair => pair.Key != MeleeDpsA).Select(pair => pair.Value).ToList();
        var mine = watch.Sent("cast", P2ActionId.HawkBlaster).Select(blaster => blaster.Position)
            .Single(spot => others.All(other => Vector2.Distance(spot, other) > 0.5f));
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(mine, stood[31.3f]), Is.LessThan(0.15f), "where it stood as Optical Sight went out");
            Assert.That(Vector2.Distance(mine, stood[31.0f]), Is.GreaterThan(1.8f));
            Assert.That(Vector2.Distance(mine, stood[31.5f]), Is.GreaterThan(1.1f));
        });
    }

    private static void Press(ScenarioProbe p, uint actionId)
        => p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, actionId, (ulong)p.World.Party.Player!.GameObjectId));
}
