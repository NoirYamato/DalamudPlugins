using System.Globalization;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.Uwu.P1Garuda;
using AnoMech.Scenarios.Uwu.P4Ultima;
using NUnit.Framework;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Tests;

// The arena's looks, the tracks and the Ultima Aether gauge, read off what the run sends the client. The whole phase
// starts 3 s before Freefire: Lahabrea falls at 41.45, Ultima wakes at 84.18 and turns targetable at 90.77. Predation
// is cast at 111.35, Annihilation at 189.77, Suppression at 247.66 and Aetheric Boom at 306.71.
public class UwuP4UltimaArenaTests
{
    private const float Predation = 111.35f;
    private const float Annihilation = 189.77f;
    private const float Suppression = 247.66f;
    private const float Boom = 306.71f;
    private const uint FloorHidden = 0x40;

    private sealed record Sent(float At, string Id, uint Value);

    private static IReadOnlyList<Dictionary<string, string>> Play(Type scenario, float? stopAt = null, UwuP4Part? from = null)
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = ScenarioRun.Execute(scenario, 0, 1, new ScenarioRunOptions
        {
            StopAt = stopAt,
            Configure = config => config.SuppressBgm = false,
            Overrides = from is { } part ? o => ((UwuP4UltimaStateOverrides)o).StartFrom = part : null,
            Probe = p => rows = p.Fake.Timeline.Rows,
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        return rows;
    }

    private static List<Sent> Of(IReadOnlyList<Dictionary<string, string>> rows, string kind) =>
        rows.Where(row => row["kind"] == kind).Select(row => new Sent(At(row), row["id"], 0)).ToList();

    private static List<Sent> Golds(IReadOnlyList<Dictionary<string, string>> rows) =>
        rows.Where(row => row["kind"] == "director_data")
            .Select(row => new Sent(At(row), row["id"], Convert.ToUInt32(row["detail"].Split("data=")[1], 16))).ToList();

    private static List<Sent> Gauge(IReadOnlyList<Dictionary<string, string>> rows) =>
        rows.Where(row => row["kind"] == "director" && row["id"] == $"0x{UltimaAether.Category:X}")
            .Select(row => row["p"].Split(','))
            .Zip(rows.Where(row => row["kind"] == "director" && row["id"] == $"0x{UltimaAether.Category:X}"),
                (p, row) => new Sent(At(row), p[1], p.Length > 2 ? Convert.ToUInt32(p[2], 16) : 0)).ToList();

    private static float At(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    [Test]
    public void TheRingOfFireAndItsTrackOpenThePhaseAndTheGoldComesAsUltimaWakes()
    {
        var rows = Play(typeof(UwuP4UltimaScenario), stopAt: 95f);
        var weathers = Of(rows, "weather");
        var tracks = Of(rows, "bgm");
        var golds = Golds(rows);
        Assert.Multiple(() =>
        {
            Assert.That(weathers.Select(sent => sent.Id), Is.EqualTo(new[] { "25", "95" }));
            Assert.That(weathers.Select(sent => sent.At), Is.EqualTo(new[] { 0f, 84.18f }).Within(0.05f));
            Assert.That(tracks.Select(sent => sent.Id), Is.EqualTo(new[] { "569", "547" }));
            Assert.That(tracks.Select(sent => sent.At), Is.EqualTo(new[] { 0f, 41.45f }).Within(0.05f));
            Assert.That(golds.Select(sent => sent.Value), Is.EqualTo(new[] { FloorHidden, 1u }));
            Assert.That(golds.Select(sent => sent.At), Is.EqualTo(new[] { 0f, 84.18f }).Within(0.05f));
        });
    }

    [Test]
    public void TheGoldGrowsAndTheGaugeFillsThroughThePhase()
    {
        var rows = Play(typeof(UwuP4UltimaScenario));
        var golds = Golds(rows);
        var gauge = Gauge(rows);
        Assert.Multiple(() =>
        {
            Assert.That(golds.Select(sent => sent.Value), Is.EqualTo(new[] { FloorHidden, 1u, 2u, 4u }));
            Assert.That(golds.Select(sent => sent.At), Is.EqualTo(new[] { 0f, 84.18f, Predation + 69.07f, Suppression + 22.2f }).Within(0.05f));
            Assert.That(gauge.Select(sent => sent.Id), Is.All.EqualTo($"0x{UltimaAether.Row:X}"));
            Assert.That(gauge[0], Is.EqualTo(new Sent(gauge[0].At, gauge[0].Id, UltimaAether.Gone)));
            Assert.That(gauge.Skip(1).SkipLast(1).Select(sent => sent.Value), Is.EqualTo(new uint[]
            {
                0, 400, 800, 1200, 1600, 2000, 2400, 2800, 3200, 3300, 3400, 3800, 4200, 4600, 5000, 5400, 5800, 6200,
                6400, 6600, 6800, 7000, 7200, 7400, 7600, 7800, 8000, 8200, 8400,
            }));
            Assert.That(gauge[1].At, Is.EqualTo(90.77f).Within(0.05f));
            Assert.That(gauge.First(sent => sent.Value == 400).At, Is.EqualTo(Predation - 0.09f).Within(0.05f));
            Assert.That(gauge.First(sent => sent.Value == 2400).At, Is.EqualTo(Annihilation + 20.3f).Within(0.05f));
            Assert.That(gauge.First(sent => sent.Value == 3800).At, Is.EqualTo(Suppression - 0.09f).Within(0.05f));
            Assert.That(gauge.First(sent => sent.Value == 5000).At, Is.EqualTo(Boom + 47.34f).Within(0.05f));
            Assert.That(gauge[^1].Value, Is.EqualTo(UltimaAether.Gone));
            Assert.That(gauge[^1].At, Is.EqualTo(Boom + 106.04f).Within(0.05f));
        });
    }

    // Everything the parts before have left shows within the first second, and nothing of the ring of fire does.
    [TestCase(UwuP4Part.Predation, 0u, new[] { FloorHidden, 1u })]
    [TestCase(UwuP4Part.Annihilation, 2000u, new[] { FloorHidden, 1u, 2u })]
    [TestCase(UwuP4Part.Suppression, 3400u, new[] { FloorHidden, 1u, 2u })]
    [TestCase(UwuP4Part.AethericBoom, 4600u, new[] { FloorHidden, 1u, 2u, 4u })]
    public void ALaterStartOpensOnTheGoldItsTrackAndTheGaugeSoFar(UwuP4Part from, uint gauge, uint[] golds)
    {
        var rows = Play(typeof(UwuP4UltimaScenario), stopAt: 2f, from: from);
        Assert.Multiple(() =>
        {
            Assert.That(Of(rows, "weather")[^1].Id, Is.EqualTo("95"));
            Assert.That(Of(rows, "bgm")[^1].Id, Is.EqualTo("547"));
            Assert.That(Golds(rows).Select(sent => sent.Value), Is.EqualTo(golds));
            Assert.That(Golds(rows)[^1].At, Is.EqualTo(1f).Within(0.05f));
            Assert.That(Gauge(rows)[^1].Value, Is.EqualTo(gauge));
        });
    }

    // The zone outlives a run, so the next one, in whichever phase, takes off what this one left.
    [Test]
    public void EveryRunInTheZoneStartsWithoutTheGoldOrTheGauge()
    {
        var rows = Play(typeof(UwuP1GarudaScenario), stopAt: 2f);
        Assert.Multiple(() =>
        {
            Assert.That(Golds(rows).Select(sent => sent.Value), Is.EqualTo(new[] { FloorHidden }));
            Assert.That(Gauge(rows).Select(sent => sent.Value), Is.EqualTo(new[] { UltimaAether.Gone }));
        });
    }

    [Test]
    public void TheNextRunHidesTheFloorThatTheLastOneShowed([Values] bool onUltimaAgain)
    {
        using var stay = new PracticeRun(world => new UwuUtils(world).UpdateArena(4), phase: UwuZone.UltimaWeapon);
        stay.StartInZone(stay.Params());
        stay.For(1f);
        stay.Game.StartScenario(new RunScenarioParams(new TimelineScenario(onUltimaAgain ? UwuZone.UltimaWeapon : UwuZone.Garuda, PracticeRun.Clean),
            new LocalPartyProvider(), null, 0, null));
        stay.For(1f);

        Assert.That(Golds(stay.Fake.Timeline.Rows).Select(sent => sent.Value), Is.EqualTo(new[] { FloorHidden, 4u, FloorHidden }));
    }
}
