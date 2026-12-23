using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// The Super Jump part's attacks on their own, each from an actor of its own put where the test says, with everyone on
// a spot of the test's a second before the first cast.
public class TeaP2ActionsTests
{
    private static readonly Vector2 FarNorth = new(0f, -18f);

    // Cruise Chaser faces south; his tank stands east of him.
    [Test]
    public void PhotonsBarTurnsCruiseChaserToNobody()
    {
        float facesAfter = float.NaN;
        var run = Run(world =>
        {
            var cruiseChaser = Spawn(world, P2BNpcBaseId.CruiseChaser, P2BNpcNameId.CruiseChaser, new Placement(Vector3.Zero, 0f));
            world.Events.Add(0.5f, () => Everyone(world, (MainTank, new Vector2(5f, 0f))));
            world.Events.Add(1f, () => cruiseChaser.Cast(TeaP2Actions.Photon));
            world.Events.Add(4.1f, () => facesAfter = cruiseChaser.Rotation);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Sent("cast", P2ActionId.Photon).Single().Rotation, Is.Zero.Within(0.001f));
            var release = run.Sent("ability", P2ActionId.Photon).Single();
            Assert.That(release.Time, Is.EqualTo(4f).Within(TimelineRun.FrameLate), "3 s after its start");
            Assert.That(release.Rotation, Is.Zero.Within(0.001f));
            Assert.That(release.Hits, Is.EqualTo(new[] { release.Actor }), "nobody but itself");
            Assert.That(facesAfter, Is.Zero.Within(0.001f));
        });
    }

    // Everyone stands within a yalm of the main tank.
    [Test]
    public void PhotonsHitLandsOnItsOneTargetAndKillsNobody()
    {
        var run = Run(world =>
        {
            var helper = Spawn(world, P2BNpcBaseId.Helper, P2BNpcNameId.BruteJustice, new Placement(new Vector3(0f, 0f, -10f), 0f), helper: true);
            world.Events.Add(0.5f, () => TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, role => new Vector2((int)role * 0.1f, 0f))));
            world.Events.Add(1f, () => helper.Cast(TeaP2Actions.PhotonHit, world.Party.Get(MainTank)));
        }, out var hit);

        Assert.That(run.Passed, run.ToString);
        Assert.That(hit(P2ActionId.PhotonHit), Is.EqualTo(new[] { MainTank }));
    }

    // Brute Justice 10 y north of the main tank. As the bar ends, at 4.7, H2 and M1 stand in it and M2 does not; M1
    // steps out and M2 in at 4.8, before it goes out at 5.0. Its damage shows a second after it is decided, at 5.7.
    [Test]
    public void DoubleRocketPunchShowsItsHitOnEveryoneWithinThreeYalmsOfItsTargetAsTheBarEndsAndKillsNobody()
    {
        var run = Run(world =>
        {
            var bruteJustice = Spawn(world, P2BNpcBaseId.BruteJustice, P2BNpcNameId.BruteJustice, new Placement(new Vector3(0f, 0f, -10f), 0f));
            world.Events.Add(0.5f, () => Everyone(world,
                (MainTank, Vector2.Zero), (OffTank, new Vector2(2.9f, 0f)), (RegenHealer, new Vector2(3.1f, 0f)),
                (ShieldHealer, new Vector2(0f, 2.9f)), (MeleeDpsA, new Vector2(-2f, 0f)), (MeleeDpsB, new Vector2(0f, 6f))));
            world.Events.Add(1f, () => bruteJustice.Cast(TeaP2Actions.DoubleRocketPunch, world.Party.Get(MainTank)));
            world.Events.Add(4.8f, () =>
            {
                TimelineRun.Place(world, MeleeDpsA, -6f, 0f);
                TimelineRun.Place(world, MeleeDpsB, 0f, 1f);
            });
        }, out var hit);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Sent("ability", P2ActionId.DoubleRocketPunch).Single().Time, Is.EqualTo(5f).Within(TimelineRun.FrameLate));
        Assert.That(hit(P2ActionId.DoubleRocketPunch), Is.EquivalentTo(new[] { MainTank, OffTank, ShieldHealer, MeleeDpsA }));
        Assert.That(Impacts(run, P2ActionId.DoubleRocketPunch), Is.EqualTo(new[] { 5.7f }).Within(TimelineRun.FrameLate), "its damage shown");
    }

    // He faces south, from 17 y west of the landing or on it; the circle is the sheet's 10 y either way, and the
    // landing turns him nowhere. Its damage shows 0.98 s after it goes out, at 1.98.
    [TestCase(false)]
    [TestCase(true)]
    public void SuperJumpsLandingCoversTenYalmsRoundItsSpotWhereverItIsCastFrom(bool fromThatSpot)
    {
        var landing = new Vector3(5f, 0f, 0f);
        var run = Run(world =>
        {
            var bruteJustice = Spawn(world, P2BNpcBaseId.BruteJustice, P2BNpcNameId.BruteJustice,
                new Placement(fromThatSpot ? landing : new Vector3(-12f, 0f, 0f), 0f));
            world.Events.Add(0.5f, () => Everyone(world,
                (MainTank, new Vector2(14.9f, 0f)), (OffTank, new Vector2(-5.1f, 0f)), (RegenHealer, new Vector2(5f, 0f)),
                (ShieldHealer, new Vector2(5f, 9.8f)), (MeleeDpsA, new Vector2(5f, -10.2f))));
            world.Events.Add(1f, () => bruteJustice.Cast(TeaP2Actions.SuperJumpLanding, landing));
        }, out var hit);

        Assert.That(run.Passed, run.ToString);
        Assert.That(hit(P2ActionId.SuperJumpLanding), Is.EquivalentTo(new[] { MainTank, RegenHealer, ShieldHealer }));
        Assert.That(run.Sent("ability", P2ActionId.SuperJumpLanding).Single().Rotation, Is.Zero.Within(0.001f), "it goes out the way he faced");
        Assert.That(Impacts(run, P2ActionId.SuperJumpLanding), Is.EqualTo(new[] { 1.98f }).Within(TimelineRun.FrameLate), "its damage shown");
    }

    // From a helper 12 y west of the middle, turned east: the sheet's 25 y and the helper's own half yalm, 45 degrees
    // either side of its facing. The main tank, at its far edge, is under Hallowed Ground. Whoever it caught falls 0.18 s
    // after it goes out, at 1.0.
    [Test]
    public void ApocalypticRayFromAHelperIsAQuarterCircleTwentyFivePointFiveYalmsDeepThatKillsAllButAnInvulnerableTank()
    {
        var apex = new Vector2(-12f, 0f);
        var run = Run(world =>
        {
            var helper = Spawn(world, P2BNpcBaseId.Helper, P2BNpcNameId.BruteJustice, new Placement(new Vector3(apex.X, 0f, apex.Y), MathF.PI / 2f), helper: true);
            world.Events.Add(0.5f, () =>
            {
                Everyone(world,
                    (MainTank, apex + new Vector2(25.4f, 0f)), (OffTank, apex + new Vector2(25.6f, 0f)),
                    (RegenHealer, apex + OffItsFacing(15f, 44f)), (ShieldHealer, apex + OffItsFacing(15f, 46f)),
                    (MeleeDpsA, apex + OffItsFacing(15f, -44f)), (MeleeDpsB, apex + new Vector2(-2f, 0f)), (PhysRangedDps, apex));
                world.Party.Get(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.HallowedGround, 10f);
            });
            world.Events.Add(1f, () => helper.Cast(TeaP2Actions.ApocalypticRayHit));
        }, out var hit);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(hit(P2ActionId.ApocalypticRayHit), Is.EquivalentTo(new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps }));
            Assert.That(run.Deaths.Select(d => d.Role), Is.EquivalentTo(new[] { RegenHealer, MeleeDpsA, PhysRangedDps }), run.ToString);
            Assert.That(run.Deaths.Select(d => d.Time), Is.All.EqualTo(1.18f).Within(0.05f));
            Assert.That(run.Deaths.Select(d => d.Cause), Is.All.Contain(TeaP2Actions.CaughtInTheRay));
        });
    }

    // Brute Justice himself, 15 y west of the middle, turned east: his own 5.4 y hitbox would be added.
    [TestCase(30.3f, true)]
    [TestCase(30.5f, false)]
    public void TheRayCastByBruteJusticeFromHisOwnSpotWouldReachThirtyPointFourYalms(float fromHim, bool hits)
    {
        var run = Run(world =>
        {
            var bruteJustice = Spawn(world, P2BNpcBaseId.BruteJustice, P2BNpcNameId.BruteJustice, new Placement(new Vector3(-15f, 0f, 0f), MathF.PI / 2f));
            world.Events.Add(0.5f, () => Everyone(world, (MainTank, new Vector2(-15f + fromHim, 0f))));
            world.Events.Add(1f, () => bruteJustice.Cast(TeaP2Actions.ApocalypticRayHit));
        }, out var hit);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(hit(P2ActionId.ApocalypticRayHit), hits ? Is.EqualTo(new[] { MainTank }) : Is.Empty);
    }

    // -- The Chakrams part --

    // A chakram 55 y east, turned west, so that its lane ends inside the arena: the sheet's 70 y and its own 3 y hitbox.
    // Its bar starts at 1.0 and ends at 6.7; whoever it caught dies 1.15 s on. The main tank, a human under Holmgang,
    // stands in it 15 y east of the middle, and is thrown 30 y west.
    [Test]
    public void EyeOfTheChakramRunsSeventyThreeYalmsAlongItsFacingSixWideAndThrowsAHumanItLeavesAlive()
    {
        TeaPresses? presses = null;
        Vector3 thrownTo = default;
        var run = TimelineRun.Execute(world =>
        {
            presses = new TeaPresses(world);
            var chakram = Spawn(world, P2BNpcBaseId.SteamChakram, P2BNpcNameId.SteamChakram, new Placement(new Vector3(55f, 0f, 0f), -MathF.PI / 2f));
            world.Events.Add(0.5f, () =>
            {
                Everyone(world,
                    (MainTank, new Vector2(15f, 0f)), (MeleeDpsA, new Vector2(-17.9f, 0f)), (MeleeDpsB, new Vector2(-18.1f, 0f)),
                    (PhysRangedDps, new Vector2(0f, 2.9f)), (CasterDps, new Vector2(0f, -3.1f)));
                world.Party.Get(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
            });
            world.Events.Add(1f, () => chakram.Cast(TeaP2Actions.EyeOfTheChakram(presses)));
            world.Events.Add(8.5f, () => thrownTo = world.Party.Get(MainTank)!.Position);
        }, new TimelineRunOptions { Phase = TeaZone.P2, HumanPlayer = true });
        presses?.Dispose();

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { MeleeDpsA, PhysRangedDps }), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(7.85f).Within(0.05f));
            Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contain(TeaP2Actions.CaughtInAChakramsLane));
            Assert.That(new Vector2(thrownTo.X, thrownTo.Z), Is.EqualTo(new Vector2(-15f, 0f)).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.1f), "thrown 30 y");
        });
    }

    // From a helper at the middle, cast at 1.0: its bar ends at 5.7, and whoever it caught then dies a second on but a tank
    // under its invulnerability, the main tank under Holmgang 3 y from its spot. M2 steps out at 5.6 and R2 in at 5.8.
    [Test]
    public void AHawkBlasterCatchesEveryoneWithinTenYalmsOfItsSpotAsItsBarEndsButATankUnderItsInvulnerability()
    {
        var run = Run(world =>
        {
            var helper = Spawn(world, P2BNpcBaseId.Helper, P2BNpcNameId.CruiseChaser, new Placement(new Vector3(0f, 0f, -10f), 0f), helper: true);
            world.Events.Add(0.5f, () =>
            {
                Everyone(world, (MeleeDpsA, new Vector2(9.9f, 0f)), (MeleeDpsB, new Vector2(0f, 5f)), (PhysRangedDps, new Vector2(-10.1f, 0f)),
                    (CasterDps, new Vector2(0f, 15f)), (MainTank, new Vector2(3f, 0f)));
                world.Party.Get(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
            });
            world.Events.Add(1f, () => helper.Cast(TeaP2Actions.HawkBlaster, Vector3.Zero));
            world.Events.Add(5.6f, () => TimelineRun.Place(world, MeleeDpsB, 0f, 12f));
            world.Events.Add(5.8f, () => TimelineRun.Place(world, CasterDps, 0f, 3f));
        }, out var hit);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Actions.CaughtInAHawkBlaster))), Is.EqualTo(new[] { (MeleeDpsA, true) }), run.ToString);
        Assert.That(run.Deaths[0].Time, Is.EqualTo(6.7f).Within(0.05f));
        Assert.That(hit(P2ActionId.HawkBlaster), Is.EquivalentTo(new[] { MeleeDpsA, MainTank }), "it hits the main tank too");
    }

    // Cruise Chaser, hitbox 5.0, on the middle facing south; or a helper there, whose hitbox is half a yalm.
    [TestCase(false, 9.9f, 0f, true)]
    [TestCase(false, 10.1f, 0f, false)]
    [TestCase(false, 8f, 44f, true)]
    [TestCase(false, 8f, 46f, false)]
    [TestCase(true, 5.4f, 0f, true)]
    [TestCase(true, 5.6f, 0f, false)]
    public void SpinCrusherFromHisOwnSpotReachesTenYalmsFortyFiveDegreesEitherSide(bool fromAHelper, float fromHim, float offHisFacing, bool hits)
    {
        TeaPresses? presses = null;
        var radians = offHisFacing * MathF.PI / 180f;
        var run = Run(world =>
        {
            presses = new TeaPresses(world);
            var caster = fromAHelper
                ? Spawn(world, P2BNpcBaseId.Helper, P2BNpcNameId.CruiseChaser, new Placement(Vector3.Zero, 0f), helper: true)
                : Spawn(world, P2BNpcBaseId.CruiseChaser, P2BNpcNameId.CruiseChaser, new Placement(Vector3.Zero, 0f));
            world.Events.Add(0.5f, () => Everyone(world, (MeleeDpsA, fromHim * new Vector2(MathF.Sin(radians), MathF.Cos(radians)))));
            world.Events.Add(1f, () => caster.Cast(TeaP2Actions.SpinCrusher(presses)));
        });
        presses?.Dispose();

        Assert.That(run.Failure, Is.Null, run.ToString);
        if (hits)
        {
            Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Actions.CaughtInSpinCrusher))), Is.EqualTo(new[] { (MeleeDpsA, true) }), run.ToString);
            Assert.That(run.Deaths[0].Time, Is.EqualTo(4.7f).Within(0.05f), "a second after its bar ends at 3.7");
        }
        else Assert.That(run.Deaths, Is.Empty, run.ToString);
    }

    // A tank seat in it, on a tank's job or not, lives; asked for no cooldown.
    [Test]
    public void SpinCrusherKillsNoTankSeat()
    {
        TeaPresses? presses = null;
        var run = Run(world =>
        {
            presses = new TeaPresses(world);
            var cruiseChaser = Spawn(world, P2BNpcBaseId.CruiseChaser, P2BNpcNameId.CruiseChaser, new Placement(Vector3.Zero, 0f));
            world.Events.Add(0.5f, () => Everyone(world, (MainTank, new Vector2(0f, 7f)), (OffTank, new Vector2(1f, 7f))));
            world.Events.Add(1f, () => cruiseChaser.Cast(TeaP2Actions.SpinCrusher(presses)));
        }, out var hit);
        presses?.Dispose();

        Assert.That(run.Passed, run.ToString);
        Assert.That(hit(P2ActionId.SpinCrusher), Is.EquivalentTo(new[] { MainTank, OffTank }));
    }

    // From a helper at the middle: each hits everyone within its reach, the sheet's 8 y, or the whole arena for a
    // Punishing; Drainage, cast at M1, everyone within 6 y of it. None kills.
    [TestCase(P2ActionId.CrashingWave)]
    [TestCase(P2ActionId.CrashingThunder)]
    [TestCase(P2ActionId.PunishingWave)]
    [TestCase(P2ActionId.PunishingThunder)]
    [TestCase(P2ActionId.Drainage)]
    public void TheStacksThePunishingsAndDrainageShowTheirHitsAndKillNobody(uint actionId)
    {
        var action = actionId switch
        {
            P2ActionId.CrashingWave => TeaP2Actions.CrashingWave,
            P2ActionId.CrashingThunder => TeaP2Actions.CrashingThunder,
            P2ActionId.PunishingWave => TeaP2Actions.PunishingWave,
            P2ActionId.PunishingThunder => TeaP2Actions.PunishingThunder,
            _ => TeaP2Actions.Drainage,
        };
        var run = Run(world =>
        {
            var helper = Spawn(world, P2BNpcBaseId.Helper, P2BNpcNameId.BruteJustice, new Placement(Vector3.Zero, 0f), helper: true);
            world.Events.Add(0.5f, () => Everyone(world, (MeleeDpsA, Vector2.Zero), (MeleeDpsB, new Vector2(5.9f, 0f)), (PhysRangedDps, new Vector2(7.9f, 0f)),
                (CasterDps, new Vector2(8.1f, 0f))));
            world.Events.Add(1f, () =>
            {
                if (actionId == P2ActionId.Drainage) helper.Cast(action, world.Party.Get(MeleeDpsA));
                else helper.Cast(action);
            });
        }, out var hit);

        var reach = actionId switch
        {
            P2ActionId.PunishingWave or P2ActionId.PunishingThunder => PerRole.All,
            P2ActionId.Drainage => new[] { MeleeDpsA, MeleeDpsB },
            _ => new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps },
        };
        Assert.That(run.Passed, run.ToString);
        Assert.That(hit(actionId), Is.EquivalentTo(reach));
    }

    // Each boss, facing south, casts at nobody at 1.0, and is given its tank, east of it, to face at 1.05: its bar, then its
    // hold, keep it still and facing south.
    [TestCase(P2BNpcBaseId.CruiseChaser, P2ActionId.Whirlwind, 3.1f)]
    [TestCase(P2BNpcBaseId.CruiseChaser, P2ActionId.OpticalSight, 4.2f)]
    [TestCase(P2BNpcBaseId.CruiseChaser, P2ActionId.SpinCrusher, 3.1f)]
    [TestCase(P2BNpcBaseId.BruteJustice, P2ActionId.JudgmentNisi, 2.1f)]
    [TestCase(P2BNpcBaseId.BruteJustice, P2ActionId.LinkUp, 2.1f)]
    [TestCase(P2BNpcBaseId.BruteJustice, P2ActionId.JKick, 3.1f)]
    [TestCase(P2BNpcBaseId.BruteJustice, P2ActionId.MissileCommand, 3.1f)]
    [TestCase(P2BNpcBaseId.BruteJustice, P2ActionId.Verdict, 2.1f)]
    [TestCase(P2BNpcBaseId.BruteJustice, P2ActionId.Flarethrower, 2.1f)]
    [TestCase(P2BNpcBaseId.BruteJustice, P2ActionId.Gavel, 2.1f)]
    [TestCase(P2BNpcBaseId.CruiseChaser, P2ActionId.LimitCut, 10.2f)]
    [TestCase(P2BNpcBaseId.CruiseChaser, P2ActionId.PropellerWind, 3.1f)]
    public void EachBarHoldsItsCasterForItsLockAfterItGoesOutAndTurnsItNowhere(uint boss, uint actionId, float holds)
    {
        TeaPresses? presses = null;
        var held = new List<(bool Busy, float Rotation)>();
        var releases = float.NaN;
        var run = Run(world =>
        {
            presses = new TeaPresses(world);
            var action = actionId switch
            {
                P2ActionId.Whirlwind => TeaP2Actions.Whirlwind,
                P2ActionId.OpticalSight => TeaP2Actions.OpticalSight,
                P2ActionId.SpinCrusher => TeaP2Actions.SpinCrusher(presses),
                P2ActionId.JudgmentNisi => TeaP2Actions.JudgmentNisi,
                P2ActionId.LinkUp => TeaP2Actions.LinkUp,
                P2ActionId.MissileCommand => TeaP2Actions.MissileCommand,
                P2ActionId.Verdict => TeaP2Actions.Verdict,
                P2ActionId.Flarethrower => TeaP2Actions.Flarethrower,
                P2ActionId.Gavel => TeaP2Actions.Gavel,
                P2ActionId.LimitCut => TeaP2Actions.LimitCut,
                P2ActionId.PropellerWind => TeaP2Actions.PropellerWind,
                _ => TeaP2Actions.JKick,
            };
            releases = 1f + action.ReleasesAfter();
            var caster = Spawn(world, boss, boss == P2BNpcBaseId.BruteJustice ? P2BNpcNameId.BruteJustice : P2BNpcNameId.CruiseChaser,
                new Placement(new Vector3(0f, 0f, -10f), 0f));
            world.Events.Add(0.5f, () => Everyone(world, (MainTank, new Vector2(15f, -10f))));
            world.Events.Add(1f, () => caster.Cast(action));
            world.Events.Add(1.05f, () =>
            {
                caster.SetTarget(world.Party.Get(MainTank), follow: false);
                caster.KeepFacing(world.Party.Get(MainTank));
            });
            foreach (var at in new[] { releases + holds - 0.05f, releases + holds + 0.05f })
                world.Events.Add(at, () => held.Add((caster.AnimationLock, caster.Rotation)));
        });
        presses?.Dispose();

        Assert.That(run.Passed, run.ToString);
        Assert.That(held.Select(each => each.Busy), Is.EqualTo(new[] { true, false }), $"held {holds} s after its release at {releases}");
        Assert.That(held[0].Rotation, Is.Zero.Within(0.001f), "not turned to its tank while held");
    }

    // -- The Missile Command part --

    // From a helper at the middle, cast at its spot at 1.0: its bar ends at 3.7, where it is decided, and it goes out at
    // 4.0; whoever it caught dies 0.93 s after the decision, at 4.63, but a tank under its invulnerability, the main tank
    // under Holmgang a yalm from its centre. R1 steps out at 3.6 and R2 in at 3.8.
    [TestCase(P2ActionId.EarthMissile, TeaP2Actions.CaughtInAnEarthMissile)]
    [TestCase(P2ActionId.HiddenMinefield, TeaP2Actions.CaughtInHiddenMinefield)]
    public void EarthMissileAndTheMinefieldKillWhoeverIsWithinFiveYalmsAsTheirBarsEnd(uint actionId, string because)
    {
        var action = actionId == P2ActionId.EarthMissile ? TeaP2Actions.EarthMissile : TeaP2Actions.HiddenMinefield;
        var run = Run(world =>
        {
            var helper = Spawn(world, P2BNpcBaseId.Helper, P2BNpcNameId.BruteJustice, new Placement(Vector3.Zero, 0f), helper: true);
            world.Events.Add(0.5f, () =>
            {
                Everyone(world, (MeleeDpsA, new Vector2(4.9f, 0f)), (MeleeDpsB, new Vector2(5.1f, 0f)), (MainTank, new Vector2(0f, 1f)),
                    (PhysRangedDps, new Vector2(0f, -3f)), (CasterDps, new Vector2(0f, 12f)));
                world.Party.Get(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
            });
            world.Events.Add(1f, () => helper.Cast(action, Vector3.Zero));
            world.Events.Add(3.6f, () => TimelineRun.Place(world, PhysRangedDps, 0f, -12f));
            world.Events.Add(3.8f, () => TimelineRun.Place(world, CasterDps, 0f, 3f));
        }, out var hit);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            var bar = run.Sent("cast", actionId).Single();
            Assert.That((bar.Time, bar.Position.X, bar.Position.Z), Is.EqualTo((1f, 0f, 0f)).Using<(float, float, float)>((a, b) =>
                MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.05f && MathF.Abs(a.Item3 - b.Item3) < 0.05f), "its bar at its spot");
            Assert.That(run.Sent("ability", actionId).Single().Time, Is.EqualTo(4f).Within(TimelineRun.FrameLate));
            Assert.That(hit(actionId), Is.EquivalentTo(new[] { MeleeDpsA, MainTank }), "who stood in it as the bar ended");
            Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(because))), Is.EqualTo(new[] { (MeleeDpsA, true) }), run.ToString);
            Assert.That(run.Deaths[0].Time, Is.EqualTo(4.63f).Within(0.05f));
        });
    }

    // From a helper on the main tank, cast at it at 1.0: M1 5.9 y from it dies a second on, M2 6.1 y off lives, and the off
    // tank, 3 y off under Holmgang, lives; the main tank takes a plain hit.
    [Test]
    public void TheIceMissileCoversSixYalmsRoundItsTargetAndKillsTheOthersInIt()
    {
        var run = Run(world =>
        {
            var helper = Spawn(world, P2BNpcBaseId.Helper, P2BNpcNameId.BruteJustice, new Placement(Vector3.Zero, 0f), helper: true);
            world.Events.Add(0.5f, () =>
            {
                Everyone(world, (MainTank, Vector2.Zero), (MeleeDpsA, new Vector2(5.9f, 0f)), (MeleeDpsB, new Vector2(-6.1f, 0f)), (OffTank, new Vector2(0f, 3f)));
                world.Party.Get(OffTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
            });
            world.Events.Add(1f, () => helper.Cast(TeaP2Actions.IceMissile, world.Party.Get(MainTank)));
        }, out var hit);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(hit(P2ActionId.EarthMissileIce), Is.EquivalentTo(new[] { MainTank, MeleeDpsA, OffTank }));
            Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Actions.CaughtInTheIceMissile))), Is.EqualTo(new[] { (MeleeDpsA, true) }), run.ToString);
            Assert.That(run.Deaths[0].Time, Is.EqualTo(2f).Within(0.05f));
        });
    }

    // From a helper at the middle, cast at its spot at 1.0, with M1 on it and M2 4 y off: it goes out on both, with no
    // damage shown, and kills nobody.
    [Test]
    public void EnumerationGoesOutWithNoDamageAndKillsNobody()
    {
        var run = Run(world =>
        {
            var helper = Spawn(world, P2BNpcBaseId.Helper, P2BNpcNameId.BruteJustice, new Placement(Vector3.Zero, 0f), helper: true);
            world.Events.Add(0.5f, () => Everyone(world, (MeleeDpsA, Vector2.Zero), (MeleeDpsB, new Vector2(4f, 0f))));
            world.Events.Add(1f, () => helper.Cast(TeaP2Actions.Enumeration, Vector3.Zero));
            world.Events.Add(3f, () => { });
        }, out var hit);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Sent("ability", P2ActionId.Enumeration).Single().Time, Is.EqualTo(1f).Within(TimelineRun.FrameLate));
        Assert.That(hit(P2ActionId.Enumeration), Is.EquivalentTo(new[] { MeleeDpsA, MeleeDpsB }));
        Assert.That(Impacts(run, P2ActionId.Enumeration), Is.Empty, "no damage shown");
    }

    // From a helper at the middle: a hidden mine round its own spot, the sheet's 8 y, Shrapnel and Severe Contamination over
    // the whole arena. None kills: the piece decides whom they kill.
    [TestCase(P2ActionId.HiddenMine)]
    [TestCase(P2ActionId.Shrapnel)]
    [TestCase(P2ActionId.SevereContamination)]
    public void TheMinesAndTheFloodShowTheirHitsAndKillNobody(uint actionId)
    {
        var action = actionId switch
        {
            P2ActionId.HiddenMine => TeaP2Actions.HiddenMine,
            P2ActionId.Shrapnel => TeaP2Actions.HiddenMineShrapnel,
            _ => TeaP2Actions.SevereContamination,
        };
        var run = Run(world =>
        {
            var helper = Spawn(world, P2BNpcBaseId.Helper, P2BNpcNameId.BruteJustice, new Placement(Vector3.Zero, 0f), helper: true);
            world.Events.Add(0.5f, () => Everyone(world, (MeleeDpsA, new Vector2(7.9f, 0f)), (MeleeDpsB, new Vector2(8.1f, 0f))));
            world.Events.Add(1f, () => helper.Cast(action));
        }, out var hit);

        Assert.That(run.Passed, run.ToString);
        Assert.That(hit(actionId), actionId == P2ActionId.HiddenMine ? Is.EquivalentTo(new[] { MeleeDpsA }) : Is.EquivalentTo(PerRole.All));
    }

    // -- The Verdict part --

    // Brute Justice, hitbox 5.4, on the middle turned east, casts the cone on himself at 1.0: it takes H1 15 y out 44
    // degrees off his facing and M1 44 degrees the other way, not H2 at 46 nor anyone behind him, leaves Fire Resistance
    // Down II on whom it takes, kills nobody, and holds him 2.1 s from its ActionEffect.
    [Test]
    public void FlarethrowersConeCoversFortyFiveDegreesEitherSideOfHisFacingAndLeavesFireResistanceDownOnWhomItTakes()
    {
        var held = new List<bool>();
        var run = Run(world =>
        {
            var bruteJustice = Spawn(world, P2BNpcBaseId.BruteJustice, P2BNpcNameId.BruteJustice, new Placement(Vector3.Zero, MathF.PI / 2f));
            world.Events.Add(0.5f, () => Everyone(world,
                (RegenHealer, OffAFacingEast(15f, 44f)), (ShieldHealer, OffAFacingEast(15f, 46f)), (MeleeDpsA, OffAFacingEast(15f, -44f)), (MeleeDpsB, new Vector2(-3f, 0f))));
            world.Events.Add(1f, () => bruteJustice.Cast(TeaP2Actions.FlarethrowerCone));
            foreach (var at in new[] { 3.05f, 3.15f }) world.Events.Add(at, () => held.Add(bruteJustice.AnimationLock));
        }, out var hit);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(hit(P2ActionId.FlarethrowerCone), Is.EquivalentTo(new[] { RegenHealer, MeleeDpsA }));
            Assert.That(run.Sent("ability", P2ActionId.FlarethrowerCone).Single().Time, Is.EqualTo(1f).Within(TimelineRun.FrameLate), "instant");
            Assert.That(held, Is.EqualTo(new[] { true, false }), "held 2.1 s from it");
        });
    }

    // He faces south; the main tank and M1 stand in front of him, the off tank behind. Read at 1.5, half a second on.
    [Test]
    public void FlarethrowersConeLeavesFireResistanceDownForItsSecondsAndHarmsNobody()
    {
        var watched = new List<(PartyRole Seat, float Seconds)>();
        var run = Run(world =>
        {
            var bruteJustice = Spawn(world, P2BNpcBaseId.BruteJustice, P2BNpcNameId.BruteJustice, new Placement(Vector3.Zero, 0f));
            world.Events.Add(0.5f, () => Everyone(world, (MainTank, new Vector2(0f, 6f)), (MeleeDpsA, new Vector2(1f, 10f)), (OffTank, new Vector2(0f, -6f))));
            world.Events.Add(1f, () => bruteJustice.Cast(TeaP2Actions.FlarethrowerCone));
            world.Events.Add(1.5f, () =>
            {
                foreach (var seat in new[] { MainTank, MeleeDpsA, OffTank })
                    if (world.Party.Get(seat)!.FindStatus(P2StatusId.FireResistanceDownII) is { } status) watched.Add((seat, status.RemainingTime));
            });
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(watched.Select(each => each.Seat), Is.EqualTo(new[] { MainTank, MeleeDpsA }), "the tank and the non-tank it took, alive");
        Assert.That(watched.Select(each => each.Seconds), Is.All.EqualTo(5.96f - 0.5f).Within(0.05f));
    }

    // Read as the engine reads it: from his own spot, a cone's reach is the sheet's 100 y with no hitbox added.
    [TestCase(99.5f, true)]
    [TestCase(100.5f, false)]
    public void FlarethrowersConeReachesTheSheetsHundredYalmsWithNoHitboxAdded(float out_, bool inIt)
    {
        _ = FakeGame.Install();
        var query = new AoeQuery(P2ActionId.FlarethrowerCone, new Placement(Vector3.Zero, 0f), size: P2Geometry.FlarethrowerHalfAngle, casterHitboxRadius: 5.4f);

        Assert.That(query.SignedDistance(new Vector3(0f, 0f, out_)) <= 0f, Is.EqualTo(inIt));
    }

    // Cruise Chaser on the middle; everyone within 50 y.
    [Test]
    public void PropellerWindShowsNoDamageOnAnyoneAndKillsNobody()
    {
        var run = Run(world =>
        {
            var cruiseChaser = Spawn(world, P2BNpcBaseId.CruiseChaser, P2BNpcNameId.CruiseChaser, new Placement(Vector3.Zero, 0f));
            world.Events.Add(0.5f, () => Everyone(world, (MainTank, new Vector2(3f, 0f)), (MeleeDpsA, new Vector2(-10f, 4f))));
            world.Events.Add(1f, () => cruiseChaser.Cast(TeaP2Actions.PropellerWind));
        }, out var hit);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Sent("ability", P2ActionId.PropellerWind).Single().Time, Is.EqualTo(7f).Within(TimelineRun.FrameLate));
        Assert.That(hit(P2ActionId.PropellerWind), Is.EquivalentTo(PerRole.All));
        Assert.That(Impacts(run, P2ActionId.PropellerWind), Is.Empty, "no damage shown");
    }

    [Test]
    public void GavelShowsItsHitOnEveryoneAndKillsNobody()
    {
        var run = Run(world =>
        {
            var bruteJustice = Spawn(world, P2BNpcBaseId.BruteJustice, P2BNpcNameId.BruteJustice, new Placement(Vector3.Zero, 0f));
            world.Events.Add(0.5f, () => Everyone(world));
            world.Events.Add(1f, () => bruteJustice.Cast(TeaP2Actions.Gavel));
        }, out var hit);

        Assert.That(run.Passed, run.ToString);
        Assert.That(hit(P2ActionId.Gavel), Is.EquivalentTo(PerRole.All));
    }

    // `degrees` off a facing east, toward the south when positive.
    private static Vector2 OffAFacingEast(float distance, float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return distance * new Vector2(MathF.Cos(radians), MathF.Sin(radians));
    }

    // When each ActionEffect of `actionId` showed its damage, as the client shows it: once, with its first target's.
    private static IReadOnlyList<float> Impacts(TimelineRunResult run, uint actionId)
        => run.Rows.Where(row => row["kind"] == "impact" && row["id"] == actionId.ToString())
               .Select(row => float.Parse(row["t"], System.Globalization.CultureInfo.InvariantCulture)).ToList();

    // `degrees` off a facing east, to its right (south) when positive.
    private static Vector2 OffItsFacing(float distance, float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return distance * new Vector2(MathF.Cos(radians), MathF.Sin(radians));
    }

    // Everyone far north but the seats given, each on its spot.
    private static void Everyone(SimWorld world, params (PartyRole Seat, Vector2 Spot)[] spots)
    {
        TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => FarNorth));
        foreach (var (seat, spot) in spots) TimelineRun.Place(world, seat, spot.X, spot.Y);
    }

    private static SimEnemy Spawn(SimWorld world, uint bnpcBaseId, uint nameId, Placement at, bool helper = false)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: helper ? EnemyListMode.Never : EnemyListMode.Always,
            Visibility: helper ? SpawnVisibility.InvisibleHelper : SpawnVisibility.Visible,
            Placement: at))!;

    private static TimelineRunResult Run(Action<SimWorld> schedule) => Run(schedule, out _);

    // `hit` gives the seats an action's one ActionEffect hit.
    private static TimelineRunResult Run(Action<SimWorld> schedule, out Func<uint, IEnumerable<PartyRole>> hit)
    {
        Dictionary<string, PartyRole> seats = [];
        var run = TimelineRun.Execute(world =>
        {
            world.Events.Add(0.4f, () => seats = TimelineRun.Seats(world));
            schedule(world);
        }, new TimelineRunOptions { Phase = TeaZone.P2 });
        hit = actionId => run.Sent("ability", actionId).Single().Hits.Select(id => seats[id]);
        return run;
    }
}
