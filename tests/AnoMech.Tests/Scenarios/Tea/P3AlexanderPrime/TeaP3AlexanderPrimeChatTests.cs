using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;

namespace AnoMech.Tests;

// A run talks the player through nothing: a run with nobody dead prints nothing in chat but the session's own start
// line, on the stage and beside the strat's bots, with the player's seat driven as a bot, from the start and from a start at
// Wormhole or at Judgment, each on to the last blow.
public class TeaP3AlexanderPrimeChatTests
{
    private const int Seed = 17;

    [TestCase(Stasis, Stasis, 49.0f)]
    [TestCase(Inception, Inception, 92.42f)]
    [TestCase(Stasis, Inception, 42.03f + 92.42f)]
    [TestCase(Judgment, Judgment, 119.81f)]
    public void ARunWithNobodyDeadPrintsNothingInChat(TeaP3AlexanderPrimePart first, TeaP3AlexanderPrimePart last, float theTimelineEnds)
    {
        IReadOnlyList<string> chat = [];
        var run = new Stage { Seed = Seed, First = first, Last = last }.Run(MainTank, probe: p => chat = p.Chat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(theTimelineEnds), "played on to the part's end");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }

    [TestCase(MainTank, Stasis)]
    [TestCase(OffTank, Stasis)]
    [TestCase(RegenHealer, Stasis)]
    [TestCase(MeleeDpsA, Stasis)]
    [TestCase(CasterDps, Stasis)]
    [TestCase(ShieldHealer, Wormhole)]
    [TestCase(PhysRangedDps, Wormhole)]
    [TestCase(OffTank, Judgment)]
    [TestCase(MeleeDpsB, Judgment)]
    public void ARunOfTheStratWithNobodyDeadPrintsNothingInChat(PartyRole player, TeaP3AlexanderPrimePart first)
    {
        IReadOnlyList<string> chat = [];
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), 0, Seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((TeaP3AlexanderPrimeStateOverrides)o).Parts = first == Stasis ? null : (first, Judgment),
            Probe = p => chat = p.Chat,
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(new TeaP3AlexanderPrimeParts(first, Judgment).Start(Judgment) + 119.81f), "played on to the last blow");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }
}
