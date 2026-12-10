using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Fight = AnoMech.Scenarios.Tea.TeaP2BruteJusticeAndCruiseChaser;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// What the tanks play: each boss on its tank's seat, walking after it once it is out of reach and holding still
// through its own bar, Brute Justice held from Super Jump on, and Double Rocket Punch asking a human tank's own
// cooldown.
public class TeaP2BjccTankTests
{
    private const string Died = " died: ";

    private const ushort RampartsStatus = 1191;
    private const ushort HeartOfCorundum = 2683;
    private const ushort ClarityOfCorundum = 2684;

    private static readonly JobId[] TankJobs = [JobId.Warrior, JobId.DarkKnight, JobId.Paladin, JobId.Gunbreaker];

    private static readonly Stage HumanTankThroughThePunch = new() { HumanUntil = 60f, UserActionsEnabled = true };

    // -- The bosses --

    [Test]
    public void EachBossTakesItsTanksSeatAtHalfASecondAndWalksAfterIt()
    {
        var targets = new List<(PartyRole? BruteJustice, PartyRole? CruiseChaser)>();
        float bruteJusticeRests = 0f, cruiseChaserRests = 0f, bruteJusticeLooks = 0f, cruiseChaserLooks = 0f;
        var run = new Stage().Run(MainTank, stopAt: 9.2f, probe: p =>
        {
            var fight = Stage.Fight(p);
            foreach (var at in new[] { 0.4f, 0.6f })
                if (p.Crossed(at)) targets.Add((Scenario.Seat(fight.BruteJustice.Target), Scenario.Seat(fight.CruiseChaser.Target)));
            if (!p.Crossed(9f)) return;
            var (mainTank, offTank) = (p.Member(MainTank)!, p.Member(OffTank)!);
            var (bruteJustice, cruiseChaser) = (fight.BruteJustice.Enemy!, fight.CruiseChaser.Enemy!);
            bruteJusticeRests = TeaParty.Apart(bruteJustice.Position, mainTank.Position);
            cruiseChaserRests = TeaParty.Apart(cruiseChaser.Position, offTank.Position);
            bruteJusticeLooks = Scenario.Turn(bruteJustice.Rotation, bruteJustice.Placement().Face(mainTank.Position).Rotation);
            cruiseChaserLooks = Scenario.Turn(cruiseChaser.Rotation, cruiseChaser.Placement().Face(offTank.Position).Rotation);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(targets, Is.EqualTo(new (PartyRole?, PartyRole?)[] { (null, null), (MainTank, OffTank) }));
            Assert.That(bruteJusticeRests, Is.InRange(7.85f, 8.0f), "Brute Justice, hitbox 5.4, stops 2 y past the hitboxes");
            Assert.That(cruiseChaserRests, Is.InRange(7.45f, 7.6f), "Cruise Chaser, hitbox 5.0, the same");
            Assert.That(bruteJusticeLooks, Is.Zero.Within(0.02f), "each faces its tank");
            Assert.That(cruiseChaserLooks, Is.Zero.Within(0.02f));
        });
    }

