using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Top;

namespace AnoMech.Tests;

// "Require healing" takes HP only for a hit its zone's table names, so every hit a TOP or TEA scenario deals needs a
// row: one the table lacks takes nothing and is listed in PartyHealth.Unmapped. A scenario that gains a hit gains its row
// with it. Each scenario plays its first strat on one seed with the player in the regen healer's seat, both healers'
// bots healing, under godmode, so that a member who runs out of HP doesn't end the run before its later hits.
public class PartyDamageCoverageTests
{
    private static IEnumerable<TestCaseData> TopAndTea()
        => ScenarioCatalog.Create().Scenarios
            .Where(s => s.Phase.Zone is TopZone or TeaZone)
            .Select(s => new TestCaseData(s.GetType()).SetName($"{s.FullName()} names every hit"));

    [TestCaseSource(nameof(TopAndTea))]
    public void EveryHitHasARow(Type scenario)
    {
        var unmapped = new SortedSet<uint>();
        var kept = false;
        var run = ScenarioRun.Execute(scenario, 0, 1, new ScenarioRunOptions
        {
            GodMode = true,
            UserActionsEnabled = true,
            PlayerRole = PartyRole.RegenHealer,
            WriteArtifactsOnFailure = false,
            Configure = c => c.EnableHealing = true,
            Probe = probe =>
            {
                kept |= probe.World.Party.Health.Active;
                unmapped.UnionWith(probe.World.Party.Health.Unmapped);
                // Godmode reports a member who ran out of HP as a mistake, and a run with one never succeeds.
                if (probe.Game.Status == SessionStatus.CompletedWithMistake) probe.Stop();
            },
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(kept, "the run kept the party's HP");
        Assert.That(unmapped.Select(id => $"0x{id:X}"), Is.Empty, "hits with no row in the zone's PartyDamage table");
    }
}
