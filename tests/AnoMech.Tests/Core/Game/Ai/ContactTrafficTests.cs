using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The planner on a bare timeline (TimelineRun), on a rule of the test's own: each seat holds a colour or none, and two
// that hold different ones must not meet; the clearances are 2 y between bots and 3 y from a guess of the human, the
// touch 1 y. Seats a case leaves alone wait in a row at the south wall, holding nothing. Spots are the arena's (x east, z
// south).
public class ContactTrafficTests
{
    private const float Clearance = 2f;
    private const float HumanClearance = 3f;

    // The planner samples routes every 0.05 s: two walks that pass between two samples can come a little nearer.
    private const float Sampling = 0.05f;

    private sealed class Case
    {
        public PartyRole Player { get; init; } = MainTank;
        public bool Human { get; init; }
        public bool KeepsApartOnceApart { get; init; }
        public float Ends { get; init; } = 8f;
        public Dictionary<PartyRole, int> Colours { get; init; } = [];
        public List<TrafficHazard> Hazards { get; } = [];
        public ContactTraffic Traffic { get; private set; } = null!;
        public IReadOnlyList<TrafficMove> Moves(PartyRole seat) => Traffic.Moves.Where(move => move.Seat == seat).ToList();

        private readonly Dictionary<(PartyRole, PartyRole), float> least = [];

        public float Least(PartyRole a, PartyRole b) => least.GetValueOrDefault((a, b), float.MaxValue);

        // Every seat in `spots` is put there at 0.5, the rest at the south wall.
        public TimelineRunResult Run(IReadOnlyDictionary<PartyRole, Vector2> spots, Action<SimWorld, ContactTraffic> timeline, Action<SimWorld, float>? everyFrame = null,
            float measureFrom = 1f)
        {
            SimWorld? world = null;
            var seats = Enum.GetValues<PartyRole>();
            return TimelineRun.Execute(w =>
            {
                world = w;
                Traffic = new ContactTraffic(w, new ContactRules("Test traffic", (a, b) => Colour(a) != Colour(b), Clearance, HumanClearance, 1f, 20f,
                    () => Hazards) { KeepsApartOnceApart = KeepsApartOnceApart });
                w.Events.Add(0.5f, () =>
                {
                    var parked = 0;
                    foreach (var seat in seats)
                    {
                        var spot = spots.TryGetValue(seat, out var given) ? given : new Vector2(-10.5f + 3f * parked++, 17f);
                        TimelineRun.Place(w, seat, spot.X, spot.Y);
                    }
                });
                timeline(w, Traffic);
                w.Events.Add(Ends, () => { });
            }, new TimelineRunOptions
            {
                Phase = TeaZone.P2,
                PlayerRole = Player,
                HumanPlayer = Human,
                Tick = () =>
                {
                    Traffic.Tick();
                    var now = world!.Events.Elapsed;
                    everyFrame?.Invoke(world, now);
                    if (now < measureFrom) return;
                    foreach (var a in seats)
                    foreach (var b in seats.Where(b => b > a))
                    {
                        if (!world.Party.Get(a).IsAlive() || !world.Party.Get(b).IsAlive()) continue;
                        var apart = Vector2.Distance(At(world, a), At(world, b));
                        least[(a, b)] = least[(b, a)] = MathF.Min(Least(a, b), apart);
                    }
                },
            });
        }

        private int? Colour(SimCharacter member) => Colours.TryGetValue(((ISimPartyMember)member).Role, out var colour) ? colour : null;
    }

    private static Vector2 At(SimWorld world, PartyRole seat) => new(world.Party.Get(seat)!.Position.X, world.Party.Get(seat)!.Position.Z);

    private static ContactTraffic.Order To(float x, float z) => new(new Vector2(x, z), Jitter: 0f);

    private static Dictionary<PartyRole, ContactTraffic.Order> Orders(params (PartyRole Seat, ContactTraffic.Order Order)[] orders)
        => orders.ToDictionary(order => order.Seat, order => order.Order);

    // The player's seat walks toward `to` from `from` on at `speed`, as a human does, moved by the test.
    private static Action<SimWorld, float> Walks(PartyRole seat, Vector2 to, float from, float speed = 6f)
    {
        var last = 0f;
        return (world, now) =>
        {
            var step = (now - MathF.Max(last, from)) * speed;
            last = now;
            if (now <= from || step <= 0f) return;
            var at = At(world, seat);
            var left = Vector2.Distance(at, to);
            var next = left <= step ? to : at + (to - at) / left * step;
            world.Party.Get(seat)!.SetPosition(new Vector3(next.X, 0f, next.Y));
        };
    }

    private static void Watch(SimWorld world, ContactTraffic traffic, float from, float until)
    {
        for (var t = from; t < until; t += 0.1f)
            world.Events.Add(t, traffic.KeepWatchingTheHuman);
    }

    private static IEnumerable<string> PlannerWarnings(TimelineRunResult run) => run.Warnings.Where(warning => warning.Contains("[Test traffic]"));

    // -- Walks between bots --

    // The main tank and the off tank cross the middle at once; H1 and H2 walk side by side far apart.
    [Test]
    public void TwoWalksThatCrossKeepTheClearanceAndWalksThatDoNotLeaveAtOnce()
    {
        var play = new Case { Colours = { [MainTank] = 1, [OffTank] = 2, [RegenHealer] = 3, [ShieldHealer] = 4 } };
        var run = play.Run(new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = new(-6f, 0f), [OffTank] = new(0f, -6f), [RegenHealer] = new(-12f, 8f), [ShieldHealer] = new(12f, 8f),
        }, (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders(
            (MainTank, To(6f, 0f)), (OffTank, To(0f, 6f)), (RegenHealer, To(-12f, 2f)), (ShieldHealer, To(12f, 2f))), deadline: 6f)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        var crossers = new[] { play.Moves(MainTank).Single(), play.Moves(OffTank).Single() };
        Assert.Multiple(() =>
        {
            Assert.That(play.Least(MainTank, OffTank), Is.GreaterThanOrEqualTo(Clearance - Sampling), "the two that cross");
            Assert.That(crossers.Any(move => move.Departs > move.At + 0.01f || move.Via.Count > 1), "one of them waits or goes round");
            foreach (var seat in new[] { RegenHealer, ShieldHealer })
            {
                var move = play.Moves(seat).Single();
                Assert.That((move.Departs - move.At, move.Via.Count), Is.EqualTo((0f, 1)), $"{seat} leaves at once, straight");
            }
            Assert.That(PlannerWarnings(run), Is.Empty);
        });
    }