    // Each tank is put straight south of its boss at 1.0: a boss lets it stand within 3 y past their hitboxes, and
    // beyond that walks to 2 y past them.
    [TestCase(TeaP2Boss.BruteJustice, 8.8f, 0f)]
    [TestCase(TeaP2Boss.BruteJustice, 9.0f, 1.1f)]
    [TestCase(TeaP2Boss.CruiseChaser, 8.4f, 0f)]
    [TestCase(TeaP2Boss.CruiseChaser, 8.6f, 1.1f)]
    public void ABossStandsStillWhileItsTankIsInReach(TeaP2Boss boss, float tankAt, float walks)
    {
        float walked = -1f, looks = 0f;
        var run = Bosses((world, fight) =>
        {
            var tank = boss == TeaP2Boss.BruteJustice ? MainTank : OffTank;
            var from = Vector3.Zero;
            world.Events.Add(0.5f, () =>
            {
                fight.TakeTargets();
                from = fight[boss].Position();
            });
            world.Events.Add(1f, () => TimelineRun.Place(world, tank, from.X, from.Z + tankAt));
            world.Events.Add(4f, () =>
            {
                walked = TeaParty.Apart(fight[boss].Position(), from);
                looks = Scenario.Turn(fight[boss].Enemy!.Rotation, 0f);
            });
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(walked, Is.EqualTo(walks).Within(0.06f));
        Assert.That(looks, Is.Zero.Within(0.02f), "it faces its tank either way");
    }

    // Both tanks walk 21 y off together at 3.05, once both bars have started, behind their bosses: the main tank due south
    // of Brute Justice, the off tank south-west of Cruise Chaser, who faces north to where it stood. Photon's bar holds
    // Cruise Chaser from 2.0 to its release at 5.0, cast at nobody, and he keeps his spot and facing 3.1 s more, to 8.1;
    // Double Rocket Punch's holds Brute Justice from 3.0 to 7.0, and his spot 2.1 s more, to 9.1. Each then walks after
    // its tank.
    [Test]
    public void NeitherBossWalksOrTurnsThroughItsOwnBarOrItsHoldAfterIt()
    {
        var bruteJustice = new List<Vector3>();
        var cruiseChaser = new List<(Vector3 At, float Facing)>();
        float bruteJusticeRests = 0f, cruiseChaserRests = 0f;
        var run = Bosses((world, fight) =>
        {
            world.Events.Add(0.5f, fight.TakeTargets);
            fight.Photon(2f, [MainTank, OffTank]);
            fight.DoubleRocketPunch(3f);
            world.Events.Add(3.05f, () =>
            {
                TimelineRun.Place(world, MainTank, 0f, 14f);
                TimelineRun.Place(world, OffTank, 0.6f, 14.2f);
            });
            foreach (var at in new[] { 1.9f, 7.9f, 8.4f })
                world.Events.Add(at, () => cruiseChaser.Add((fight.CruiseChaser.Position(), fight.CruiseChaser.Enemy!.Rotation)));
            foreach (var at in new[] { 1.9f, 8.9f, 9.4f })
                world.Events.Add(at, () => bruteJustice.Add(fight.BruteJustice.Position()));
            world.Events.Add(11.5f, () =>
            {
                bruteJusticeRests = TeaParty.Apart(fight.BruteJustice.Position(), world.Party.Get(MainTank)!.Position);
                cruiseChaserRests = TeaParty.Apart(fight.CruiseChaser.Position(), world.Party.Get(OffTank)!.Position);
            });
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(cruiseChaser[1], Is.EqualTo(cruiseChaser[0]), "Cruise Chaser, 2.9 s after Photon goes out");
            Assert.That(cruiseChaser[2].At, Is.Not.EqualTo(cruiseChaser[0].At), "Cruise Chaser walks once his hold has ended");
            Assert.That(MathF.Abs(Scenario.Turn(cruiseChaser[2].Facing, cruiseChaser[0].Facing)), Is.GreaterThan(2f), "and turns to his tank");
            Assert.That(bruteJustice[1], Is.EqualTo(bruteJustice[0]), "Brute Justice, 1.9 s after the punch goes out");
            Assert.That(bruteJustice[2], Is.Not.EqualTo(bruteJustice[0]), "Brute Justice walks once his hold has ended");
            Assert.That(bruteJusticeRests, Is.InRange(7.85f, 8.0f), "after his tank");
            Assert.That(cruiseChaserRests, Is.InRange(7.45f, 7.6f));
        });
    }

    // The main tank walks off north-west at 17.0, past Brute Justice's reach, while Super Jump's bar runs.
    [Test]
    public void BruteJusticeKeepsHisSpotAndFacingFromSuperJumpsBar()
    {
        var seen = new List<(bool Held, Vector3 Position, float Rotation)>();
        var run = new Stage().Run(MainTank, takeovers: new Takeover(17f, new Vector2(-10f, -15f)), probe: p =>
        {
            var boss = Stage.Fight(p).BruteJustice;
            foreach (var at in new[] { 15.9f, 16.1f, 19.5f })
                if (p.Crossed(at)) seen.Add((boss.KeepsItsFacing, boss.Position(), boss.Enemy!.Rotation));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen.Select(s => s.Held), Is.EqualTo(new[] { false, true, true }));
            Assert.That(seen[2].Position, Is.EqualTo(seen[1].Position), "he stays where he was");
            Assert.That(Scenario.Turn(seen[2].Rotation, seen[1].Rotation), Is.Zero.Within(0.001f), "and keeps his facing");
        });
    }

    [Test]
    public void ABossSpawnedUnseenIsSpawnedHiddenAndIsTargetableAndListedOnlyOnceItTurnsTargetable()
    {
        var seen = new List<(bool SpawnedHidden, bool Targetable, bool Listed)>();
        var run = TimelineRun.Execute(world =>
        {
            var presses = new TeaPresses(world);
            var fight = new Fight(world, presses);
            fight.Spawn(P2Geometry.BruteJusticeAtJKick, P2Geometry.CruiseChaserAtJKick, unseen: true);
            void See() => seen.AddRange(new[] { fight.BruteJustice.Enemy!, fight.CruiseChaser.Enemy! }
                .Select(boss => (boss.SpawnConfig.Visibility == SpawnVisibility.HiddenUntilShown, boss.Targetable, boss.InEnemyList)));
            world.Events.Add(0.5f, See);
            world.Events.Add(1f, () =>
            {
                fight.BruteJustice.TurnTargetable();
                fight.CruiseChaser.TurnTargetable();
            });
            world.Events.Add(1.5f, See);
            world.Events.Add(2f, presses.Dispose);
        }, new TimelineRunOptions { Phase = TeaZone.P2 });

        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.EqualTo(new[] { (true, false, false), (true, false, false), (true, true, true), (true, true, true) }));
    }

