using AnoMech.Core.UserActions;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Tests;

// What the replays of real pulls (JobReplayTests) don't press or don't reach.
public unsafe class JobStateTests
{
    // -- Samurai --

    private const uint Hakaze = 7477, Yukikaze = 7480, Gekko = 7481, Kasha = 7482, Mangetsu = 7484, Oka = 7485;
    private const uint Hagakure = 7495, Meikyo = 7499;

    [TestCase(new uint[0], 0)]
    [TestCase(new[] { Gekko }, 10)]
    [TestCase(new[] { Gekko, Kasha }, 20)]
    [TestCase(new[] { Mangetsu, Oka, Yukikaze }, 30)]
    public void HagakureTurnsEachSenIntoTenKenki(uint[] finishers, int kenki)
    {
        using var client = new OwnActionsClient(JobId.Samurai);
        client.Press(Meikyo);
        foreach (var finisher in finishers) client.Press(finisher);
        client.Gauges->Samurai.Kenki = 5;

        client.Press(Hagakure);

        Assert.That((client.Gauges->Samurai.Kenki, client.Gauges->Samurai.SenFlags), Is.EqualTo(((byte)(5 + kenki), SenFlags.None)));
    }

    [Test]
    public void MeikyoMeetsThreeCombosAndNoMore()
    {
        using var client = new OwnActionsClient(JobId.Samurai);
        client.Press(Gekko);
        Assert.That(client.Gauges->Samurai.SenFlags, Is.EqualTo(SenFlags.None), "off its combo");

        client.Press(Meikyo);
        client.Press(Gekko);
        client.Press(Kasha);
        Assert.That(client.Gauges->Samurai.SenFlags, Is.EqualTo(SenFlags.Getsu | SenFlags.Ka));
        client.Press(Hagakure);
        client.Press(Yukikaze);
        client.Press(Hagakure);
        client.Press(Gekko);

        Assert.That(client.Gauges->Samurai.SenFlags, Is.EqualTo(SenFlags.None), "the fourth");
        Assert.That(client.Player.HasStatus(1233), Is.False);
    }

    // Tenka Goken, Midare Setsugekka and the Tendo two, each with the Kaeshi that repeats it.
    private static readonly (uint Iaijutsu, uint Kaeshi, ushort Ready)[] Tsubame = [(7488, 16485, 3852), (7487, 16486, 4216), (36965, 36967, 4217), (36966, 36968, 4218)];

    [Test]
    public void EachIaijutsuReadiesItsOwnKaeshi([Values(0, 1, 2, 3)] int which)
    {
        using var client = new OwnActionsClient(JobId.Samurai);
        var (iaijutsu, kaeshi, ready) = Tsubame[which];
        client.Press(iaijutsu);
        Assert.That(Tsubame.Where(t => client.Player.HasStatus(t.Ready)).Select(t => t.Ready), Is.EqualTo(new[] { ready }));

        foreach (var other in Tsubame.Where(t => t.Ready != ready)) client.Press(other.Kaeshi);
        Assert.That(client.Player.HasStatus(ready), "after the others' Kaeshi");
        client.Press(kaeshi);
        Assert.That(client.Player.HasStatus(ready), Is.False);
    }

    // -- Summoner --

    private const uint SummonBahamut = 7427, SummonPhoenix = 25831, SolarBahamut = 36992, Ifrit = 25838, Titan = 25839, RubyRite = 25823;
    private const AetherFlags Gems = AetherFlags.IfritReady | AetherFlags.TitanReady | AetherFlags.GarudaReady;

    [TestCase(SummonBahamut)]
    [TestCase(SummonPhoenix)]
    [TestCase(SolarBahamut)]
    public void EveryDemiSummonGivesTheThreeGems(uint demi)
    {
        using var client = new OwnActionsClient(JobId.Summoner);
        client.Press(demi);
        Assert.That(client.Gauges->Summoner.AetherFlags & Gems, Is.EqualTo(Gems));

        client.Press(Ifrit);
        Assert.That(client.Gauges->Summoner.AetherFlags & Gems, Is.EqualTo(AetherFlags.TitanReady | AetherFlags.GarudaReady));
    }

    // At level 90 there is no Solar Bahamut, and Phoenix and Bahamut take turns.
    [Test]
    public void BelowLevelAHundredPhoenixFollowsBahamut()
    {
        using var client = new OwnActionsClient(JobId.Summoner, level: 90);
        client.Press(SummonBahamut);
        client.Tick(15.5f);
        Assert.That(client.Gauges->Summoner.AetherFlags & ~Gems, Is.EqualTo(AetherFlags.PhoenixPrimed));
        client.Press(SummonPhoenix);
        client.Tick(15.5f);

        Assert.That(client.Gauges->Summoner.AetherFlags & ~Gems, Is.EqualTo(AetherFlags.None));
    }

    [Test]
    public void AnAttunementLeftUnspentRunsOut()
    {
        using var client = new OwnActionsClient(JobId.Summoner);
        client.Press(SolarBahamut);
        client.Tick(16f);
        client.Press(Titan);
        client.Tick(29f);
        Assert.That(client.Gauges->Summoner.AttunementCount, Is.EqualTo(4));
        client.Tick(1.5f);

        Assert.That((client.Gauges->Summoner.AttunementCount, client.Gauges->Summoner.AttunementType, client.Gauges->Summoner.AttunementTimer), Is.EqualTo(((byte)0, (byte)0, (ushort)0)));
    }

    // -- Black Mage --

