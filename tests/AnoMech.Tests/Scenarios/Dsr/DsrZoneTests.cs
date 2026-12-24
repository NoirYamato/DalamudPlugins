using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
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
    public void EveryPhaseShowsTheMapOfItsFloor()
        => Assert.Multiple(() =>
        {
            foreach (var phase in new[] { DsrZone.P1, DsrZone.P2, DsrZone.P3, DsrZone.P4, DsrZone.Intermission, DsrZone.P5, DsrZone.P6, DsrZone.P7 })
                Assert.That(MapsShown(TimelineRun.Execute(_ => { }, new TimelineRunOptions { Phase = phase }).Rows),
                    Is.EqualTo(new[] { phase == DsrZone.P2 || phase == DsrZone.P5 || phase == DsrZone.P7 ? MapId.Round : MapId.Square }), phase.Name);
        });

    [Test]
    public void APeerSeesTheMapToo()
    {
        List<uint> shown = [];
        var run = MultiplayerRun.Play(typeof(DsrP3NidhoggScenario), 0, 1, new PlayerSeat(MeleeDpsA), [new PlayerSeat(CasterDps)],
            inputs: [(3, 1, client => shown.AddRange(MapsShown(client.Fake.Timeline.Rows)))], timeout: 5);
        Assert.That(shown, Is.EqualTo(new[] { MapId.Square }), () => run.Failure ?? "");
    }

    private static IEnumerable<uint> MapsShown(IEnumerable<IReadOnlyDictionary<string, string>> rows)
        => rows.Where(row => row["kind"] == "director" && row["id"] == $"0x{DirectorMap:X}").Select(row => Convert.ToUInt32(row["p"].Split(',')[1], 16));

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
