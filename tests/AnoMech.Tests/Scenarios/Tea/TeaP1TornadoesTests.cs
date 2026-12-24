using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Tests;

// P1's three Liquid Rages on their own, raised at 1.0 with the north open, so on the west, south and east, their water
// hurting from 3.8 on. Everyone stands in the middle, dry, unless a test puts them elsewhere, and every seat's Dropsy ticks
// at 0.5, 3.5, 6.5, 9.5 and so on unless a test says otherwise.
public class TeaP1TornadoesTests
{
    private const float RaisedAt = 1f;
    private const float HurtsAt = RaisedAt + P1Duration.PuddleHurtsAfter;
    private static readonly string Dropsy = P1StatusId.Dropsy.ToString();
    private static readonly Vector2 West = new(-P1Geometry.TornadoRingRadius, 0f);
    private static readonly Vector2 South = new(0f, P1Geometry.TornadoRingRadius);
    private static readonly Vector2 Dry = Vector2.Zero;

    [Test]
    public void SteppingIntoTheWaterGivesDropsyAndItsNextTickKills()
    {
        var run = Raised((world, _) =>
        {
            Step(world, 4f, MeleeDpsA, West);
            world.Events.Add(8f, () => { });
        });

        AssertDied(run, (MeleeDpsA, 6.5f));
        Assert.That(DropsyRows(run, "status_gain"), Is.EqualTo(new[] { 4f }).Within(TimelineRun.FrameLate), "Dropsy as it steps in, and nobody else's");
        Assert.That(DropsyRows(run, "status_lose"), Is.EqualTo(new[] { 6.5f }).Within(TimelineRun.FrameLate), "and it goes with them");
        Assert.That(run.Deaths[0].Cause, Does.Contain(TeaP1Tornadoes.StoodInThePuddle));
    }

    // The ticks keep their own clock: how long after stepping in one falls hangs on where in it that was.
    [TestCase(4f, 6.5f)]
    [TestCase(6.4f, 6.5f)]
    [TestCase(6.6f, 9.5f)]
    public void TheTicksKeepTheirOwnClockWheneverTheWaterIsEntered(float stepsInAt, float diesAt)
        => AssertDied(Raised((world, _) =>
        {
            Step(world, stepsInAt, MeleeDpsA, South);
            world.Events.Add(10f, () => { });
        }), (MeleeDpsA, diesAt));

    [Test]
    public void EachSeatTicksOnAClockOfItsOwn()
        => AssertDied(Raised((world, _) =>
        {
            foreach (var (seat, at) in new[] { (MainTank, West), (RegenHealer, South), (CasterDps, West) }) Step(world, 4f, seat, at);
            world.Events.Add(8f, () => { });
        }, ticks: PerRole.All.ToDictionary(role => role, role => role switch { MainTank => 2.9f, RegenHealer => 1.2f, _ => 2f })),
            (RegenHealer, 4.2f), (CasterDps, 5f), (MainTank, 5.9f));

