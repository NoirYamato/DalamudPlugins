using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ucob.P1Twintania;
using AnoMech.Scenarios.Ucob.P2Nael;
using AnoMech.Scenarios.Ucob.P3BahamutPrime;
using AnoMech.Scenarios.Ucob.P4TwintaniaNael;
using AnoMech.Scenarios.Ucob.P5GoldenBahamut;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Tests;

// A hidden caster spawned from a boss's own row (Nael Geminus, Twintania in Tenstrike) is drawn with that boss's model
// unless it takes the helper's: a second Nael stood on Bahamut through P3.
public class UcobUnseenCastersTests
{
    [TestCase(typeof(UcobP1TwintaniaScenario))]
    [TestCase(typeof(UcobP2NaelScenario))]
    [TestCase(typeof(UcobP3BahamutPrimeScenario))]
    [TestCase(typeof(UcobP4TwintaniaNaelScenario))]
    [TestCase(typeof(UcobP5GoldenBahamutScenario))]
    public void EveryHiddenCasterHasTheHelpersModel(Type scenario)
    {
        var drawn = new HashSet<(uint BNpcBaseId, uint ModelCharaId)>();
        var hidden = 0;
        var run = ScenarioRun.Execute(scenario, 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                foreach (var enemy in p.World.Children.OfType<SimEnemy>())
                {
                    var config = enemy.SpawnConfig;
                    if (config.Visibility != SpawnVisibility.InvisibleHelper) continue;
                    hidden++;
                    if (config.BNpcBaseId != BNpcBaseId.Helper && config.ModelCharaId != ModelCharaId.Unseen)
                        drawn.Add((config.BNpcBaseId, config.ModelCharaId));
                }
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(hidden, Is.GreaterThan(0), "no hidden caster was seen");
        Assert.That(drawn, Is.Empty, "hidden casters with a model of their own (base id, model override)");
    }
}
