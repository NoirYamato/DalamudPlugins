using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// A run talks the player through nothing: the Final Word part with nobody dead prints nothing in chat but the session's
// own start line, with the player's seat driven as a bot or a human from the first frame. Played on the stage until the
// part has its strat, which the strat's and the scripted human's cases replace.
public class TeaP4PerfectAlexanderChatTests
{
    private const int Seed = 17;
    private const float TheTimelineEnds = 57.6f;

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
}
