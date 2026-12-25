using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ass;
using AnoMech.Scenarios.Dsr;

namespace AnoMech.Tests;

public class ScenarioCatalogTests
{
    internal static IEnumerable<TestCaseData> ScenarioStrats()
        => from scenario in ScenarioCatalog.Create().Scenarios
           from strat in scenario.AiStrats.Select((ai, index) => (ai, index))
           select new TestCaseData(scenario.GetType(), strat.index)
               .SetName($"{scenario.FullName()} [{strat.ai.Name}]");

    [TestCaseSource(nameof(ScenarioStrats))]
    public void SunnyDay(Type scenarioType, int strat)
    {
        var seeds = TestContext.Parameters.Get("SunnySeeds", 1);
        var failures = Enumerable.Range(0, seeds)
            .Select(_ => ScenarioRun.Execute(scenarioType, strat, Random.Shared.Next()))
            .Where(run => !run.Passed)
            .ToList();

        Assert.That(failures, Is.Empty, () => $"{failures.Count}/{seeds} seeds failed:{Environment.NewLine}" + string.Join(Environment.NewLine,
            failures.Select(run => $"{run}{Environment.NewLine}  replay: {run.ReplayTestCase}")));
    }

    [Test]
    public void TheMenuListsDragonsongsRepriseInTheFightsOrder()
    {
        var catalog = ScenarioCatalog.Create();
        var phases = catalog.PhasesOf(DsrZone.Instance).SelectMany(catalog.ScenariosOf).Select(scenario => scenario.Phase);
        Assert.That(phases, Is.EqualTo(new[] { DsrZone.P1, DsrZone.P2, DsrZone.P3, DsrZone.P4, DsrZone.Intermission, DsrZone.P5, DsrZone.P6, DsrZone.P7 }));
    }

    // The menu's headings: the ultimates, then the criterion dungeons, then the Quantum fights, each duty once.
    [Test]
    public void TheMenuGroupsEveryDutyUnderItsKind()
    {
        var catalog = ScenarioCatalog.Create();
        Assert.Multiple(() =>
        {
            Assert.That(catalog.Duties.Select(duty => duty.Kind), Is.Ordered);
            Assert.That(catalog.Duties.Where(duty => duty.Kind != ZoneKind.Ultimate).Select(duty => (duty.Kind, duty.Name)), Is.EqualTo(new[]
            {
                (ZoneKind.Criterion, "Another Sil'dihn Subterrane"),
                (ZoneKind.Criterion, "Another Mount Rokkon"),
                (ZoneKind.Criterion, "Another Aloalo Island"),
                (ZoneKind.Criterion, "Another Merchant's Tale"),
                (ZoneKind.Quantum, "The Final Verse (Quantum)"),
            }));
            Assert.That(catalog.Duties.SelectMany(catalog.ScenariosOf), Is.EqualTo(catalog.Scenarios.OrderBy(scenario => scenario.Phase.Zone.Kind)));
            Assert.That(catalog.Scenarios.Select(scenario => scenario.FullName()), Is.Unique);
        });
    }

    // Two rooms of one dungeon share its heading.
    [Test]
    public void ADungeonsRoomsShareItsHeading()
    {
        var other = new BossRoom
        {
            Name = AssZone.ZelessGahsRoom.Name, Room = "Another room", TerritoryId = 1, Origin = default, Arena = new CircleArena(20f), Helpers = 1,
            MapEffectSlots = 0, WaymarkPresets = [new WaymarkLayout("None", [])],
        };
        IScenario first = new TimelineScenario(new Phase(AssZone.ZelessGahsRoom, "", null, 0), _ => { });
        IScenario second = new TimelineScenario(new Phase(other, "", null, 0), _ => { });

        var catalog = new ScenarioCatalog([first, second]);

        Assert.That(catalog.Duties.Single().Rooms, Is.EqualTo(new[] { AssZone.ZelessGahsRoom, other }));
        Assert.That(catalog.ScenariosOf(catalog.DutyOf(second)), Is.EqualTo(new[] { first, second }));
    }

    // Paste the replay line of a failing seed here to debug it.
    [Explicit]
    [TestCase(typeof(global::AnoMech.Scenarios.Umad.P3BlackHole.UmadP3BlackHoleScenario), 0, 285776436)]
    public void Replay(Type scenarioType, int strat, int seed)
    {
        var run = ScenarioRun.Execute(scenarioType, strat, seed, new ScenarioRunOptions { AlwaysWriteArtifacts = true });
        Assert.That(run.Passed, run.ToString);
    }

    // Replay driven by run parameters (Scenario = type full name, Strat, Seed, optional StopAt);
    // ScenarioRun.ReplayCommand prints the invocation.
    [Explicit]
    [Test]
    public void ReplayFromParameters()
    {
        var name = TestContext.Parameters.Get("Scenario");
        var scenarioType = name is null ? null : typeof(Game).Assembly.GetType(name);
        Assert.That(scenarioType, Is.Not.Null, $"Scenario parameter '{name}' is not a scenario type's full name.");
        var stopAt = TestContext.Parameters.Get("StopAt") is { } text ? float.Parse(text, System.Globalization.CultureInfo.InvariantCulture) : (float?)null;
        var run = ScenarioRun.Execute(scenarioType!, TestContext.Parameters.Get("Strat", 0), TestContext.Parameters.Get("Seed", 0),
            new ScenarioRunOptions { AlwaysWriteArtifacts = true, StopAt = stopAt });
        Assert.That(run.Passed, run.ToString);
    }
}
