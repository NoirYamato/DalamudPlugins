using System.Globalization;
using AnoMech.Scenarios.Dsr.IntermissionRewind;
using AnoMech.Scenarios.Dsr.P1TheVault;
using AnoMech.Scenarios.Dsr.P2KingThordan;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using AnoMech.Scenarios.Dsr.P4Eyes;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using AnoMech.Scenarios.Dsr.P7DragonKing;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.P2Bjcc;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using AnoMech.Scenarios.Top.P1Omega;
using AnoMech.Scenarios.Top.P2OmegaMF;
using AnoMech.Scenarios.Top.P3OmegaReconfigured;
using AnoMech.Scenarios.Top.P4BlueScreen;
using AnoMech.Scenarios.Top.P5RunDynamis;
using AnoMech.Scenarios.Top.P6Gauntlet;
using AnoMech.Scenarios.Ucob.P2Nael;
using AnoMech.Scenarios.Ucob.P3BahamutPrime;
using AnoMech.Scenarios.Ucob.P4TwintaniaNael;
using AnoMech.Scenarios.Umad.P3ExdeathChaos;
using AnoMech.Scenarios.Umad.P5UltimaKefka;
using AnoMech.Scenarios.Uwu.P1Garuda;
using AnoMech.Scenarios.Uwu.P2Ifrit;
using AnoMech.Scenarios.Uwu.P3Titan;
using AnoMech.Scenarios.Uwu.P4Ultima;

namespace AnoMech.Tests;

// Every spoken line of the older fights' phases and of Kefka's shouts, in order: what is said, under whose name, for how
// long and when, as the logs have them against the casts around them. FRU's are FruLinesTests'.
public class SpokenLinesTests
{
    public enum Way
    {
        Box,
        Chat,
        Voice,
    }

    // One of `Lines` is said; more than one where the run rolls which. A chat line has no length, and a voice line no
    // speaker either.
    public sealed record Said(float At, Way Way, uint[] Lines, uint Speaker = 0, uint Ms = 0);

    private static Said Box(float at, uint line, uint speaker, uint ms) => new(at, Way.Box, [line], speaker, ms);
    private static Said Chat(float at, uint speaker, params uint[] lines) => new(at, Way.Chat, lines, speaker);
    private static Said Voice(float at, uint line) => new(at, Way.Voice, [line]);

    private const uint WanderingMinstrel = 4494;
    private const uint DragonKingThordan = 11319;
    private const uint Nidhogg = 3458;
    private const uint Estinien = 11312;
    private const uint Alphinaud = 4130;
    private const uint Hraesvelgr = 4954;
    private const uint Adelphel = 3634;
    private const uint Grinnaux = 3639;
    private const uint Charibert = 3642;
    private const uint Zephirin = 3633;
    private const uint KingThordan = 3632;
    private const uint Janlenoux = 3635;
    private const uint Vellguine = 3636;
    private const uint Paulecrain = 3637;
    private const uint Ignasse = 3638;
    private const uint Hermenost = 3640;
    private const uint Guerrique = 3641;
    private const uint Haumeric = 3643;
    private const uint Noudenet = 3644;
    private const uint Haurchefant = 1455;
    private const uint Vedrfolnir = 3984;
    private const uint Vidofnir = 11314;
    private const uint Darkscale = 3983;
    private const uint BruteJustice = 9216;
    private const uint CruiseChaser = 9218;
    private const uint AlexanderPrime = 9220;
    private const uint Shanoa = 9222;
    private const uint Alexander = 5174;
    private const uint PerfectAlexander = 9042;
    private const uint OmegaBeetle = 7695;
    private const uint OmegaM = 7633;
    private const uint OmegaF = 7634;
    private const uint OmegaMerging = 7666;
    private const uint OmegaFinal = 7636;
    private const uint OmegaMDynamis = 12257;
    private const uint OmegaFDynamis = 12258;
    private const uint AlphaOmega = 12256;
    private const uint Nael = 2612;
    private const uint TeraflareCount = 2664;
    private const uint Garuda = 1644;
    private const uint Ifrit = 1185;
    private const uint Titan = 1801;
    private const uint Lahabrea = 2143;
    private const uint Kefka = 7131;

