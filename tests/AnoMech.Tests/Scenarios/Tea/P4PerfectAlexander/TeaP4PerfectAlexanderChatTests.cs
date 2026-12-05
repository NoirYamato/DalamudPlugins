using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// A run talks the player through nothing: a run with nobody dead prints nothing in chat but the session's
// own start line, with the player's seat driven as a bot or a human from the first frame: on the stage, and beside the
// strat's bots as the scripted human.
public class TeaP4PerfectAlexanderChatTests
{
    private const int Seed = 17;
    private const float TheTimelineEnds = 58.84f;

    [TestCase(null)]
    [TestCase(MainTank)]
    [TestCase(RegenHealer)]
    [TestCase(MeleeDpsA)]
    public void ARunWithNobodyDeadPrintsNothingInChat(PartyRole? human)
    {
        IReadOnlyList<string> chat = [];
        var stage = human is null ? new Stage { Seed = Seed } : new Stage { Seed = Seed, HumanUntil = 60f };
        var run = stage.Run(human ?? MainTank, probe: p => chat = p.Chat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(TheTimelineEnds), "played on to the part's end");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }

    // Fate Calibration alpha on the stage with bots alone, from its own start and on from the Final Word part.
    [TestCase(Alpha, 74.96f)]
    [TestCase(FinalWord, 58.84f + 74.96f)]
    public void AnAlphaRunWithNobodyDeadPrintsNothingInChat(TeaP4PerfectAlexanderPart first, float theTimelineEnds)
    {
        IReadOnlyList<string> chat = [];
        var run = new Stage { Seed = Seed, First = first, Last = Alpha }.Run(MainTank, probe: p => chat = p.Chat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(theTimelineEnds), "played on to the part's end");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }

    [Test]
    public void ARunOfTheStratWithNobodyDeadPrintsNothingInChat()
    {
        IReadOnlyList<string> chat = [];
        var run = TeaP4PerfectAlexanderFinalWordLpduAiTests.Play(new Stage(), MainTank, Seed, p => chat = p.Chat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(TheTimelineEnds), "played on to the part's end");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }

    [TestCase(MainTank)]
    [TestCase(RegenHealer)]
    [TestCase(MeleeDpsA)]
    public void ARunOfTheStratBesideAHumanWithNobodyDeadPrintsNothingInChat(PartyRole seat)
    {
        IReadOnlyList<string> chat = [];
        var (run, _) = TeaP4PerfectAlexanderHuman.Play(new TeaP4PerfectAlexanderHumanPlay(seat, TeaP4HumanPace.Walk, 0f), Seed, probe: p => chat = p.Chat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(TheTimelineEnds), "played on to the part's end");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }

    // Through alpha, from its own start and on from the Final Word part: the off tank Provokes for itself, and a tank
    // presses its own cooldown.
    [TestCase(OffTank, Alpha, 74.96f)]
    [TestCase(MainTank, Alpha, 74.96f)]
    [TestCase(MeleeDpsA, Alpha, 74.96f)]
    [TestCase(RegenHealer, FinalWord, 58.84f + 74.96f)]
    public void ARunOfTheStratThroughAlphaBesideAHumanWithNobodyDeadPrintsNothingInChat(PartyRole seat, TeaP4PerfectAlexanderPart first, float theTimelineEnds)
    {
        IReadOnlyList<string> chat = [];
        var (run, _) = TeaP4PerfectAlexanderHuman.Play(new TeaP4PerfectAlexanderHumanPlay(seat, TeaP4HumanPace.Walk, 0f), Seed, probe: p => chat = p.Chat,
            first: first, last: Alpha);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(theTimelineEnds), "played on to the part's end");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }

    // Through beta, from its own start and on from the Final Word part.
    [TestCase(OffTank, Beta, 75.0f)]
    [TestCase(RegenHealer, Beta, 75.0f)]
    [TestCase(MeleeDpsB, Beta, 75.0f)]
    [TestCase(CasterDps, FinalWord, 58.84f + 74.96f + 75.0f)]
    public void ARunOfTheStratThroughBetaBesideAHumanWithNobodyDeadPrintsNothingInChat(PartyRole seat, TeaP4PerfectAlexanderPart first, float theTimelineEnds)
    {
        IReadOnlyList<string> chat = [];
        var (run, _) = TeaP4PerfectAlexanderHuman.Play(new TeaP4PerfectAlexanderHumanPlay(seat, TeaP4HumanPace.Walk, 0f), Seed, probe: p => chat = p.Chat,
            first: first, last: Beta);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(theTimelineEnds), "played on to the part's end");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }
}
