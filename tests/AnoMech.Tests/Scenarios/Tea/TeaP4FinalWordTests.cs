using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// The Final Word and its march on a real Perfect Alexander, the piece without a scenario: the statuses dealt at 1.0, the
// march ordained at 3.0, its push from 4.0 to 8.0, everyone read at 8.4. The dealing goes round the seats in order, the
// light beacon first, then its three followers, the dark beacon and its three; on the usual spots the light followers
// start 23 y from their beacon at the north wall and the dark ones about 3 y from theirs near the south wall, inward.
public class TeaP4FinalWordTests
{
    private const float DealtAt = 1f;
    private const float OrdainedAt = 3f;
    private const float PushStartsAt = 4f;
    private const float PushEndsAt = 8f;
    private const float DarkStruckAt = 7.72f;
    private const float ReadAt = 8.4f;

    private static readonly Vector2[] UsualSpots =
    [
        new(0f, -17f), new(-2f, 6f), new(0f, 6f), new(2f, 6f),
        new(0f, 15f), new(-1.5f, 12f), new(0f, 12f), new(1.5f, 12f),
    ];

    private const PartyRole LightBeacon = MainTank;
    private const PartyRole LightFollower = RegenHealer;
    private const PartyRole DarkBeacon = MeleeDpsA;
    private const PartyRole DarkFollower = PhysRangedDps;

    // -- The statuses --

    [Test]
    public void TheFinalWordIsShownOnEverySeatAndGivesWayToTheShownOrdainedStatusesWhichLockUntilThePushEnds()
    {
        var read = new List<string>();
        var march = Marched(extra: (world, roles) =>
        {
            void Read(string when, Func<TeaP4MarchRole, SimCharacter, string> what)
                => world.Events.Add(when switch { "dealt" => 2f, "ordained" => 3.2f, _ => ReadAt }, () =>
                    read.AddRange(roles.Select(role => $"{when} {role.Seat}: {what(role, world.Party.Get(role.Seat)!)}")));
            Read("dealt", (role, member) => Shown(member, FinalWordOf(role)) + " " + Shown(member, OrdainedOf(role)));
            Read("ordained", (role, member) => Shown(member, FinalWordOf(role)) + " " + Shown(member, OrdainedOf(role)) + $" locked {member.MovementLocked}");
            Read("ended", (role, member) => Shown(member, OrdainedOf(role)) + $" locked {member.MovementLocked}");
        });

        Assert.That(march.Run.Passed, march.Run.ToString);
        Assert.That(read, Is.EqualTo(Dealing(0).Select(role => $"dealt {role.Seat}: shown none")
            .Concat(Dealing(0).Select(role => $"ordained {role.Seat}: none shown locked True"))
            .Concat(Dealing(0).Select(role => $"ended {role.Seat}: none locked False"))));
    }

    // A follower's is shown as its beacon's; a beacon's as nobody's.
    [Test]
    public void EachFollowersOrdainedStatusIsShownAsItsBeacons()
    {
        var shownFrom = new List<string>();
        var march = Marched(extra: (world, roles) => world.Events.Add(3.2f, () =>
        {
            foreach (var role in roles)
            {
                var source = world.Party.Get(role.Seat)!.FindStatus(OrdainedOf(role))!.ShownSource;
                var beacon = world.Party.Get(roles.First(other => other.Beacon && other.Colour == role.Colour).Seat)!;
                shownFrom.Add($"{role.Seat}: {(source is null ? "nobody" : Equals(source, beacon.GameObjectId) ? "its beacon" : "another")}");
            }
        }));

        Assert.That(march.Run.Passed, march.Run.ToString);
        Assert.That(shownFrom, Is.EqualTo(Dealing(0).Select(role => $"{role.Seat}: {(role.Beacon ? "nobody" : "its beacon")}")));
    }

