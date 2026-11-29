using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.Top.P6Gauntlet;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// A run talks the player through nothing, its limit breaks included: the Magic Number part played to Alpha Omega's fall
// with nobody dead prints nothing in chat but the session's own start line, with bots alone or with the player's seat a
// human from the first frame pressing its own duties, the main tank's Magic Number 1 or the enrage holder's.
public class TopP6GauntletChatTests
{
    private const int Seed = 17;

    // Multiplayer fixtures leave their hosting session installed, which would make every seat real here too.
    private MultiplayerManager? leftInstalled;

    [SetUp]
    public void Solo()
    {
        leftInstalled = Plugin.Multiplayer;
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
    }

    [TearDown]
    public void PutBackWhatWasInstalled() => DalamudServices.Install(nameof(Plugin.Multiplayer), leftInstalled!);

    [TestCase(null)]
    [TestCase(MainTank)]
    [TestCase(MeleeDpsA)]
    public void ARunWithNobodyDeadPrintsNothingInChat(PartyRole? human)
    {
        IReadOnlyList<string> chat = [];
        var alphaOmegaFell = false;
        Action<ScenarioProbe> watch = p =>
        {
            chat = p.Chat;
            alphaOmegaFell |= TopP6GauntletRun.Scenario(p).AlphaOmega?.Enemy is { Dead: true };
        };
        var run = human is { } seat
            ? TopP6GauntletMagicNumberLpduHumanTests.PlayTheStrat(seat, watch)
            : ScenarioRun.Execute(typeof(TopP6GauntletScenario), 0, Seed, new ScenarioRunOptions
            {
                Overrides = o => ((TopP6GauntletStateOverrides)o).StartFrom = TopP6GauntletPart.MagicNumber,
                Probe = watch,
            });

        Assert.That(run.Passed, run.ToString);
        Assert.That(alphaOmegaFell, Is.True, "played on to Alpha Omega's fall");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }
}