    private static IEnumerable<TestCaseData> Phases()
    {
        yield return Phase<DsrP1TheVaultScenario>("DSR P1",
        [
            Chat(0.84f, Grinnaux, 3103), Chat(5.87f, Adelphel, 2519), Chat(16.88f, Adelphel, 2520), Chat(24.05f, Adelphel, 2522),
            Chat(45.47f, Grinnaux, 3107), Chat(50.51f, Grinnaux, 3105), Chat(61.74f, Adelphel, 2523), Chat(77.66f, Charibert, 3464),
            Chat(86.75f, Charibert, 3466), Chat(108.21f, Grinnaux, 3106), Chat(112.48f, Charibert, 3467), Chat(116.67f, Haurchefant, 13578),
            Chat(119.48f, Zephirin, 13579),
        ]);
        yield return Phase<DsrP2KingThordanScenario>("DSR P2",
        [
            Box(0.61f, 32623, WanderingMinstrel, 5000), Box(5.97f, 32601, KingThordan, 5000), Chat(21.36f, KingThordan, 2545), Chat(30.46f, KingThordan, 13584),
            Chat(34.07f, Ignasse, 3782), Chat(34.07f, Paulecrain, 3781), Chat(34.07f, Vellguine, 3783), Chat(38.32f, Guerrique, 2567), Chat(49.41f, Grinnaux, 2563),
            Chat(52.71f, Adelphel, 2550), Chat(52.71f, Janlenoux, 2551), Chat(58.79f, Grinnaux, 2564), Chat(59.82f, Hermenost, 2559), Chat(89.35f, KingThordan, 2545),
            Chat(98.43f, KingThordan, 13585), Chat(102.01f, Zephirin, 2549), Chat(110.27f, Adelphel, 2547), Chat(110.27f, Janlenoux, 2548),
            Box(119.53f, 32604, KingThordan, 5000), Chat(121.56f, Hermenost, 2558), Chat(121.61f, Noudenet, 2565), Chat(121.65f, Charibert, 2557),
            Chat(121.70f, Haumeric, 2561), Box(169.50f, 32605, KingThordan, 6000),
        ]);
        yield return Phase<DsrRewindScenario>("DSR Rewind",
        [
            Chat(3.35f, Grinnaux, 3106), Chat(7.62f, Charibert, 3467), Chat(11.81f, Haurchefant, 13578), Chat(14.62f, Zephirin, 13579),
            Chat(56.95f, Haurchefant, 13580),
        ]);
        yield return Phase<DsrP3NidhoggScenario>("DSR P3",
        [
            Box(0f, 32624, WanderingMinstrel, 5000), Voice(3.98f, 8201236), Box(3.98f, 32607, Nidhogg, 4000), Box(10f, 32608, Nidhogg, 4000),
            Voice(18.42f, 8201234), Chat(18.42f, Nidhogg, 13589),
        ]);
        yield return Phase<DsrP4EyesScenario>("DSR P4",
        [
            Chat(4.76f, Alphinaud, 13590), Chat(7.8f, Estinien, 13593), Chat(11.91f, Estinien, 13594), Chat(15.97f, Estinien, 13595),
            Chat(22.17f, Estinien, 13592), Box(88.85f, 32602, Nidhogg, 4000),
        ]);
        yield return Phase<DsrP5KingThordanScenario>("DSR P5",
        [
            Chat(6.37f, KingThordan, 13599), Chat(7.18f, Darkscale, 13600), Chat(7.18f, Vidofnir, 13601), Chat(7.18f, Vedrfolnir, 13602),
            Chat(22.95f, KingThordan, 13581), Voice(31.99f, 8201185), Chat(32.02f, KingThordan, 13582), Chat(35.82f, Ignasse, 3786),
            Chat(35.82f, Vellguine, 3785), Chat(49.32f, Charibert, 2557), Chat(51.42f, Grinnaux, 3803), Box(67.82f, 32627, KingThordan, 5000),
            Chat(84.31f, KingThordan, 13581), Voice(92.23f, 8201187), Chat(92.31f, KingThordan, 13583), Chat(102.55f, Zephirin, 3788),
            Chat(105.59f, Guerrique, 2567), Chat(111.68f, Charibert, 3464), Chat(117.81f, Grinnaux, 3787), Chat(117.85f, Noudenet, 2565),
            Chat(122.95f, Charibert, 3466), Box(148.85f, 32628, KingThordan, 5000), Chat(171.56f, KingThordan, 13586), Chat(180.56f, KingThordan, 13588),
            Box(185.66f, 32625, WanderingMinstrel, 5000),
        ]);
        yield return Phase<DsrP6NidhoggHraesvelgrScenario>("DSR P6",
        [
            Box(0.35f, 32625, WanderingMinstrel, 5000), Box(5.57f, 32610, Nidhogg, 4000), Box(32.4f, 32611, Hraesvelgr, 4000),
            Box(171.96f, 32612, Hraesvelgr, 4000),
        ]);
        // As his first Edge of each kind starts, and the enrage.
        yield return Phase<DsrP7DragonKingScenario>("DSR P7",
            [Box(7.95f, 32626, WanderingMinstrel, 5000), Box(14.94f, 32617, DragonKingThordan, 4000), Box(36.16f, 32618, DragonKingThordan, 4000),
            Box(60.63f, 32619, DragonKingThordan, 4000), Box(221.71f, 32620, DragonKingThordan, 4000)]);
        yield return Phase<TeaP1LivingLiquidScenario>("TEA P1", [Box(124.57f, 24000, CruiseChaser, 4000), Box(155.65f, 24001, BruteJustice, 4000)]);
        yield return Phase<TeaP2BjccScenario>("TEA P2",
            [Box(1.9f, 24001, BruteJustice, 4000), Box(80.59f, 24002, BruteJustice, 4000), Box(133.18f, 24003, BruteJustice, 4000)]);
        yield return Phase<TeaP3AlexanderPrimeScenario>("TEA P3",
        [
            Box(0.1f, 24005, AlexanderPrime, 4000), Chat(73.98f, Shanoa, 9430), Chat(74.93f, Shanoa, 9431), Box(206.73f, 24006, AlexanderPrime, 4000),
            Box(255.65f, 24007, Alexander, 4000), Box(260.59f, 24008, Alexander, 1000), Box(261.57f, 24009, Alexander, 1000),
            Box(262.57f, 24010, Alexander, 1000), Box(263.57f, 24011, Alexander, 1000), Box(264.57f, 24012, Alexander, 1000),
        ]);
        yield return Phase<TeaP4PerfectAlexanderScenario>("TEA P4",
            [Box(0.1f, 24016, PerfectAlexander, 4000), Box(60.75f, 24017, PerfectAlexander, 4000), Box(307.49f, 24018, PerfectAlexander, 4000)]);
        yield return Phase<TopP1OmegaScenario>("TOP P1", [Box(0.42f, 35800, OmegaBeetle, 6000), Box(63.76f, 35801, OmegaBeetle, 6000)]);
        yield return Phase<TopP2OmegaMFScenario>("TOP P2",
            [Box(0.61f, 35802, OmegaM, 6000), Box(28.54f, 35803, OmegaF, 6000), Box(78.29f, 35804, OmegaF, 6000)]);
        yield return Phase<TopP3OmegaReconfiguredScenario>("TOP P3",
        [
            Box(6.2f, 35805, OmegaMerging, 5000), Box(12.3f, 35806, OmegaMerging, 5000), Box(18.3f, 35807, OmegaMerging, 5000),
            Box(26.4f, 35808, OmegaFinal, 6000), Box(36.46f, 35809, OmegaFinal, 6000),
        ]);
        yield return Phase<TopP4BlueScreenScenario>("TOP P4",
        [
            Box(3f, 35810, OmegaFinal, 5000), Box(10.1f, 35811, OmegaFinal, 6000), Box(19.4f, 35812, OmegaFinal, 6000),
            Box(44.9f, 35813, OmegaFinal, 4000), Box(57f, 35814, OmegaFinal, 6000), Box(67.1f, 35815, OmegaFinal, 5000),
        ]);
        yield return Phase<TopP5RunDynamisScenario>("TOP P5",
            [
            Box(22.72f, 35817, OmegaMDynamis, 6000), Box(104.55f, 35818, OmegaMDynamis, 6000), Box(194.0f, 35819, OmegaFDynamis, 6000),
            Box(277.21f, 35820, OmegaFDynamis, 6000),
        ]);
        yield return Phase<TopP6GauntletScenario>("TOP P6",
        [
            Box(1.81f, 35828, AlphaOmega, 6000), Box(16.21f, 35829, AlphaOmega, 6000), Box(31.31f, 35831, AlphaOmega, 6000),
            Box(50.31f, 35830, AlphaOmega, 6000), Box(159.8f, 35832, AlphaOmega, 6000), Box(167.3f, 35833, AlphaOmega, 6000),
            Box(202.8f, 35834, AlphaOmega, 6000), Box(218.9f, 35835, AlphaOmega, 6000), Box(233.0f, 35836, AlphaOmega, 6000),
            Box(243.1f, 35837, AlphaOmega, 6000),
        ]);
        yield return Phase<UcobP2NaelScenario>("UCoB P2",
            [Chat(36.97f, Nael, 6492, 6493), Chat(65.32f, Nael, 6494, 6495), Chat(98.66f, Nael, 6496, 6497), Chat(137.25f, Nael, 6500, 6501)]);
        yield return Phase<UcobP3BahamutPrimeScenario>("UCoB P3", [Chat(134.12f, Nael, 6502, 6503)]);
        yield return Phase<UcobP4TwintaniaNaelScenario>("UCoB P4",
        [
            Box(1.4f, 18100, Nael, 3000), Chat(33.56f, Nael, 6504, 6505, 6506, 6507), Chat(96.31f, Nael, 6504, 6505, 6506, 6507),
            Box(137.92f, 18101, Nael, 3000), Box(144.08f, 18102, TeraflareCount, 3000), Box(149.08f, 18103, TeraflareCount, 1000),
            Box(150.06f, 18104, TeraflareCount, 1000), Box(151.04f, 18105, TeraflareCount, 1000), Box(152.07f, 18106, TeraflareCount, 1000),
            Box(153.05f, 18107, TeraflareCount, 1000),
        ]);
        yield return Phase<UwuP1GarudaScenario>("UWU P1",
        [
            Box(0.3f, 19300, Garuda, 4000), Box(73.5f, 19301, Garuda, 4000), Box(84.9f, 19302, Garuda, 4000), Box(126.8f, 19304, Garuda, 4000),
            Box(168.0f, 19303, Garuda, 4000),
        ]);
        yield return Phase<UwuP2IfritScenario>("UWU P2",
        [
            Box(12.32f, 19305, Ifrit, 4000), Box(20.42f, 19306, Ifrit, 4000), Box(36.62f, 19307, Ifrit, 4000), Box(70.2f, 19309, Ifrit, 4000),
            Box(166.5f, 19308, Ifrit, 4000),
        ]);
        yield return Phase<UwuP3TitanScenario>("UWU P3",
        [
            Box(7.92f, 19310, Titan, 4000), Box(16.06f, 19311, Titan, 4000), Box(71.1f, 19314, Titan, 4000), Box(92.38f, 19312, Titan, 4000),
            Box(175.0f, 19313, Titan, 4000),
        ]);
        yield return Phase<UwuP4UltimaScenario>("UWU P4",
        [
            Box(17.11f, 19315, Lahabrea, 4000), Box(23.22f, 19316, Lahabrea, 4000), Box(41.47f, 19317, Lahabrea, 4000),
            Box(46.05f, 19318, Lahabrea, 4000), Box(56.11f, 19319, Lahabrea, 4000), Box(58.12f, 19320, Lahabrea, 4000),
        ]);
        yield return Phase<UmadP5UltimaKefkaScenario>("DMU P5's shouts",
        [
            Voice(19.6f, 8206499), Chat(19.6f, Kefka, 19494), Voice(32.8f, 8206501), Chat(32.8f, Kefka, 19496), Voice(85.0f, 8206502),
            Chat(85.0f, Kefka, 19497), Voice(115.68f, 8206500), Chat(115.68f, Kefka, 19495),
        ]);
    }

