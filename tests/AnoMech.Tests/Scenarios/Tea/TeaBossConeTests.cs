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

// The family's cone on its own: Brute Justice (hitbox 5.4) on the middle facing south, everyone far north unless a test
// puts them elsewhere, the boss ticked as an owner ticks it. Flarethrower's cone is a self-cast of the sheet's 100 y with
// no hitbox added, 45 degrees either side.
public class TeaBossConeTests
{
    private static readonly Vector2 FarNorth = new(0f, -18f);
    private const float East = MathF.PI / 2f;

    // M1 and R1 4 y from him, H1 5 y, the rest farther; M1 dies at 1.1.
    [Test]
    public void TheClosestIsTheNearestLivingMemberAndATieGoesToTheEarlierSeat()
    {
        var closest = new List<PartyRole?>();
        IReadOnlyList<PartyRole?> two = [], all = [];
        var run = OneBoss((world, boss, cone) =>
        {
            world.Events.Add(0.5f, () => Everyone(world, (MeleeDpsA, new Vector2(4f, 0f)), (PhysRangedDps, new Vector2(0f, 4f)), (RegenHealer, new Vector2(-5f, 0f))));
            world.Events.Add(1f, () =>
            {
                closest.Add(Seat(cone.Closest()));
                two = cone.ClosestN(2).Select(Seat).ToList();
                all = cone.ClosestN(12).Select(Seat).ToList();
            });
            world.Events.Add(1.1f, () => world.Party.Get(MeleeDpsA)!.Die(SimCharacterDeathExtensions.Environment, "the test"));
            world.Events.Add(1.5f, () => closest.Add(Seat(cone.Closest())));
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MeleeDpsA }), run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(closest, Is.EqualTo(new PartyRole?[] { MeleeDpsA, PhysRangedDps }), "a tie to the earlier seat, then the nearest living");
            Assert.That(two, Is.EqualTo(new PartyRole?[] { MeleeDpsA, PhysRangedDps }));
            Assert.That(all, Has.Count.EqualTo(8), "no more than the living");
            Assert.That(all[2], Is.EqualTo(RegenHealer));
        });
    }

    [Test]
    public void WithNobodyAliveThereIsNoClosest()
    {
        SimCharacter? closest = null;
        var count = -1;
        var run = OneBoss((world, boss, cone) =>
        {
            world.Events.Add(1f, () => world.Party.WipeAllPlayers(P2ActionId.Whirlwind));
            world.Events.Add(1.1f, () => (closest, count) = (cone.Closest(), cone.ClosestN(3).Count));
        });

        Assert.That(run.Deaths, Has.Count.EqualTo(8), run.ToString);
        Assert.That((closest, count), Is.EqualTo(((SimCharacter?)null, 0)));
    }

    // Fired at 1.0 toward a point 10 y east: he is turned to it and the cone goes out along it, taking H1 15 y out 44
    // degrees off its line and M1 44 degrees the other way, and not H2 at 46.
    [Test]
    public void FireTurnsHimToThePointAndTheConeGoesOutAlongIt()
    {
        TeaBossConeShot? shot = null;
        var facing = float.NaN;
        var stood = new Dictionary<PartyRole, Vector3>();
        var run = OneBoss((world, boss, cone) =>
        {
            world.Events.Add(0.5f, () => Everyone(world, (RegenHealer, OffItsLine(East, 15f, 44f)), (ShieldHealer, OffItsLine(East, 15f, 46f)),
                (MeleeDpsA, OffItsLine(East, 15f, -44f)), (MeleeDpsB, OffItsLine(East, 19f, 0f))));
            world.Events.Add(1f, () =>
            {
                foreach (var seat in PerRole.All) stood[seat] = world.Party.Get(seat)!.Position;
                shot = cone.Fire(TeaP2Actions.FlarethrowerCone, new Vector3(10f, 0f, 0f));
                facing = boss.Enemy!.Rotation;
            });
        }, out var hit);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(facing, Is.EqualTo(East).Within(0.001f), "turned to the point");
            Assert.That(shot!.From.Rotation, Is.EqualTo(East).Within(0.001f));
            Assert.That(shot.HalfAngle, Is.EqualTo(MathF.PI / 4f).Within(0.0001f), "the action's own");
            Assert.That(shot.Reach, Is.EqualTo(100f), "the sheet's, no hitbox added");
            Assert.That(run.Sent("ability", P2ActionId.FlarethrowerCone).Single().Rotation, Is.EqualTo(East).Within(0.001f), "along it");
            Assert.That(hit(P2ActionId.FlarethrowerCone), Is.EquivalentTo(new[] { RegenHealer, MeleeDpsA, MeleeDpsB }));
            foreach (var seat in PerRole.All)
                Assert.That(shot.Covers(stood[seat]), Is.EqualTo(hit(P2ActionId.FlarethrowerCone).Contains(seat)), $"{seat}: the shot covers whom the cone hit");
        });
    }

    // From the middle facing east, 30 y out.
    [TestCase(44f, 30f, true)]
    [TestCase(46f, 30f, false)]
    [TestCase(-44f, 30f, true)]
    [TestCase(0f, 99f, true)]
    [TestCase(0f, 101f, false)]
    public void ItCoversACentreWithinItsHalfAngleAndItsReach(float offItsLine, float out_, bool covers)
    {
        var shot = new TeaBossConeShot(new Placement(Vector3.Zero, East), MathF.PI / 4f, 100f);
        var point = OffItsLine(East, out_, offItsLine);

        Assert.That(shot.Covers(new Vector3(point.X, 0f, point.Y)), Is.EqualTo(covers));
    }

    // From the middle facing east: a hitbox of 4 y round a centre 10 y out is taken up to 45 + asin(0.4), 68.6 degrees off
    // the line, as the engine takes an NPC anywhere on its hitbox.
    [TestCase(66f, true)]
    [TestCase(70f, false)]
    [TestCase(-66f, true)]
    [TestCase(150f, false)]
    public void ItReachesAHitboxWithinTheHalfAngleAndTheAsinOfItsRadiusOverItsDistance(float offItsLine, bool reaches)
    {
        var shot = new TeaBossConeShot(new Placement(Vector3.Zero, East), MathF.PI / 4f, 100f);
        var centre = OffItsLine(East, 10f, offItsLine);

        Assert.That(shot.Reaches(new Vector3(centre.X, 0f, centre.Y), 4f), Is.EqualTo(reaches));
    }

    // Read as the engine reads an NPC in an area, on a grid round a cone from (3, -2) facing south-west.
    [Test]
    public void ItReachesWhatTheEngineWouldHit()
    {
        _ = FakeGame.Install();
        var from = new Placement(new Vector3(3f, 0f, -2f), -MathF.PI * 3f / 4f);
        var shot = new TeaBossConeShot(from, MathF.PI / 4f, 100f);
        var engine = new AoeQuery(P2ActionId.FlarethrowerCone, from, size: MathF.PI / 4f);
        var disagree = new List<string>();
        for (var x = -20f; x <= 20f; x += 1.3f)
        for (var z = -20f; z <= 20f; z += 1.3f)
        foreach (var radius in new[] { 0.5f, 2.55f, 4f })
        {
            var centre = new Vector3(x, 0f, z);
            if (shot.Reaches(centre, radius) != (engine.SignedDistance(centre) <= radius)) disagree.Add($"({x:F1},{z:F1}) r {radius}");
        }

        Assert.That(disagree, Is.Empty);
    }

    // He casts Verdict at 1.0, which holds him 2.1 s from its release at 5.0, and fires a cone of 0.6 s at 5.2: free at
    // 5.8, not 7.1.
    [Test]
    public void EachShotSetsHisHoldToItsOwnWhateverHeHadLeft()
    {
        var brief = TeaP2Actions.FlarethrowerCone with { Cast = new() { AnimationLock = 0.6f } };
        var held = new List<bool>();
        var run = OneBoss((world, boss, cone) =>
        {
            world.Events.Add(1f, () => boss.Enemy!.Cast(TeaP2Actions.Verdict));
            world.Events.Add(5.1f, () => held.Add(boss.Enemy!.AnimationLock));
            world.Events.Add(5.2f, () => cone.Fire(brief, new Vector3(0f, 0f, 10f)));
            foreach (var at in new[] { 5.75f, 5.85f }) world.Events.Add(at, () => held.Add(boss.Enemy!.AnimationLock));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(held, Is.EqualTo(new[] { true, true, false }), "held by the bar's lock, then by the cone's alone");
    }

    [Test]
    public void ABossThatHasDiedFiresNothing()
    {
        TeaBossConeShot? shot = new(default, 0f, 0f);
        var run = OneBoss((world, boss, cone) =>
        {
            world.Events.Add(1f, () => boss.Enemy!.Defeat());
            world.Events.Add(1.5f, () => shot = cone.Fire(TeaP2Actions.FlarethrowerCone, new Vector3(0f, 0f, 10f)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(shot, Is.Null);
        Assert.That(run.Sent("ability", P2ActionId.FlarethrowerCone), Is.Empty);
    }

    // A boss with no target, spawned untargetable and listed by hand, as a phase's robots are before they turn targetable:
    // its cone goes out all the same, from its spot toward the point, and holds it for the cone's lock.
    [Test]
    public void ABossWithNoTargetThatCannotBeTargetedAndIsListedByHandFiresAllTheSame()
    {
        TeaBossConeShot? shot = null;
        var (listed, targetable, targeted, held) = (true, true, true, false);
        var run = OneBoss((world, boss, cone) =>
        {
            world.Events.Add(0.5f, () => Everyone(world, (MainTank, new Vector2(0f, 12f))));
            world.Events.Add(1f, () =>
            {
                (listed, targetable, targeted) = (boss.Enemy!.InEnemyList, boss.Enemy.Targetable, boss.Target is not null);
                shot = cone.Fire(TeaP2Actions.FlarethrowerCone, new Vector3(0f, 0f, 5f));
            });
            world.Events.Add(2.5f, () => held = boss.Enemy!.AnimationLock);
        }, out var hit, spawn: Untargetable);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That((listed, targetable, targeted), Is.EqualTo((false, false, false)), "off the list, untargetable, with no target");
            Assert.That(shot, Is.Not.Null);
            Assert.That(hit(P2ActionId.FlarethrowerCone), Is.EqualTo(new[] { MainTank }));
            Assert.That(held, Is.True, "held for the cone's 2.1 s");
        });
    }

    // `degrees` off a line along `rotation` (Placement's convention), `distance` out; positive one way, negative the other.
    private static Vector2 OffItsLine(float rotation, float distance, float degrees)
    {
        var turned = rotation - degrees * MathF.PI / 180f;
        return distance * new Vector2(MathF.Sin(turned), MathF.Cos(turned));
    }

    private static PartyRole? Seat(SimCharacter? member) => (member as ISimPartyMember)?.Role;

    // Everyone far north but the seats given, each on its spot.
    private static void Everyone(SimWorld world, params (PartyRole Seat, Vector2 Spot)[] spots)
    {
        TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => FarNorth));
        foreach (var (seat, spot) in spots) TimelineRun.Place(world, seat, spot.X, spot.Y);
    }

    private static EnemySpawnConfig Shown(Placement at) => new(
        BNpcBaseId: P2BNpcBaseId.BruteJustice, NameId: P2BNpcNameId.BruteJustice, Level: Level, Targetable: true, EnemyList: EnemyListMode.Always,
        Visibility: SpawnVisibility.Visible, Placement: at);

    private static EnemySpawnConfig Untargetable(Placement at) => new(
        BNpcBaseId: P2BNpcBaseId.BruteJustice, NameId: P2BNpcNameId.BruteJustice, Level: Level, Targetable: false, EnemyList: EnemyListMode.Manual,
        Visibility: SpawnVisibility.Visible, Placement: at);

    private static TimelineRunResult OneBoss(Action<SimWorld, TeaBoss, TeaBossCone> schedule) => OneBoss(schedule, out _);

    // `hit` gives the seats an action's one ActionEffect hit.
    private static TimelineRunResult OneBoss(Action<SimWorld, TeaBoss, TeaBossCone> schedule, out Func<uint, IEnumerable<PartyRole>> hit,
        Func<Placement, EnemySpawnConfig>? spawn = null)
    {
        TeaBoss? piece = null;
        Dictionary<string, PartyRole> seats = [];
        var run = TimelineRun.Execute(world =>
        {
            var boss = piece = new TeaBoss(world, new TeaBossWalk(P2Rules.BossWalkSpeed, P2Rules.BossStopsPastTheHitboxes, P2Rules.BossSetsOffPastTheHitboxes));
            boss.Spawn((spawn ?? Shown)(new Placement(Vector3.Zero, 0f)));
            world.Events.Add(0.1f, () => Everyone(world));
            world.Events.Add(0.4f, () => seats = TimelineRun.Seats(world));
            schedule(world, boss, new TeaBossCone(world, boss));
        }, new TimelineRunOptions
        {
            Phase = TeaZone.P2,
            Tick = () =>
            {
                piece?.Position();
                piece?.Tick();
            },
        });
        hit = actionId => run.Sent("ability", actionId).Single().Hits.Select(id => seats[id]);
        return run;
    }
}
