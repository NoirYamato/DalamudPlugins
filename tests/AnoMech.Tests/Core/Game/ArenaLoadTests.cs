using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

// A run waits for its arena to be there, however long a slow disk takes over it, and no longer than it ever did on a fast one.
public class ArenaLoadTests
{
    private static int Frames(float seconds) => (int)(seconds / ScenarioRun.FrameSeconds);

    private static float SecondsToTheRun(PracticeRun run)
    {
        var frames = 0;
        run.Game.EnterAndStart(run.Params(), SessionMode.Local);
        run.Until(() =>
        {
            frames++;
            return run.Started.Count > 0;
        });
        return frames * ScenarioRun.FrameSeconds;
    }

    [TestCase(0f, 2f)]
    [TestCase(0.5f, 2f)]
    [TestCase(1.5f, 2.5f)]
    [TestCase(8f, 9f)]
    [TestCase(25f, 26f)]
    public void ARunStartsASecondAfterItsArenaIsThere(float load, float start)
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.Zone.LoadFrames = Frames(load);
        Assert.That(SecondsToTheRun(run), Is.EqualTo(start).Within(0.15f));
    }

    [Test]
    public void AZoneThatNeverSaysItLoadedIsPlayedAnyway()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.Zone.LoadFrames = int.MaxValue;
        Assert.That(SecondsToTheRun(run), Is.EqualTo(ArenaLoad.PatienceSeconds + 1f).Within(0.15f));
    }

    [Test]
    public void TheNextRunOfAStayStartsAtOnce()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.Zone.LoadFrames = Frames(5f);
        SecondsToTheRun(run);
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);
        run.Game.EnterAndStart(run.Params(), SessionMode.Local);
        run.For(0.1f);

        Assert.That(run.Started, Has.Count.EqualTo(2));
    }

    // The party stands in the arena while it loads, as it did.
    [Test]
    public void ThePartyIsSeatedAsTheZoneTakesPackets()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.Zone.LoadFrames = Frames(8f);
        run.Game.EnterAndStart(run.Params(), SessionMode.Local);
        run.For(1f);

        Assert.That(run.Started, Is.Empty);
        Assert.That(PerRole.All.Where(role => run.Game.World.Party.Get(role) is not null), Is.EqualTo(PerRole.All));
    }

    [Test]
    public void AZoneThatNeverTakesPacketsIsLeftAndTheStartSaysSoOnce()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.Zone.TakesPackets = false;
        List<string?> answers = [];
        run.Game.EnterAndStart(run.Params(), SessionMode.Local, answers.Add);
        run.For(30f);
        Assert.That(run.Game.Zone, Is.Not.Null, "a slow disk still loading");

        run.For(31f);
        Assert.That(run.Game.Zone, Is.Null);
        Assert.That(answers, Is.EqualTo(new[] { "the zone didn't finish loading" }));
    }

    [Test]
    public void AZoneLeftUnloadedAfterAStopSaysSoInChat()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.Zone.TakesPackets = false;
        run.Game.EnterAndStart(run.Params(), SessionMode.Local);
        run.For(1f);
        run.Game.Reset();
        run.For(60.5f);

        Assert.That(run.Game.Zone, Is.Null);
        Assert.That(run.Chat.Lines, Has.One.Contains("didn't finish loading"));
    }

    // A session's host hears of its stage, and a peer tells the host of its own, only then.
    [Test]
    public void AStageIsSetOnceItsArenaHasLoaded()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.Zone.LoadFrames = Frames(4f);
        List<string?> answers = [];
        run.Game.ZoneIn(run.Scenario.Phase.Zone, SessionMode.Host, _ => run.Game.PrepareRun(run.Params(), answers.Add));
        run.For(3f);
        Assert.That(answers, Is.Empty);

        run.For(1.5f);
        Assert.That(answers, Is.EqualTo(new string?[] { null }));
    }

    [Test]
    public void LeavingAnswersAStageStillWaiting()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.Zone.LoadFrames = Frames(4f);
        List<string?> answers = [];
        run.Game.ZoneIn(run.Scenario.Phase.Zone, SessionMode.Host, _ => run.Game.PrepareRun(run.Params(), answers.Add));
        run.For(1f);
        run.Game.Leave();
        run.For(5f);

        Assert.That(answers, Is.EqualTo(new[] { "left the zone before it finished loading" }));
    }
}
