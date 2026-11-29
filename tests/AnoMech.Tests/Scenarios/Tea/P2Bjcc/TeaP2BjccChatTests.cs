using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using Human = AnoMech.Tests.TeaP2BjccHuman;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// A run talks the player through nothing: from J Kick to both bosses' fall with nobody dead, it prints nothing in chat
// but the session's own start line, with bots alone or with the player's seat a human from the first frame.
public class TeaP2BjccChatTests
{
    private const int Seed = 17;

    // Both bosses fall 28.3 s into the Super Jump part.
    private static readonly float TheFallAt = new TeaP2BjccParts(Chakrams, SuperJump).Start(SuperJump) + 28.3f;

    [TestCase(null)]
    [TestCase(RegenHealer)]
    [TestCase(PhysRangedDps)]
    public void ARunWithNobodyDeadPrintsNothingInChat(PartyRole? human)
    {
        IReadOnlyList<string> chat = [];
        var run = human is { } seat
            ? Human.Play(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f), Seed, stage: new Stage { First = Chakrams, Last = SuperJump },
                probe: p => chat = p.Chat).Run
            : ScenarioRun.Execute(typeof(TeaP2BjccScenario), Human.LpduStrat, Seed, new ScenarioRunOptions { Probe = p => chat = p.Chat });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(TheFallAt), "played on to the fall");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }
}
