using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// Limit Cut and the Plasma Shield: on the stage (TeaP2BjccStage), Cruise Chaser stood on (-8.3, 7.1) facing 54 and the
// off tank 4.85 y in front of him from 9.5; and the shield's count on the piece alone (TeaP2PlasmaShield), Cruise Chaser
// on (0, 8) facing north, so the shield stands on (0.3, 3.75) facing north.
public class TeaP2BjccShieldTests
{
    private static readonly Stage TheStage = TeaP2BjccVerdictTests.TheStage;

    // -- On the stage --

    // In godmode, the off tank the human from 9.5: it walks round him to his west at 12.0 and his south at 20.0.
    [Test]
    public void LimitCutKeepsTheFacingHeHadAsItBeganUntilWhirlwindsHoldHasEnded()
    {
        var watch = new Scenario.Watch();
        var seen = new List<(float At, float Rotation, bool Invincible)>();
        var run = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, GodMode = true }.Run(OffTank, stopAt: 29.2f, probe: p =>
        {
            watch.See(p);
            var cruiseChaser = Stage.Fight(p).CruiseChaser.Enemy!;
            if (p.Crossed(12f)) Scenario.Put(p, OffTank, cruiseChaser.Position.X - 4.85f, cruiseChaser.Position.Z);
            if (p.Crossed(20f)) Scenario.Put(p, OffTank, cruiseChaser.Position.X, cruiseChaser.Position.Z + 4.85f);
            foreach (var at in new[] { 9.45f, 12.0f, 12.1f, 19.6f, 19.7f, 28.5f, 28.8f })
                if (p.Crossed(at)) seen.Add((at, cruiseChaser.Rotation, cruiseChaser.HasStatus(P2StatusId.Invincibility)));
        }, takeovers: new Takeover(9.5f, null));