    // In at 4.0 and out at 6.4, a tenth before the tick; in again at 6.6 and out at 9.4.
    [Test]
    public void WhoeverIsOutAgainBeforeTheTickLosesDropsyAndLives()
    {
        var run = Raised((world, _) =>
        {
            foreach (var (at, spot) in new[] { (4f, West), (6.4f, Dry), (6.6f, South), (9.4f, Dry) }) Step(world, at, MeleeDpsA, spot);
            world.Events.Add(11f, () => { });
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(DropsyRows(run, "status_gain"), Is.EqualTo(new[] { 4f, 6.6f }).Within(TimelineRun.FrameLate));
        Assert.That(DropsyRows(run, "status_lose"), Is.EqualTo(new[] { 6.4f, 9.4f }).Within(TimelineRun.FrameLate));
    }

    // From one tornado's water straight into another's: Dropsy stays, and so does the tick.
    [Test]
    public void DropsyHoldsFromOneWaterStraightIntoAnother()
    {
        var run = Raised((world, _) =>
        {
            Step(world, 4f, MeleeDpsA, South);
            Step(world, 5f, MeleeDpsA, West);
            world.Events.Add(8f, () => { });
        });

        AssertDied(run, (MeleeDpsA, 6.5f));
        Assert.That(DropsyRows(run, "status_gain"), Has.Count.EqualTo(1));
        Assert.That(DropsyRows(run, "status_lose"), Is.EqualTo(new[] { 6.5f }).Within(TimelineRun.FrameLate));
    }

    // They rise on M1, whose Dropsy would tick at 3.5: the water does not hurt yet.
    [Test]
    public void NewWaterHurtsNobodyAtFirst()
    {
        var run = Raised((world, _) =>
        {
            Step(world, 0.5f, MeleeDpsA, West);
            world.Events.Add(8f, () => { });
        });

        Assert.That(DropsyRows(run, "status_gain"), Is.EqualTo(new[] { HurtsAt }).Within(2 * TimelineRun.FrameLate), "counted from the frame it rose in");
        AssertDied(run, (MeleeDpsA, 6.5f));
    }

    [Test]
    public void ATanksInvulnerabilityTakesItThroughATickAndTheNextWithoutItKills([ValueSource(typeof(P1StatusId), nameof(P1StatusId.Invulnerabilities))] ushort invulnerability)
    {
        var run = Raised((world, _) =>
        {
            Step(world, 4f, MainTank, West);
            world.Events.Add(5f, () => world.Party.Get(MainTank)!.AddStatus(invulnerability, 10f));
            world.Events.Add(20f, () => { });
        });

        AssertDied(run, (MainTank, 15.5f));
        Assert.That(DropsyRows(run, "status_gain"), Has.Count.EqualTo(1), "one stay, one Dropsy");
    }

    // M1 stands in the west one's water as they leave at 5.0 and stays there.
    [Test]
    public void TheWaterLeavingTakesItsDropsyWithIt()
    {
        var run = Raised((world, tornadoes) =>
        {
            Step(world, 4f, MeleeDpsA, West);
            world.Events.Add(5f, tornadoes.Leave);
            world.Events.Add(10f, () => { });
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(DropsyRows(run, "status_lose"), Is.EqualTo(new[] { 5f }).Within(TimelineRun.FrameLate));
    }

    // Three ticks fall in the first stay and one in the second.
    [Test]
    public void GodmodeHearsOfEachStayOnceHoweverLongItLasts()
    {
        const string died = " died: ";
        var run = Raised((world, _) =>
        {
            Step(world, 4f, MeleeDpsA, West);
            Step(world, 13f, MeleeDpsA, Dry);
            Step(world, 14f, MeleeDpsA, West);
            world.Events.Add(16f, () => { });
        }, godMode: true);

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(run.Chat.Where(line => line.Contains(died)).ToList(), Has.Count.EqualTo(2).And.All.Contains(TeaP1Tornadoes.StoodInThePuddle),
            () => string.Join(Environment.NewLine, run.Chat));
    }

    private static void Step(SimWorld world, float at, PartyRole role, Vector2 to)
        => world.Events.Add(at, () => TimelineRun.Place(world, role, to.X, to.Y));

    private static TimelineRunResult Raised(Action<SimWorld, TeaP1Tornadoes> schedule, IReadOnlyDictionary<PartyRole, float>? ticks = null, bool godMode = false)
    {
        TeaP1Tornadoes? tornadoes = null;
        return TimelineRun.Execute(world =>
        {
            tornadoes = new TeaP1Tornadoes(world) { DropsyTicks = ticks ?? PerRole.All.ToDictionary(role => role, _ => 0.5f) };
            world.Events.Add(0.1f, () => TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => Dry)));
            world.Events.Add(RaisedAt, () => tornadoes.Appear(new TeaP1TornadoLayout(TeaP1OpenQuarter.North)));
            schedule(world, tornadoes);
        }, new TimelineRunOptions { Phase = TeaZone.P1, GodMode = godMode, Tick = () => tornadoes?.Tick() });
    }

    private static void AssertDied(TimelineRunResult run, params (PartyRole Role, float At)[] expected)
    {
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.StatusId)), Is.EqualTo(expected.Select(e => (e.Role, (ushort?)P1StatusId.Dropsy))), run.ToString);
        Assert.That(run.Deaths.Select(death => death.Time), Is.EqualTo(expected.Select(e => e.At)).Within(TimelineRun.FrameLate), run.ToString);
    }

    private static IReadOnlyList<float> DropsyRows(TimelineRunResult run, string kind)
        => run.Rows.Where(row => row["kind"] == kind && row["id"] == Dropsy).Select(row => float.Parse(row["t"], CultureInfo.InvariantCulture)).ToList();
}
