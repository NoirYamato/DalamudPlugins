using System.Globalization;
using AnoMech.Scenarios.Top.P3OmegaReconfigured;
using AnoMech.Scenarios.Top.P4BlueScreen;
using AnoMech.Scenarios.Top.P5RunDynamis;
using AnoMech.Scenarios.Top.P6Gauntlet;

namespace AnoMech.Tests;

// The phases' tracks against the fight's: P3's comes in over P2's as Omega-M goes, and plays on through P4; P5's comes in out
// of silence as Omega-M turns targetable, and P6's before the run's first frame. A start past that has the track where the
// fight has it by then.
public class TopMusicTests
{
    private const int P2sTrack = 963, P3sTrack = 950, P5sTrack = 964, P6sTrack = 951, Silence = 1;

    [Test]
    public void P3sTrackComesInOverP2s()
        => Plays(typeof(TopP3OmegaReconfiguredScenario), null, (P3sTrack, 0f, 0f), (P2sTrack, 0f, 137.2f), (P3sTrack, 12.25f, 0f));

    [TestCase(TopP3OmegaReconfiguredPart.HelloWorld, 22.75f)]
    [TestCase(TopP3OmegaReconfiguredPart.Monitors, 128.2f)]
    public void ALaterStartInP3HasItsTrackWhereTheFightHasIt(TopP3OmegaReconfiguredPart part, float secondsIn)
        => Plays(typeof(TopP3OmegaReconfiguredScenario), o => ((TopP3OmegaReconfiguredStateOverrides)o).StartFrom = part, (P3sTrack, 0f, secondsIn));

    [Test]
    public void P4PlaysP3sTrackOnAndGoesSilentAsHisBlueScreenGoesOff()
        => Plays(typeof(TopP4BlueScreenScenario), null, (P3sTrack, 0f, 159.5f), (Silence, 65.1f, 0f));

    [Test]
    public void P5sTrackComesInOutOfSilenceAndStopsAfterBlindFaith()
        => Plays(typeof(TopP5RunDynamisScenario), null, (P5sTrack, 0f, 0f), (Silence, 0f, 0f), (P5sTrack, 3.08f, 0f), (Silence, 290.03f, 0f));

    [TestCase(TopP5RunDynamisPart.Sigma, 81.57f, 203.93f)]
    [TestCase(TopP5RunDynamisPart.Omega, 170.94f, 114.56f)]
    public void ALaterStartInP5HasItsTrackWhereTheFightHasIt(TopP5RunDynamisPart part, float secondsIn, float stops)
        => Plays(typeof(TopP5RunDynamisScenario), o => ((TopP5RunDynamisStateOverrides)o).StartFrom = part, (P5sTrack, 0f, secondsIn), (Silence, stops, 0f));

    [TestCase(TopP6GauntletPart.CosmoMemory, 13.59f)]
    [TestCase(TopP6GauntletPart.Exaflares1, 62.09f)]
    [TestCase(TopP6GauntletPart.MagicNumber, 214.59f)]
    public void P6HasItsTrackWhereTheFightHasIt(TopP6GauntletPart part, float secondsIn)
        => Plays(typeof(TopP6GauntletScenario), o => ((TopP6GauntletStateOverrides)o).StartFrom = part, (P6sTrack, 0f, secondsIn));

    private static void Plays(Type scenario, Action<object>? set, params (int Track, float At, float SecondsIn)[] expected)
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(scenario, 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = set,
            Probe = p => timeline ??= p.Fake.Timeline,
        });
        Assert.That(run.Passed, run.ToString);

        var played = timeline!.Rows.Where(r => r["kind"] == "bgm").Select(r => (Track: int.Parse(r["id"]), At: Number(r["t"]), SecondsIn: SecondsIn(r["detail"]))).ToList();
        var shown = string.Join("; ", played);
        Assert.Multiple(() =>
        {
            Assert.That(played.Select(p => p.Track), Is.EqualTo(expected.Select(e => e.Track)), shown);
            Assert.That(played.Select(p => p.At), Is.EqualTo(expected.Select(e => e.At)).Within(0.04f), shown);
            Assert.That(played.Select(p => p.SecondsIn), Is.EqualTo(expected.Select(e => e.SecondsIn)).Within(0.04f), shown);
        });
    }

    private static float SecondsIn(string detail) => detail.Split("seconds_in=") is [_, var seconds] ? Number(seconds) : 0f;

    private static float Number(string value) => float.Parse(value, CultureInfo.InvariantCulture);
}