    // A dark follower too far loses its Ordained status 0.09 s before it is struck; the others keep theirs to the end.
    [Test]
    public void ADarkFollowerTooFarLosesItsOrdainedStatusJustBeforeItIsStruck()
    {
        var kept = new List<(float At, bool Far, bool Near)>();
        var march = Marched(spots: new() { [DarkFollower] = new(0f, 10f) }, extra: (world, roles) =>
        {
            bool Carries(PartyRole seat) => world.Party.Get(seat)!.FindStatus(OrdainedOf(roles.First(role => role.Seat == seat))) is not null;
            foreach (var at in new[] { DarkStruckAt - 0.12f, DarkStruckAt - 0.06f, PushEndsAt - 0.05f, PushEndsAt + 0.05f })
                world.Events.Add(at, () => kept.Add((at, Carries(DarkFollower), Carries(MeleeDpsB))));
        });

        Assert.That(march.Run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { DarkFollower }), march.Run.ToString);
        Assert.That(kept.Select(entry => (entry.Far, entry.Near)), Is.EqualTo(new[] { (true, true), (false, true), (false, true), (false, false) }));
    }

    private static string Shown(SimCharacter member, ushort statusId)
        => member.FindStatus(statusId) is not { } status ? "none" : status.Hidden ? "hidden" : "shown";

    // -- Everyone where the fight asks --

    [TestCase(0), TestCase(1), TestCase(2), TestCase(3), TestCase(4), TestCase(5), TestCase(6), TestCase(7)]
    public void OnTheUsualSpotsNobodyDiesAndEachFollowerMarchesTwentyYalms(int rotation)
    {
        var march = Marched(rotation);

        Assert.That(march.Run.Passed, march.Run.ToString);
        foreach (var role in Dealing(rotation))
        {
            var moved = Vector2.Distance(march.Start[role.Seat], march.End[role.Seat]);
            Assert.That(moved, Is.EqualTo(role.Beacon ? 0f : P4Geometry.MarchLength).Within(0.05f), $"{role}");
        }
    }

    // -- The light --

    [TestCase(20.9f, true)]
    [TestCase(21.1f, false)]
    public void ALightFollowerThatWouldComeWithinAYalmOfItsBeaconDiesAsThePushBringsItThereWithDivineRetributionAtIt(float distance, bool dies)
    {
        var march = Marched(spots: new() { [LightFollower] = new(0f, -17f + distance) });

        if (!dies)
        {
            Assert.That(march.Run.Passed, march.Run.ToString);
            return;
        }
        Assert.That(march.Run.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(new[] { (LightFollower, TeaP4March.TouchedItsLightBeacon) }), march.Run.ToString);
        Assert.That(march.Run.Deaths[0].Time, Is.EqualTo(TouchesAt(distance)).Within(TimelineRun.FrameLate));
        Assert.That(march.At(P4ActionId.DivineRetributionLight), Is.EqualTo(new[] { LightFollower }));
    }

    // Pushed 20 y toward a beacon 11 y off, a light follower would pass through it and on past the rim: it dies as it
    // comes within a yalm of the beacon, two seconds into the push, before the rim; its body slides on, as a body thrown does.
    [Test]
    public void ALightFollowerPushedThroughItsBeaconDiesAtTheTouchAndNotOfTheRim()
    {
        var march = Marched(spots: new() { [LightFollower] = new(0f, -6f) });
        var death = march.Run.Deaths.Single();

        Assert.Multiple(() =>
        {
            Assert.That((death.Role, TeaP4OrdainedTests.Reason(death.Cause)), Is.EqualTo((LightFollower, TeaP4March.TouchedItsLightBeacon)), march.Run.ToString);
            Assert.That(death.Time, Is.EqualTo(TouchesAt(11f)).Within(TimelineRun.FrameLate));
            Assert.That(death.Time, Is.LessThan(PushStartsAt + 2.5f), "before the rim, 2.8 s into the push");
        });
    }

    // The beacon is moved after the statuses and before the push: its followers go toward where it stands then.
    [Test]
    public void ALightFollowerIsPushedTowardWhereItsBeaconStandsAsThePushStarts()
    {
        var march = Marched(
            spots: new() { [RegenHealer] = new(-12f, 8f), [OffTank] = new(-12f, 10f), [ShieldHealer] = new(-12f, 12f) },
            extra: (world, _) => world.Events.Add(OrdainedAt + 0.3f, () => TimelineRun.Place(world, LightBeacon, 14f, 10f)));

        Assert.That(march.Run.Passed, march.Run.ToString);
        Assert.That(Vector2.Distance(march.End[OffTank], new Vector2(8f, 10f)), Is.LessThan(0.05f), $"{march.End[OffTank]}");
    }

    // A marching bot walks, as a player under a forced march does: every move it is sent through the push carries the walk
    // flag (no knockback flag) at the march's 5 y/s, and six bots march.
    [Test]
    public void EachMarchingBotsModelWalksAtTheMarchsSpeed()
    {
        var march = Marched();

        Assert.That(march.Run.Passed, march.Run.ToString);
        var speed = P4Geometry.MarchLength / P4Duration.MarchPush;
        var slides = march.Run.Rows
            .Where(row => row["kind"] == "move" && row["detail"].Contains("flags=Walk", StringComparison.Ordinal))
            .Select(row => (Actor: row["actor"], At: float.Parse(row["t"], System.Globalization.CultureInfo.InvariantCulture),
                Speed: float.Parse(row["detail"][(row["detail"].IndexOf("speed=", StringComparison.Ordinal) + 6)..],
                    System.Globalization.CultureInfo.InvariantCulture)))
            .Where(slide => slide.At > PushStartsAt + 0.15f && slide.At < PushEndsAt - 0.15f)
            .ToList();
        Assert.Multiple(() =>
        {
            Assert.That(slides.Select(slide => slide.Actor).Distinct().Count(), Is.EqualTo(6), "the six followers");
            foreach (var slide in slides)
                Assert.That(slide.Speed, Is.EqualTo(speed).Within(0.5f), $"{slide.Actor} at {slide.At:0.00}");
        });
    }

    // -- The dark --

    [TestCase(4.25f, true)]
    [TestCase(4.05f, false)]
    public void ADarkFollowerFartherThanItsReachFromItsBeaconAsTheMarchIsOrdainedIsStruckBeforeTheMarchEnds(float distance, bool dies)
    {
        var march = Marched(spots: new() { [DarkFollower] = new(0f, 15f - distance) });

        if (!dies)
        {
            Assert.That(march.Run.Passed, march.Run.ToString);
            return;
        }
        Assert.That(march.Run.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(new[] { (DarkFollower, TeaP4March.TooFarFromItsDarkBeacon) }), march.Run.ToString);
        Assert.That(march.Run.Deaths[0].Time, Is.EqualTo(DarkStruckAt).Within(TimelineRun.FrameLate));
        Assert.That(march.At(P4ActionId.DivineRetributionDark), Is.EqualTo(new[] { DarkFollower }));
    }

    // Its distance is read as the march is ordained: where it stands as the push starts changes nothing.
    [TestCase(4.05f, 6f, false)]
    [TestCase(4.25f, 3f, true)]
    public void ADarkFollowersReachIsReadAsTheMarchIsOrdained(float atTheOrdain, float atThePush, bool dies)
    {
        var march = Marched(spots: new() { [DarkFollower] = new(0f, 15f - atTheOrdain) },
            extra: (world, _) => world.Events.Add(OrdainedAt + 0.5f, () => TimelineRun.Place(world, DarkFollower, 0f, 15f - atThePush)));

        Assert.That(march.Run.Deaths.Select(death => death.Role), Is.EqualTo(dies ? new[] { DarkFollower } : []), march.Run.ToString);
    }

    [Test]
    public void ADarkFollowerPushedOutOfTheArenaDiesThereOfTheRimAndIsNotJudgedAgain()
    {
        var march = Marched(spots: new() { [DarkFollower] = new(0f, 16.5f) });

        Assert.That(march.Run.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(new[] { (DarkFollower, TeaZone.WentPastTheRim) }), march.Run.ToString);
        Assert.That(march.Run.Deaths[0].Time, Is.GreaterThan(PushStartsAt).And.LessThan(PushEndsAt));
        Assert.That(march.At(P4ActionId.DivineRetributionDark), Is.Empty);
    }

    // -- The heading --

    // A heading taken as a compass bearing would turn a push along the north-south axis round: the dark follower would
    // end on (0, 29.6), past the rim.
    [TestCase(TeaP4Colour.Dark, 12.9f, false)]
    [TestCase(TeaP4Colour.Dark, 12.9f, true)]
    [TestCase(TeaP4Colour.Light, -17.9f, false)]
    [TestCase(TeaP4Colour.Light, -17.9f, true)]
    public void AFollowerOnTheNorthSouthAxisMarchesNorthTwentyYalms(TeaP4Colour colour, float beaconZ, bool player)
    {
        var (follower, beacon) = colour == TeaP4Colour.Light ? (LightFollower, LightBeacon) : (DarkFollower, DarkBeacon);
        var march = Marched(spots: new() { [follower] = new(0f, 9.6f), [beacon] = new(0f, beaconZ) }, player: player ? follower : null);

        Assert.That(march.Run.Passed, march.Run.ToString);
        Assert.That(Vector2.Distance(march.End[follower], new Vector2(0f, -10.4f)), Is.LessThan(0.05f), $"{march.End[follower]}");
    }

    [Test]
    public void ADarkFollowerHalfAYalmNorthOfItsBeaconEndsTwentyYalmsOnNorthAndLives()
    {
        var march = Marched(spots: new() { [DarkFollower] = new(0f, 12.4f), [DarkBeacon] = new(0f, 12.9f) });

        Assert.That(march.Run.Passed, march.Run.ToString);
        Assert.That(Vector2.Distance(march.End[DarkFollower], new Vector2(0f, -7.6f)), Is.LessThan(0.05f), $"{march.End[DarkFollower]}");
    }

    // On its beacon it has no way from it, and goes backward along its own facing: facing north it goes south, 7.1 y to
    // the rim, facing south it goes north, and facing east it goes west, 15.28 y to the rim. A bot is pushed at one speed,
    // past the rim 1.42 and 3.06 s into the push; the human, standing still, is pushed from 0.5 s in, the march's length in
    // the time left, and its fake client eases that slide out, 1 - (1 - t)^2 of the way at t of its time, past the rim
    // 1.20 and 2.32 s in.
    [TestCase(MathF.PI, false, 1.42f)]
    [TestCase(MathF.PI, true, 1.20f)]
    [TestCase(0f, false, float.NaN)]
    [TestCase(0f, true, float.NaN)]
    [TestCase(MathF.PI / 2f, false, 3.06f)]
    [TestCase(MathF.PI / 2f, true, 2.32f)]
    public void ADarkFollowerOnItsBeaconGoesBackwardAlongItsOwnFacing(float facing, bool player, float crossesTheRimAfter)
    {
        var lives = float.IsNaN(crossesTheRimAfter);
        var march = Marched(
            spots: new() { [DarkFollower] = new(0f, 12.9f), [DarkBeacon] = new(0f, 12.9f), [MeleeDpsB] = new(-1.5f, 10.8f), [CasterDps] = new(1.5f, 10.8f) },
            facings: new() { [DarkFollower] = facing }, player: player ? DarkFollower : null);

        if (lives)
        {
            Assert.That(march.Run.Passed, march.Run.ToString);
            Assert.That(Vector2.Distance(march.End[DarkFollower], new Vector2(0f, -7.1f)), Is.LessThan(0.05f), $"{march.End[DarkFollower]}");
            return;
        }
        Assert.That(march.Run.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(new[] { (DarkFollower, TeaZone.WentPastTheRim) }), march.Run.ToString);
        Assert.That(march.Run.Deaths[0].Time, Is.EqualTo(PushStartsAt + crossesTheRimAfter).Within(0.05f));
    }

    // -- A beacon fallen --

    // Under the Final Word's statuses, under the Ordained ones in the standstill or the push, or before the statuses are
    // dealt: its own colour's followers die as it falls, or as theirs land, and are not pushed; the other colour marches,
    // read just before the death freezes the run, 5 s after the beacon's, within a frame's march of it.
    [TestCase(LightBeacon, 0.5f, DealtAt)]
    [TestCase(LightBeacon, OrdainedAt - 0.1f, OrdainedAt - 0.1f)]
    [TestCase(DarkBeacon, OrdainedAt + 0.5f, OrdainedAt + 0.5f)]
    public void ABeaconsFallTakesItsOwnColoursFollowersAtOnceAndTheyAreNotPushed(PartyRole beacon, float fallsAt, float followersDieAt)
    {
        var readAt = MathF.Min(ReadAt, fallsAt + 4.9f);
        var read = new Dictionary<PartyRole, Vector2>();
        var march = Marched(extra: (world, _) =>
        {
            world.Events.Add(fallsAt, () => world.Party.Get(beacon)!.Die(SimCharacterDeathExtensions.Environment, "the test"));
            world.Events.Add(readAt, () => Read(world, read));
        });

        var (followers, others, retribution) = beacon == LightBeacon
            ? (new[] { OffTank, RegenHealer, ShieldHealer }, new[] { MeleeDpsB, PhysRangedDps, CasterDps }, P4ActionId.DivineRetributionLight)
            : (new[] { MeleeDpsB, PhysRangedDps, CasterDps }, new[] { OffTank, RegenHealer, ShieldHealer }, P4ActionId.DivineRetributionDark);
        Assert.That(march.Run.Deaths.Skip(1).Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EquivalentTo(followers.Select(seat => (seat, TeaP4March.ItsBeaconFell))), march.Run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(march.Run.Deaths.Skip(1).Select(death => death.Time), Has.All.EqualTo(followersDieAt).Within(TimelineRun.FrameLate));
            Assert.That(march.At(retribution), Is.EquivalentTo(followers));
            foreach (var seat in followers)
                Assert.That(Vector2.Distance(march.Start[seat], read[seat]), Is.LessThan(0.01f), $"{seat} pushed");
            var marched = P4Geometry.MarchLength * Math.Clamp((readAt - PushStartsAt) / P4Duration.MarchPush, 0f, 1f);
            foreach (var seat in others)
                Assert.That(Vector2.Distance(march.Start[seat], read[seat]), Is.EqualTo(marched).Within(P4Geometry.MarchLength / P4Duration.MarchPush * TimelineRun.FrameLate), $"{seat} not marched");
        });
    }

    // Fallen a second into the push, the dark beacon takes its followers there and then, wherever the push has them.
    [Test]
    public void ABeaconFallenInThePushTakesItsFollowersAtOnceAndTheLightMarchesOn()
    {
        var march = Marched(extra: (world, _) => world.Events.Add(PushStartsAt + 1f,
            () => world.Party.Get(DarkBeacon)!.Die(SimCharacterDeathExtensions.Environment, "the test")));

        var followers = new[] { MeleeDpsB, PhysRangedDps, CasterDps };
        Assert.That(march.Run.Deaths.Skip(1).Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause), death.Time)),
            Is.EquivalentTo(followers.Select(seat => (seat, TeaP4March.ItsBeaconFell, PushStartsAt + 1f))).Using<(PartyRole, string, float)>(
                (a, b) => a.Item1 == b.Item1 && a.Item2 == b.Item2 && MathF.Abs(a.Item3 - b.Item3) <= TimelineRun.FrameLate),
            march.Run.ToString);
        foreach (var seat in new[] { OffTank, RegenHealer, ShieldHealer })
            Assert.That(Vector2.Distance(march.Start[seat], march.End[seat]), Is.EqualTo(P4Geometry.MarchLength).Within(0.05f), $"{seat} not marched");
    }

    // -- Nothing spares --

    [Test]
    public void ATankUnderItsInvulnerabilityIsNotSpared()
    {
        var march = Marched(spots: new() { [OffTank] = new(0f, 3.9f) },
            extra: (world, _) => world.Events.Add(0.5f, () => world.Party.Get(OffTank)!.AddStatus(82, 10f)));

        Assert.That(march.Run.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(new[] { (OffTank, TeaP4March.TouchedItsLightBeacon) }), march.Run.ToString);
    }

    // -- The march on the run's clock --

    // A second march, as β calls one, with no Final Word dealt: from 10.0, its push to 15.0, on spots put back at 9.0.
    // Both are ordained before either plays, so the end read is the one going or next to come, not the last called.
    [Test]
    public void TheMarchIsTimedOnTheRunsClockAndASecondOneWithoutTheFinalWordPlaysTheSame()
    {
        var read = new List<(float At, bool Marching, float PushEndsAt)>();
        var march = Marched(extra: (world, roles) =>
        {
            var fight = Fight!;
            world.Events.Add(9f, () => TimelineRun.Place(world, Spots(0, [])));
            fight.March.Ordain(10f, roles);
            foreach (var at in new[] { 2.9f, 3.05f, 8.02f, 8.3f, 9.9f, 10.05f, 15.0f, 15.3f })
                world.Events.Add(at, () => read.Add((at, fight.March.Marching, fight.March.PushEndsAt)));
            world.Events.Add(16f, () => { });
        });

        Assert.That(march.Run.Passed, march.Run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Fight!.March.Marches, Is.EqualTo(new[] { (3f, 8f), (10f, 15f) }).Using<(float, float)>(Near));
            Assert.That(read.Select(entry => entry.Marching), Is.EqualTo(new[] { false, true, true, false, false, true, true, false }));
            Assert.That(read.Select(entry => entry.PushEndsAt), Is.EqualTo(new[] { 8f, 8f, 8f, 15f, 15f, 15f, 15f, 15f }).Within(0.001f),
                "the march going, else the next, else the last");
        });
    }

    private static float TouchesAt(float distance) => PushStartsAt + TouchesAfter(distance);

    // How far into the push a light follower that starts `distance` from its beacon comes within a yalm of it, at the
    // push's one speed.
    internal static float TouchesAfter(float distance)
        => P4Duration.MarchPush * (distance - P4Geometry.LightFollowerTouchesWithin) / P4Geometry.MarchLength;

    private static bool Near((float, float) a, (float, float) b) => MathF.Abs(a.Item1 - b.Item1) < 0.001f && MathF.Abs(a.Item2 - b.Item2) < 0.001f;

    [ThreadStatic] private static TeaP4PerfectAlexander? Fight;

    // -- The run --

    private sealed record March(TimelineRunResult Run, Dictionary<PartyRole, Vector2> Start, Dictionary<PartyRole, Vector2> End,
        Func<uint, IReadOnlyList<PartyRole>> At);

    private static IReadOnlyList<TeaP4MarchRole> Dealing(int rotation)
    {
        var seats = PerRole.All.Skip(rotation).Concat(PerRole.All.Take(rotation)).ToList();
        return seats.Select((seat, slot) => new TeaP4MarchRole(seat, slot < 4 ? TeaP4Colour.Light : TeaP4Colour.Dark, slot % 4 == 0)).ToList();
    }

    private static Dictionary<PartyRole, Vector2> Spots(int rotation, Dictionary<PartyRole, Vector2> spots)
    {
        var all = Dealing(rotation).Select((role, slot) => (role.Seat, Spot: UsualSpots[slot])).ToDictionary(entry => entry.Seat, entry => entry.Spot);
        foreach (var (seat, spot) in spots) all[seat] = spot;
        return all;
    }

    private static ushort FinalWordOf(TeaP4MarchRole role) => (role.Colour, role.Beacon) switch
    {
        (TeaP4Colour.Light, false) => P4StatusId.ContactProhibition,
        (TeaP4Colour.Light, true) => P4StatusId.ContactRegulation,
        (TeaP4Colour.Dark, false) => P4StatusId.EscapeProhibition,
        _ => P4StatusId.EscapeDetection,
    };

    private static ushort OrdainedOf(TeaP4MarchRole role) => (role.Colour, role.Beacon) switch
    {
        (TeaP4Colour.Light, false) => P4StatusId.ContactProhibitionOrdained,
        (TeaP4Colour.Light, true) => P4StatusId.ContactRegulationOrdained,
        (TeaP4Colour.Dark, false) => P4StatusId.EscapeProhibitionOrdained,
        _ => P4StatusId.EscapeDetectionOrdained,
    };

    // Everyone put on its spot at 0.1 and turned at 0.2; with `player`, that seat is a human's, standing still.
    private static March Marched(int rotation = 0, Dictionary<PartyRole, Vector2>? spots = null, Dictionary<PartyRole, float>? facings = null,
        PartyRole? player = null, Action<SimWorld, IReadOnlyList<TeaP4MarchRole>>? extra = null)
    {
        TeaP4PerfectAlexander? piece = null;
        TeaPresses? presses = null;
        var roles = Dealing(rotation);
        var start = new Dictionary<PartyRole, Vector2>();
        var end = new Dictionary<PartyRole, Vector2>();
        Dictionary<string, PartyRole> seats = [];
        var run = TimelineRun.Execute(world =>
        {
            presses = new TeaPresses(world);
            var fight = piece = Fight = new TeaP4PerfectAlexander(world, presses);
            fight.Spawn(targetable: true);
            world.Events.Add(0.1f, () => TimelineRun.Place(world, Spots(rotation, spots ?? [])));
            world.Events.Add(0.2f, () =>
            {
                foreach (var (seat, facing) in facings ?? [])
                    world.Party.Get(seat)!.SetRotation(facing);
            });
            world.Events.Add(0.4f, () => seats = TimelineRun.Seats(world));
            fight.March.DealTheFinalWord(DealtAt, roles);
            fight.March.Ordain(OrdainedAt, roles);
            world.Events.Add(PushStartsAt - 0.05f, () => Read(world, start));
            world.Events.Add(ReadAt, () => Read(world, end));
            extra?.Invoke(world, roles);
            world.Events.Add(9f, () => { });
        }, new TimelineRunOptions
        {
            Phase = TeaZone.P4,
            HumanPlayer = player is not null,
            PlayerRole = player ?? MainTank,
            Tick = () => piece?.Tick(),
        });
        presses?.Dispose();
        return new March(run, start, end, actionId => run.Sent("ability", actionId).Select(cast => seats[cast.Target]).ToList());
    }

    private static void Read(SimWorld world, Dictionary<PartyRole, Vector2> into)
    {
        foreach (var role in PerRole.All)
            if (world.Party.Get(role) is { } member) into[role] = new Vector2(member.Position.X, member.Position.Z);
    }
}
