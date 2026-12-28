using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ucob;

namespace AnoMech.Tests;

// A Start from the inn zones in first and waits for the arena; what the player presses meanwhile comes before it.
public class FirstStartTests
{
    // Past every wait of a zone that loads at once, and short of the stand-in's own end.
    private const float WellPast = 2.5f;

    private static PracticeRun InTheInn() => new(world => world.Events.Add(60f, () => { }));

    private static int Frames(float seconds) => (int)(seconds / ScenarioRun.FrameSeconds);

    private static void EnterAndStart(PracticeRun run, RunScenarioParams p, List<string?>? answers = null)
        => run.Game.EnterAndStart(p, SessionMode.Local, answers is null ? null : answers.Add);

    [Test]
    public void OnePressStartsOneRun()
    {
        using var run = InTheInn();
        List<string?> answers = [];
        EnterAndStart(run, run.Params(), answers);
        run.For(2f * WellPast);

        Assert.That(run.Started, Has.Count.EqualTo(1));
        Assert.That(answers, Is.EqualTo(new string?[] { null }));
    }

    [Test]
    public void StopCallsOffTheStartAndStaysInTheArena()
    {
        using var run = InTheInn();
        EnterAndStart(run, run.Params());
        run.For(1f);
        run.Game.Reset();
        run.For(2f * WellPast);

        Assert.That(run.Started, Is.Empty);
        Assert.That(run.Game.Zone, Is.SameAs(run.Scenario.Phase.Zone));
    }

    // The zone itself is still coming up, and the party with it.
    [Test]
    public void AStopBeforeTheZoneIsUpStillSeatsTheParty()
    {
        using var run = InTheInn();
        run.Fake.Zone.TakesPackets = false;
        EnterAndStart(run, run.Params());
        run.For(1f);
        run.Game.Reset();
        run.Fake.Zone.TakesPackets = true;
        run.For(2f * WellPast);

        Assert.That(run.Started, Is.Empty);
        Assert.That(PerRole.All.Where(role => run.Game.World.Party.Get(role) is not null), Is.EqualTo(PerRole.All));
    }

    [Test]
    public void AStartAfterAStopPlays()
    {
        using var run = InTheInn();
        EnterAndStart(run, run.Params(seed: 1));
        run.For(1f);
        run.Game.Reset();
        EnterAndStart(run, run.Params(seed: 2));
        run.For(2f * WellPast);

        Assert.That(run.Started.Select(r => r.Seed), Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void ALaterStartTakesTheWaitingOnesPlace()
    {
        using var run = InTheInn();
        EnterAndStart(run, run.Params(PartyRole.MainTank, seed: 1));
        run.For(1f);
        EnterAndStart(run, run.Params(PartyRole.OffTank, seed: 2));
        run.For(2f * WellPast);

        Assert.That(run.Started.Select(r => (r.Seed, r.Seat)), Is.EqualTo(new[] { (2, PartyRole.OffTank) }));
        Assert.That(run.Game.Events.Elapsed, Is.GreaterThan(WellPast), "never started over");
    }

    [Test]
    public void LeaveCallsOffTheStartForTheNextStayToo()
    {
        using var run = InTheInn();
        EnterAndStart(run, run.Params());
        run.For(1f);
        run.Game.Leave();
        run.Game.ZoneIn(run.Scenario.Phase.Zone, SessionMode.Local);
        run.For(2f * WellPast);

        Assert.That(run.Started, Is.Empty);
        Assert.That(run.Game.Zone, Is.SameAs(run.Scenario.Phase.Zone));
    }

    // Stopped or replaced, the arena is as far from loaded as it was.
    [Test]
    public void AStartAfterAStopStillWaitsForTheArena()
    {
        using var run = InTheInn();
        run.Fake.Zone.LoadFrames = Frames(6f);
        EnterAndStart(run, run.Params(seed: 1));
        run.For(1f);
        run.Game.Reset();
        EnterAndStart(run, run.Params(seed: 2));
        run.For(4f);
        Assert.That(run.Started, Is.Empty);

        run.For(3f);
        Assert.That(run.Started.Select(r => r.Seed), Is.EqualTo(new[] { 2 }));
    }

    // Another fight's Start is refused from this arena, so it takes nobody's place.
    [Test]
    public void AStartRefusedForItsZoneLeavesTheWaitingOne()
    {
        using var run = InTheInn();
        EnterAndStart(run, run.Params());
        run.For(1f);
        List<string?> answers = [];
        var elsewhere = new TimelineScenario(UcobZone.P1, PracticeRun.Clean);
        EnterAndStart(run, new RunScenarioParams(elsewhere, new LocalPartyProvider(), null, 0), answers);
        run.For(WellPast);

        Assert.That(run.Started, Has.Count.EqualTo(1));
        Assert.That(run.Game.ActiveScenario, Is.SameAs(run.Scenario));
        Assert.That(answers, Has.Count.EqualTo(1).And.All.Contain("already in"));
    }
}