    // The off tank's straight walk east runs over the human main tank, which stands still in the middle.
    [Test]
    public void ABotGoesRoundAHumanStandingOnItsStraightLine()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 } };
        Vector2 offTank = default;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = Vector2.Zero, [OffTank] = new(-8f, 0f) },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(8f, 0f))), deadline: 8f)),
            (world, now) => offTank = At(world, OffTank));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Least(MainTank, OffTank), Is.GreaterThanOrEqualTo(HumanClearance - Sampling));
            Assert.That(Vector2.Distance(offTank, new Vector2(8f, 0f)), Is.LessThan(0.1f), "it arrives");
            Assert.That(PlannerWarnings(run), Is.Empty);
        });
    }

    // The human main tank is sent across the off tank's walk and sets off half a second late, at a player's 6 y/s: the
    // off tank keeps 3 y from it.
    [Test]
    public void AHumanGuessedToSetOffUpToASecondLateIsLetGoFirst()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 } };
        var humanWalks = Walks(MainTank, new Vector2(0f, 7f), from: 1.5f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -7f), [OffTank] = new(-7f, 0f) }, (world, traffic) =>
        {
            Watch(world, traffic, 1f, 6f);
            world.Events.Add(1f, () => traffic.Send(Orders((MainTank, To(0f, 7f)), (OffTank, To(7f, 0f))), deadline: 8f));
        }, humanWalks);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(play.Least(MainTank, OffTank), Is.GreaterThanOrEqualTo(HumanClearance - Sampling));
    }

    // The same, the human setting off a full second late at the guess's own 6.5 y/s, with no watch to see it go late: the
    // plan alone keeps the off tank 3 y from it.
    [Test]
    public void AHumanSettingOffAFullSecondLateIsInsideTheGuessTheBotsArePlannedAgainst()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 } };
        var humanWalks = Walks(MainTank, new Vector2(0f, 7f), from: 2f, speed: 6.5f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -7f), [OffTank] = new(-7f, 0f) }, (world, traffic) =>
            world.Events.Add(1f, () => traffic.Send(Orders((MainTank, To(0f, 7f)), (OffTank, To(7f, 0f))), deadline: 8f)), humanWalks);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(play.Least(MainTank, OffTank), Is.GreaterThanOrEqualTo(HumanClearance - Sampling));
    }

    // -- The follow order --

    // M1 follows the main tank, which walks 8 y east at the same time.
    [Test]
    public void AFollowerWalksOntoItsPartnerWhereverItGoesAndStopsHalfTheContactShortOfIt()
    {
        var play = new Case { Colours = { [MainTank] = 1 } };
        float? touched = null;
        var ends = 0f;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = Vector2.Zero, [MeleeDpsA] = new(-6f, 4f) },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders(
                (MainTank, To(8f, 0f)), (MeleeDpsA, new ContactTraffic.Order(default, Follows: MainTank))), deadline: 6f)),
            (world, now) =>
            {
                var apart = Vector2.Distance(At(world, MeleeDpsA), At(world, MainTank));
                if (apart <= 1f) touched ??= now;
                ends = apart;
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var walkedOnTo = play.Moves(MeleeDpsA).Single();
        Assert.Multiple(() =>
        {
            Assert.That(walkedOnTo.Kind, Is.EqualTo(TrafficMoveKind.Follow));
            Assert.That(touched, Is.Not.Null, "it comes within the touch");
            Assert.That(ends, Is.EqualTo(0.5f).Within(0.06f), "and stands half the touch from it");
        });
    }

    // R1 is sent 2 y south at 1.0, onto a spot a hazard covers until 3.0, so it is to leave at 3.0: at 2.0 a newer order
    // leaves it where it stands, or sends it north onto the main tank, or the planner stands down.
    [TestCase("stay")]
    [TestCase("follow")]
    [TestCase("stand down")]
    public void ADepartureStillDueDoesNothingOnceANewerOrderIsSentOrThePlannerStandsDown(string newer)
    {
        var play = new Case { Colours = { [PhysRangedDps] = 1, [MainTank] = 1 } };
        var start = new Vector2(-10f, 0f);
        play.Hazards.Add(TrafficHazard.Circle(new Vector2(-10f, 2f), 1.5f, 0f, 3f));
        var farthestSouth = float.MinValue;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [PhysRangedDps] = start, [MainTank] = new(-10f, -6f) }, (world, traffic) =>
        {
            world.Events.Add(1f, () => traffic.Send(Orders((PhysRangedDps, To(-10f, 2f))), deadline: 20f));
            world.Events.Add(2f, () =>
            {
                if (newer == "stay") traffic.Send(Orders((PhysRangedDps, To(start.X, start.Y))), deadline: 20f);
                else if (newer == "follow") traffic.Send(Orders((PhysRangedDps, new ContactTraffic.Order(default, Follows: MainTank))), deadline: 20f);
                else traffic.StandDown();
            });
        }, (world, now) => farthestSouth = MathF.Max(farthestSouth, At(world, PhysRangedDps).Y));

        Assert.That(run.Failure, Is.Null, run.ToString);
        var first = play.Moves(PhysRangedDps)[0];
        Assert.Multiple(() =>
        {
            Assert.That(first.Departs - first.At, Is.EqualTo(2f).Within(0.001f), "the first walk was to leave 2 s on, at the hazard's end");
            Assert.That(farthestSouth, Is.LessThan(start.Y + 0.3f), "it never set off south");
        });
    }

    // -- Lanes and hazards --

    [Test]
    public void AnOrderThatKeepsToItsLaneGoesByWayOfItsPoint()
    {
        var play = new Case { Colours = { [MeleeDpsB] = 1 } };
        var lane = new Vector2(1f, 1f);
        var nearest = float.MaxValue;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MeleeDpsB] = new(-2.76f, -2.76f) },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders((MeleeDpsB, new ContactTraffic.Order(new Vector2(16.8f, -4.8f), Jitter: 0f,
                Lane: [lane], KeepsToItsLane: true))), deadline: 8f)),
            (world, now) => nearest = MathF.Min(nearest, Vector2.Distance(At(world, MeleeDpsB), lane)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(MeleeDpsB).Single().Via[0], Is.EqualTo(lane));
            Assert.That(nearest, Is.LessThan(0.15f), "it walks over the lane's point");
        });
    }

    // A circle of 3 y on the middle is decided from 2.3 to 2.8; the off tank's straight walk east would be on it at 2.54.
    [Test]
    public void AHazardIsNeverStoodInWhileItIsDecided()
    {
        var play = new Case { Colours = { [OffTank] = 1 } };
        play.Hazards.Add(TrafficHazard.Circle(Vector2.Zero, 3f, 2.3f, 2.8f));
        var nearest = float.MaxValue;
        Vector2 ends = default;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [OffTank] = new(-10f, 0f) },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(10f, 0f))), deadline: 10f)),
            (world, now) =>
            {
                ends = At(world, OffTank);
                if (now >= 2.3f && now <= 2.8f) nearest = MathF.Min(nearest, ends.Length());
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(nearest, Is.GreaterThanOrEqualTo(3f - Sampling));
            Assert.That(Vector2.Distance(ends, new Vector2(10f, 0f)), Is.LessThan(0.1f), "it arrives");
        });
    }

    // A circle of 3 y on the middle stands the whole run and spares the off tank: its straight walk east goes through
    // it, and H1's, alongside, goes round it.
    [Test]
    public void ASeatAHazardSparesWalksStraightThroughItWhileAnotherGoesRound()
    {
        var play = new Case();
        play.Hazards.Add(TrafficHazard.Circle(Vector2.Zero, 3f, 0f, float.PositiveInfinity, spares: [OffTank]));
        var (offTank, healer) = (float.MaxValue, float.MaxValue);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [OffTank] = new(-10f, 0f), [RegenHealer] = new(-10f, 1f) },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(10f, 0f)), (RegenHealer, To(10f, 1f))), deadline: 8f)),
            (world, now) =>
            {
                if (now < 1f) return;
                offTank = MathF.Min(offTank, At(world, OffTank).Length());
                healer = MathF.Min(healer, At(world, RegenHealer).Length());
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var spared = play.Moves(OffTank).Single();
        Assert.Multiple(() =>
        {
            Assert.That((spared.Departs - spared.At, spared.Via.Count, spared.Shortfall), Is.EqualTo((0f, 1, 0f)), "the off tank leaves at once, straight");
            Assert.That(offTank, Is.LessThan(0.1f), "through the middle");
            Assert.That(healer, Is.GreaterThanOrEqualTo(3f - Sampling), () => $"H1 round the circle: {string.Join("; ", play.Moves(RegenHealer).Select(move => $"{move.Kind} at {move.At:F2}, leaving {move.Departs:F2} by {string.Join(" ", move.Via)}, {move.Shortfall:F2} short"))}");
            Assert.That(PlannerWarnings(run), Is.Empty);
        });
    }

    // The same circle spares the off tank and H1, as a stack spares the seats that are to take it: both walk straight
    // through it side by side, and H2, beside them, goes round it.
    [Test]
    public void AHazardThatSparesSeveralSeatsLetsEachOfThemThroughWhileAnotherGoesRound()
    {
        var play = new Case();
        play.Hazards.Add(TrafficHazard.Circle(Vector2.Zero, 3f, 0f, float.PositiveInfinity, spares: [OffTank, RegenHealer]));
        var nearest = new Dictionary<PartyRole, float> { [OffTank] = float.MaxValue, [RegenHealer] = float.MaxValue, [ShieldHealer] = float.MaxValue };
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [OffTank] = new(-10f, 0f), [RegenHealer] = new(-10f, -1f), [ShieldHealer] = new(-10f, 1.5f) },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(10f, 0f)), (RegenHealer, To(10f, -1f)), (ShieldHealer, To(10f, 1.5f))),
                deadline: 8f)),
            (world, now) =>
            {
                if (now < 1f) return;
                foreach (var seat in nearest.Keys.ToList()) nearest[seat] = MathF.Min(nearest[seat], At(world, seat).Length());
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var seat in new[] { OffTank, RegenHealer })
            {
                var spared = play.Moves(seat).Single();
                Assert.That((spared.Departs - spared.At, spared.Via.Count, spared.Shortfall), Is.EqualTo((0f, 1, 0f)), $"{seat} leaves at once, straight");
                Assert.That(nearest[seat], Is.LessThan(1.1f), $"{seat} through the middle");
            }
            Assert.That(nearest[ShieldHealer], Is.GreaterThanOrEqualTo(3f - Sampling), "H2 round the circle");
            Assert.That(PlannerWarnings(run), Is.Empty);
        });
    }

    // From (0, 0) toward (0, 10), 3 y either side: ahead of its start at its edge and past (0, 10), and behind its start,
    // where it reaches only 3 y from the start itself.
    [TestCase(2.9f, 5f, true)]
    [TestCase(3.1f, 5f, false)]
    [TestCase(-2.9f, 15f, true)]
    [TestCase(-3.1f, 15f, false)]
    [TestCase(0f, -2.9f, true)]
    [TestCase(2.2f, -2.2f, false)]
    public void AStripsDepthIsPositiveOnlyInsideIt(float x, float z, bool inside)
        => Assert.That(TrafficHazard.Strip(Vector2.Zero, new Vector2(0f, 10f), 3f, 0f, 1f).Depth(new Vector2(x, z)) > 0f, Is.EqualTo(inside));

    // From (0, 0) facing south, 45 degrees either side and 10 y deep: at its reach, at its edges, beside its apex and
    // behind it.
    [TestCase(0f, 9.9f, true)]
    [TestCase(0f, 10.1f, false)]
    [TestCase(44f, 8f, true)]
    [TestCase(46f, 8f, false)]
    [TestCase(-44f, 8f, true)]
    [TestCase(90f, 2f, false)]
    [TestCase(180f, 2f, false)]
    public void AConesDepthIsPositiveOnlyInsideIt(float offItsFacing, float fromItsApex, bool inside)
    {
        var radians = offItsFacing * MathF.PI / 180f;
        var cone = TrafficHazard.Cone(Vector2.Zero, Vector2.UnitY, MathF.PI / 4f, 10f, 0f, 1f);
        Assert.That(cone.Depth(fromItsApex * new Vector2(MathF.Sin(radians), MathF.Cos(radians))) > 0f, Is.EqualTo(inside));
    }

    // H2 stands on the centre of a hazard of 8 y that stands from 0 on, and is sent 9 y out of it.
    [Test]
    public void ABotStandingInALiveHazardOnlyOwesGoingNoDeeperAndLeavesAtOnce()
    {
        var play = new Case { Colours = { [ShieldHealer] = 1 } };
        play.Hazards.Add(TrafficHazard.Circle(new Vector2(-13.8f, 0f), 8f, 0f, float.PositiveInfinity));
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [ShieldHealer] = new(-13.8f, 0f) },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders((ShieldHealer, To(-4.9f, -1.6f))), deadline: 5f)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        var move = play.Moves(ShieldHealer).Single();
        Assert.Multiple(() =>
        {
            Assert.That((move.Departs - move.At, move.Via.Count, move.Shortfall), Is.EqualTo((0f, 1, 0f)));
            Assert.That(PlannerWarnings(run), Is.Empty);
        });
    }

    // The off tank's only spot lies in a hazard that stands to the end.
    [Test]
    public void WithNoClearRouteTheLeastShortIsTakenAndOneWarningLogged()
    {
        var play = new Case { Colours = { [OffTank] = 1 } };
        play.Hazards.Add(TrafficHazard.Circle(new Vector2(10f, 0f), 2f, 0f, float.PositiveInfinity));
        Vector2 ends = default;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [OffTank] = new(-10f, 0f) },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(10f, 0f))), deadline: 6f)),
            (world, now) => ends = At(world, OffTank));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(PlannerWarnings(run).Count(warning => warning.Contains("OffTank has no clear way")), Is.EqualTo(1));
            Assert.That(Vector2.Distance(ends, new Vector2(10f, 0f)), Is.LessThan(0.1f), "it walks there anyway");
        });
    }

    // The off tank walks 32 y from (16, 0) to (-16, 0) from 1.0; H1 is sent at 1.2 from (-6, 8) onto its line, at (-6, 0),
    // due by 2.5, and would stand there as the off tank passes at 4.4: no walk of H1's can clear it, so the off tank plans
    // its walk once more, round H1.
    [Test]
    public void ABotOnItsWayMakesWayForASeatSentLaterThatCannotPlanClearOfIt()
    {
        var play = new Case { Colours = { [OffTank] = 1, [RegenHealer] = 2 } };
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [OffTank] = new(16f, 0f), [RegenHealer] = new(-6f, 8f) }, (world, traffic) =>
        {
            world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(-16f, 0f))), deadline: 7f));
            world.Events.Add(1.2f, () => traffic.Send(Orders((RegenHealer, To(-6f, 0f))), deadline: 2.5f));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(OffTank), Has.Count.EqualTo(2), "the off tank's walk, planned once more");
            Assert.That(play.Moves(RegenHealer).Single().Shortfall, Is.Zero, "H1's walk");
            Assert.That(PlannerWarnings(run), Is.Empty);
            Assert.That(play.Least(OffTank, RegenHealer), Is.GreaterThanOrEqualTo(Clearance - Sampling));
        });
    }

    // In one batch the off tank walks 24 y east through the middle, at 6.5 y/s past it 1.85 s on, and H1 walks 5.5 y onto
    // a spot half a yalm off its line, there 1 s before the off tank passes. Planned farthest first, the off tank's route
    // is planned without H1's; H1's, sampled on to the off tank's arrival, sees the off tank pass its spot and waits or
    // goes round, and the off tank's, planned once more against the batch as planned, keeps clear of H1's.
    [Test]
    public void ASeatOfABatchThatEndsOnTheWayOfOnePlannedBeforeItIsPlannedRoundIt()
    {
        var play = new Case { Colours = { [OffTank] = 1, [RegenHealer] = 2 } };
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [OffTank] = new(-12f, 0f), [RegenHealer] = new(0f, 6f) },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(12f, 0f)), (RegenHealer, To(0f, 0.5f))), deadline: 8f)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Least(OffTank, RegenHealer), Is.GreaterThanOrEqualTo(Clearance - Sampling));
            var moves = play.Moves(OffTank).Concat(play.Moves(RegenHealer)).ToList();
            Assert.That(moves.Any(move => move.Departs > move.At + 0.01f || move.Via.Count > 1), "one of them waits or goes round");
            Assert.That(moves.Select(move => move.Shortfall), Is.All.Zero);
            Assert.That(PlannerWarnings(run), Is.Empty);
        });
    }

    // H1 is sent at 4.6 onto a spot 6 y off, in the 1.5 s before a decision at 6.0 that holds it; H2 has been walking
    // since 4.0 to a spot it reaches at about 6.3, past the decision, which holds it too. Neither order is held up.
    [Test]
    public void AHoldLetsAnOrderSentInItAndAWalkUnderWayGoOn()
    {
        var play = new Case { Colours = { [RegenHealer] = 1, [ShieldHealer] = 2 } };
        var ends = new Dictionary<PartyRole, Vector2>();
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [RegenHealer] = new(-8f, -8f), [ShieldHealer] = new(8f, -8f) }, (world, traffic) =>
        {
            traffic.Hold(6f, [RegenHealer, ShieldHealer]);
            world.Events.Add(4f, () => traffic.Send(Orders((ShieldHealer, To(8f, 7f))), deadline: 8f));
            world.Events.Add(4.6f, () => traffic.Send(Orders((RegenHealer, To(-8f, -2f))), deadline: 8f));
        }, (world, now) =>
        {
            ends[RegenHealer] = At(world, RegenHealer);
            ends[ShieldHealer] = At(world, ShieldHealer);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(RegenHealer).Single().Departs, Is.EqualTo(4.6f).Within(0.01f), "H1 leaves at once");
            Assert.That(Vector2.Distance(ends[RegenHealer], new Vector2(-8f, -2f)), Is.LessThan(0.1f), "and arrives");
            Assert.That(Vector2.Distance(ends[ShieldHealer], new Vector2(8f, 7f)), Is.LessThan(0.1f), "H2 walks on through the hold");
        });
    }

    // At 2.0 the planner stands down: R1, sent at 1.0 by way of the middle to the far side, is still on its first leg and
    // never takes the second, and M1, following the main tank 14 y east from 1.0, stops following it.
    [Test]
    public void StandingDownDropsALanesNextLegAndAFollow()
    {
        var play = new Case { Colours = { [MainTank] = 1 } };
        var ends = new Dictionary<PartyRole, Vector2>();
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [PhysRangedDps] = new(-12f, -12f), [MainTank] = new(0f, 8f), [MeleeDpsA] = new(-6f, 8f) },
            (world, traffic) =>
            {
                world.Events.Add(1f, () => traffic.Send(Orders(
                    (PhysRangedDps, new ContactTraffic.Order(new Vector2(10f, -12f), Jitter: 0f, Lane: [new Vector2(0f, -12f)], KeepsToItsLane: true)),
                    (MainTank, To(14f, 8f)), (MeleeDpsA, new ContactTraffic.Order(default, Follows: MainTank))), deadline: 8f));
                world.Events.Add(2f, traffic.StandDown);
            }, (world, now) =>
            {
                ends[PhysRangedDps] = At(world, PhysRangedDps);
                ends[MeleeDpsA] = At(world, MeleeDpsA);
                ends[MainTank] = At(world, MainTank);
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(ends[PhysRangedDps], new Vector2(0f, -12f)), Is.LessThan(0.1f), "R1 stops on the lane's point");
            Assert.That(Vector2.Distance(ends[MeleeDpsA], ends[MainTank]), Is.GreaterThan(2f), "M1 no longer follows the main tank");
        });
    }

    // The off tank steps aside from the human main tank sent through its spot, as in the watch's own case, and is due to
    // try its step back half a second after it arrives aside; the planner stands down at 1.8, before that try, and the
    // human, which walks through from 2.0, walks back through at 5.0: the off tank neither steps back nor aside again.
    [Test]
    public void StandingDownDropsAStepBackAndEndsTheWatch()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 }, Ends = 9f };
        var there = Walks(MainTank, new Vector2(0f, 10f), from: 2f);
        var back = Walks(MainTank, new Vector2(0f, -10f), from: 5f);
        Vector2 offTank = default;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -10f), [OffTank] = Vector2.Zero }, (world, traffic) =>
        {
            Watch(world, traffic, 1f, 9f);
            world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(0f, 0f))), deadline: 2f));
            world.Events.Add(1.2f, () => traffic.Send(Orders((MainTank, To(0f, 10f))), deadline: 5f));
            world.Events.Add(1.8f, traffic.StandDown);
        }, (world, now) =>
        {
            if (now < 5f) there(world, now);
            else back(world, now);
            offTank = At(world, OffTank);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var moves = play.Moves(OffTank);
        var described = string.Join(", ", moves.Select(move => $"{move.Kind} at {move.At:F2}, leaving {move.Departs:F2}"));
        Assert.Multiple(() =>
        {
            Assert.That(moves.Select(move => move.Kind).Take(2), Is.EqualTo(new[] { TrafficMoveKind.Order, TrafficMoveKind.StepAside }), described);
            Assert.That(moves.Where(move => move.Kind == TrafficMoveKind.StepBack), Is.Empty, $"no step back: {described}");
            Assert.That(moves.Where(move => move.At >= 1.8f), Is.Empty, $"nothing from the stand-down on: {described}");
            Assert.That(offTank.Length(), Is.GreaterThan(1f), "it stays where it stepped");
        });
    }

    // -- A pass --

    // M1 follows the main tank, past R2: neither M1 nor R2 holds anything, but M1 will hold the main tank's colour. R2
    // walks off east at 2.0.
    [Test]
    public void EachSeatOfAPassKeepsClearOfWhoeverTheOtherMustNotMeet()
    {
        var play = new Case { Colours = { [MainTank] = 1 } };
        float ends = 0f;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -6f), [MeleeDpsA] = new(0f, 6f), [CasterDps] = Vector2.Zero },
            (world, traffic) =>
            {
                world.Events.Add(1f, () => traffic.Send(Orders((MeleeDpsA, new ContactTraffic.Order(default, Follows: MainTank))), deadline: 8f));
                world.Events.Add(2f, () => traffic.Send(Orders((CasterDps, To(8f, 0f))), deadline: 8f));
            },
            (world, now) => ends = Vector2.Distance(At(world, MeleeDpsA), At(world, MainTank)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Least(MeleeDpsA, CasterDps), Is.GreaterThanOrEqualTo(1.7f), "M1 held back from R2");
            Assert.That(ends, Is.EqualTo(0.5f).Within(0.06f), "and reached the main tank once R2 had gone");
        });
    }

    // R1 follows the main tank north up x = 0 and waits, H1 standing 1.8 y off its way. At 2.0 H1 walks off east, and H2,
    // sent with it, crosses R1's way from the east along z = 0, planned round R1 waiting: R1 waits on until H2 has gone by,
    // rather than setting off as H1 leaves and stopping in H2's way as H2 comes at it.
    [Test]
    public void AFollowerWaitingForOneBotToGoDoesNotSetOffIntoAWalkPlannedRoundItWaiting()
    {
        var play = new Case { Colours = { [MainTank] = 1, [RegenHealer] = 2, [ShieldHealer] = 3 } };
        float? touched = null;
        var run = play.Run(new Dictionary<PartyRole, Vector2>
            {
                [MainTank] = new(0f, -6f), [PhysRangedDps] = new(0f, 6f), [RegenHealer] = new(1.8f, 5f), [ShieldHealer] = new(7f, 0f),
            },
            (world, traffic) =>
            {
                world.Events.Add(1f, () => traffic.Send(Orders((PhysRangedDps, new ContactTraffic.Order(default, Follows: MainTank))), deadline: 8f));
                world.Events.Add(2f, () => traffic.Send(Orders((RegenHealer, To(14f, 5f)), (ShieldHealer, To(-7f, 0f))), deadline: 8f));
            },
            (world, now) =>
            {
                if (Vector2.Distance(At(world, PhysRangedDps), At(world, MainTank)) <= 1f) touched ??= now;
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Least(PhysRangedDps, ShieldHealer), Is.GreaterThanOrEqualTo(Clearance - Sampling), "R1 kept clear of H2's walk");
            Assert.That(play.Least(PhysRangedDps, RegenHealer), Is.GreaterThanOrEqualTo(Clearance - Sampling), "and of H1");
            Assert.That(touched, Is.Not.Null, "and reached the main tank once H2 had gone by");
            Assert.That(PlannerWarnings(run), Is.Empty);
        });
    }

    // R1 follows the main tank north up x = 0 from (0, 6); H2, sent at 1.2 from (7, 4) west along z = 4, is planned round
    // R1's walk, which has crossed z = 4 by then. At 1.5 the main tank dies: R1 stops on x = 0, 1.25 y short of z = 4, planned
    // standing there, and H2 plans its walk once more round it, rather than going on as planned round its walk.
    [Test]
    public void AFollowerWhoseSeatDiesStopsAndTheBotsOnTheirWayGoRoundItStanding()
    {
        var play = new Case { Colours = { [MainTank] = 1, [ShieldHealer] = 3 } };
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -6f), [PhysRangedDps] = new(0f, 6f), [ShieldHealer] = new(7f, 4f) },
            (world, traffic) =>
            {
                world.Events.Add(1f, () => traffic.Send(Orders((PhysRangedDps, new ContactTraffic.Order(default, Follows: MainTank))), deadline: 8f));
                world.Events.Add(1.2f, () => traffic.Send(Orders((ShieldHealer, To(-7f, 4f))), deadline: 8f));
                world.Events.Add(1.5f, () => world.Party.Get(MainTank)!.Die(SimCharacterDeathExtensions.Environment, "test"));
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MainTank }), run.ToString);
            Assert.That(play.Least(PhysRangedDps, ShieldHealer), Is.GreaterThanOrEqualTo(Clearance - Sampling), "H2 kept clear of R1 standing");
            Assert.That(play.Moves(ShieldHealer), Has.Count.GreaterThan(1), "H2 planned its walk once more");
        });
    }

    // -- Keeping apart once apart --

    // The off tank stands 1 y west of H1, which must not meet it, as a pair does once it has passed, and H1 is sent past it
    // to the west by way of a lane point 2.06 y from it, from which the lane's walk on comes back within 1.5 y of it. Under
    // rules that keep apart once apart, H1 owes the off tank the clearance from the moment the two have drawn it apart, and
    // goes round farther; under rules that do not, it owes only the gap it set off with, and takes the lane.
    [TestCase(true)]
    [TestCase(false)]
    public void APairThatHasDrawnTheClearanceApartKeepsItOnlyUnderRulesThatKeepApartOnceApart(bool keepsApart)
    {
        var play = new Case { KeepsApartOnceApart = keepsApart, Colours = { [OffTank] = 1, [RegenHealer] = 2 } };
        var (drawnApart, nearest, nearestOnceApart) = (false, float.MaxValue, float.MaxValue);
        var past = new ContactTraffic.Order(new Vector2(2f, 0f), Jitter: 0f, Lane: [new Vector2(5.5f, 2f)]);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [OffTank] = new(5f, 0f), [RegenHealer] = new(6f, 0f) },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders((RegenHealer, past)), deadline: 8f)),
            (world, now) =>
            {
                if (now < 1f) return;
                var apart = Vector2.Distance(At(world, OffTank), At(world, RegenHealer));
                nearest = MathF.Min(nearest, apart);
                if (apart >= Clearance) drawnApart = true;
                else if (drawnApart) nearestOnceApart = MathF.Min(nearestOnceApart, apart);
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(drawnApart, "the two drew the clearance apart");
            Assert.That(nearest, Is.GreaterThanOrEqualTo(1f - Sampling), "never nearer than they set off");
            if (keepsApart) Assert.That(nearestOnceApart, Is.GreaterThanOrEqualTo(Clearance - Sampling), "kept the clearance once apart");
            else Assert.That(nearestOnceApart, Is.LessThan(Clearance - 0.25f), "back within the clearance on the lane's walk on");
            Assert.That(PlannerWarnings(run), Is.Empty);
        });
    }

    // -- A fight in parts --

    // At 1.0 the main tank walks east across the middle under the test's rule. At 1.5 the planner goes on under a next
    // part's rule, by which nobody may meet anybody, and at 1.6 the off tank is sent across the main tank's walk, still
    // under way, and H1 and H2, who hold one colour and could meet under the first rule, across each other: the off tank
    // is planned round the walk planned before the switch, which goes on as it was, and H1 and H2 keep apart.
    [Test]
    public void ANextPartsRulesGoOnWithTheWalksAlreadyPlanned()
    {
        var play = new Case { Colours = { [MainTank] = 1, [OffTank] = 2, [RegenHealer] = 3, [ShieldHealer] = 3 } };
        var next = new ContactRules("Next part", (_, _) => true, Clearance, HumanClearance, 1f, 20f, () => []);
        var run = play.Run(new Dictionary<PartyRole, Vector2>
            {
                [MainTank] = new(-8f, 0f), [OffTank] = new(0f, -6f), [RegenHealer] = new(-6f, 9f), [ShieldHealer] = new(0f, 3f),
            },
            (world, traffic) =>
            {
                world.Events.Add(1f, () => traffic.Send(Orders((MainTank, To(8f, 0f))), deadline: 8f));
                world.Events.Add(1.5f, () => traffic.GoesOnUnder(next));
                world.Events.Add(1.6f, () => traffic.Send(Orders((OffTank, To(0f, 6f)), (RegenHealer, To(6f, 9f)), (ShieldHealer, To(0f, 15f))), deadline: 8f));
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(MainTank), Has.Count.EqualTo(1), "the main tank's walk goes on as planned");
            Assert.That(play.Least(MainTank, OffTank), Is.GreaterThanOrEqualTo(Clearance - Sampling), "the off tank round it");
            Assert.That(play.Least(RegenHealer, ShieldHealer), Is.GreaterThanOrEqualTo(Clearance - Sampling), "H1 and H2 kept apart by the next part's rule");
            Assert.That(run.Warnings.Where(warning => warning.Contains("[Next part]") || warning.Contains("[Test traffic]")), Is.Empty);
        });
    }

    // -- The human --

    // The off tank stands on its spot in the middle; the human main tank is sent through it to the south and walks from
    // 2.0, at a player's 6 y/s. With a hold, the off tank keeps its spot for a decision at 6.0.
    [TestCase(false)]
    [TestCase(true)]
    public void TheWatchStepsABotAsideFromAHumanWalkingAtItAndBackOnceItHasPassed(bool holdsItsSpot)
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 }, Ends = 9f };
        Vector2 offTank = default;
        var humanWalks = Walks(MainTank, new Vector2(0f, 10f), from: 2f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -10f), [OffTank] = Vector2.Zero }, (world, traffic) =>
        {
            if (holdsItsSpot) traffic.Hold(6f, [OffTank]);
            Watch(world, traffic, 1f, 9f);
            world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(0f, 0f))), deadline: 2f));
            world.Events.Add(1.2f, () => traffic.Send(Orders((MainTank, To(0f, 10f))), deadline: 5f));
        }, (world, now) =>
        {
            humanWalks(world, now);
            offTank = At(world, OffTank);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var kinds = play.Moves(OffTank).Select(move => move.Kind).ToList();
        if (holdsItsSpot)
            Assert.That(kinds, Has.No.Member(TrafficMoveKind.StepAside));
        else
            Assert.Multiple(() =>
            {
                Assert.That(kinds, Is.SupersetOf(new[] { TrafficMoveKind.StepAside, TrafficMoveKind.StepBack }));
                Assert.That(play.Least(MainTank, OffTank), Is.GreaterThanOrEqualTo(2.6f - Sampling), "stepped aside 2.6 y from the human's walk");
                Assert.That(offTank.Length(), Is.LessThan(0.1f), "and back on its spot");
            });
    }

    // H2 follows H1 onto its spot in the middle; the human main tank walks through them both from 2.0.
    [Test]
    public void AFollowIsSentAgainAfterAStepAside()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [RegenHealer] = 2 }, Ends = 9f };
        float ends = 0f;
        var humanWalks = Walks(MainTank, new Vector2(0f, 10f), from: 2f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -10f), [RegenHealer] = Vector2.Zero, [ShieldHealer] = new(1.5f, 0f) },
            (world, traffic) =>
            {
                Watch(world, traffic, 1f, 9f);
                world.Events.Add(1f, () => traffic.Send(Orders((RegenHealer, To(0f, 0f)), (ShieldHealer, new ContactTraffic.Order(default, Follows: RegenHealer))),
                    deadline: 2f));
                world.Events.Add(1.2f, () => traffic.Send(Orders((MainTank, To(0f, 10f))), deadline: 5f));
            },
            (world, now) =>
            {
                humanWalks(world, now);
                ends = Vector2.Distance(At(world, ShieldHealer), At(world, RegenHealer));
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var kinds = play.Moves(ShieldHealer).Select(move => move.Kind).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(kinds.SkipWhile(kind => kind != TrafficMoveKind.StepAside).Skip(1), Has.Member(TrafficMoveKind.Follow), $"{string.Join(", ", kinds)}");
            Assert.That(play.Least(MainTank, ShieldHealer), Is.GreaterThanOrEqualTo(2f), "clear of the human");
            Assert.That(ends, Is.EqualTo(0.5f).Within(0.06f), "back on H1");
        });
    }

    // The off tank walks 25 y from (12, 0) to (-12, 6), keeping to its lane through the middle; the human main tank walks
    // across it and stops 2.5 y from the lane's point, short of the 3 y owed it, so no way back is clear. With a decision
    // at 16.0 holding the off tank from 14.5, it gives up waiting in time to sprint the rest of its way and is on its spot
    // by then.
    [Test]
    public void ABotWithNoClearWayBackFromAStepAsideSetsOffInTimeToSprintThereBeforeTheHold()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 }, Ends = 18f };
        var spot = new Vector2(-12f, 6f);
        var fromItsSpotAtTheHold = float.NaN;
        var humanWalks = Walks(MainTank, new Vector2(0f, 2.5f), from: 1.5f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -8f), [OffTank] = new(12f, 0f) }, (world, traffic) =>
        {
            traffic.Hold(16f, [OffTank]);
            Watch(world, traffic, 1f, 16f);
            world.Events.Add(1f, () => traffic.Send(Orders((OffTank, new ContactTraffic.Order(spot, Jitter: 0f, Lane: [Vector2.Zero], KeepsToItsLane: true))), deadline: 6f));
            world.Events.Add(1.2f, () => traffic.Send(Orders((MainTank, To(0f, 2.5f))), deadline: 4f));
        }, (world, now) =>
        {
            humanWalks(world, now);
            if (MathF.Abs(now - 14.5f) < 0.01f || (float.IsNaN(fromItsSpotAtTheHold) && now > 14.5f)) fromItsSpotAtTheHold = Vector2.Distance(At(world, OffTank), spot);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(OffTank).Select(move => move.Kind), Has.Member(TrafficMoveKind.StepAside), "it stepped aside from the human");
            Assert.That(play.Least(MainTank, OffTank), Is.GreaterThan(1f), "and never touched it");
            Assert.That(fromItsSpotAtTheHold, Is.LessThan(0.1f), "from its spot as the hold begins");
        });
    }

    // As above, with H1 sent from (-6, -15.5) to (-6, 12) at 10.6, before the off tank gives up waiting: its walk south crosses
    // the off tank's sprint back, planned short of the human. H1 plans its walk once more round that way back, as a batch's
    // walkers do, and the two keep the clearance.
    [Test]
    public void ABotOnItsWayMakesWayForAStepBackThatCannotPlanClearOfTheHuman()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2, [RegenHealer] = 3 }, Ends = 18f };
        var spot = new Vector2(-12f, 6f);
        var fromItsSpotAtTheHold = float.NaN;
        var humanWalks = Walks(MainTank, new Vector2(0f, 2.5f), from: 1.5f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -8f), [OffTank] = new(12f, 0f), [RegenHealer] = new(-6f, -15.5f) }, (world, traffic) =>
        {
            traffic.Hold(16f, [OffTank]);
            Watch(world, traffic, 1f, 16f);
            world.Events.Add(1f, () => traffic.Send(Orders((OffTank, new ContactTraffic.Order(spot, Jitter: 0f, Lane: [Vector2.Zero], KeepsToItsLane: true))), deadline: 6f));
            world.Events.Add(1.2f, () => traffic.Send(Orders((MainTank, To(0f, 2.5f))), deadline: 4f));
            world.Events.Add(10.6f, () => traffic.Send(Orders((RegenHealer, To(-6f, 12f))), deadline: 16f));
        }, (world, now) =>
        {
            humanWalks(world, now);
            if (MathF.Abs(now - 14.5f) < 0.01f || (float.IsNaN(fromItsSpotAtTheHold) && now > 14.5f)) fromItsSpotAtTheHold = Vector2.Distance(At(world, OffTank), spot);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(OffTank).Select(move => move.Kind), Has.Member(TrafficMoveKind.StepBack), "it stepped back");
            Assert.That(play.Moves(RegenHealer).Count(move => move.Kind == TrafficMoveKind.Order), Is.GreaterThan(1), "H1 planned its walk once more");
            Assert.That(play.Least(OffTank, RegenHealer), Is.GreaterThan(Clearance - Sampling), "H1 from the off tank");
            Assert.That(fromItsSpotAtTheHold, Is.LessThan(0.1f), "the off tank from its spot as the hold begins");
        });
    }

    // The off tank walks from (-5, 0) onto the middle, which the human main tank's guessed walk from (0, -10) to its spot
    // at (0, 15) crosses. The human never sets off: from 2.0 it shuffles 0.6 y east or back every second, so it is
    // guessed again as it moves and as it stops, and the off tank planned again round each guess. With a decision at 8.0
    // holding the off tank, it is on its spot by then.
    [Test]
    public void ABotPlannedAgainEachTimeTheHumanStepsIntoItsGuessIsOnItsSpotByTheDecisionThatHoldsIt()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 }, Ends = 9f };
        var fromItsSpotAtTheDecision = float.NaN;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -10f), [OffTank] = new(-5f, 0f) }, (world, traffic) =>
        {
            traffic.Hold(8f, [OffTank]);
            Watch(world, traffic, 1f, 9f);
            world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(0f, 0f))), deadline: 4f));
            world.Events.Add(1.2f, () => traffic.Send(Orders((MainTank, To(0f, 15f))), deadline: 6f));
        }, (world, now) =>
        {
            if (now >= 2f)
            {
                var second = (int)MathF.Floor(now - 2f);
                var stepped = MathF.Min(0.6f, 3f * (now - 2f - second));
                var x = second % 2 == 0 ? stepped : 0.6f - stepped;
                world.Party.Get(MainTank)!.SetPosition(new Vector3(x, 0f, -10f));
            }
            if (MathF.Abs(now - 8f) < 0.01f || (float.IsNaN(fromItsSpotAtTheDecision) && now > 8f)) fromItsSpotAtTheDecision = At(world, OffTank).Length();
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(OffTank).Count(move => move.Kind == TrafficMoveKind.Order), Is.GreaterThan(2), "planned again round the human");
            Assert.That(fromItsSpotAtTheDecision, Is.LessThan(0.1f), "from its spot at the decision");
        });
    }

    // The human main tank is sent from the middle to (0, -10) and stops at (-2, -8) instead, 2.8 y short of it, at 2.6,
    // taking that spot as its own. The off tank walks down x = -3.5 from 1.0, clear of every guess of the human's walk,
    // and would pass 1.5 y from that spot at 3.15: it goes round the human once it has stopped.
    [Test]
    public void ABotWhoseWalkPassesWhereAHumanTakesItsOwnSpotGoesRoundIt()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 } };
        var humanWalks = Walks(MainTank, new Vector2(-2f, -8f), from: 1.2f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = Vector2.Zero, [OffTank] = new(-3.5f, 6f) }, (world, traffic) =>
        {
            Watch(world, traffic, 1f, 6f);
            world.Events.Add(1f, () => traffic.Send(Orders((MainTank, To(0f, -10f)), (OffTank, To(-3.5f, -16f))), deadline: 8f));
        }, humanWalks);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(OffTank), Has.Count.GreaterThan(1), "the off tank's walk, planned again");
            Assert.That(play.Least(MainTank, OffTank), Is.GreaterThanOrEqualTo(2.5f), "the nearest it came to the human");
        });
    }

    // M1 comes back in from the wall to its clock spot, 2.98 y from the human main tank's, which has stood there all along.
    [Test]
    public void TwoClockNeighboursOneOfThemAHumanOweEachOtherOnlyTheirGap()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [MeleeDpsA] = 2 } };
        Vector2 ends = default;
        var clockSpot = new Vector2(2.76f, -2.76f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -3.9f), [MeleeDpsA] = new(15.45f, -8.22f) }, (world, traffic) =>
        {
            Watch(world, traffic, 0.6f, 6f);
            world.Events.Add(2f, () => traffic.Send(Orders((MeleeDpsA, To(clockSpot.X, clockSpot.Y))), deadline: 6f));
        }, (world, now) => ends = At(world, MeleeDpsA));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(MeleeDpsA).Single().Shortfall, Is.Zero);
            Assert.That(PlannerWarnings(run), Is.Empty);
            Assert.That(Vector2.Distance(ends, clockSpot), Is.LessThan(0.1f));
        });
    }

    // The human main tank has stood a second and more at its spot at the edge for north-south chakrams, 17.5 y out on
    // bearing 50, as it and M1, at its own on 62, are sent back to the clock at 2.0: the main tank to (0, -3.9) and M1 to
    // (2.76, -2.76), 2.98 y apart. The human stays where it is. M1 owes it only the gap the clock spots leave, and a human
    // that stays is guessed staying where it stands, not anywhere along its way home, which passes 2.33 y from M1's clock
    // spot: M1 finds a clear walk.
    [Test]
    public void ABotSentBesideTheSpotAStillHumanIsSentToOwesItOnlyTheirGapAndNotItsWholeWayThere()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [MeleeDpsA] = 2 } };
        var clockSpot = new Vector2(2.76f, -2.76f);
        Vector2 ends = default;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = OutOnBearing(50f), [MeleeDpsA] = OutOnBearing(62f) }, (world, traffic) =>
        {
            Watch(world, traffic, 0.6f, 8f);
            world.Events.Add(2f, () => traffic.Send(Orders((MainTank, To(0f, -3.9f)), (MeleeDpsA, To(clockSpot.X, clockSpot.Y))), deadline: 7f));
        }, (world, now) => ends = At(world, MeleeDpsA));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(MeleeDpsA).Single().Shortfall, Is.Zero);
            Assert.That(PlannerWarnings(run), Is.Empty);
            Assert.That(Vector2.Distance(ends, clockSpot), Is.LessThan(0.1f));
        });
    }

    // The off tank, which the planner has never sent anywhere, stands on (0, 0), and the human main tank 1.2 y from it as
    // the watch first looks, at 1.0: inside its touch and half a yalm, so the bot steps aside. The human walks off north
    // at the given time, and the bot steps back onto the spot it stood on once it has gone: with a decision at 12.0
    // holding it, after the human has stood there 3 s; with none, while it is not yet overdue there, 1.5 s on.
    [TestCase(true, 4f)]
    [TestCase(false, 1.4f)]
    public void ABotTheHumanMetBeforeItsFirstOrderStepsBackOntoTheSpotItStoodOn(bool holdsItsSpot, float leaves)
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 } };
        Vector2 offTank = default;
        var humanWalks = Walks(MainTank, new Vector2(0f, -10f), from: leaves);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -1.2f), [OffTank] = Vector2.Zero }, (world, traffic) =>
        {
            if (holdsItsSpot) traffic.Hold(12f, [OffTank]);
            Watch(world, traffic, 1f, 8f);
        }, (world, now) =>
        {
            humanWalks(world, now);
            offTank = At(world, OffTank);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var moves = play.Moves(OffTank);
        Assert.Multiple(() =>
        {
            Assert.That(moves.Select(move => move.Kind), Is.EqualTo(new[] { TrafficMoveKind.StepAside, TrafficMoveKind.StepBack }),
                string.Join(", ", moves.Select(move => $"{move.Kind} at {move.At:F2}")));
            Assert.That(moves[^1].At, Is.GreaterThan(leaves), "once the human has gone");
            Assert.That(offTank.Length(), Is.LessThan(0.1f), "back on the spot it stood on");
        });
    }

    private static Vector2 OutOnBearing(float degrees, float radius = 17.5f)
        => new(radius * MathF.Sin(degrees * MathF.PI / 180f), -radius * MathF.Cos(degrees * MathF.PI / 180f));

    // The off tank is sent the given distance from where the human main tank has stood for a second and more: it is owed
    // the touch and a yalm, not the 3 y of a human that may set off, so 2.5 y is clear and 1.5 y is not.
    [TestCase(1.5f, 1)]
    [TestCase(2.5f, 0)]
    public void AHumanThatHasStoodStillIsGuessedStayingAndOwedTheTouchAndAYalm(float fromIt, int warnings)
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 } };
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = Vector2.Zero, [OffTank] = new(10f, 0f) }, (world, traffic) =>
        {
            Watch(world, traffic, 0.6f, 6f);
            world.Events.Add(2f, () => traffic.Send(Orders((OffTank, To(fromIt, 0f))), deadline: 6f));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(PlannerWarnings(run).Count(warning => warning.Contains("OffTank has no clear way")), Is.EqualTo(warnings));
    }

    // The watch sees the human main tank standing from 0.7, its second look: at 1.5 it has not stood still a second yet,
    // at 1.8 it has, and at 2.5, walking since 2.0, it has not.
    [Test]
    public void TheWatchTellsWhetherTheHumanHasStoodStillASecond()
    {
        var play = new Case { Human = true };
        bool? early = null, still = null, walking = null;
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = Vector2.Zero }, (world, traffic) =>
        {
            Watch(world, traffic, 0.6f, 6f);
            world.Events.Add(1.55f, () => early = traffic.TheHumanHasStoodStillFor(1f));
            world.Events.Add(1.8f, () => still = traffic.TheHumanHasStoodStillFor(1f));
            world.Events.Add(2.5f, () => walking = traffic.TheHumanHasStoodStillFor(1f));
        }, Walks(MainTank, new Vector2(10f, 0f), from: 2f));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That((early, still, walking), Is.EqualTo(((bool?)false, (bool?)true, (bool?)false)));
    }

    // The off tank stands on its spot in the middle; the human main tank, sent through it to the south, walks from 2.0 and
    // stops 0.5 y short of that spot at 3.6, where it stands to the end. The off tank steps aside and finds no clear way
    // back while the human stands there. With a decision at 12.0 holding it, it goes back anyway in time for it, but short
    // of the human by the touch and a yalm, toward its spot; with none, it stays where it stepped once its order is
    // overdue, and the run ends.
    [TestCase(true)]
    [TestCase(false)]
    public void ABotWhoseSpotAHumanStandsOnGoesBackShortOfItForAHoldAndOtherwiseStaysAside(bool holdsItsSpot)
    {
        TraceLog? trace = null;
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 }, Ends = 13f };
        var stops = new Vector2(0f, -0.5f);
        Vector2 offTank = default;
        var humanWalks = Walks(MainTank, stops, from: 2f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -10f), [OffTank] = Vector2.Zero }, (world, traffic) =>
        {
            trace = (TraceLog)(object)Plugin.Log;
            if (holdsItsSpot) traffic.Hold(12f, [OffTank]);
            Watch(world, traffic, 1f, 13f);
            world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(0f, 0f))), deadline: 2f));
            world.Events.Add(1.2f, () => traffic.Send(Orders((MainTank, To(0f, 10f))), deadline: 5f));
        }, (world, now) =>
        {
            humanWalks(world, now);
            offTank = At(world, OffTank);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var kinds = play.Moves(OffTank).Select(move => move.Kind).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(kinds, Has.Member(TrafficMoveKind.StepAside), "it stepped aside from the human");
            Assert.That(play.Least(MainTank, OffTank), Is.GreaterThan(1.5f), "and never came near it");
            if (holdsItsSpot)
            {
                Assert.That(kinds.Last(), Is.EqualTo(TrafficMoveKind.StepBack), $"it went back for the hold: {string.Join(", ", kinds)}");
                Assert.That(Vector2.Distance(offTank, stops), Is.EqualTo(2f).Within(0.1f), "to the touch and a yalm from the human");
                Assert.That(offTank.Length(), Is.LessThan(2.6f), "toward its spot");
            }
            else
            {
                Assert.That(kinds.Last(), Is.EqualTo(TrafficMoveKind.StepAside), $"it ends aside: {string.Join(", ", kinds)}");
                Assert.That(trace!.Lines.Count(line => line.Contains("OffTank stays where it stepped aside")), Is.EqualTo(1));
                Assert.That(run.Elapsed, Is.LessThan(play.Ends + 3f), "the run ended");
            }
        });
    }

    // The human main tank, sent to its spot at the north wall and standing there, is next expected at the south wall, a
    // later part's first spot, given after its own. It walks off south at 2.0 before any order sends it, at a run, and at
    // 2.5 the off tank is sent west across its way, 5 y south of the middle, where the two would meet: with that spot the
    // human is guessed heading there at once, and the off tank waits or goes round, keeping the 3 y owed it. Without it the
    // human is guessed turning back for its own spot, and the off tank sets off straight at once, into it.
    [TestCase(true)]
    [TestCase(false)]
    public void AHumanThatLeavesItsLastSpotIsGuessedHeadingForTheSpotGivenAfterIt(bool given)
    {
        TraceLog? trace = null;
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 } };
        var humanWalks = Walks(MainTank, new Vector2(0f, 10f), from: 2f, speed: 6.5f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -10f), [OffTank] = new(12f, 5f) }, (world, traffic) =>
        {
            trace = (TraceLog)(object)Plugin.Log;
            Watch(world, traffic, 1f, 7f);
            world.Events.Add(1f, () =>
            {
                traffic.ExpectTheHumanToVisit([new Vector2(0f, -10f)]);
                traffic.Send(Orders((MainTank, To(0f, -10f))), deadline: 2f);
                if (given) traffic.ThenExpectTheHumanToVisit([new Vector2(0f, 10f)]);
            });
            world.Events.Add(2.5f, () => traffic.Send(Orders((OffTank, To(-12f, 5f))), deadline: 7f));
        }, humanWalks, measureFrom: 2.5f);

        Assert.That(run.Failure, Is.Null, run.ToString);
        var first = play.Moves(OffTank).First();
        var straightAtOnce = first.Departs <= first.At + 0.01f && first.Via.Count == 1;
        Assert.Multiple(() =>
        {
            Assert.That(trace!.Lines.Count(line => line.Contains("The human left for (0.0,10.0) before its cue")), Is.EqualTo(given ? 1 : 0));
            Assert.That(straightAtOnce, Is.EqualTo(!given), $"the off tank's order: leaving {first.Departs:F2} by {string.Join(" ", first.Via)}");
            if (given) Assert.That(play.Least(OffTank, MainTank), Is.GreaterThanOrEqualTo(HumanClearance - 2f * Sampling), "the off tank from the human");
        });
    }

    // H1 stands still from 0.5, is sent north at 2.0 and sets off a full second late; the off tank is sent then to a yalm
    // west of it, where every route ends a yalm short of what the stay is owed. Scored apart from its walks, the stay leaves
    // the off tank the route that waits for the walks to go; scored with them, every route tied on the stay alone, and
    // the first, at once, stood beside the human as it set off.
    [Test]
    public void WhereNoRouteClearsAStillHumansStayOneClearOfItsWalksIsTaken()
    {
        var play = new Case { Player = RegenHealer, Human = true, Colours = { [RegenHealer] = 1, [OffTank] = 2 } };
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [RegenHealer] = Vector2.Zero, [OffTank] = new(-8f, 1f) }, (world, traffic) =>
        {
            Watch(world, traffic, 0.6f, 7f);
            world.Events.Add(2f, () => traffic.Send(Orders((RegenHealer, To(0f, -10f)), (OffTank, To(-1f, 0f))), deadline: 7f));
        }, Walks(RegenHealer, new Vector2(0f, -10f), from: 3f, speed: 6.5f), measureFrom: 2f);

        Assert.That(run.Failure, Is.Null, run.ToString);
        var first = play.Moves(OffTank).First();
        Assert.Multiple(() =>
        {
            Assert.That(first.Departs - first.At, Is.GreaterThanOrEqualTo(0.15f), $"the off tank waits for the walks: leaving {first.Departs:F2} by {string.Join(" ", first.Via)}");
            Assert.That(play.Least(OffTank, RegenHealer), Is.GreaterThanOrEqualTo(1.9f), "the off tank from the human");
            Assert.That(PlannerWarnings(run).Count(warning => warning.Contains("OffTank has no clear way")), Is.EqualTo(1), "the stay, which no route clears");
        });
    }

    // The human main tank, sent nowhere yet, walks east from the middle at 2.0, at a run, straight at the off tank, which
    // stands 5 y east of it, half a yalm off its line: the human is guessed keeping its heading, and the off tank steps
    // aside, and back once it has passed.
    [Test]
    public void AHumanWalkingBeforeItHasBeenSentAnywhereIsGuessedKeepingItsHeading()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 } };
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = Vector2.Zero, [OffTank] = new(5f, 0.5f) },
            (world, traffic) => Watch(world, traffic, 1f, 7f), Walks(MainTank, new Vector2(12f, 0f), from: 2f, speed: 6.5f));

        Assert.That(run.Failure, Is.Null, run.ToString);
        var kinds = play.Moves(OffTank).Select(move => move.Kind).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(kinds.Take(1), Is.EqualTo(new[] { TrafficMoveKind.StepAside }), $"the off tank's moves: {string.Join(", ", kinds)}");
            Assert.That(kinds.Last(), Is.EqualTo(TrafficMoveKind.StepBack), $"it went back once the human had passed: {string.Join(", ", kinds)}");
            Assert.That(play.Least(OffTank, MainTank), Is.GreaterThanOrEqualTo(Clearance), "the off tank from the human");
        });
    }
    // The human main tank, sent nowhere, walks east from the middle at 2.0 straight at the off tank, which stands 5 y east of it,
    // half a yalm off its line, as in the case of a human guessed keeping its heading; but the strat has named the off tank
    // the seat the human passes something with: the watch never steps it aside, and the two meet.
    [Test]
    public void TheSeatTheHumanPassesWithIsNeverSteppedAsideFromIt()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 } };
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = Vector2.Zero, [OffTank] = new(5f, 0.5f) }, (world, traffic) =>
        {
            world.Events.Add(1f, () => traffic.TheHumanPassesWith(OffTank));
            Watch(world, traffic, 1f, 7f);
        }, Walks(MainTank, new Vector2(12f, 0f), from: 2f, speed: 6.5f));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(play.Moves(OffTank).Select(move => move.Kind), Has.No.Member(TrafficMoveKind.StepAside));
            Assert.That(play.Least(MainTank, OffTank), Is.LessThan(1f), "the two meet");
        });
    }

    // The off tank steps aside from the human main tank walking through its spot in the middle, onto a spot a hazard covers
    // from 6.0; the human stops 1.9 y from the off tank's spot, nearer than a still human is owed, so no way back is clear,
    // and no decision holds the off tank. It goes back anyway before the hazard goes live where it stands, short of the
    // human.
    [Test]
    public void ABotSteppedAsideIntoAHazardThatGoesLiveLaterIsBackOutOfItBeforeItDoes()
    {
        var play = new Case { Human = true, Colours = { [MainTank] = 1, [OffTank] = 2 }, Ends = 8f };
        var steppedTo = (Vector2?)null;
        var atTheHazard = float.NaN;
        var humanWalks = Walks(MainTank, new Vector2(0f, 1.9f), from: 2f);
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [MainTank] = new(0f, -10f), [OffTank] = Vector2.Zero }, (world, traffic) =>
        {
            Watch(world, traffic, 1f, 8f);
            world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(0f, 0f))), deadline: 2f));
            world.Events.Add(1.2f, () => traffic.Send(Orders((MainTank, To(0f, 1.9f))), deadline: 5f));
        }, (world, now) =>
        {
            humanWalks(world, now);
            if (steppedTo is null && play.Traffic.Moves.FirstOrDefault(move => move.Seat == OffTank && move.Kind == TrafficMoveKind.StepAside) is { } aside)
            {
                steppedTo = aside.Via[^1];
                play.Hazards.Add(TrafficHazard.Circle(aside.Via[^1], 1.5f, 6f, float.PositiveInfinity));
            }
            if (steppedTo is { } spot && float.IsNaN(atTheHazard) && now >= 6f) atTheHazard = Vector2.Distance(At(world, OffTank), spot);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(steppedTo, Is.Not.Null, "the off tank stepped aside from the human");
            Assert.That(atTheHazard, Is.GreaterThan(1.5f), "and is out of the hazard as it goes live");
            Assert.That(play.Moves(OffTank).Select(move => move.Kind), Has.Member(TrafficMoveKind.StepBack));
        });
    }

    // The off tank's only quick way east, due by 4.0, runs through H1 standing in the middle; two hazards a hair north and
    // south of H1 stand the whole run, each twice over, so that every way round H1 out of its touch runs deep into them and
    // falls shorter than the straight one through H1. With no clear route, the off tank takes the least short of those
    // that keep out of H1's touch.
    [Test]
    public void WithNoClearRouteTheLeastShortOutOfEveryBotsTouchIsTaken()
    {
        var play = new Case { Colours = { [OffTank] = 1, [RegenHealer] = 2 } };
        foreach (var z in new[] { -5f, 5f })
        {
            play.Hazards.Add(TrafficHazard.Circle(new Vector2(0f, z), 4.95f, 0f, float.PositiveInfinity));
            play.Hazards.Add(TrafficHazard.Circle(new Vector2(0f, z), 4.95f, 0f, float.PositiveInfinity));
        }
        var run = play.Run(new Dictionary<PartyRole, Vector2> { [OffTank] = new(-10f, 0f), [RegenHealer] = Vector2.Zero },
            (world, traffic) => world.Events.Add(1f, () => traffic.Send(Orders((OffTank, To(10f, 0f))), deadline: 4f)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(PlannerWarnings(run).Count(warning => warning.Contains("OffTank has no clear way")), Is.EqualTo(1));
            Assert.That(play.Least(OffTank, RegenHealer), Is.GreaterThanOrEqualTo(1f - Sampling), "out of H1's touch");
        });
    }
}
