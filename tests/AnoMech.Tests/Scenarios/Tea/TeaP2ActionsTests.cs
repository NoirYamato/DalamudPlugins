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
            Assert.That(release.Hits, Is.Empty);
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
            world.Events.Add(1f, () => helper.Cast(TeaP2Actions.ApocalypticRay));
        }, out var hit);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(hit(P2ActionId.ApocalypticRay), Is.EquivalentTo(new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps }));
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
            world.Events.Add(1f, () => bruteJustice.Cast(TeaP2Actions.ApocalypticRay));
        }, out var hit);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(hit(P2ActionId.ApocalypticRay), hits ? Is.EqualTo(new[] { MainTank }) : Is.Empty);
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
