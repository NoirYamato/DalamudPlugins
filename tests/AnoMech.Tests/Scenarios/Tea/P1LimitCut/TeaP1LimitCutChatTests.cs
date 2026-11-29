using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tea.P1LimitCut;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// A run talks the player through nothing: from the numbers to J Kick with nobody dead, it prints nothing in chat but the
// session's own start line, with bots alone or with the player's seat a human number 1 from the first frame, the number
// Cruise Chaser gives the least time.
public class TeaP1LimitCutChatTests
{
    private const int Seed = 17;
    private const float JKickAt = 34.05f;

    [TestCase(null)]
    [TestCase(MeleeDpsA)]
    public void ARunWithNobodyDeadPrintsNothingInChat(PartyRole? humanNumberOne)
    {
        IReadOnlyList<string> chat = [];
        var problems = new List<string>();
        ScenarioRun run;
        if (humanNumberOne is { } seat)
            problems.AddRange(TeaP1LimitCutLpduHumanTests.PlayTheStrat(seat, number: 1, Seed, p => chat = p.Chat, out run));
        else
            run = ScenarioRun.Execute(typeof(TeaP1LimitCutScenario), TeaP1LimitCutLpduAiTests.LpduStrat, Seed, new ScenarioRunOptions { Probe = p => chat = p.Chat });

        Assert.That(run.Passed, run.ToString);
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems));
        Assert.That(run.Elapsed, Is.GreaterThan(JKickAt), "played on past J Kick");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }
}