    // -- Provoke --
    // The human main tank presses Provoke on Cruise Chaser at 1.0, the off tank his target from 0.5; or the human off
    // tank presses it on Brute Justice, the main tank's. Each stops 2 y past the two hitboxes from whoever it walks after:
    // Brute Justice 7.9 y, Cruise Chaser 7.5.

    [TestCase(MainTank, TeaP2Boss.CruiseChaser, 7.45f, 7.6f)]
    [TestCase(OffTank, TeaP2Boss.BruteJustice, 7.85f, 8.0f)]
    public void AProvokeGivesABossToWhoeverPressedItAndHeThenWalksAfterIt(PartyRole presser, TeaP2Boss provoked, float stopsFrom, float stopsBy)
    {
        var takesHoldAt = 1f + P2Duration.ProvokeTakesHold;
        var targets = new List<(PartyRole? BruteJustice, PartyRole? CruiseChaser)>();
        var rests = float.NaN;
        var run = Bosses((world, fight) =>
        {
            world.Events.Add(0.5f, fight.TakeTargets);
            world.Events.Add(1f, () => Provoke(fight[provoked]));
            foreach (var at in new[] { takesHoldAt - 0.05f, takesHoldAt + 0.05f })
                world.Events.Add(at, () => targets.Add((Scenario.Seat(fight.BruteJustice.Target), Scenario.Seat(fight.CruiseChaser.Target))));
            world.Events.Add(5f, () => rests = TeaParty.Apart(fight[provoked].Position(), world.Party.Get(presser)!.Position));
        }, human: true, player: presser);

        Assert.That(run.Passed, run.ToString);
        Assert.That(targets, Is.EqualTo(new (PartyRole?, PartyRole?)[]
        {
            (MainTank, OffTank), provoked == TeaP2Boss.BruteJustice ? (presser, OffTank) : (MainTank, presser),
        }));
        Assert.That(rests, Is.InRange(stopsFrom, stopsBy), $"{provoked} walks after the {presser}");
    }

    // Spawned unseen, as at J Kick, and turned targetable at 2.0: a Provoke at 1.0 is none, one at 2.5 takes hold.
    [Test]
    public void AProvokeOnABossThatCannotBeTargetedYetIsNone()
    {
        var targets = new List<PartyRole?>();
        Fight? piece = null;
        TeaPresses? presses = null;
        var run = TimelineRun.Execute(world =>
        {
            presses = new TeaPresses(world);
            var fight = piece = new Fight(world, presses);
            fight.Spawn(P2Geometry.BruteJusticeAtJKick, P2Geometry.CruiseChaserAtJKick, unseen: true);
            world.Events.Add(0.5f, fight.TakeTargets);
            world.Events.Add(1f, () => Provoke(fight.CruiseChaser));
            world.Events.Add(2f, () =>
            {
                fight.BruteJustice.TurnTargetable();
                fight.CruiseChaser.TurnTargetable();
            });
            world.Events.Add(2.5f, () => Provoke(fight.CruiseChaser));
            foreach (var at in new[] { 1.9f, 2.55f + P2Duration.ProvokeTakesHold })
                world.Events.Add(at, () => targets.Add(Scenario.Seat(fight.CruiseChaser.Target)));
        }, new TimelineRunOptions { Phase = TeaZone.P2, HumanPlayer = true, Tick = () => piece?.Tick() });
        presses?.Dispose();

        Assert.That(run.Passed, run.ToString);
        Assert.That(targets, Is.EqualTo(new PartyRole?[] { OffTank, MainTank }));
    }

