using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P1Garuda;
using NUnit.Framework;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Tests;

public class UwuP1GarudaLpduAiTests
{
    private const int Lpdu = 0;

    // Woken by the fourth charge before her woken moves, she falls and H1 walks into her light; MT, H1, H2 and R1 keep a
    // Thermal Low each.
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void WakesGarudaAndEndsWithItsThermalLowsAndLight(int seed)
    {
        var wokenAt = (float?)null;
        var stacksAtTheEnd = new Dictionary<PartyRole, int>();
        PartyRole? lightOn = null;
        var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Lpdu, seed, new ScenarioRunOptions
        {
            Probe = p =>
            {
                var garuda = p.World.Children.OfType<SimEnemy>().FirstOrDefault(enemy => enemy.BNpcBaseId == BNpcBaseId.Garuda);
                if (wokenAt is null && garuda?.HasStatus(StatusId.Woken) == true) wokenAt = p.Time;
                if (p.Crossed(171.9f))
                    foreach (var role in PerRole.All)
                        stacksAtTheEnd[role] = p.Member(role)?.FindStatus(StatusId.ThermalLow)?.Stacks ?? 0;
                foreach (var role in PerRole.All)
                    if (lightOn is null && p.Member(role)?.HasStatus(StatusId.BeyondLimits) == true) lightOn = role;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(run.Elapsed, Is.GreaterThan(170f), run.ToString());
        Assert.That(wokenAt, Is.Not.Null.And.LessThan(137f));
        Assert.That(lightOn, Is.EqualTo(PartyRole.RegenHealer));
        Assert.That(stacksAtTheEnd.Where(pair => pair.Value > 0).Select(pair => pair.Key),
            Is.EquivalentTo(new[] { PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.PhysRangedDps }));
    }

    [TestCase(UwuP1SisterPair.NorthEast)]
    [TestCase(UwuP1SisterPair.NorthSouth)]
    [TestCase(UwuP1SisterPair.NorthWest)]
    [TestCase(UwuP1SisterPair.EastSouth)]
    [TestCase(UwuP1SisterPair.EastWest)]
    [TestCase(UwuP1SisterPair.SouthWest)]
    public void TheTanksMeetEitherSistersSongsFromEveryPairOfCardinals(UwuP1SisterPair pair)
    {
        foreach (var seed in new[] { 11, 12, 13 })
        {
            var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Lpdu, seed, new ScenarioRunOptions
            {
                Overrides = o => ((UwuP1GarudaStateOverrides)o).Sisters = pair,
            });
            Assert.That(run.Passed, Is.True, run.ToString());
        }
    }

    [TestCase(UwuP1Melee.M2, UwuP1Healer.H2)]
    [TestCase(UwuP1Melee.M1, UwuP1Healer.H2)]
    public void ClearsWithTheOtherMeleeCleansingFirstAndTheOtherHealerTakingTheLight(UwuP1Melee first, UwuP1Healer light)
    {
        PartyRole? lightOn = null;
        var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Lpdu, 21, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (UwuP1GarudaStateOverrides)o;
                overrides.CleansesFirst = first;
                overrides.TakesTheLight = light;
            },
            Probe = p =>
            {
                foreach (var role in PerRole.All)
                    if (lightOn is null && p.Member(role)?.HasStatus(StatusId.BeyondLimits) == true) lightOn = role;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(lightOn, Is.EqualTo(light == UwuP1Healer.H1 ? PartyRole.RegenHealer : PartyRole.ShieldHealer));
    }

    [TestCase(UwuP1Healer.H1)]
    [TestCase(UwuP1Healer.H2)]
    public void TheOpeningSongGoesToTheHealerASettingNames(UwuP1Healer healer)
    {
        var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), Lpdu, 5, new ScenarioRunOptions
        {
            Overrides = o => ((UwuP1GarudaStateOverrides)o).MistralSongHealer = healer,
        });
        Assert.That(run.Passed, Is.True, run.ToString());
    }
}
