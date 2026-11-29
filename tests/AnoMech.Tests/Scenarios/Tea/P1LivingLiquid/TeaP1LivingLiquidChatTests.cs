using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P1LivingLiquid.TeaP1LivingLiquidPart;
using Human = AnoMech.Tests.TeaP1LivingLiquidHuman;
using Roll = AnoMech.Tests.TeaP1LivingLiquidLpduAiTests.Roll;
using Stage = AnoMech.Tests.TeaP1LivingLiquidStage;

namespace AnoMech.Tests;

// A run talks the player through nothing: from the pull to the Living Liquid's fall with nobody dead, it prints nothing
// in chat but the session's own start line, with bots alone or with the player's seat a human from the first frame. A
// human that holds a Jagd Doll, as a damage dealer does under the strat, is also told, once, that it is under a quarter
// of its health, the stand-in for a bar the client may not draw.
public class TeaP1LivingLiquidChatTests
{
    private const int Seed = 17;

    private static readonly string ItsDollIsReady = $"[{Plugin.DisplayName}] Your Jagd Doll is under a quarter of its health: feed it to a boss";

    // The Living Liquid falls 39.7 s into Cascade 2's part.
    private const float TheLiquidFallsAt = Stage.ProteanOne + Stage.CascadeTwo + 39.7f;

    [TestCase(null)]
    [TestCase(RegenHealer)]
    [TestCase(MeleeDpsA)]
    public void ARunWithNobodyDeadPrintsNothingInChat(PartyRole? human)
    {
        IReadOnlyList<string> chat = [];
        var run = human is { } seat
            ? Human.Play(new Roll { First = Pull }, new TeaP1LivingLiquidHumanPlay(seat, TeaP1HumanPace.Walking, 0f), Seed, probe: p => chat = p.Chat).Run
            : ScenarioRun.Execute(typeof(TeaP1LivingLiquidScenario), Human.LpduStrat, Seed, new ScenarioRunOptions { Probe = p => chat = p.Chat });

        string[] said = human is MeleeDpsA ? [ItsDollIsReady] : [];
        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(TheLiquidFallsAt), "played on to the Living Liquid's fall");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.EqualTo(said), () => string.Join(Environment.NewLine, chat));
    }
}
