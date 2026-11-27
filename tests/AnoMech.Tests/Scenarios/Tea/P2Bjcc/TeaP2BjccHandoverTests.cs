using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;

namespace AnoMech.Tests;

// The catalog's sunny day plays the default start, the Chakrams part, which a run from it plays alone while Missile
// Command isn't built: every later start Start from offers plays here with bots alone, the player's seat by the seed.
public class TeaP2BjccHandoverTests
{
    [Test]
    public void EveryLaterStartClearsWithBotsAlone([Values(TeaP2BjccPart.SuperJump)] TeaP2BjccPart part, [Range(1, 10)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            Overrides = o => ((TeaP2BjccStateOverrides)o).StartFrom = part,
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(TeaP2BjccParts.Built, Does.Contain(part), "a part Start from offers");
    }
}
