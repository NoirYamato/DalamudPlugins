using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Tests;

public class DsrZoneTests
{
    private static readonly EnemyAction CostsADamageDown = new(ActionId.GnashingWheel)
    {
        Effects = [DsrMistakes.DamageDown],
        DeathExplanation = "stood in it",
    };

    [Test]
    public void TheVaultsPhasesOpenOnTheirOwnMarkersAndTheOthersOnTheFightsMain()
    {
        var presets = DsrZone.Instance.WaymarkPresets;

        Assert.Multiple(() =>
        {
            Assert.That(presets.Select(preset => preset.Name), Is.EqualTo(new[] { "LPDU", "LPDU P1", "NAUR" }));
            foreach (var phase in new[] { DsrZone.P1, DsrZone.Intermission })
                Assert.That(presets[phase.DefaultWaymarks].Name, Is.EqualTo("LPDU P1"), phase.Name);
            foreach (var phase in new[] { DsrZone.P2, DsrZone.P3, DsrZone.P4, DsrZone.P5, DsrZone.P6, DsrZone.P7 })
                Assert.That(presets[phase.DefaultWaymarks].Name, Is.EqualTo("LPDU"), phase.Name);
        });
    }

    [Test]
    public void ADamageDownFailsTheRunOnceNamingEveryoneItCaughtAndKillsNobody()
    {
        var hears = new HearsMistakes();
        var run = TimelineRun.Execute(world =>
        {
            hears.Mistakes = new DsrMistakes(world);
            world.Events.Add(1f, () =>
            {
                TimelineRun.Place(world, MainTank, 1f, 0f);
                TimelineRun.Place(world, RegenHealer, -1f, 0f);
                foreach (var far in new[] { OffTank, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps })
                    TimelineRun.Place(world, far, 0f, 18f);
            });
            world.Events.Add(1.5f, () => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: DsrActors.Nidhogg.BNpcBaseId, Level: Level,
                Placement: new Placement(Vector3.Zero, 0f)))?.Cast(CostsADamageDown));
            world.Events.Add(12f, () => Assert.That(world.Party.Get(MainTank)!.HasStatus(StatusId.DamageDown), Is.True));
        }, new TimelineRunOptions { Phase = DsrZone.P3, Tick = () => hears.Mistakes?.Tick(), Listener = hears });

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(run.MechanicFailures.Select(failure => failure.Reason), Is.EqualTo(new[] { "MT, H1: stood in it" }), run.ToString);
    }

    private sealed class HearsMistakes : IWorldEventListener
    {
        public DsrMistakes? Mistakes { get; set; }

        public void OnStatusAdded(StatusAdded added) => Mistakes?.Hear(added);
    }
}
