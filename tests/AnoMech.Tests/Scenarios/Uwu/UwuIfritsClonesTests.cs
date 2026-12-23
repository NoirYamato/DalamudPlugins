using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Uwu.P2Ifrit;
using AnoMech.Scenarios.Uwu.P4Ultima;
using NUnit.Framework;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Tests;

// The Ifrits that come to the edge to dash are spawned hidden and shown by their warp in, which the client drops until it
// has them: each is seen by its bar, with every spawn landing frames after it is sent.
public class UwuIfritsClonesTests
{
    [Test]
    public void AreSeenAsTheyDashInTheIfritPhase()
        => Assert.That(Dashers(typeof(UwuP2IfritScenario), o => ((UwuP2IfritStateOverrides)o).StartFrom = UwuP2IfritPart.SecondHellfire),
            Is.EqualTo(Enumerable.Repeat(true, 6)));

    [Test]
    public void AreSeenAsTheyDashInTheRoulette()
        => Assert.That(Dashers(typeof(UwuP4UltimaScenario), o => ((UwuP4UltimaStateOverrides)o).StartFrom = UwuP4Part.AethericBoom),
            Is.EqualTo(Enumerable.Repeat(true, 2)));

    // Whether each of them was seen as its dash's bar showed.
    private static IEnumerable<bool> Dashers(Type scenario, Action<object> startFrom)
    {
        var seen = new Dictionary<SimEnemy, bool>();
        var run = ScenarioRun.Execute(scenario, 0, 1, new ScenarioRunOptions
        {
            SpawnFrames = (2, 6),
            Overrides = o => startFrom(o),
            Probe = p =>
            {
                foreach (var ifrit in p.World.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId == BNpcBaseId.Ifrit))
                    if (ifrit.Proxy is { IsCasting: true, CastActionId: ActionId.CrimsonCyclone } proxy)
                        seen.TryAdd(ifrit, proxy.IsDrawObjectVisible);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return seen.Values;
    }
}
