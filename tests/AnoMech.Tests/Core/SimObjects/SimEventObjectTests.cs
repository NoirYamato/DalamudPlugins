using System.Globalization;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

public class SimEventObjectTests
{
    private static bool Goes(Dictionary<string, string> row) => row["kind"] == "ac" && (row["id"] == "0x25F" || row["id"] == "0x6A" && row["p"] == "0x7");

    private static float At(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static readonly TestCaseData[] WaysToGo =
    [
        new TestCaseData((Action<SimEventObject>)(prop => prop.FadeAway())).SetName("{m}(it fades away)"),
        new TestCaseData((Action<SimEventObject>)(prop => prop.BurnOut())).SetName("{m}(it burns out)"),
    ];

    [TestCaseSource(nameof(WaysToGo))]
    public void OneThatGoesIsGoneASecondLater(Action<SimEventObject> goes)
    {
        var stands = new List<bool>();
        var run = TimelineRun.Execute(world =>
        {
            var prop = world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = 2007457 })!;
            world.Events.Add(1f, () => goes(prop));
            world.Events.Add(1.9f, () => stands.Add(prop.IsAlive));
            world.Events.Add(2.1f, () => stands.Add(prop.IsAlive));
        });

        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(run.Rows.Where(Goes).Select(At).Where(at => at > 0.5f), Has.Exactly(1).EqualTo(1f).Within(0.05f), "the room's own barrier opens at 0");
            Assert.That(stands, Is.EqualTo(new[] { true, false }));
        });
    }

    internal static IEnumerable<TestCaseData> FourPlayerFights()
        => ScenarioCatalog.Create().Scenarios.Where(scenario => scenario.Phase.Zone is BossRoom)
            .Select(scenario => new TestCaseData(scenario.GetType()).SetName($"{{m}}({scenario.FullName()})"));

    [TestCaseSource(nameof(FourPlayerFights))]
    public void NothingFadedIsLeftStandingInAFourPlayerFight(Type scenarioType)
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(scenarioType, 0, 1, new ScenarioRunOptions { Probe = p => rows = p.Fake.Timeline.Rows });

        var ends = At(rows[^1]);
        var left = rows.Where(row => Goes(row) && row["actor_name"].StartsWith("EObj") && At(row) < ends - 2f)
            .Where(faded => !rows.Any(row => row["kind"] == "despawn" && row["actor"] == faded["actor"] && At(row) >= At(faded) && At(row) <= At(faded) + 2f))
            .Select(faded => $"{faded["actor_name"]} faded at {faded["t"]} and stands on");

        Assert.That(left, Is.Empty);
    }
}
