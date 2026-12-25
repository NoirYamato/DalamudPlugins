using System.Reflection;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai.Ketuduke;
using AnoMech.Scenarios.Aai.Lala;
using AnoMech.Scenarios.Aai.Statice;
using AnoMech.Scenarios.Amr.Gorai;
using AnoMech.Scenarios.Amr.Moko;
using AnoMech.Scenarios.Amr.Shishio;
using AnoMech.Scenarios.Amt.Darya;
using AnoMech.Scenarios.Amt.Pari;
using AnoMech.Scenarios.Amt.Swordmaster;
using AnoMech.Scenarios.Ass.Gladiator;
using AnoMech.Scenarios.Ass.Silkie;
using AnoMech.Scenarios.Ass.ZelessGah;
using AnoMech.Scenarios.Dsr.IntermissionRewind;
using AnoMech.Scenarios.Dsr.P1TheVault;
using AnoMech.Scenarios.Dsr.P2KingThordan;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using AnoMech.Scenarios.Dsr.P4Eyes;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using AnoMech.Scenarios.Dsr.P7DragonKing;
using AnoMech.Scenarios.Fru.P1Fatebreaker;
using AnoMech.Scenarios.Fru.P2Usurper;
using AnoMech.Scenarios.Fru.P3Oracle;
using AnoMech.Scenarios.Fru.P4UsurperOracle;
using AnoMech.Scenarios.Fru.P5Pandora;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.P2Bjcc;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using AnoMech.Scenarios.Tfv;
using AnoMech.Scenarios.Top.P1Omega;
using AnoMech.Scenarios.Top.P2OmegaMF;
using AnoMech.Scenarios.Top.P3OmegaReconfigured;
using AnoMech.Scenarios.Top.P5RunDynamis;
using AnoMech.Scenarios.Top.P6Gauntlet;
using AnoMech.Scenarios.Ucob.P1Twintania;
using AnoMech.Scenarios.Ucob.P2Nael;
using AnoMech.Scenarios.Ucob.P3BahamutPrime;
using AnoMech.Scenarios.Ucob.P4TwintaniaNael;
using AnoMech.Scenarios.Ucob.P5GoldenBahamut;
using AnoMech.Scenarios.Umad.P1Kefka;
using AnoMech.Scenarios.Umad.P2ForsakenKefka;
using AnoMech.Scenarios.Umad.P3ExdeathChaos;
using AnoMech.Scenarios.Umad.P4KefkaSaysPhase;
using AnoMech.Scenarios.Umad.P5UltimaKefka;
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
        typeof(TopP1OmegaScenario),
        typeof(TopP2OmegaMFScenario),
        typeof(TopP3OmegaReconfiguredScenario),
        typeof(TopP5RunDynamisScenario),
        typeof(TopP6GauntletScenario),
        typeof(DsrP1TheVaultScenario),
        typeof(DsrP2KingThordanScenario),
        typeof(DsrP3NidhoggScenario),
        typeof(DsrP4EyesScenario),
        typeof(DsrRewindScenario),
        typeof(DsrP5KingThordanScenario),
        typeof(DsrP6NidhoggHraesvelgrScenario),
        typeof(DsrP7DragonKingScenario),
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
        typeof(UmadP1KefkaScenario),
        typeof(UmadP2ForsakenKefkaScenario),
        typeof(UmadP3ExdeathChaosScenario),
        typeof(UmadP4KefkaSaysPhaseScenario),
        typeof(UmadP5UltimaKefkaScenario),
        typeof(AssSilkieScenario),
        typeof(AssGladiatorScenario),
        typeof(AssZelessGahScenario),
        typeof(AmrShishioScenario),
        typeof(AmrGoraiScenario),
        typeof(AmrMokoScenario),
        typeof(AaiKetudukeScenario),
        typeof(AaiLalaScenario),
        typeof(AaiStaticeScenario),
        typeof(AmtDaryaScenario),
        typeof(AmtSwordmasterScenario),
        typeof(AmtPariScenario),
        typeof(TfvScenario),
    ];

    [Test]
    public void EveryWholePhaseOnTheMenuOffersStartFromAndNothingElseDoes()
    {
        var offering = ScenarioCatalog.Create().Scenarios.Where(scenario => StartFromOf(scenario) is not null).Select(scenario => scenario.GetType());

        Assert.That(offering, Is.EquivalentTo(WholePhases));
    }

    [Test]
    public void EveryWholePhaseOffersItsStartFromToTheCompactRow()
    {
        var offering = ScenarioCatalog.Create().Scenarios.OfType<IStartsFromAPart>().Select(scenario => scenario.GetType());

        Assert.That(offering, Is.EquivalentTo(WholePhases));
    }

    // The compact row's pick and the settings' row are one setting: the first part is no pick, as the row stores it.
    [TestCaseSource(nameof(WholePhases))]
    public void TheCompactRowsPickIsTheSettingsStartFrom(Type scenarioType)
    {
        var scenario = (IScenario)Activator.CreateInstance(scenarioType)!;
        var overrides = scenario.SettingsOverrides!;
        var parts = Enum.GetValues(PartType(overrides));
        var pick = ((IStartsFromAPart)scenario).StartFrom;

        Assert.Multiple(() =>
        {
            Assert.That(pick.Labels, Has.Length.EqualTo(parts.Length));
            Assert.That(pick.Index, Is.Zero);
            Assert.That(pick.Tip, Is.Not.Empty, "what a later start puts in place");
            for (var i = parts.Length - 1; i >= 0; i--)
            {
                pick.Index = i;
                Assert.That(pick.Index, Is.EqualTo(i));
                Assert.That(StartFromProperty(overrides)!.GetValue(overrides), Is.EqualTo(i == 0 ? null : parts.GetValue(i)));
            }
            StartFromProperty(overrides)!.SetValue(overrides, parts.GetValue(parts.Length - 1));
            Assert.That(pick.Index, Is.EqualTo(parts.Length - 1), "a part the settings' row picked");
        });
    }

    // Retry and Drill put a run's settings back but Start from, so that a roll can be played again from another part.
    [Test]
    public void ARunsSettingsPutBackKeepTheStartFromPickedSince()
    {
        var scenario = new UcobP5GoldenBahamutScenario();
        var overrides = (UcobP5GoldenBahamutStateOverrides)scenario.SettingsOverrides!;
        overrides.StartFrom = UcobP5GoldenBahamutPart.ThirdExaflare;
        overrides.ExaflareDodge = UcobP5ExaflareDodge.Middle;
        var played = ScenarioSettingsSync.Serialize(overrides)!;
        overrides.StartFrom = null;
        overrides.ExaflareDodge = UcobP5ExaflareDodge.Wall;

        StartFromSetting.PutBackKeepingThePick(scenario, overrides, played);

        Assert.Multiple(() =>
        {
            Assert.That(overrides.StartFrom, Is.Null);
            Assert.That(overrides.ExaflareDodge, Is.EqualTo(UcobP5ExaflareDodge.Middle));
        });
    }

    [TestCaseSource(nameof(LaterStarts))]
    public void ALaterStartClearsWithTheBotsAlone(Type scenarioType, string part)
    {
        var seeds = TestContext.Parameters.Get("StartFromSeeds", 2);
        var failures = Enumerable.Range(0, seeds)
            .Select(_ => ScenarioRun.Execute(scenarioType, 0, Random.Shared.Next(), new ScenarioRunOptions
            {
                Overrides = From(part),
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

    internal static IEnumerable<TestCaseData> LaterStarts()
        => from scenario in ScenarioCatalog.Create().Scenarios
           let property = StartFromOf(scenario)
           where property is not null
           from part in Enum.GetNames(Nullable.GetUnderlyingType(property.PropertyType)!).Skip(1)
           select new TestCaseData(scenario.GetType(), part).SetName($"{scenario.FullName()} from {part}");

    // ScenarioRunOptions.Overrides for a run from the part so named.
    internal static Action<object> From(string part)
        => overrides => StartFromProperty(overrides)!.SetValue(overrides, Enum.Parse(PartType(overrides), part));

    private static PropertyInfo? StartFromOf(IScenario scenario)
        => scenario.SettingsOverrides is { } overrides ? StartFromProperty(overrides) : null;

    private static PropertyInfo? StartFromProperty(object overrides)
        => overrides.GetType().GetProperty("StartFrom", BindingFlags.Instance | BindingFlags.Public) is { } property
           && Nullable.GetUnderlyingType(property.PropertyType) is { IsEnum: true }
            ? property
            : null;

    private static Type PartType(object overrides) => Nullable.GetUnderlyingType(StartFromProperty(overrides)!.PropertyType)!;
}
