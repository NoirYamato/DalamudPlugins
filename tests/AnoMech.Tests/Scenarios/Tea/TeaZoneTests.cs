using System.Globalization;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.I1LimitCut;
using AnoMech.Scenarios.Tea.P1LimitCut;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.P2Bjcc;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Tea.P3Wormhole;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// TEA's zone: upstream's file with NoirMech's P1, P2 and P4 phases, its EU waymarks and its reason for a death past the
// rim, beside upstream's I1 and P3 phases and its duty data. The weather each phase sets as a run starts: retail's
// settled weather on the first run after the zone-in, a change on every later one.
public class TeaZoneTests
{
    // In one stay a run of P3 (Wormhole's Beyond Time) and then one of P1: the P1 run brings back its Fair Skies, which a
    // phase that set no weather would have left as Beyond Time.
    [Test]
    public void P1BringsBackFairSkiesAfterAP3RunInTheSameStay()
    {
        Assert.That(WeathersOfAP3RunThenOneOf(TeaZone.P1), Is.EqualTo(new[]
        {
            ($"{TeaConstants.Weather.BeyondTime}", "apply"),
            ($"{TeaConstants.Weather.FairSkies}", "transition=0.5"),
        }));
    }

    // And P2 its own, the weather from J Kick on.
    [Test]
    public void P2BringsBackItsFairSkiesAfterAP3RunInTheSameStay()
    {
        Assert.That(WeathersOfAP3RunThenOneOf(TeaZone.P2), Is.EqualTo(new[]
        {
            ($"{TeaConstants.Weather.BeyondTime}", "apply"),
            ($"{TeaConstants.Weather.FairSkiesP2}", "transition=0.5"),
        }));
    }

    // A run places the first preset unless another is picked.
    [Test]
    public void TheEuWaymarksComeFirstSoTheyAreTheDefaultAndUpstreamsPfTrinesSecond()
    {
        var presets = TeaZone.Instance.WaymarkPresets;

        Assert.That(presets.Select(preset => preset.Name), Is.EqualTo(new[] { "EU", "PF Trines" }));
        Assert.That(presets[0].Markers, Is.EqualTo(TeaP1Constants.EuWaymarks));
        Assert.That(presets[1].Markers, Is.EqualTo(TeaConstants.PfTrinesWaymarks));
    }

