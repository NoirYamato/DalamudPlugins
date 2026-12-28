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

    // The first step of each combo gives Kenki under both its names, the Fuga of a synced duty less than Fuko.
    [TestCase(7477u, 5)]
    [TestCase(36963u, 5)]
    [TestCase(7483u, 5)]
    [TestCase(25780u, 10)]
    public void AComboStarterGivesKenki(uint starter, int kenki)
    {
        using var client = new OwnActionsClient(JobId.Samurai);
        client.Press(starter);

        Assert.That(client.Gauges->Samurai.Kenki, Is.EqualTo((byte)kenki));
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

    private const uint LeyLines = 3573, Retrace = 36988;
    private const ushort CircleOfPower = 738;

    [Test]
    public void LeyLinesQuickenWhoeverStandsInThem()
    {
        using var client = new OwnActionsClient(JobId.BlackMage);
        var lines = client.Player.Position;
        client.Press(LeyLines);
        client.Tick(1f);
        Assert.That(client.Player.HasStatus(CircleOfPower), "in them");

        client.Player.SetPosition(lines + new System.Numerics.Vector3(5f, 0f, 0f));
        client.Tick(8f);
        Assert.That(client.Player.HasStatus(CircleOfPower), Is.False, "out of them");
        client.Press(Retrace);
        client.Tick(1f);
        Assert.That(client.Player.HasStatus(CircleOfPower), "with them brought along");

        client.Tick(12f);
        Assert.That(client.Player.HasStatus(CircleOfPower), Is.False, "once they are gone");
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

    // At level 80 there is no Communio to end it.
    [Test]
    public void AnEnshroudEndsWithItsLastLemureShroud()
    {
        using var client = new OwnActionsClient(JobId.Reaper, level: 80);
        client.Gauges->Reaper.Shroud = 50;
        client.Press(Enshroud);
        for (var reaping = 0; reaping < 5; reaping++)
        {
            Assert.That(client.Player.HasStatus(Enshrouded), $"before reaping {reaping + 1}");
            client.Press(reaping % 2 == 0 ? 24395u : 24396u);
            client.Tick(1.5f);
        }

        Assert.That((client.Player.HasStatus(Enshrouded), client.Gauges->Reaper.EnshroudedTimeRemaining, client.Gauges->Reaper.VoidShroud), Is.EqualTo((false, (ushort)0, (byte)0)));
    }

    private const uint BloodStalk = 24389, Gluttony = 24393, Slice = 24373, Gibbet = 24382, Soulsow = 24387;
    private const ushort SoulReaver = 2587, Executioner = 3858, Enshrouded = 2593;

    [TestCase((byte)100, Executioner, SoulReaver)]
    [TestCase((byte)90, SoulReaver, Executioner)]
    public void GluttonyGivesTheReaverOfItsLevel(byte level, int gives, int not)
    {
        using var client = new OwnActionsClient(JobId.Reaper, level);
        client.Gauges->Reaper.Soul = 100;
        client.Press(BloodStalk);
        client.Press(Gluttony);

        Assert.That((client.Player.FindStatus((ushort)gives)?.Stacks, client.Player.HasStatus((ushort)not)), Is.EqualTo(((int?)2, false)));
    }

    [TestCase(Gibbet, false)]
    [TestCase(Slice, false)]
    [TestCase(Soulsow, true)]
    public void SoulReaverNeitherStacksNorOutlastsAnotherWeaponskill(uint next, bool stays)
    {
        using var client = new OwnActionsClient(JobId.Reaper);
        client.Gauges->Reaper.Soul = 100;
        client.Press(BloodStalk);
        client.Press(BloodStalk);
        Assert.That(client.Player.FindStatus(SoulReaver)?.Stacks, Is.EqualTo(1));

        client.Press(next);
        Assert.That(client.Player.HasStatus(SoulReaver), Is.EqualTo(stays));
    }

    // -- Warrior --

    private const uint InnerRelease = 7389, FellCleave = 3549, Decimate = 3550, PrimalWrath = 36924, Maim = 37, StormsEye = 45;
    private const ushort SurgingTempest = 2677;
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

    [Test]
    public void SurgingTempestGrowsUpToAMinute()
    {
        using var client = new OwnActionsClient(JobId.Warrior);
        client.Press(InnerRelease);
        Assert.That(client.Player.HasStatus(SurgingTempest), Is.False, "nothing to add to");

        Eye();
        Assert.That(Left(), Is.EqualTo(30f).Within(0.1f));
        client.Tick(10f);
        client.Press(InnerRelease);
        Assert.That(Left(), Is.EqualTo(30f).Within(0.1f));
        Eye();
        Eye();
        Assert.That(Left(), Is.EqualTo(60f).Within(0.1f));

        float? Left() => client.Player.FindStatus(SurgingTempest)?.RemainingTime;

        void Eye()
        {
            client.SetCombo(Maim);
            client.Press(StormsEye);
        }
    }

    [TestCase(FellCleave, 5f)]
    [TestCase(Decimate, 5f)]
    [TestCase(16465u, 5f)]    // Inner Chaos
    [TestCase(16463u, 5f)]    // Chaotic Cyclone
    [TestCase(Maim, 0f)]
    public void ACleaveBringsInfuriateCloser(uint cleave, float seconds)
    {
        using var client = new OwnActionsClient(JobId.Warrior);
        client.Gauges->Warrior.BeastGauge = 100;
        (client.Recast->IsActive, client.Recast->Elapsed, client.Recast->Total) = (true, 20f, 120f);
        client.Press(cleave);

        Assert.That(client.Recast->Elapsed, Is.EqualTo(20f + seconds));
    }

    // -- Viper --

    private const uint Reawaken = 34626, Ouroboros = 34631, HuntersCoil = 34621, UncoiledFury = 34633;
    private const ushort Reawakened = 3670;

    [Test]
    public void AReawakenBelowOuroborosIsFourGenerations()
    {
        using var client = new OwnActionsClient(JobId.Viper, level: 90);
        client.Player.AddStatus(3671, 30f);
        client.Press(Reawaken);
        Assert.That(client.Gauges->Viper.AnguineTribute, Is.EqualTo((byte)4));
        for (var generation = 34627u; generation <= 34630; generation++)
        {
            Assert.That(client.Player.HasStatus(Reawakened), $"before {generation}");
            client.Press(generation);
            Assert.That((int)client.Gauges->Viper.SerpentCombo, Is.Zero, "a Legacy, which comes at level 100");
        }

        AssertReawakenOver(client);
    }

    [Test]
    public void AnOuroborosEndsTheReawakenHoweverMuchIsLeft()
    {
        using var client = new OwnActionsClient(JobId.Viper);
        client.Player.AddStatus(3671, 30f);
        client.Press(Reawaken);
        client.Press(34627);
        Assert.That(client.Gauges->Viper.AnguineTribute, Is.EqualTo((byte)4));
        client.Press(Ouroboros);

        AssertReawakenOver(client);
    }

    private static void AssertReawakenOver(OwnActionsClient client)
        => Assert.That((client.Player.HasStatus(Reawakened), client.Gauges->Viper.AnguineTribute, client.Gauges->Viper.ReawakenedTimer, (int)client.Gauges->Viper.DreadCombo),
            Is.EqualTo((false, (byte)0, (ushort)0, 0)));

    [TestCase(HuntersCoil, (byte)70, false)]
    [TestCase(HuntersCoil, (byte)80, true)]
    [TestCase(UncoiledFury, (byte)90, false)]
    [TestCase(UncoiledFury, (byte)100, true)]
    public void ACoilArmsItsTwinsOnceTheyExist(uint action, byte level, bool arms)
    {
        using var client = new OwnActionsClient(JobId.Viper, level);
        client.Gauges->Viper.RattlingCoilStacks = 3;
        client.Press(action);

        Assert.That((int)client.Gauges->Viper.SerpentCombo != 0, Is.EqualTo(arms));
    }

    // -- What a duty's level has not opened yet --

    [TestCase(JobId.Warrior, 7389u, 2624, (byte)90)]         // Inner Release, Primal Rend
    [TestCase(JobId.Warrior, 25753u, 3834, (byte)100)]       // Primal Rend, Primal Ruination
    [TestCase(JobId.Warrior, 52u, 1897, (byte)80)]           // Infuriate, Nascent Chaos
    [TestCase(JobId.Reaper, 24394u, 3857, (byte)100)]        // Enshroud, Oblatio
    [TestCase(JobId.Viper, 34647u, 3671, (byte)90)]          // Serpent's Ire, Ready to Reawaken
    [TestCase(JobId.Viper, 34633u, 3665, (byte)100)]         // Uncoiled Fury, Poised for Twinfang
    [TestCase(JobId.Summoner, 25801u, 3873, (byte)100)]      // Searing Light, Ruby's Glimmer
    [TestCase(JobId.Summoner, 25805u, 2724, (byte)90)]       // Summon Ifrit, Ifrit's Favor
    [TestCase(JobId.Astrologian, 16552u, 3893, (byte)100)]   // Divination, Divining
    [TestCase(JobId.Astrologian, 16559u, 3895, (byte)100)]   // Neutral Sect, Suntouched
    public void AFollowUpIsReadiedOnlyWhereItExists(JobId job, uint action, int status, byte from)
    {
        foreach (var level in new byte[] { 70, 80, 90, 100 })
        {
            using var client = new OwnActionsClient(job, level);
            client.Press(action);

            Assert.That(client.Player.HasStatus((ushort)status), Is.EqualTo(level >= from), $"at level {level}");
        }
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

    // A song fills by itself, whatever is on the enemy.
    [TestCase((byte)100, true)]
    [TestCase((byte)70, false)]
    public void ASongBringsRepertoireWithoutADamageOverTime(byte level, bool soulVoice)
    {
        using var client = new OwnActionsClient(JobId.Bard, level);
        client.Press(WanderersMinuet);
        client.Tick(44f);

        Assert.That((client.Gauges->Bard.Repertoire, client.Gauges->Bard.SoulVoice > 0), Is.EqualTo(((byte)3, soulVoice)));
    }

    [Test]
    public void APauseCostsASongNothing()
    {
        using var client = new OwnActionsClient(JobId.Bard);
        client.Press(WanderersMinuet);
        client.Tick(10f);
        client.Pause(12f);
        client.Tick(1f);

        Assert.That(client.Gauges->Bard.SongTimer / 1000f, Is.EqualTo(34f).Within(0.2f));
    }
}
