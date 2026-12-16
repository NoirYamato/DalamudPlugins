using System.Globalization;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Ucob.P1Twintania;
using AnoMech.Scenarios.Ucob.P2Nael;
using AnoMech.Scenarios.Ucob.P3BahamutPrime;
using AnoMech.Scenarios.Ucob.P4TwintaniaNael;
using AnoMech.Scenarios.Ucob.P5GoldenBahamut;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Tests;

// Each UCoB phase plays in its own arena, the level's sets for its weather: every phase on Golden Bahamut's showed his
// floor and sky from the pull.
public class UcobZoneTests
{
    [TestCase(typeof(UcobP1TwintaniaScenario), UcobZone.TwintaniasWeather)]
    [TestCase(typeof(UcobP3BahamutPrimeScenario), UcobZone.BahamutPrimesWeather)]
    [TestCase(typeof(UcobP4TwintaniaNaelScenario), UcobZone.TwintaniaAndNaelsWeather)]
    [TestCase(typeof(UcobP5GoldenBahamutScenario), UcobZone.GoldenBahamutsWeather)]
    public void EachPhaseOpensInItsOwnArenaAndKeepsIt(Type scenario, byte weather)
    {
        var rows = Rows(scenario, stopAt: 30f);
        Assert.That(Weathers(rows).Select(turn => turn.Id), Is.EqualTo(new[] { $"{weather}" }));
    }

    [Test]
    public void NaelsPhaseOpensInTwintaniasArenaAndTurnsToHersWithHerMusic()
    {
        var rows = Rows(typeof(UcobP2NaelScenario), stopAt: 30f);
        var turns = rows.Where(row => row["kind"] is "weather" or "bgm").Select(row => (row["kind"], row["id"], T(row))).ToList();

        Assert.That(turns.Where(turn => turn.Item3 <= 0.5f).Select(turn => (turn.Item1, turn.Item2)), Is.EquivalentTo(new[]
        {
            ("weather", $"{UcobZone.TwintaniasWeather}"), ("bgm", "173"),
        }));
        var later = turns.Where(turn => turn.Item3 > 0.5f).ToList();
        Assert.That(later.Select(turn => (turn.Item1, turn.Item2)), Is.EqualTo(new[]
        {
            ("weather", $"{UcobZone.NaelsWeather}"), ("bgm", "199"),
        }));
        Assert.That(later.Select(turn => turn.Item3), Is.All.EqualTo(UcobP2NaelScenario.N - 3.12f).Within(0.05f));
    }

    [TestCase(UcobP2NaelPart.FirstQuote)]
    [TestCase(UcobP2NaelPart.Divebombs)]
    public void ALaterStartOfNaelsPhaseTurnsToHerArenaAtOnce(UcobP2NaelPart part)
    {
        var rows = Rows(typeof(UcobP2NaelScenario), stopAt: 5f, overrides: o => ((UcobP2NaelStateOverrides)o).StartFrom = part);
        var weathers = Weathers(rows);

        Assert.That(weathers.Select(turn => turn.Id), Is.EqualTo(new[] { $"{UcobZone.TwintaniasWeather}", $"{UcobZone.NaelsWeather}" }));
        Assert.That(weathers.Select(turn => turn.T), Is.All.LessThan(0.1f));
    }

    // The Teraflare sky stands from before the favour until Teraflare, so only P4 shows it.
    [TestCase(typeof(UcobP1TwintaniaScenario), false)]
    [TestCase(typeof(UcobP2NaelScenario), false)]
    [TestCase(typeof(UcobP3BahamutPrimeScenario), false)]
    [TestCase(typeof(UcobP4TwintaniaNaelScenario), true)]
    [TestCase(typeof(UcobP5GoldenBahamutScenario), false)]
    public void OnlyTwintaniaAndNaelsPhaseRaisesTheTeraflareSky(Type scenario, bool raised)
    {
        var beats = BeatsOn(Rows(scenario, stopAt: 10f), ArenaLayoutId.Piece1);
        Assert.That(beats.Select(beat => beat.P), Is.EqualTo(raised ? new[] { "0x4,0x8" } : []));
        Assert.That(beats.Select(beat => beat.T), Is.All.InRange(1f, 1.05f));
    }

    private static List<Dictionary<string, string>> Rows(Type scenario, float stopAt, Action<object>? overrides = null)
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = ScenarioRun.Execute(scenario, 0, 1, new ScenarioRunOptions
        {
            StopAt = stopAt,
            Overrides = overrides,
            Configure = config => config.SuppressBgm = false,
            Probe = p => rows = p.Fake.Timeline.Rows,
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        return [.. rows];
    }

    private static List<(string Id, float T)> Weathers(IEnumerable<Dictionary<string, string>> rows)
        => rows.Where(row => row["kind"] == "weather").Select(row => (row["id"], T(row))).ToList();

    // The ActorControl 413 beats sent to the arena object bound to `layout`.
    private static List<(string P, float T)> BeatsOn(List<Dictionary<string, string>> rows, uint layout)
    {
        var actors = rows.Where(row => row["kind"] == "eobj_spawn" && row["detail"].Contains($"layout=0x{layout:X} "))
            .Select(row => row["actor"]).ToHashSet();
        Assert.That(actors, Has.Count.EqualTo(1), $"the arena object on layout 0x{layout:X}");
        return rows.Where(row => row["kind"] == "ac" && row["id"] == "0x19D" && actors.Contains(row["actor"]))
            .Select(row => (row["p"], T(row))).ToList();
    }

    private static float T(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);
}
