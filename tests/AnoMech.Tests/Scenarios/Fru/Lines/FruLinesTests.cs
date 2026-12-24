using System.Globalization;
using AnoMech.Scenarios.Fru;
using AnoMech.Scenarios.Fru.P1Fatebreaker;
using AnoMech.Scenarios.Fru.P2Usurper;
using AnoMech.Scenarios.Fru.P3Oracle;
using AnoMech.Scenarios.Fru.P4UsurperOracle;
using AnoMech.Scenarios.Fru.P5Pandora;
using static AnoMech.Scenarios.Fru.FruBattleTalk.Line;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Tests;

// Every spoken line of each phase, in the order and at the times the clears hear them: who says it, and whether from
// an actor in the arena or from nowhere.
public class FruLinesTests
{
    private const uint Fatebreaker = 0x25EB;
    private const uint Oracle = 0x2668;
    private const uint Gaia = 0x2666;
    private const uint Ryne = 0x2665;
    private const uint Pandora = 0x34F9;
    private const uint UsurperAndOracle = 0x3584;

    public readonly record struct Spoken(uint Line, uint Speaker, bool FromAnActor, float At);

    private static readonly Spoken[] P1 =
    [
        new(0x0, Fatebreaker, true, 0.3f),
        new(0x1, Fatebreaker, true, 31.42f),
        new(0x2, Fatebreaker, true, 151.11f),
    ];

    private static readonly Spoken[] P2 =
    [
        new(FoolsYouWouldStokeTheFires, UsurperBattleTalk, true, 4.29f),
        new(0x4, UsurperBattleTalk, true, 58.87f),
        new(StillYouResist, UsurperBattleTalk, true, 177.61f),
        new(NoIWontLetYou, RyneBattleTalk, false, 185.25f),
        new(RyneCriesOut, RyneBattleTalk, false, 192.07f),
        new(FruBattleTalk.Line.Ryne, GaiaBattleTalk, false, 197.17f),
        new(SheWontLastMuchLonger, GaiaBattleTalk, false, 200.85f),
        new(GaiaCriesOut, GaiaBattleTalk, false, 205.37f),
        new(HoldOnRyne, Gaia, true, 212.93f),
        new(RyneAreYouAlright, GaiaBattleTalk, false, 258.21f),
        new(IAmThanksToYouGaia, UsurperBattleTalk, false, 264.33f),
        new(YoureMitron, GaiaBattleTalk, false, 270.49f),
    ];

    private static readonly Spoken[] P3 =
    [
        new(0xC, Oracle, true, 2.37f),
        new(0xD, Oracle, true, 7.4f),
        new(0xB, Oracle, true, 97.57f),
        new(HerAwakeningIsIncomplete, UsurperBattleTalk, false, FruP3OracleScenario.HerAwakeningIsIncompleteAt - 22.5f),
    ];

    private static readonly Spoken[] P4 =
    [
        new(SuchImpediments, UsurperBattleTalk, true, 5.15f),
        new(0x5, UsurperBattleTalk, true, 14.34f),
        new(0x6, UsurperBattleTalk, true, 28.87f),
        new(0x7, Gaia, true, 36.97f),
        new(0x8, Ryne, true, 41.97f),
        new(0x9, Gaia, true, 47.87f),
        new(0x35, UsurperAndOracle, true, 65.68f),
        new(0xE, Oracle, true, 85.36f),
        new(0xF, Oracle, true, 90.46f),
        new(0x35, UsurperAndOracle, true, 148.37f),
        new(YouEndure, UsurperBattleTalk, false, FruP4UsurperOracleScenario.YouEndureAt),
    ];

    // The second and third cycles bring no lines of their own until Paradise Lost.
    private static readonly Spoken[] P5 =
    [
        new(IllNeverStop, Pandora, true, 1.2f),
        new(0x23, Pandora, true, 42.28f),
        new(0x27, RyneBattleTalk, false, 48.38f),
        new(0x28, GaiaBattleTalk, false, 53.51f),
        new(0x29, GaiaBattleTalk, false, 90.47f),
        new(YesTogether, RyneBattleTalk, false, 96.0f),
        new(ThisCacophony, Pandora, true, 103.8f),
        new(BegoneFromMyMemories, Pandora, true, 108.4f),
        new(OurFriendWontFailUs, RyneBattleTalk, false, 133.96f),
        new(YoudBetterNot, GaiaBattleTalk, false, 138.96f),
        new(WhenNextIReturn, Pandora, true, 146.0f),
        new(WeWontGiveUpOnTheFuture, GaiaBattleTalk, false, 234.2f),
        new(LetOurPrayersBeHeard, RyneBattleTalk, false, 239.3f),
        new(IfThisPlaceCannotBeOurUtopia, Pandora, true, 244.16f),
        new(ThenNaughtInExistence, Pandora, true, 250.68f),
        new(ALittleMelodramatic, GaiaBattleTalk, false, 256.12f),
        new(YouCanWeatherThis, RyneBattleTalk, false, 261.36f),
    ];