    private static TestCaseData Phase<TScenario>(string name, Said[] lines) => new TestCaseData(typeof(TScenario), lines).SetArgDisplayNames(name);

    [TestCaseSource(nameof(Phases))]
    public void EachLineIsSpokenByItsSpeakerOnTheLogsTimeline(Type scenario, Said[] expected)
    {
        var seed = Random.Shared.Next();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(scenario, 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            GodMode = true,
            Probe = p => rows = p.Fake.Timeline.Rows,
        });
        var spoken = rows.Select(Heard).OfType<Said>().ToList();

        Assert.That(spoken, Has.Count.EqualTo(expected.Length), $"seed {seed}: {string.Join(", ", spoken.Select(said => $"{said.Lines[0]} at {said.At}"))}");
        Assert.Multiple(() =>
        {
            foreach (var (said, due) in spoken.Zip(expected))
            {
                Assert.That(due.Lines, Does.Contain(said.Lines[0]), $"seed {seed}, at {said.At}");
                Assert.That((said.Way, said.Speaker, said.Ms), Is.EqualTo((due.Way, due.Speaker, due.Ms)), $"seed {seed}, line {said.Lines[0]}");
                Assert.That(said.At, Is.EqualTo(due.At).Within(0.05f), $"seed {seed}, line {said.Lines[0]}");
            }
        });
    }

    // Kefka's lines the client voices itself (0x80000027), as a clear's video shows their box against the ones upstream timed.
    [Test]
    public void KefkaTalksThroughExdeathAndChaos()
    {
        var seed = Random.Shared.Next();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(typeof(UmadP3ExdeathChaosScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            GodMode = true,
            Probe = p => rows = p.Fake.Timeline.Rows,
        });
        var spoken = rows.Where(row => row["kind"] == "director" && row["id"] == "0x80000027")
            .Select(row => (At: float.Parse(row["t"], CultureInfo.InvariantCulture), Line: Detail(row, "values", text => Convert.ToUInt32(text.Split(',')[0], 16))))
            .ToList();
        (float At, uint Line)[] expected =
        [
            (0.1f, 21), (3.94f, 22), (63.84f, 23), (72.89f, 24), (79.88f, 47), (101.96f, 25), (123.48f, 26), (131.58f, 27), (147.04f, 28),
            (202.9f, 29), (271.13f, 30),
        ];

        Assert.That(spoken.Select(said => said.Line), Is.EqualTo(expected.Select(due => due.Line)), $"seed {seed}");
        Assert.Multiple(() =>
        {
            foreach (var (said, due) in spoken.Zip(expected)) Assert.That(said.At, Is.EqualTo(due.At).Within(0.05f), $"seed {seed}, line {said.Line}");
        });
    }

    private static Said? Heard(Dictionary<string, string> row)
    {
        var at = float.Parse(row["t"], CultureInfo.InvariantCulture);
        return row["kind"] switch
        {
            "battle_talk" => new(at, Way.Box, [uint.Parse(row["id"])], Detail(row, "speaker"), Detail(row, "duration_ms")),
            "npc_yell" => new(at, Way.Chat, [uint.Parse(row["id"])], Detail(row, "speaker")),
            "ac" or "ac_self" when row["id"] == "0x46" => new(at, Way.Voice, [Convert.ToUInt32(row["p"].Split(',')[0], 16)]),
            _ => null,
        };
    }

    private static uint Detail(Dictionary<string, string> row, string name) => Detail(row, name, uint.Parse);

    private static T Detail<T>(Dictionary<string, string> row, string name, Func<string, T> read)
        => read(row["detail"].Split(' ').Single(part => part.StartsWith(name + "=")).Split('=')[1]);
}
