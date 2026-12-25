using AnoMech.Scenarios;

namespace AnoMech.Tests;

// The client has a spawned actor only some frames after its spawn packet and drops what is sent to it before: a head marker, a tether, a
// cast's bar or an animation given on the frame it spawns never shows. Where it stands goes out again once it is there. Neither an
// instant cast of its own nor what is sent to another about it, such as a tether that ends on it, is looked at.
public class SentBeforeItLandsTests
{
    [TestCaseSource(typeof(SimEventObjectTests), nameof(SimEventObjectTests.FourPlayerFights))]
    public void NothingIsLostInAFourPlayerFight(Type scenarioType)
        => Assert.That(Lost(scenarioType, null), Is.Empty);

    [TestCaseSource(nameof(FourPlayerFightsLaterStarts))]
    public void NothingIsLostInALaterStart(Type scenarioType, string part)
        => Assert.That(Lost(scenarioType, StartFromTests.From(part)), Is.Empty);

    private static IEnumerable<TestCaseData> FourPlayerFightsLaterStarts()
    {
        var fights = SimEventObjectTests.FourPlayerFights().Select(fight => fight.Arguments[0]).ToHashSet();
        return StartFromTests.LaterStarts().Where(start => fights.Contains(start.Arguments[0]));
    }

    private static List<string> Lost(Type scenarioType, Action<object>? overrides)
    {
        List<string> lost = [];
        var run = ScenarioRun.Execute(scenarioType, 0, 1, new ScenarioRunOptions
        {
            SpawnFrames = (2, 6),
            WriteArtifactsOnFailure = false,
            Overrides = overrides,
            Probe = p =>
            {
                foreach (var sent in p.Fake.BattleCharas.TakeDropped())
                    if (!sent.StartsWith("move") && !sent.StartsWith("set_pos")) lost.Add($"at {p.Time:F2} {sent}");
            },
        });
        Assert.That(run.Failure, Is.Null);
        return lost;
    }
}