    private static IEnumerable<TestCaseData> Phases()
    {
        yield return new TestCaseData(typeof(FruP1FatebreakerScenario), P1).SetArgDisplayNames("P1");
        yield return new TestCaseData(typeof(FruP2UsurperScenario), P2).SetArgDisplayNames("P2");
        yield return new TestCaseData(typeof(FruP3OracleScenario), P3).SetArgDisplayNames("P3");
        yield return new TestCaseData(typeof(FruP4UsurperOracleScenario), P4).SetArgDisplayNames("P4");
        yield return new TestCaseData(typeof(FruP5PandoraScenario), P5).SetArgDisplayNames("P5");
    }

    [TestCaseSource(nameof(Phases))]
    public void EachLineIsSpokenByItsSpeakerOnTheClearsTimeline(Type scenario, Spoken[] expected)
    {
        var spoken = WholeRun(scenario)
            .Where(r => r["kind"] == "director" && r["id"] == $"0x{FruBattleTalk.Director:X}")
            .Select(r =>
            {
                var p = r["p"].Split(',').Select(v => Convert.ToUInt32(v, 16)).ToArray();
                return new Spoken(p[1], p[3], p[4] != FruBattleTalk.NoActor, Float(r["t"]));
            })
            .ToList();

        Assert.Multiple(() =>
        {
            Assert.That(spoken.Select(s => (s.Line, s.Speaker, s.FromAnActor)), Is.EqualTo(expected.Select(s => (s.Line, s.Speaker, s.FromAnActor))));
            Assert.That(spoken.Select(s => s.At), Is.EqualTo(expected.Select(s => s.At)).Within(0.05f));
        });
    }

    [Test]
    public void TheFatebreakerBarksTwice()
    {
        var voices = Voices(typeof(FruP1FatebreakerScenario));
        Assert.Multiple(() =>
        {
            Assert.That(voices.Select(v => v.Id), Is.EqualTo(new[] { VoiceLineId.NoMatchForMe, VoiceLineId.AFeebleSeal }));
            Assert.That(voices.Select(v => v.At), Is.EqualTo(new[] { 14.0f, 24.5f }).Within(0.05f));
        });
    }

    [Test]
    public void TheUsurperCallsHerReapAndGaiaHerSurge()
    {
        var voices = Voices(typeof(FruP2UsurperScenario));
        Assert.Multiple(() =>
        {
            Assert.That(voices.Where(v => v.Id == VoiceLineId.ScytheKick).Select(v => v.At), Has.Some.EqualTo(101.22f).Within(0.05f));
            Assert.That(voices.Where(v => v.Id == VoiceLineId.MyPowerSurges).Select(v => v.At), Is.EqualTo(new[] { 232.77f }).Within(0.05f));
        });
    }

    [Test]
    public void TheOracleSaysAnotherLineForEachPulsar()
    {
        var voices = Voices(typeof(FruP3OracleScenario));
        Assert.That(voices.Where(v => v.Id is VoiceLineId.FirstShockwavePulsar or VoiceLineId.ShockwavePulsar).Select(v => v.Id),
            Is.EqualTo(new[] { VoiceLineId.FirstShockwavePulsar, VoiceLineId.ShockwavePulsar }));
    }

    private static List<(uint Id, float At)> Voices(Type scenario) => WholeRun(scenario)
        .Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x46")
        .Select(r => (Convert.ToUInt32(r["p"].Split(',')[0], 16), Float(r["t"])))
        .ToList();

    private static IReadOnlyList<Dictionary<string, string>> WholeRun(Type scenario)
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(scenario, 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            GodMode = true,
            Probe = p => rows = p.Fake.Timeline.Rows,
        });
        return rows;
    }

    private static float Float(string value) => float.Parse(value, CultureInfo.InvariantCulture);
}