    private const uint FireIII = 152, BlizzardIII = 154, FireIV = 3577;

    [Test]
    public void AstralFireStaysUntilSomethingEndsIt()
    {
        using var client = new OwnActionsClient(JobId.BlackMage);
        client.Press(FireIII);
        client.Tick(65f);
        Assert.That((client.Gauges->BlackMage.ElementStance, client.Gauges->BlackMage.EnochianActive, client.Gauges->BlackMage.PolyglotStacks), Is.EqualTo(((sbyte)3, true, (byte)2)));

        client.Press(BlizzardIII);
        Assert.That(client.Gauges->BlackMage.ElementStance, Is.EqualTo((sbyte)-3));
    }

    [Test]
    public void NoPolyglotComesWithoutAnElement()
    {
        using var client = new OwnActionsClient(JobId.BlackMage);
        client.Tick(65f);

        Assert.That(client.Gauges->BlackMage.PolyglotStacks, Is.Zero);
    }

    // The client counts down through a pause of the sim's, and is shown the sim's own time after it.
    [Test]
    public void APauseCostsThePolyglotNothing()
    {
        using var client = new OwnActionsClient(JobId.BlackMage);
        client.Press(FireIII);
        client.Tick(10f);
        client.Pause(12f);
        client.Tick(1f);
        Assert.That(client.Gauges->BlackMage.EnochianTimer / 1000f, Is.EqualTo(19f).Within(0.2f));
        client.Tick(20f);

        Assert.That(client.Gauges->BlackMage.PolyglotStacks, Is.EqualTo((byte)1));
    }

    // -- Reaper --

    private const uint ArcaneCircle = 24405, PlentifulHarvest = 24385, Enshroud = 24394;
    private const ushort ImmortalSacrifice = 2592;

    [Test]
    public void ArcaneCircleOpensPlentifulHarvestWithAStackForEachMemberAlive()
    {
        using var client = new OwnActionsClient(JobId.Reaper);
        client.Press(ArcaneCircle);
        Assert.That(client.Player.HasStatus(ImmortalSacrifice), Is.False);
        client.Tick(3f);
        Assert.That(client.Player.FindStatus(ImmortalSacrifice)?.Stacks, Is.EqualTo(8));

        client.Press(PlentifulHarvest);
        Assert.That(client.Player.HasStatus(ImmortalSacrifice), Is.False);
    }

    [Test]
    public void AnEnshroudLeftUnspentRunsOut()
    {
        using var client = new OwnActionsClient(JobId.Reaper);
        client.Gauges->Reaper.Shroud = 50;
        client.Press(Enshroud);
        client.Tick(29f);
        Assert.That((client.Gauges->Reaper.LemureShroud, client.Gauges->Reaper.EnshroudedTimeRemaining > 0), Is.EqualTo(((byte)5, true)));
        client.Tick(1.5f);

        Assert.That((client.Gauges->Reaper.LemureShroud, client.Gauges->Reaper.EnshroudedTimeRemaining), Is.EqualTo(((byte)0, (ushort)0)));
    }

    // -- Warrior --

    private const uint InnerRelease = 7389, FellCleave = 3549, Decimate = 3550, PrimalWrath = 36924;
    private const ushort BurgeoningFury = 3833, Wrathful = 3901;

    [TestCase((byte)100, true)]
    [TestCase((byte)95, false)]
    public void ThreeCleavesUnderInnerReleaseOpenPrimalWrath(byte level, bool opens)
    {
        using var client = new OwnActionsClient(JobId.Warrior, level);
        client.Press(InnerRelease);
        client.Press(FellCleave);
        client.Press(Decimate);
        Assert.That(client.Player.FindStatus(BurgeoningFury)?.Stacks, Is.EqualTo(opens ? 2 : null));
        client.Press(FellCleave);
        Assert.That((client.Player.HasStatus(Wrathful), client.Player.HasStatus(BurgeoningFury)), Is.EqualTo((opens, false)));

        client.Press(PrimalWrath);
        Assert.That(client.Player.HasStatus(Wrathful), Is.False);
    }

    [Test]
    public void ACleaveOutsideInnerReleaseBuildsNoFury()
    {
        using var client = new OwnActionsClient(JobId.Warrior);
        client.Gauges->Warrior.BeastGauge = 100;
        client.Press(FellCleave);

        Assert.That(client.Player.HasStatus(BurgeoningFury), Is.False);
    }

    // -- Bard --

    private const uint MagesBallad = 114, ArmysPaeon = 116, WanderersMinuet = 3559, RadiantFinale = 25785;
    private const SongFlags Codas = SongFlags.MagesBalladCoda | SongFlags.ArmysPaeonCoda | SongFlags.WanderersMinuetCoda;

    [TestCase((byte)100, 3)]
    [TestCase((byte)89, 0)]
    public void EachSongLeavesItsCodaForRadiantFinale(byte level, int codas)
    {
        using var client = new OwnActionsClient(JobId.Bard, level);
        client.Press(WanderersMinuet);
        client.Press(MagesBallad);
        client.Press(ArmysPaeon);
        Assert.That(System.Numerics.BitOperations.PopCount((uint)(client.Gauges->Bard.SongFlags & Codas)), Is.EqualTo(codas));

        client.Press(RadiantFinale);
        Assert.That((client.Gauges->Bard.SongFlags & Codas, client.Gauges->Bard.RadiantFinaleCoda), Is.EqualTo((SongFlags.None, (byte)codas)));
    }
}
