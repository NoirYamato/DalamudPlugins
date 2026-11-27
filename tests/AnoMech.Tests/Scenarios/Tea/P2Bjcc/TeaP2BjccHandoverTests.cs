using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;

namespace AnoMech.Tests;

// The catalog's sunny day and its pause sweep play the default start, the Chakrams part, which a run from it plays alone
// while Missile Command isn't built: every later start Start from offers plays here with bots alone, the player's seat by
// the seed, and again through pauses as the sweep makes them.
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

    // As GamePauseTests' sweep pauses a catalog run: a long pause early on, then a short one every 5 s from where the seed
    // picks; and a short one in each of the Super Jump part's holds and looks: the punch's decision and hold, Super Jump's
    // bar, the landing's looks and the ray's turn.
    [Test]
    public void EveryLaterStartClearsWithBotsAloneThroughPauses([Values(TeaP2BjccPart.SuperJump)] TeaP2BjccPart part, [Range(1, 5)] int seed)
    {
        var offset = 0.5f + 4.5f * (float)new Random(seed).NextDouble();
        var pauses = Enumerable.Range(0, 7).Select(i => offset + 5f * i).Concat([12.7f, 14f, 17f, 20.45f, 22.55f]).ToList();
        var paused = 0;
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            Overrides = o => ((TeaP2BjccStateOverrides)o).StartFrom = part,
            Probe = p =>
            {
                p.PauseFor(offset / 2f, 600);
                foreach (var at in pauses) p.PauseFor(at, 30);
                if (p.Game.UserPaused) paused++;
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(paused, Is.GreaterThanOrEqualTo(600), "frames paused");
    }
}