        Assert.That(run.Passed, run.ToString);
        var cruiseChaserActor = watch.Spawned(P2BNpcBaseId.CruiseChaser).Single();
        var facing = Scenario.Facing(Stage.CruiseChaserDraggedTo, Stage.Off(Stage.CruiseChaserDraggedTo, 5.8f, Stage.CruiseChaserFacesAfterTheDrag));
        Assert.Multiple(() =>
        {
            TeaP2BjccVerdictTests.AssertBars(watch.Bars(P2ActionId.LimitCut), [(9.42f, cruiseChaserActor, 1.7f)]);
            Assert.That(watch.Sent("ability", P2ActionId.LimitCut).Single().Hits, Is.Empty, "at nobody");
            Assert.That(seen.Take(6).Select(each => Scenario.Turn(each.Rotation, facing)), Is.All.EqualTo(0f).Within(0.001f), "his facing as Limit Cut began");
            Assert.That(seen.Select(each => each.Invincible), Is.EqualTo(new[] { false, false, true, true, false, false, false }),
                "Invincibility from 12.04 until the shield breaks");
            Assert.That(Scenario.Turn(seen[6].Rotation, 0f), Is.Zero.Within(0.05f), "then he turns to his tank, south of him");
        });
    }

    [Test]
    public void TheShieldStandsAheadOfHimAndARightOfHisLimitCutFacingTurnedAsHeWas()
    {
        var watch = new Scenario.Watch();
        (Placement At, bool Targetable, bool Listed, bool Directional)? shield = null;
        var raisedAt = float.NaN;
        var run = TheStage.Run(MainTank, stopAt: 15f, probe: p =>
        {
            watch.See(p);
            if (float.IsNaN(raisedAt) && Stage.Fight(p).Shield.Shield is { } raised)
            {
                raisedAt = p.Time;
                shield = (raised.Placement(), raised.Targetable, raised.InEnemyList, raised.HasStatus(P2StatusId.DirectionalInvincibility));
            }
        });

        Assert.That(run.Passed, run.ToString);
        var facing = new Placement(new Vector3(Stage.CruiseChaserDraggedTo.X, 0f, Stage.CruiseChaserDraggedTo.Y), 0f)
            .Face(new Vector3(Stage.Off(Stage.CruiseChaserDraggedTo, 5.8f, Stage.CruiseChaserFacesAfterTheDrag).X, 0f,
                Stage.Off(Stage.CruiseChaserDraggedTo, 5.8f, Stage.CruiseChaserFacesAfterTheDrag).Y));
        var spot = Scenario.Flat(facing.MoveForward(4.25f).MoveRight(0.3f).Position);
        Assert.Multiple(() =>
        {
            Assert.That(raisedAt, Is.EqualTo(14.62f).Within(0.05f));
            Assert.That(Vector2.Distance(Scenario.Flat(shield!.Value.At.Position), spot), Is.LessThan(0.01f), $"on {spot}");
            Assert.That(Scenario.Turn(shield.Value.At.Rotation, facing.Rotation), Is.Zero.Within(0.001f), "turned as he was");
            Assert.That((shield.Value.Targetable, shield.Value.Listed, shield.Value.Directional), Is.EqualTo((true, true, true)));
            Assert.That(watch.Spawned(P2BNpcBaseId.PlasmaShield), Has.Count.EqualTo(1));
        });
    }

    // The game raises a boss's part and its name in front of the boss by itself, but only one spawned as a part of it: an
    // enemy of its own is left on the floor.
    [Test]
    public void TheShieldIsSpawnedAsAPartOfCruiseChaser()
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MainTank, stopAt: 15f, probe: p => watch.See(p));

        Assert.That(run.Passed, run.ToString);
        Assert.That(watch.PartOf(P2BNpcBaseId.PlasmaShield), Is.EqualTo((watch.Spawned(P2BNpcBaseId.CruiseChaser).Single(), 0)));
    }

    // The shield's own actor has no model: what draws it is Cruise Chaser's, which is sent the states that light it as the
    // shield stands and those that put it out as his Invincibility ends, whether the shield breaks or not.
    [TestCase(true)]
    [TestCase(false)]
    public void CruiseChasersOwnModelShowsTheShieldFromItsStandingUntilHisInvincibilityEnds(bool breaks)
    {
        var watch = new Scenario.Watch();
        var broke = false;
        var run = TheStage.Run(MainTank, stopAt: 25f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(19.6f) && !breaks) PutEveryoneButTheMainTankAndH2WestOfTheShield(p);
            if (p.Crossed(19.7f)) broke = Stage.Fight(p).Shield.Broke;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(broke, Is.EqualTo(breaks));
        var cruiseChaser = watch.Spawned(P2BNpcBaseId.CruiseChaser).Single();
        var shield = watch.Spawned(P2BNpcBaseId.PlasmaShield).Single();
        Assert.Multiple(() =>
        {
            AssertSent(watch, cruiseChaser, ModelState, [(14.62f, 4, 0), (19.66f, 0, 0)]);
            AssertSent(watch, cruiseChaser, AnimationState, [(12.04f, 1, 1), (14.62f, 0, 1), (19.66f, 0, 0)]);
            Assert.That(watch.ActorControlPairs(shield, ModelState).Concat(watch.ActorControlPairs(shield, AnimationState)), Is.Empty, "nothing goes to the shield's actor");
        });
    }

    // What came with his Invincibility stays past the shield's break, and goes just after Whirlwind.
    [Test]
    public void WhirlwindEndsWhatLimitCutLitOnHim()
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MainTank, stopAt: 27f, probe: p => watch.See(p));

        Assert.That(run.Passed, run.ToString);
        var limitCuts = watch.ActorControlPairs(watch.Spawned(P2BNpcBaseId.CruiseChaser).Single(), AnimationState)
            .Where(each => each.First == 1).ToList();
        Assert.That(limitCuts.Select(each => each.Second), Is.EqualTo(new uint[] { 1, 0 }));
        Assert.That(limitCuts.Select(each => each.At), Is.EqualTo(new[] { 12.04f, 26.34f }).Within(0.05f));
    }

    private const uint AnimationState = 0x3E;
    private const uint ModelState = 0x3F;

    private static void AssertSent(Scenario.Watch watch, string actor, uint category, (float At, uint First, uint Second)[] expected)
    {
        var sent = watch.ActorControlPairs(actor, category);
        Assert.That(sent.Select(each => (each.First, each.Second)), Is.EqualTo(expected.Select(each => (each.First, each.Second))), $"0x{category:X}");
        Assert.That(sent.Select(each => each.At), Is.EqualTo(expected.Select(each => each.At)).Within(0.05f), $"0x{category:X}");
    }

    private static void PutEveryoneButTheMainTankAndH2WestOfTheShield(ScenarioProbe p)
    {
        foreach (var (seat, spot) in new[] { (RegenHealer, (-12f, 10f)), (OffTank, (-14f, 5f)), (MeleeDpsA, (-12f, 1f)), (MeleeDpsB, (-15f, -3f)),
                     (PhysRangedDps, (-9f, 12f)), (CasterDps, (-16f, 9f)) })
            Scenario.Put(p, seat, spot.Item1, spot.Item2);
    }

    // With everyone where the fight asks, five or more stand in front of it as it is judged: it breaks and he loses his
    // Invincibility, and Whirlwind kills nobody.
    [Test]
    public void WithThreeOrMoreInFrontItBreaksAndWhirlwindKillsNobody()
    {
        (bool Broke, bool Dead, bool Invincible, bool DamageUp, int InFront) judged = default;
        var run = TheStage.Run(MainTank, stopAt: 26f, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (p.Crossed(19.6f)) judged.InFront = fight.Shield.InFront().Count;
            if (!p.Crossed(19.7f)) return;
            var cruiseChaser = fight.CruiseChaser.Enemy!;
            judged = (fight.Shield.Broke, !fight.Shield.Shield.IsAlive(), cruiseChaser.HasStatus(P2StatusId.Invincibility), cruiseChaser.HasStatus(P2StatusId.DamageUp),
                judged.InFront);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(judged, Is.EqualTo((true, true, false, false, 6)));
    }

    // Everyone but the main tank and H2 is put west of the shield at 19.6: it stands, he loses his Invincibility and gains
    // Damage Up, as an unbroken shield leaves him in the fight, and as Whirlwind's bar ends at 25.24 everyone dies of it.
    [Test]
    public void WithFewerThanThreeInFrontItStandsAndWhirlwindKillsEveryone()
    {
        var watch = new Scenario.Watch();
        (bool Stood, bool Invincible, bool DamageUp) judged = default;
        var run = TheStage.Run(MainTank, probe: p =>
        {
            watch.See(p);
            var fight = Stage.Fight(p);
            if (p.Crossed(19.6f)) PutEveryoneButTheMainTankAndH2WestOfTheShield(p);
            if (p.Crossed(19.7f))
                judged = (fight.Shield.Stood, fight.CruiseChaser.Enemy!.HasStatus(P2StatusId.Invincibility), fight.CruiseChaser.Enemy.HasStatus(P2StatusId.DamageUp));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(judged, Is.EqualTo((true, false, true)), "it stands, and he loses his Invincibility and gains Damage Up");
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(25.24f).Within(0.05f));
            Assert.That(run.Deaths.Select(death => (death.ActionId, death.Cause.Contains(TeaP2PlasmaShield.ThePlasmaShieldStood))),
                Is.All.EqualTo(((uint?)P2ActionId.Whirlwind, true)));
            Assert.That(watch.Sent("ability", P2ActionId.Whirlwind).Single().Hits, Is.EquivalentTo(PerRole.All), "with Whirlwind's hit");
        });
    }

    // -- The count, on the piece alone --
    // Two players stand well in front of it, the main tank and H2; a third is put where each case says.

    private static readonly Vector2 CruiseChaserOnThePiece = new(0f, 8f);
    private static readonly Vector2 TheShieldOnThePiece = new(0.3f, 3.75f);

    [TestCase(44f, 6f, true)]
    [TestCase(46f, 6f, false)]
    [TestCase(-44f, 6f, true)]
    [TestCase(0f, 0.3f, false)]
    [TestCase(0f, 0.6f, true)]
    public void ItCountsThoseWithinFortyFiveDegreesOfItsFacingSeenFromItsOwnCentre(float offItsFacing, float fromItsCentre, bool breaks)
    {
        var third = Stage.Off(TheShieldOnThePiece, fromItsCentre, offItsFacing);
        var (broke, stood) = Judged(third);

        Assert.That((broke, stood), Is.EqualTo((breaks, !breaks)));
    }

    // 17.6 y from Cruise Chaser 40 degrees off his facing, inside 45 seen from his centre, and 50 degrees off seen from the
    // shield's.
    [Test]
    public void ItCountsFromItsOwnCentreAndNotFromHis()
    {
        var third = Stage.Off(CruiseChaserOnThePiece, 17.6f, 40f);
        var (broke, stood) = Judged(third);

        Assert.Multiple(() =>
        {
            Assert.That(Bearing(TheShieldOnThePiece, third), Is.EqualTo(50f).Within(0.2f), "50 degrees off, seen from the shield");
            Assert.That((broke, stood), Is.EqualTo((false, true)));
        });
    }

    [Test]
    public void ADeadPlayerInFrontOfItDoesNotCount()
    {
        var (broke, stood) = Judged(Stage.Off(TheShieldOnThePiece, 6f, 0f), killTheThird: true);

        Assert.That((broke, stood), Is.EqualTo((false, true)));
    }

    // Cruise Chaser spawned on (0, 8) facing north with his Invincibility, the shield raised at 0.5; the main tank 8 y and
    // H2 5 y in front of it, M1 on `third` from 0.8, everyone else far south; judged at 1.0.
    private static (bool Broke, bool Stood) Judged(Vector2 third, bool killTheThird = false)
    {
        var (broke, stood) = (false, false);
        var run = TimelineRun.Execute(world =>
        {
            var cruiseChaser = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: P2BNpcBaseId.CruiseChaser, NameId: P2BNpcNameId.CruiseChaser, Level: Level,
                Targetable: true, Placement: new Placement(new Vector3(CruiseChaserOnThePiece.X, 0f, CruiseChaserOnThePiece.Y), MathF.PI)))!;
            var shield = new TeaP2PlasmaShield(world);
            world.Events.Add(0.1f, () =>
            {
                TimelineRun.Place(world, PerRole.All.ToDictionary(seat => seat, seat => new Vector2(-10.5f + 3f * (int)seat, 17f)));
                cruiseChaser.AddStatus(P2StatusId.Invincibility);
                shield.KeepTheFacing(cruiseChaser.Placement());
            });
            world.Events.Add(0.5f, () =>
            {
                shield.Raise(cruiseChaser);
                TimelineRun.Place(world, MainTank, TheShieldOnThePiece.X, TheShieldOnThePiece.Y - 8f);
                TimelineRun.Place(world, ShieldHealer, TheShieldOnThePiece.X - 2f, TheShieldOnThePiece.Y - 4.5f);
            });
            world.Events.Add(0.8f, () =>
            {
                TimelineRun.Place(world, MeleeDpsA, third.X, third.Y);
                if (killTheThird) world.Party.Get(MeleeDpsA)!.Die(SimCharacterDeathExtensions.Environment, "the test");
            });
            world.Events.Add(1f, () =>
            {
                shield.Judge(cruiseChaser);
                (broke, stood) = (shield.Broke, shield.Stood);
            });
        }, new TimelineRunOptions { Phase = TeaZone.P2 });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(killTheThird ? new[] { MeleeDpsA } : Array.Empty<PartyRole>()), run.ToString);
        return (broke, stood);
    }

    private static float Bearing(Vector2 from, Vector2 to) => (MathF.Atan2(to.X - from.X, from.Y - to.Y) * 180f / MathF.PI + 360f) % 360f;
}
