using System.Reflection;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using AnoMech.Scenarios.Fru.P1Fatebreaker;
using AnoMech.Scenarios.Fru.P2Usurper;
using AnoMech.Scenarios.Fru.P3Oracle;
using AnoMech.Scenarios.Fru.P4UsurperOracle;
using AnoMech.Scenarios.Fru.P5Pandora;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.P2Bjcc;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using AnoMech.Scenarios.Top.P6Gauntlet;
using AnoMech.Scenarios.Ucob.P1Twintania;
using AnoMech.Scenarios.Ucob.P2Nael;
using AnoMech.Scenarios.Ucob.P3BahamutPrime;
using AnoMech.Scenarios.Ucob.P4TwintaniaNael;
using AnoMech.Scenarios.Ucob.P5GoldenBahamut;
using AnoMech.Scenarios.Uwu.P1Garuda;
using AnoMech.Scenarios.Uwu.P2Ifrit;
using AnoMech.Scenarios.Uwu.P3Titan;
using AnoMech.Scenarios.Uwu.P4Ultima;

namespace AnoMech.Tests;

// Every scenario that plays a whole phase offers Start from, a public nullable part on its settings overrides, and a run
// from each later part clears with the bots alone, as a run from the start does (ScenarioCatalogTests' sunny day).
public class StartFromTests
{
    private static readonly Type[] WholePhases =
    [
        typeof(TopP6GauntletScenario),
        typeof(DsrP3NidhoggScenario),
        typeof(TeaP1LivingLiquidScenario),
        typeof(TeaP2BjccScenario),
        typeof(TeaP3AlexanderPrimeScenario),
        typeof(TeaP4PerfectAlexanderScenario),
        typeof(UwuP1GarudaScenario),
        typeof(UwuP2IfritScenario),
        typeof(UwuP3TitanScenario),
        typeof(UwuP4UltimaScenario),
        typeof(UcobP1TwintaniaScenario),
        typeof(UcobP2NaelScenario),
        typeof(UcobP3BahamutPrimeScenario),
        typeof(UcobP4TwintaniaNaelScenario),
        typeof(UcobP5GoldenBahamutScenario),
        typeof(FruP1FatebreakerScenario),
        typeof(FruP2UsurperScenario),
        typeof(FruP3OracleScenario),
        typeof(FruP4UsurperOracleScenario),
        typeof(FruP5PandoraScenario),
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

    [TestCaseSource(nameof(LaterStarts))]
    public void ALaterStartTravelsToPeers(Type scenarioType, string part)
    {
        var sent = ((IScenario)Activator.CreateInstance(scenarioType)!).SettingsOverrides!;
        var value = Enum.Parse(PartType(sent), part);
        StartFromProperty(sent)!.SetValue(sent, value);
        var peer = ((IScenario)Activator.CreateInstance(scenarioType)!).SettingsOverrides!;

        Assert.Multiple(() =>
        {
            Assert.That(ScenarioSettingsSync.Apply(peer, ScenarioSettingsSync.Serialize(sent)!), Is.True);
            Assert.That(StartFromProperty(peer)!.GetValue(peer), Is.EqualTo(value));
        });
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
