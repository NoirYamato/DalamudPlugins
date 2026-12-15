using System.Reflection;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.P2Bjcc;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using AnoMech.Scenarios.Top.P6Gauntlet;
using AnoMech.Scenarios.Uwu.P4Ultima;

namespace AnoMech.Tests;

// Every scenario that plays a whole phase offers Start from, a public nullable part on its settings overrides, and a run
// from each later part clears with the bots alone, as a run from the start does (ScenarioCatalogTests' sunny day).
public class StartFromTests
{
    private static readonly Type[] WholePhases =
    [
        typeof(TopP6GauntletScenario),
        typeof(TeaP1LivingLiquidScenario),
        typeof(TeaP2BjccScenario),
        typeof(TeaP3AlexanderPrimeScenario),
        typeof(TeaP4PerfectAlexanderScenario),
        typeof(UwuP4UltimaScenario),
    ];

    [Test]
    public void EveryWholePhaseOnTheMenuOffersStartFromAndNothingElseDoes()
    {
        var offering = ScenarioCatalog.Create().Scenarios.Where(scenario => StartFromOf(scenario) is not null).Select(scenario => scenario.GetType());

        Assert.That(offering, Is.EquivalentTo(WholePhases));
    }

    [TestCaseSource(nameof(LaterStarts))]
    public void ALaterStartClearsWithTheBotsAlone(Type scenarioType, string part)
    {
        var seeds = TestContext.Parameters.Get("StartFromSeeds", 2);
        var failures = Enumerable.Range(0, seeds)
            .Select(_ => ScenarioRun.Execute(scenarioType, 0, Random.Shared.Next(), new ScenarioRunOptions
            {
                Overrides = overrides => StartFromProperty(overrides)!.SetValue(overrides, Enum.Parse(PartType(overrides), part)),
            }))
            .Where(run => !run.Passed)
            .ToList();

        Assert.That(failures, Is.Empty, () => $"{failures.Count}/{seeds} seeds failed:{Environment.NewLine}" + string.Join(Environment.NewLine,
            failures.Select(run => $"{run}{Environment.NewLine}  replay: {run.ReplayTestCase}")));
    }

    private static IEnumerable<TestCaseData> LaterStarts()
        => from scenario in ScenarioCatalog.Create().Scenarios
           let property = StartFromOf(scenario)
           where property is not null
           from part in Enum.GetNames(Nullable.GetUnderlyingType(property.PropertyType)!).Skip(1)
           select new TestCaseData(scenario.GetType(), part).SetName($"{scenario.FullName()} from {part}");

    private static PropertyInfo? StartFromOf(IScenario scenario)
        => scenario.SettingsOverrides is { } overrides ? StartFromProperty(overrides) : null;

    private static PropertyInfo? StartFromProperty(object overrides)
        => overrides.GetType().GetProperty("StartFrom", BindingFlags.Instance | BindingFlags.Public) is { } property
           && Nullable.GetUnderlyingType(property.PropertyType) is { IsEnum: true }
            ? property
            : null;

    private static Type PartType(object overrides) => Nullable.GetUnderlyingType(StartFromProperty(overrides)!.PropertyType)!;
}
