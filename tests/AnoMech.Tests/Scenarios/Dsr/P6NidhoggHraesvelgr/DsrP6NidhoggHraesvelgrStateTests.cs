using System.Text.Json;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.DsrP6Runs;

namespace AnoMech.Tests;

// The rolls of the dragons' phase and their settings.
public class DsrP6NidhoggHraesvelgrStateTests
{
    // The seat rows are a session's; a multiplayer test can leave one installed.
    [SetUp]
    public void PlaySolo()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = false;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    private static List<DsrP6NidhoggHraesvelgrState> Rolls(int count, Action<DsrP6NidhoggHraesvelgrStateOverrides>? set = null, PartyRole player = MainTank)
        => Enumerable.Range(1, count).Select(seed =>
        {
            DsrP6NidhoggHraesvelgrState? state = null;
            ScenarioRun.Execute(typeof(DsrP6NidhoggHraesvelgrScenario), 0, seed, new ScenarioRunOptions
            {
                StopAt = 0.05f, PlayerRole = player, WriteArtifactsOnFailure = false,
                Overrides = o => set?.Invoke((DsrP6NidhoggHraesvelgrStateOverrides)o),
                Probe = p => state ??= Scenario(p).State,
            });
            return state!;
        }).ToList();

    [Test]
    public void EveryRollComesUpEveryWayAndIsTheFights()
    {
        var rolls = Rolls(240);

        Assert.Multiple(() =>
        {
            for (var turn = 0; turn < 2; turn++)
            {
                var nth = turn;
                Assert.That(rolls.Select(roll => roll.Glow[nth]).Distinct(), Is.EquivalentTo(Enum.GetValues<DsrP6Glow>()));
                Assert.That(rolls.Select(roll => roll.HealthLead[nth]).Distinct(), Is.EquivalentTo(Enum.GetValues<DsrP6HealthLead>()));
                Assert.That(rolls.Select(roll => (roll.Wing[nth], roll.Plumes[nth])).Distinct().Count(), Is.EqualTo(4));
                Assert.That(rolls.Select(roll => roll.Band[nth]).Distinct().Count(), Is.EqualTo(2));
                Assert.That(rolls.Select(roll => roll.NidhoggStack[nth]).Distinct(), Is.EquivalentTo(new[] { RegenHealer, ShieldHealer }));
                foreach (var roll in rolls)
                {
                    Assert.That(roll.Tethers[nth].Keys, Is.EquivalentTo(NonTanks));
                    Assert.That(roll.Tethers[nth].Values.Count(breath => breath == DsrP6Breath.Fire), Is.EqualTo(3));
                }
                // All 20 ways to deal three of six.
                Assert.That(rolls.Select(roll => string.Join(" ", NonTanks.Where(role => roll.Tethers[nth][role] == DsrP6Breath.Fire))).Distinct().Count(), Is.EqualTo(20));
            }
            Assert.That(rolls.Select(roll => roll.FirstMortalVow).Distinct(), Is.EquivalentTo(new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps }));
            Assert.That(rolls.Select(roll => (roll.NidhoggDives, roll.NidhoggDivesFrom)).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolls.Select(roll => (roll.WrothFlames.CauterizeLane, roll.WrothFlames.CauterizeFromNorth)).Distinct().Count(), Is.EqualTo(6));
            Assert.That(rolls.Select(roll => roll.WrothFlames.ThirdWave).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolls.Select(roll => roll.NidhoggDivesLast).Distinct().Count(), Is.EqualTo(2));
            foreach (var roll in rolls)
                Assert.That((roll.WrothFlames.Holding(WrothFlame.Spreading).Count(), roll.WrothFlames.Holding(WrothFlame.Entangled).Count()), Is.EqualTo((4, 2)));
        });
    }

    [Test]
    public void EveryPickIsWhatIsRolled()
    {
        foreach (var roll in Rolls(12, Pin))
            Assert.Multiple(() =>
            {
                Assert.That(roll.Glow, Is.EqualTo(new[] { DsrP6Glow.Hraesvelgr, DsrP6Glow.Nidhogg }));
                Assert.That(NonTanks.Where(role => roll.Tethers[0][role] == DsrP6Breath.Fire), Is.EquivalentTo(FirstFire));
                Assert.That(NonTanks.Where(role => roll.Tethers[1][role] == DsrP6Breath.Fire), Is.EquivalentTo(SecondFire));
                Assert.That(roll.FirstMortalVow, Is.EqualTo(MeleeDpsA));
                Assert.That(roll.NidhoggStack, Is.EqualTo(new[] { RegenHealer, ShieldHealer }));
                Assert.That(roll.HealthLead, Is.EqualTo(new[] { DsrP6HealthLead.Nidhogg, DsrP6HealthLead.Hraesvelgr }));
                Assert.That(roll.Wing, Is.EqualTo(new[] { DsrP6Half.North, DsrP6Half.South }));
                Assert.That(roll.Plumes, Is.EqualTo(new[] { DsrP6Plumes.Near, DsrP6Plumes.Far }));
                Assert.That((roll.NidhoggDives, roll.NidhoggDivesFrom), Is.EqualTo((DsrP6Side.West, DsrP6Half.North)));
                Assert.That((roll.WrothFlames.CauterizeLane, roll.WrothFlames.CauterizeFromNorth), Is.EqualTo((1, false)));
                Assert.That(roll.WrothFlames.ThirdWave.RadiansFromNorth, Is.EqualTo(Direction.SE.RadiansFromNorth).Within(0.001f));
                Assert.That(roll.WrothFlames.Holding(WrothFlame.Entangled), Is.EquivalentTo(new[] { MainTank, ShieldHealer }));
                Assert.That(roll.Band, Is.EqualTo(new[] { DsrP6Band.HotTail, DsrP6Band.HotWing }));
                Assert.That(roll.NidhoggDivesLast, Is.EqualTo(DsrP6Side.West));
            });
    }

    // A pick of one thing leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        var rolled = Rolls(6);
        var picked = Rolls(6, o => o.FirstGlow = DsrP6Glow.Both);

        Assert.That(picked.Select(Rest), Is.EqualTo(rolled.Select(Rest)));

        static string Rest(DsrP6NidhoggHraesvelgrState roll)
            => $"{roll.Glow[1]} {string.Join(",", roll.Tethers.SelectMany(deal => deal.OrderBy(one => one.Key)))} {roll.FirstMortalVow} {string.Join(",", roll.NidhoggStack)} "
               + $"{string.Join(",", roll.Wing)} {string.Join(",", roll.Plumes)} {roll.NidhoggDives} {roll.NidhoggDivesFrom} {roll.WrothFlames.CauterizeLane} "
               + $"{roll.WrothFlames.ThirdWave} {string.Join(",", roll.Band)} {roll.NidhoggDivesLast} {string.Join(",", roll.AkhMornTargets)}";
    }

    // LPDU's orders by job: the first Vow a tank takes WAR, GNB, PLD, DRK, and the plume by the middle GNB, DRK, PLD, WAR;
    // the main and the off tank when their jobs say nothing. The other tank here is the party's own warrior or paladin.
    [TestCase(MainTank, JobId.Warrior, MainTank, OffTank)]
    [TestCase(MainTank, JobId.Gunbreaker, MainTank, MainTank)]
    [TestCase(MainTank, JobId.DarkKnight, OffTank, MainTank)]
    [TestCase(OffTank, JobId.Warrior, MainTank, OffTank)]
    [TestCase(OffTank, JobId.DarkKnight, MainTank, OffTank)]
    public void TheTanksJobsSayWhoTakesTheFirstVowAndTheMiddlePlume(PartyRole player, JobId job, PartyRole firstVow, PartyRole middlePlume)
    {
        var roll = Rolls(1, _ => ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job, player).Single();
        Assert.Multiple(() =>
        {
            Assert.That(roll.VowTakers.Take(2), Is.EqualTo(new[] { firstVow, firstVow == MainTank ? OffTank : MainTank }));
            Assert.That(roll.MiddlePlume, Is.EqualTo(middlePlume));
        });
    }

    // Both orders the other way round play to the end too.
    [Test]
    public void TheTanksCanTradeTheVowAndThePlumes()
        => Clears(_ => ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)JobId.DarkKnight, player: MainTank);

    [Test]
    public void NothingPickedIsNoConflictAndNorIsAPlayableDeal()
    {
        Assert.That(new DsrP6NidhoggHraesvelgrStateOverrides().Validate().Problems, Is.Empty);

        PerRole.ForceSeats = true;
        var pinned = new DsrP6NidhoggHraesvelgrStateOverrides();
        Pin(pinned);
        Assert.That(pinned.Validate().Problems, Is.Empty);
    }

    private static IEnumerable<TestCaseData> Impossible()
    {
        yield return Case("a first Vow on a tank", o => o.FirstMortalVow = OffTank);
        yield return Case("a stack on a DPS", o => o.SecondNidhoggStack = CasterDps);
        yield return Case("a tank's tether", o => o.FirstTether[MainTank] = DsrP6Breath.Ice);
        yield return Case("four fire tethers", o =>
        {
            foreach (var role in NonTanks.Take(4)) o.SecondTether[role] = DsrP6Breath.Fire;
        });
        yield return Case("five spreads", o =>
        {
            foreach (var role in PerRole.All.Take(5)) o.Flame[role] = WrothFlame.Spreading;
        });

        static TestCaseData Case(string name, Action<DsrP6NidhoggHraesvelgrStateOverrides> set) => new TestCaseData(set).SetArgDisplayNames(name);
    }

    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsAConflict(Action<DsrP6NidhoggHraesvelgrStateOverrides> set)
    {
        PerRole.ForceSeats = true;
        var overrides = new DsrP6NidhoggHraesvelgrStateOverrides();
        set(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
    }

    [Test]
    public void ThePicksSurviveJsonBothWays()
    {
        var picked = new DsrP6NidhoggHraesvelgrStateOverrides { StartFrom = DsrP6NidhoggHraesvelgrPart.WrothFlames };
        Pin(picked);
        var read = new DsrP6NidhoggHraesvelgrStateOverrides();

        Assert.That(ScenarioSettingsSync.Apply(read, ScenarioSettingsSync.Serialize(picked)!), Is.True);
        Assert.That(ScenarioSettingsSync.Serialize(read), Is.EqualTo(ScenarioSettingsSync.Serialize(picked)));
        Assert.Multiple(() =>
        {
            Assert.That(read.StartFrom, Is.EqualTo(DsrP6NidhoggHraesvelgrPart.WrothFlames));
            Assert.That(read.SecondWave, Is.EqualTo(Direction.NW));
            Assert.That(read.FirstBand, Is.EqualTo(DsrP6Band.HotTail));
            Assert.That(JsonSerializer.Serialize(new DsrP6NidhoggHraesvelgrStateOverrides()), Does.Not.Contain("AkhMornTargets").And.Not.Contain("Parts"));
        });
    }
}