    private static void Provoke(TeaBoss boss)
        => ((FakeUserActions)Natives.UserActions).Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.Provoke,
            (ulong)boss.Enemy!.GameObjectId));

    // In the Chakrams part, the human main tank steps 15 y north at 11.0 and presses Provoke on Cruise Chaser at 4.0,
    // before he can be targeted, and at 12.0, inside Whirlwind's hold: he takes the main tank 0.38 s on, and walks after
    // it once his hold ends at 17.3.
    [Test]
    public void AProvokeOnCruiseChaserTakesHoldOnceHeCanBeTargetedAndHeWalksAfterItsPresserOnceHisHoldEnds()
    {
        var targets = new List<PartyRole?>();
        Vector3 held = default, still = default;
        var rests = float.NaN;
        var stage = new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, HumanUntil = 11f };
        var run = stage.Run(MainTank, stopAt: 19.5f, takeovers: new Takeover(11f, new Vector2(0f, -15f)), probe: p =>
        {
            var chaser = Stage.Fight(p).CruiseChaser;
            if (p.Crossed(4f) || p.Crossed(12f)) Provoke(chaser);
            foreach (var at in new[] { 4.5f, 5.5f, 12.3f, 12.45f })
                if (p.Crossed(at)) targets.Add(Scenario.Seat(chaser.Target));
            if (p.Crossed(12.45f)) held = chaser.Position();
            if (p.Crossed(17.2f)) still = chaser.Position();
            if (p.Crossed(19.4f)) rests = TeaParty.Apart(chaser.Position(), p.Member(MainTank)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(targets, Is.EqualTo(new PartyRole?[] { null, OffTank, OffTank, MainTank }));
            Assert.That(still, Is.EqualTo(held), "held through Whirlwind's hold");
            Assert.That(rests, Is.InRange(7.45f, 7.6f), "then after the main tank");
        });
    }

    // -- Spin Crusher --
    // Cruise Chaser faces south, to the off tank, as its bar starts at 45.6; it is decided at 48.3 and goes out at 48.6.

    private static readonly Stage TheChakramsStage = TeaP2BjccChakramsScenarioTests.TheStage;

    // M1 is put the given distance from him and that many degrees off his facing at 46.0; the off tank steps round his east
    // side at 45.7 as the stage has it.
    [TestCase(9.9f, 0f, true)]
    [TestCase(10.1f, 0f, false)]
    [TestCase(8f, 44f, true)]
    [TestCase(8f, -44f, true)]
    [TestCase(8f, 46f, false)]
    public void SpinCrusherIsAWideConeTenYalmsDeepWhereHeFacedAsItsBarBegan(float fromHim, float offHisFacing, bool kills)
    {
        float atTheBar = 0f, held = 0f;
        var run = TheChakramsStage.Run(MainTank, stopAt: 52f, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (p.Crossed(45.65f)) atTheBar = fight.CruiseChaser.Enemy!.Rotation;
            if (p.Crossed(46f)) PutOffHisFacing(p, MeleeDpsA, fromHim, offHisFacing);
            if (p.Crossed(51.6f)) held = fight.CruiseChaser.Enemy!.Rotation;
        });

        Assert.That(Scenario.Turn(atTheBar, 0f), Is.Zero.Within(0.02f), "facing south, to the off tank");
        Assert.That(Scenario.Turn(held, atTheBar), Is.Zero.Within(0.001f), "and not turned to it on his east side before 51.7");
        if (kills) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.SpinCrusher, 49.3f, TeaP2Actions.CaughtInSpinCrusher);
        else Assert.That(run.Passed, run.ToString);
    }

    // The human off tank, on the given job, stays 5.5 y south of him through the bar instead of stepping out: it lives,
    // asked for no cooldown, and is thrown 3.5 y straight away from him from 48.6.
    [TestCase(JobId.Paladin, false)]
    [TestCase(JobId.Warrior, true)]
    [TestCase(JobId.WhiteMage, true)]
    public void ATankSeatInSpinCrusherLivesOnAnyJobAndAHumanOneIsThrown(JobId job, bool userActions)
    {
        Vector2 before = default, at48p55 = default, after = default;
        var stage = new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, HumanUntil = 45f, UserActionsEnabled = userActions };
        var run = stage.Run(OffTank, stopAt: 52f, probe: p =>
        {
            if (p.Crossed(0.1f)) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            if (p.Crossed(48.3f)) before = Stage.Flat(p.Member(OffTank)!.Position);
            if (p.Crossed(48.55f)) at48p55 = Stage.Flat(p.Member(OffTank)!.Position);
            if (p.Crossed(49.5f)) after = Stage.Flat(p.Member(OffTank)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(at48p55, Is.EqualTo(before).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f), "nothing moves it before the hit goes out");
            Assert.That(after - before, Is.EqualTo(new Vector2(0f, 3.5f)).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.05f), "3.5 y south, away from him");
        });
    }

    // The same, with its Arm's Length pressed at 44.0, inside the 6 s before; or, a bot, put back in the cone at 46.0.
    [TestCase(true)]
    [TestCase(false)]
    public void ATankSeatWhoseAntiKnockbackIsUpOrABotHoldsItsSpotInSpinCrusher(bool human)
    {
        Vector2 before = default, after = default;
        var stage = new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, HumanUntil = human ? 45f : null };
        var run = stage.Run(human ? OffTank : MainTank, stopAt: 52f, probe: p =>
        {
            if (human && p.Crossed(44f)) Press(p, TeaP1Constants.P1PlayerActionId.ArmsLength);
            if (!human && p.Crossed(46f)) PutOffHisFacing(p, OffTank, 5.5f, 0f);
            if (p.Crossed(48.3f)) before = Stage.Flat(p.Member(OffTank)!.Position);
            if (p.Crossed(49.5f)) after = Stage.Flat(p.Member(OffTank)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(after, Is.EqualTo(before).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f));
    }

    // The human off tank stands in the cone on the 18 y circle from 46.0: thrown 3.5 y, it goes past the rim.
    [Test]
    public void ATankThrownPastTheRimBySpinCrusherDiesOfTheRim()
    {
        var stage = new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, HumanUntil = 45f };
        var run = stage.Run(OffTank, stopAt: 52f, probe: p =>
        {
            if (!p.Crossed(46f)) return;
            var from = Stage.Fight(p).SpinCrusherFiresFrom!.Value.Position;
            Scenario.Put(p, OffTank, from.X, MathF.Sqrt(18f * 18f - from.X * from.X));
        });

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, OffTank, SimCharacterDeathExtensions.Environment, 48.65f, TeaZone.WentPastTheRim);
    }

    // `seat` `distance` from where Cruise Chaser stood as Spin Crusher's bar began, `degrees` clockwise of the way he faced.
    private static void PutOffHisFacing(ScenarioProbe p, PartyRole seat, float distance, float degrees)
    {
        var from = Stage.Fight(p).SpinCrusherFiresFrom!.Value;
        var facing = 180f - from.Rotation * 180f / MathF.PI;
        var spot = Stage.Off(Stage.Flat(from.Position), distance, facing + degrees);
        Scenario.Put(p, seat, spot.X, spot.Y);
    }

    // -- Missile Command --
    // From a start here, on the stage (TeaP2BjccStage): Brute Justice resting where the first water left him for the axis,
    // Cruise Chaser 4 y from the off tank.

    private static Stage MissileCommandOn(TeaP2ChakramAxis axis) => new() { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, Axis = axis };

    // The main tank, the player, walks 12 y east of him at 3.0: Missile Command's bar, 2.0 to its release at 5.0, and his
    // 3.1 s hold after it keep him on his spot until 8.1.
    [Test]
    public void BruteJusticeStandsStillThroughMissileCommandAndHisHoldAfterIt()
    {
        var seen = new List<Vector3>();
        var at = Stage.AtTheFirstWater[TeaP2ChakramAxis.NorthSouth].BruteJustice;
        var run = MissileCommandOn(TeaP2ChakramAxis.NorthSouth).Run(MainTank, stopAt: 8.5f, takeovers: new Takeover(3f, at + new Vector2(12f, 0f)), probe: p =>
        {
            foreach (var time in new[] { 2.9f, 8.0f, 8.3f })
                if (p.Crossed(time)) seen.Add(Stage.Fight(p).BruteJustice.Position());
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(Stage.Flat(seen[0]), at), Is.LessThan(0.01f), "where the first water left him");
            Assert.That(seen[1], Is.EqualTo(seen[0]), "held to 8.1");
            Assert.That(seen[2], Is.Not.EqualTo(seen[1]), "then he walks after the main tank");
        });
    }

    // The main tank takes the ice to its drop at 8.25 and comes back to the north wall at 13.3.
    [Test]
    public void BruteJusticeFollowsAMainTankWithTheIceToItsDropAndStaysWhereItLeavesHim()
    {
        var seen = new Dictionary<float, (Vector3 BruteJustice, Vector3 MainTank)>();
        var run = MissileCommandOn(TeaP2ChakramAxis.NorthSouth).Run(MainTank, stopAt: 17f, probe: p =>
        {
            foreach (var time in new[] { 8.2f, 13.1f, 16.9f })
                if (p.Crossed(time)) seen[time] = (Stage.Fight(p).BruteJustice.Position(), p.Member(MainTank)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(TeaParty.Apart(seen[13.1f].BruteJustice, seen[8.2f].BruteJustice), Is.GreaterThan(3f), "he walked after it");
            Assert.That(TeaParty.Apart(seen[13.1f].BruteJustice, seen[13.1f].MainTank), Is.EqualTo(7.9f).Within(0.1f), "to his stop from it");
            Assert.That(TeaParty.Apart(seen[16.9f].BruteJustice, seen[13.1f].BruteJustice), Is.LessThan(0.01f), "and stays there");
            Assert.That(TeaParty.Apart(seen[16.9f].BruteJustice, seen[16.9f].MainTank), Is.LessThan(8.9f), "the main tank back within his reach");
        });
    }

    // Cruise Chaser walks after the off tank only once it is more than 8.5 y from him: to its bait at 0.6, its wait west
    // of its mine at 8.25, and through the mines to its pass spot from 13.6, by the axis; on every axis he stays through its
    // 6.5 y step north at 6.25 and comes to rest 7.5 y short of its pass spot.
    [TestCase(TeaP2ChakramAxis.NorthSouth, true, false)]
    [TestCase(TeaP2ChakramAxis.EastWest, false, true)]
    [TestCase(TeaP2ChakramAxis.NortheastSouthwest, true, true)]
    [TestCase(TeaP2ChakramAxis.SoutheastNorthwest, false, false)]
    public void CruiseChaserFollowsTheOffTankOnlyOutOfHisReach(TeaP2ChakramAxis axis, bool southWithTheBait, bool westWithTheWait)
    {
        var seen = new Dictionary<float, Vector3>();
        var run = MissileCommandOn(axis).Run(MainTank, stopAt: 18f, probe: p =>
        {
            foreach (var time in new[] { 0.55f, 6.2f, 8.2f, 13.25f, 17.9f })
                if (p.Crossed(time)) seen[time] = Stage.Fight(p).CruiseChaser.Position();
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(TeaParty.Apart(seen[6.2f], seen[0.55f]) > 0.1f, Is.EqualTo(southWithTheBait), "after the off tank to its bait");
            Assert.That(TeaParty.Apart(seen[8.2f], seen[6.2f]), Is.LessThan(0.01f), "through its step north");
            Assert.That(TeaParty.Apart(seen[13.25f], seen[8.2f]) > 0.1f, Is.EqualTo(westWithTheWait), "after it to its wait");
            Assert.That(TeaParty.Apart(seen[17.9f], new Vector3(Stage.OffTanksPassSpot.X, 0f, Stage.OffTanksPassSpot.Y)), Is.EqualTo(7.5f).Within(0.1f),
                "at rest short of its pass spot");
        });
    }

    // -- A human tank's own mitigation under Double Rocket Punch --
    // The human stays on its stage spot, stacked with the other tank, with "Resolve your own actions" on.

    [Test]
    public void ThePunchKillsAHumanTankOnATanksJobWithoutACooldown([Values(MainTank, OffTank)] PartyRole seat, [ValueSource(nameof(TankJobs))] JobId job)
    {
        var run = ThroughThePunch(HumanTankThroughThePunch, seat, job);

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, seat, P2ActionId.DoubleRocketPunch, 12.7f, Fight.PunchWithoutMitigation);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // The bar ends at 12.7: Rampart pressed at 9.5 is up then.
    [Test]
    public void RampartTakesAHumanTankThroughThePunchWhenItIsUpAsTheBarEnds([Values(MainTank, OffTank)] PartyRole seat)
    {
        var run = ThroughThePunch(HumanTankThroughThePunch, seat, (JobId)PartyPresets.Standard[(int)seat].ClassJob, TopP6HumanMitigation.Rampart, 9.5f);

        Assert.That(run.Passed, run.ToString);
    }

    // In godmode, so the human lives on past the bar's end at 12.7 and presses Rampart at 12.9, before the punch goes out
    // at 13.0: Rampart is up as it goes out, but the punch was decided as the bar ended, and godmode reports it once, then.
    [Test]
    public void RampartPressedAfterThePunchsBarHasEndedComesTooLate([Values(MainTank, OffTank)] PartyRole seat)
    {
        var reportedAt = new List<float>();
        var upAsItGoesOut = false;
        var run = ThroughThePunch(new Stage { HumanUntil = 60f, UserActionsEnabled = true, GodMode = true }, seat, (JobId)PartyPresets.Standard[(int)seat].ClassJob,
            TopP6HumanMitigation.Rampart, 12.9f, probe: p =>
            {
                var reports = p.Chat.Count(line => line.Contains(Fight.PunchWithoutMitigation));
                while (reportedAt.Count < reports) reportedAt.Add(p.Time);
                if (p.Crossed(13f)) upAsItGoesOut = p.Member(seat)!.HasStatus(RampartsStatus);
            });

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(upAsItGoesOut, "Rampart up as the punch goes out");
            Assert.That(reportedAt, Is.EqualTo(new[] { 12.7f }).Within(0.05f), "godmode's reports of the punch, as the bar ends");
        });
    }

    // Camouflage and Oblation, pressed at 9.5, each take a tenth off, half of what the punch asks.
    [TestCase(JobId.Gunbreaker, TopP6HumanMitigation.Camouflage, (ushort)1832)]
    [TestCase(JobId.DarkKnight, TopP6HumanMitigation.Oblation, (ushort)2682)]
    public void AShortCooldownAloneDoesNotTakeAHumanTankThroughThePunch(JobId job, uint shortCooldown, ushort itsStatus)
    {
        var up = false;
        var run = ThroughThePunch(HumanTankThroughThePunch, MainTank, job, shortCooldown, probe: p =>
        {
            if (p.Crossed(12.6f)) up = p.Member(MainTank)!.HasStatus(itsStatus);
        });

        Assert.That(up, "the cooldown is up as the bar ends");
        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MainTank, P2ActionId.DoubleRocketPunch, 12.7f, Fight.PunchWithoutMitigation);
    }

    // Heart of Corundum takes 0.15 off, and its Clarity of Corundum another 0.15 for its first 4 s. Pressed at 9.5 both are
    // up as the bar ends at 12.7; pressed at 8.5 the Clarity has run out at 12.5, and the 0.15 left is short of the
    // punch's 0.2.
    [TestCase(9.5f, false)]
    [TestCase(8.5f, true)]
    public void HeartOfCorundumTakesAHumanTankThroughThePunchOnlyWhileItsClarityIsUp(float pressedAt, bool dies)
    {
        (bool Heart, bool Clarity) up = default;
        var run = ThroughThePunch(HumanTankThroughThePunch, MainTank, JobId.Gunbreaker, TopP6HumanMitigation.HeartOfCorundum, pressedAt, probe: p =>
        {
            if (p.Crossed(12.6f)) up = (p.Member(MainTank)!.HasStatus(HeartOfCorundum), p.Member(MainTank)!.HasStatus(ClarityOfCorundum));
        });

        Assert.That(up, Is.EqualTo((true, !dies)), "Heart of Corundum, and Clarity of Corundum, up as the bar ends");
        if (dies) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MainTank, P2ActionId.DoubleRocketPunch, 12.7f, Fight.PunchWithoutMitigation);
        else Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void ThePunchAsksNoCooldownOfAHumanOnAnotherJobInATankSeat([Values(MainTank, OffTank)] PartyRole seat,
        [Values(JobId.WhiteMage, JobId.Monk, JobId.Machinist, JobId.Summoner)] JobId job)
    {
        var run = ThroughThePunch(HumanTankThroughThePunch, seat, job);

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void ThePunchAsksNoCooldownWithTheSettingOrTheModuleOffOfABotOrOfADebugDrivenPlayer([Values(MainTank, OffTank)] PartyRole seat)
    {
        var settingOff = ThroughThePunch(new Stage { HumanUntil = 60f, UserActionsEnabled = true, Configure = config => config.EnableTankMitigation = false }, seat, JobId.Warrior);
        var moduleOff = ThroughThePunch(new Stage { HumanUntil = 60f }, seat, JobId.Warrior);
        var bots = new Stage { HumanUntil = 60f, UserActionsEnabled = true }.Run(RegenHealer, stopAt: 14f);
        var debugDriven = ThroughThePunch(new Stage { UserActionsEnabled = true }, seat, JobId.Warrior);

        Assert.Multiple(() =>
        {
            Assert.That(settingOff.Passed, settingOff.ToString);
            Assert.That(moduleOff.Passed, moduleOff.ToString);
            Assert.That(bots.Passed, bots.ToString);
            Assert.That(debugDriven.Passed, debugDriven.ToString);
        });
    }

    // The off tank leaves the main tank alone at 9.5; the human main tank, a warrior, presses Holmgang at 10.0.
    [Test]
    public void AHumanTanksInvulnerabilityTakesItThroughThePunchAlone([Values] bool userActions)
    {
        var run = new Stage { HumanUntil = 60f, UserActionsEnabled = userActions }.Run(MainTank, stopAt: 14f, probe: p =>
        {
            if (p.Crossed(9.5f)) Scenario.Put(p, OffTank, -10f, -12f);
            if (p.Crossed(10f)) Press(p, TopP6HumanMitigation.Holmgang);
        });

        Assert.That(run.Passed, run.ToString);
    }

    // The human, stacked with the other tank's bot, presses its job's invulnerability at 10.0 and nothing else, with
    // "Require tank mitigation" and "Resolve your own actions" on: it still counts as one of the punch's two, so the bot
    // shares the punch with it and lives.
    [Test]
    public void AHumanTankUnderItsInvulnerabilityStillSharesThePunch([Values(MainTank, OffTank)] PartyRole seat, [ValueSource(nameof(TankJobs))] JobId job)
    {
        var invulnerable = false;
        var run = ThroughThePunch(HumanTankThroughThePunch, seat, job, Invulnerability(job), pressedAt: 10f, probe: p =>
        {
            if (p.Crossed(12.6f)) invulnerable = TeaParty.Invulnerable(p.Member(seat)!);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(invulnerable, Is.True, "under its invulnerability as the bar ends");
    }

    // The human main tank presses Holmgang at 19.0 and steps in 12 y west of the landing at 19.8, after the pick: past the
    // landing's 10 y, and the ray, aimed at the off tank at the west wall 8 degrees off it, goes through it all five times.
    [Test]
    public void AHumanTanksInvulnerabilityTakesItThroughTheRay()
    {
        var watch = new Scenario.Watch();
        var run = new Stage { HumanUntil = 60f }.Run(MainTank, takeovers: new Takeover(19.8f, new Vector2(6f, 0f)), probe: p =>
        {
            watch.See(p);
            if (p.Crossed(19f)) Press(p, TopP6HumanMitigation.Holmgang);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(watch.Sent("ability", P2ActionId.ApocalypticRayHit).Select(hit => hit.Hits.Contains(MainTank)), Is.EqualTo(Enumerable.Repeat(true, 5)), "in all five hits");
    }

    // The same, 8 y west of the landing: Holmgang is up as he lands, but the landing stands in for the fight's throw,
    // which an invulnerability does not stop.
    [Test]
    public void AHumanTanksInvulnerabilityDoesNotTakeItThroughTheLanding()
    {
        var invulnerable = false;
        var run = new Stage { HumanUntil = 60f }.Run(MainTank, takeovers: new Takeover(19.8f, new Vector2(10f, 0f)), probe: p =>
        {
            if (p.Crossed(19f)) Press(p, TopP6HumanMitigation.Holmgang);
            if (p.Crossed(20.0f)) invulnerable = TeaParty.Invulnerable(p.Member(MainTank)!);
        });

        Assert.That(invulnerable, Is.True, "under Holmgang as he lands");
        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MainTank, P2ActionId.SuperJumpLanding, 20.3f, Fight.StoodWhereHeLanded);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    [Test]
    public void GodmodeReportsAHumanTankShortOfMitigationOnce()
    {
        IReadOnlyList<string> chat = [];
        var run = ThroughThePunch(new Stage { HumanUntil = 60f, UserActionsEnabled = true, GodMode = true }, MainTank, JobId.Warrior, probe: p => chat = p.Chat.ToList());

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(chat.Where(line => line.Contains(Died)).ToList(),
                    Has.Count.EqualTo(1).And.All.EndsWith($"{Died}Double Rocket Punch ({Fight.PunchWithoutMitigation})"), () => string.Join(Environment.NewLine, chat));
    }

    // The part on the stage to just past the punch, the human in `seat` on `job`, as its client has it; `press` is
    // pressed at `pressedAt`.
    private static ScenarioRun ThroughThePunch(Stage stage, PartyRole seat, JobId job, uint? press = null, float pressedAt = 9.5f,
        Action<ScenarioProbe>? probe = null)
        => stage.Run(seat, stopAt: 14f, probe: p =>
        {
            if (p.Crossed(0.1f)) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            if (press is { } pressed && p.Crossed(pressedAt)) TopP6HumanMitigation.PressNow(p.World, [pressed]);
            probe?.Invoke(p);
        });

    // The human's own press, as its client reports it.
    private static void Press(ScenarioProbe p, uint actionId)
        => p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, actionId, (ulong)p.World.Party.Player!.GameObjectId));

    private static uint Invulnerability(JobId job) => job switch
    {
        JobId.Warrior => TopP6HumanMitigation.Holmgang,
        JobId.DarkKnight => TopP6HumanMitigation.LivingDead,
        JobId.Paladin => TopP6HumanMitigation.HallowedGround,
        JobId.Gunbreaker => TopP6HumanMitigation.Superbolide,
        _ => throw new ArgumentOutOfRangeException(nameof(job), job, "not a tank job"),
    };

    // Brute Justice spawned seen on the centre and Cruise Chaser 10 y east of him, both facing south, with the main
    // tank 7 y north of Brute Justice, the off tank 7 y north of Cruise Chaser and everyone else far north; the piece
    // ticks as a scenario ticks it. With `human` the player's seat, `player`, presses its own buttons.
    internal static TimelineRunResult Bosses(Action<SimWorld, Fight> schedule, bool human = false, PartyRole player = MainTank)
    {
        Fight? piece = null;
        TeaPresses? presses = null;
        var run = TimelineRun.Execute(world =>
        {
            presses = new TeaPresses(world);
            var fight = piece = new Fight(world, presses);
            fight.Spawn(new Placement(Vector3.Zero, 0f), new Placement(new Vector3(10f, 0f, 0f), 0f));
            world.Events.Add(0.1f, () =>
            {
                TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => new Vector2(0f, -18f)));
                TimelineRun.Place(world, MainTank, 0f, -7f);
                TimelineRun.Place(world, OffTank, 10f, -7f);
            });
            schedule(world, fight);
        }, new TimelineRunOptions { Phase = TeaZone.P2, PlayerRole = player, HumanPlayer = human, Tick = () => piece?.Tick() });
        presses?.Dispose();
        return run;
    }
}