    // From the zone-in, the entrance barrier on the south edge; as the stay's first run starts, the arena's slots in the
    // zone-in's snapshot, the zone's 17 invisible helpers, which every run spawns as it starts and takes down as it ends,
    // and the arena's eight objects and its seven slots set one by one. All as the zone's duty data has them, in a run of
    // NoirMech's P1.
    [Test]
    public void ARunOfP1StandsOnUpstreamsDutyData()
    {
        var run = TimelineRun.Execute(world => world.Events.Add(1f, () => { }), new TimelineRunOptions { Phase = TeaZone.P1 });
        var init = TeaReplayData.DutyInitData;
        var objects = run.Rows.Where(row => row["kind"] == "eobj_spawn").ToList();

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            var entrance = objects.Single(row => row["id"] == $"{init.EntranceBarrier!.Value.EObjId}");
            Assert.That((Float(entrance["x"]), Float(entrance["z"])), Is.EqualTo((100f, 115f)), "the barrier");
            Assert.That((Field(entrance, "layout"), Field(entrance, "gimmick")), Is.EqualTo((init.EntranceBarrier!.Value.EObjLayoutId, init.EntranceBarrier!.Value.WallLayoutId)));
            Assert.That(run.Spawned(init.HelperPool.BNpcBaseId), Has.Count.EqualTo(17), "the zone's helpers");
            Assert.That(run.Rows.Where(row => row["kind"] == "map_effect_snapshot").Select(row => row["detail"]),
                Is.Not.Empty.And.All.EqualTo("states=0,1,4,1,4,4,4,4"), "the slots as the zone loads");
            Assert.That(objects.Where(row => row["id"] == $"{TeaConstants.ArenaEObjId}").Select(row => (Field(row, "layout"), Field(row, "gimmick"))),
                Is.EquivalentTo(TeaConstants.ArenaLayouts), "the arena's objects");
            Assert.That(run.Rows.Where(row => row["kind"] == "map_effect").Select(row => (row["id"], Field(row, "flags"))),
                Is.EqualTo(TeaConstants.ArenaStates.Select((state, i) => ($"{i + 1}", ((uint)state << 16) | state))), "the arena's slots at the start");
        });
    }

    // P4 stands on the floor P3 leaves after its thaw: after the run's start sets every slot, slots 1, 2 and 7 as the
    // thaw leaves them. It plays on weather 108, under which the level shows P4's own lights rather than P3's sky (Beyond
    // Time), with the arena's eight clocks started 1 s in, once their shared groups have attached, and sends no director
    // update.
    [Test]
    public void P4SetsTheFloorAfterTheThawOnTheArenasResets()
    {
        var run = TimelineRun.Execute(world => world.Events.Add(2f, () => { }), new TimelineRunOptions { Phase = TeaZone.P4 });
        var slots = run.Rows.Where(row => row["kind"] == "map_effect").Select(row => (row["id"], Field(row, "flags"))).ToList();
        var clocks = run.Rows.Where(row => row["kind"] == "eobj_spawn" && row["id"] == $"{TeaConstants.ArenaEObjId}").Select(row => row["actor"]).ToList();
        var beats = run.Rows.Where(row => row["kind"] == "ac" && row["id"] == "0x19D").ToList();

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(slots.Skip(TeaConstants.ArenaStates.Length), Is.EqualTo(TeaP4Constants.P4MapEffect.AfterTheThaw.Select(effect => ($"{effect.Slot}", effect.State))));
            Assert.That((TeaZone.P4.Weather, TeaZone.P4.Bgm), Is.EqualTo(((byte?)108, (ushort)726)));
            Assert.That(run.Rows.Where(row => row["kind"] == "weather").Select(row => row["id"]), Is.EqualTo(new[] { "108" }), "the weather sent");
            Assert.That(clocks, Has.Count.EqualTo(8), "the arena's clocks");
            Assert.That(beats.Select(row => row["actor"]), Is.EquivalentTo(clocks), "each clock started once");
            Assert.That(beats.Select(row => row["p"]).Distinct(), Is.EqualTo(new[] { "0x1,0x2" }), "clock1_on, then clock1_on_a");
            Assert.That(beats.Select(row => Float(row["t"])), Is.All.InRange(1f, 1.05f), "on the first frame past 1 s");
            Assert.That(run.Rows.Where(row => row["kind"] == "director"), Is.Empty, "no director update");
        });
    }

    // Upstream's own TEA tests read the environment's action alone; NoirMech's read the reason too.
    [TestCase("P1")]
    [TestCase("P2")]
    [TestCase("P3")]
    [TestCase("P4")]
    public void GoingPastTheRimKillsWithItsReasonInEveryPhase(string phaseName)
    {
        var phase = phaseName switch { "P1" => TeaZone.P1, "P2" => TeaZone.P2, "P3" => TeaZone.P3, _ => TeaZone.P4 };
        var run = TimelineRun.Execute(world => world.Events.Add(1f, () => TimelineRun.Place(world, MeleeDpsA, 0f, 20.5f)),
            new TimelineRunOptions { Phase = phase });

        Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), Is.EqualTo(new[] { (MeleeDpsA, (uint?)TheEnvironment) }), run.ToString);
        Assert.That(run.Deaths[0].Cause, Does.Contain(TeaZone.WentPastTheRim));
    }

    // TEA sits on the menu after DSR and ahead of UWU and UCoB.
    [Test]
    public void TheMenuListsTeaAfterDsrAndAheadOfUwuAndUcob()
    {
        Assert.That(ScenarioCatalog.Create().Duties.Select(duty => duty.Name), Is.EqualTo(new[]
        {
            "Dancing Mad",
            "Futures Rewritten",
            "The Omega Protocol",
            "Dragonsong's Reprise",
            "The Epic of Alexander",
            "The Weapon's Refrain",
            "The Unending Coil of Bahamut",
            "Another Sil'dihn Subterrane",
            "Another Mount Rokkon",
            "Another Aloalo Island",
            "Another Merchant's Tale",
            "The Final Verse (Quantum)",
        }));
    }

    // Limit Cut is a part of Living Liquid's, so neither NoirMech's standalone Limit Cut nor upstream's I1 Limit Cut is on
    // the menu, nor upstream's Wormhole beside Alexander Prime, which plays it as a part; the files and tests of all three
    // stay, the tests running them outside the catalog. The phases read P1, P2, P3, then P4.
    [Test]
    public void TheMenuListsTheLivingLiquidAndBjccThenAlexanderPrimeThenPerfectAlexanderAndNoStandaloneLimitCutOrWormhole()
    {
        var tea = ScenarioCatalog.Create().Scenarios.Where(scenario => scenario.Phase.Zone == TeaZone.Instance).ToList();

        Assert.That(tea.Select(scenario => (scenario.GetType(), scenario.Phase)), Is.EqualTo(new (Type, IPhase)[]
        {
            (typeof(TeaP1LivingLiquidScenario), TeaZone.P1),
            (typeof(TeaP2BjccScenario), TeaZone.P2),
            (typeof(TeaP3AlexanderPrimeScenario), TeaZone.P3),
            (typeof(TeaP4PerfectAlexanderScenario), TeaZone.P4),
        }));
        Assert.That(ScenarioCatalog.Create().Scenarios, Has.None.TypeOf<TeaP1LimitCutScenario>());
        Assert.That(ScenarioCatalog.Create().Scenarios, Has.None.TypeOf<TeaI1LimitCutScenario>());
        Assert.That(ScenarioCatalog.Create().Scenarios, Has.None.TypeOf<TeaP3WormholeScenario>());
    }

    // The weathers a stay sends for a run of P3 and then one of `phase`, each on a stand-in timeline.
    private static List<(string, string)> WeathersOfAP3RunThenOneOf(Phase phase)
    {
        using var run = new PracticeRun(PracticeRun.Clean, phase: TeaZone.P3);
        run.StartInZone(run.Params());
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);

        run.Game.StartScenario(new RunScenarioParams(new TimelineScenario(phase, PracticeRun.Clean), new LocalPartyProvider(), null, 0, null));
        run.Until(() => run.Started.Count == 2 && run.Game.Status == SessionStatus.Succeeded);

        return run.Fake.Timeline.Rows.Where(row => row["kind"] == "weather").Select(row => (row["id"], row["detail"])).ToList();
    }

    private static float Float(string value) => float.Parse(value, CultureInfo.InvariantCulture);

    // One `name=0x...` field of a row's detail.
    private static uint Field(Dictionary<string, string> row, string name)
        => Convert.ToUInt32(row["detail"].Split(' ').Single(field => field.StartsWith(name + "=", StringComparison.Ordinal))[(name.Length + 1)..], 16);
}
