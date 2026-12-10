using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P6Gauntlet;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.P6Gauntlet.TopP6LimitBreakDuty;

namespace AnoMech.Tests;

// Who presses each limit break 3 of the phase. The bots always play MT WAR, OT PLD, H1 WHM, H2 SCH, M1 DRG, M2 MNK, R1 BRD,
// R2 BLM; the human takes one seat with their own job. Tanks rank WAR > DRK > PLD > GNB and melee SAM > DRG > MNK > VPR >
// RPR > NIN; one job on both seats of a pair goes to the human, else to the earlier seat.
public class TopP6GauntletLimitBreakPlanTests
{
    [SetUp]
    public void InstallGame() => FakeGame.Install();

    // Every healer and ranged job in the seat its job sits in when no seat is picked; the tanks' and melee's are among
    // their either-seat rows.
    [TestCase(JobId.WhiteMage, RegenHealer, new[] { MagicNumber1Healer })]
    [TestCase(JobId.Astrologian, RegenHealer, new[] { MagicNumber1Healer })]
    [TestCase(JobId.Scholar, ShieldHealer, new[] { MagicNumber2Healer })]
    [TestCase(JobId.Sage, ShieldHealer, new[] { MagicNumber2Healer })]
    [TestCase(JobId.Bard, PhysRangedDps, new[] { Meteors })]
    [TestCase(JobId.Machinist, PhysRangedDps, new[] { Meteors })]
    [TestCase(JobId.Dancer, PhysRangedDps, new[] { Meteors })]
    [TestCase(JobId.BlackMage, CasterDps, new[] { Comets })]
    [TestCase(JobId.Summoner, CasterDps, new[] { Comets })]
    [TestCase(JobId.RedMage, CasterDps, new[] { Comets })]
    [TestCase(JobId.Pictomancer, CasterDps, new[] { Comets })]
    public void EachJobInItsOwnSeat(JobId job, PartyRole seat, TopP6LimitBreakDuty[] duties)
    {
        Assert.That(PartyPresets.SkipRoleForJob((uint)job), Is.EqualTo(seat), "the seat the job sits in");

        AssertTheHumanPresses(Plan(seat, job), seat, duties);
    }

    // Each tank job in either tank seat, beside the bot of the other (MT WAR, OT PLD), and what the plan gives the human;
    // the Gauntlet's tank suite plays the same rows.
    public static readonly TestCaseData[] TankJobsInEitherSeat =
    [
        new(MainTank, JobId.Warrior, new[] { CosmoMemory, MagicNumber1Tank }),
        new(MainTank, JobId.DarkKnight, new[] { CosmoMemory, MagicNumber1Tank }),
        new(MainTank, JobId.Paladin, new[] { CosmoMemory, MagicNumber1Tank }),
        new(MainTank, JobId.Gunbreaker, new[] { MagicNumber2Tank }),
        new(OffTank, JobId.Warrior, new[] { CosmoMemory, MagicNumber1Tank }),
        new(OffTank, JobId.DarkKnight, new[] { MagicNumber2Tank }),
        new(OffTank, JobId.Paladin, new[] { MagicNumber2Tank }),
        new(OffTank, JobId.Gunbreaker, new[] { MagicNumber2Tank }),
    ];

    // Each melee job in either melee seat, beside the bot of the other (M1 DRG, M2 MNK), and what the plan gives the human;
    // the Gauntlet's melee suite plays the same rows. The monk in M1 and the dragoon in M2 tie with the other seat's bot:
    // the enrage is the human's.
    public static readonly TestCaseData[] MeleeJobsInEitherSeat =
    [
        new(MeleeDpsA, JobId.Samurai, new[] { FirstDiveMelee, Enrage }),
        new(MeleeDpsA, JobId.Dragoon, new[] { FirstDiveMelee, Enrage }),
        new(MeleeDpsA, JobId.Monk, new[] { FirstDiveMelee, Enrage }),
        new(MeleeDpsA, JobId.Viper, new[] { SecondDiveMelee }),
        new(MeleeDpsA, JobId.Reaper, new[] { SecondDiveMelee }),
        new(MeleeDpsA, JobId.Ninja, new[] { SecondDiveMelee }),
        new(MeleeDpsB, JobId.Samurai, new[] { FirstDiveMelee, Enrage }),
        new(MeleeDpsB, JobId.Dragoon, new[] { FirstDiveMelee, Enrage }),
        new(MeleeDpsB, JobId.Monk, new[] { SecondDiveMelee }),
        new(MeleeDpsB, JobId.Viper, new[] { SecondDiveMelee }),
        new(MeleeDpsB, JobId.Reaper, new[] { SecondDiveMelee }),
        new(MeleeDpsB, JobId.Ninja, new[] { SecondDiveMelee }),
    ];

    [TestCaseSource(nameof(TankJobsInEitherSeat))]
    public void EachTankJobInEitherTankSeat(PartyRole seat, JobId job, TopP6LimitBreakDuty[] duties)
    {
        var plan = Plan(seat, job);
        TopP6LimitBreakDuty[] all = [CosmoMemory, MagicNumber1Tank, MagicNumber2Tank];

        AssertTheHumanPresses(plan, seat, duties);
        Assert.That(plan.DutiesOf(Other(seat)), Is.EqualTo(all.Except(duties)));
    }

    [TestCaseSource(nameof(MeleeJobsInEitherSeat))]
    public void EachMeleeJobInEitherMeleeSeat(PartyRole seat, JobId job, TopP6LimitBreakDuty[] duties)
    {
        var plan = Plan(seat, job);
        TopP6LimitBreakDuty[] all = [FirstDiveMelee, SecondDiveMelee, Enrage];

        AssertTheHumanPresses(plan, seat, duties);
        Assert.That(plan.DutiesOf(Other(seat)), Is.EqualTo(all.Except(duties)));
    }

    [TestCase(RegenHealer, JobId.Scholar, MagicNumber1Healer)]
    [TestCase(RegenHealer, JobId.Sage, MagicNumber1Healer)]
    [TestCase(ShieldHealer, JobId.WhiteMage, MagicNumber2Healer)]
    [TestCase(ShieldHealer, JobId.Astrologian, MagicNumber2Healer)]
    public void HealersGoBySeatWhateverTheirJob(PartyRole seat, JobId job, TopP6LimitBreakDuty duty)
        => Assert.That(Plan(seat, job).DutiesOf(seat), Is.EqualTo(new[] { duty }));

    // With the human elsewhere, a job on both seats of a pair goes to the earlier seat.
    [Test]
    public void BetweenTwoBotsOfOneJobTheEarlierSeatWins()
    {
        var jobs = Bots();
        jobs[(int)OffTank] = (uint)JobId.Warrior;
        jobs[(int)MeleeDpsB] = (uint)JobId.Dragoon;
        var plan = new TopP6GauntletLimitBreakPlan(jobs, CasterDps);

        Assert.That(plan.SeatOf(CosmoMemory), Is.EqualTo(MainTank));
        Assert.That(plan.SeatOf(Enrage), Is.EqualTo(MeleeDpsA));
    }

    // The bots alone: MT WAR over OT PLD, M1 DRG over M2 MNK.
    [Test]
    public void WithTheHumanElsewhereTheBotsFollowTheJobs()
    {
        var plan = Plan(PhysRangedDps, JobId.Bard);

        Assert.Multiple(() =>
        {
            Assert.That(plan.DutiesOf(MainTank), Is.EqualTo(new[] { CosmoMemory, MagicNumber1Tank }));
            Assert.That(plan.DutiesOf(OffTank), Is.EqualTo(new[] { MagicNumber2Tank }));
            Assert.That(plan.DutiesOf(RegenHealer), Is.EqualTo(new[] { MagicNumber1Healer }));
            Assert.That(plan.DutiesOf(ShieldHealer), Is.EqualTo(new[] { MagicNumber2Healer }));
            Assert.That(plan.DutiesOf(MeleeDpsA), Is.EqualTo(new[] { FirstDiveMelee, Enrage }));
            Assert.That(plan.DutiesOf(MeleeDpsB), Is.EqualTo(new[] { SecondDiveMelee }));
            Assert.That(plan.DutiesOf(PhysRangedDps), Is.EqualTo(new[] { Meteors }));
            Assert.That(plan.DutiesOf(CasterDps), Is.EqualTo(new[] { Comets }));
        });
    }

    [TestCase(MainTank, TopP6TankLimitBreaks.CosmoMemoryAndMagicNumber1, new[] { CosmoMemory, MagicNumber1Tank })]
    [TestCase(MainTank, TopP6TankLimitBreaks.CosmoMemoryAndMagicNumber2, new[] { CosmoMemory, MagicNumber2Tank })]
    [TestCase(MainTank, TopP6TankLimitBreaks.MagicNumber1, new[] { MagicNumber1Tank })]
    [TestCase(MainTank, TopP6TankLimitBreaks.MagicNumber2, new[] { MagicNumber2Tank })]
    [TestCase(OffTank, TopP6TankLimitBreaks.CosmoMemoryAndMagicNumber1, new[] { CosmoMemory, MagicNumber1Tank })]
    [TestCase(OffTank, TopP6TankLimitBreaks.CosmoMemoryAndMagicNumber2, new[] { CosmoMemory, MagicNumber2Tank })]
    [TestCase(OffTank, TopP6TankLimitBreaks.MagicNumber1, new[] { MagicNumber1Tank })]
    [TestCase(OffTank, TopP6TankLimitBreaks.MagicNumber2, new[] { MagicNumber2Tank })]
    public void TheTankRowForcesTheHumansShareAndTheOtherTankTakesTheRest(PartyRole seat, TopP6TankLimitBreaks row, TopP6LimitBreakDuty[] duties)
    {
        var plan = Plan(seat, seat == MainTank ? JobId.Gunbreaker : JobId.Paladin, tank: row);
        TopP6LimitBreakDuty[] all = [CosmoMemory, MagicNumber1Tank, MagicNumber2Tank];

        Assert.That(plan.DutiesOf(seat), Is.EqualTo(duties));
        Assert.That(plan.DutiesOf(Other(seat)), Is.EqualTo(all.Except(duties)));
    }

    [TestCase(MeleeDpsA, TopP6MeleeLimitBreaks.FirstAndTheEnrage, new[] { FirstDiveMelee, Enrage })]
    [TestCase(MeleeDpsA, TopP6MeleeLimitBreaks.SecondAndTheEnrage, new[] { SecondDiveMelee, Enrage })]
    [TestCase(MeleeDpsA, TopP6MeleeLimitBreaks.First, new[] { FirstDiveMelee })]
    [TestCase(MeleeDpsA, TopP6MeleeLimitBreaks.Second, new[] { SecondDiveMelee })]
    [TestCase(MeleeDpsB, TopP6MeleeLimitBreaks.FirstAndTheEnrage, new[] { FirstDiveMelee, Enrage })]
    [TestCase(MeleeDpsB, TopP6MeleeLimitBreaks.SecondAndTheEnrage, new[] { SecondDiveMelee, Enrage })]
    [TestCase(MeleeDpsB, TopP6MeleeLimitBreaks.First, new[] { FirstDiveMelee })]
    [TestCase(MeleeDpsB, TopP6MeleeLimitBreaks.Second, new[] { SecondDiveMelee })]
    public void TheMeleeRowForcesTheHumansShareAndTheOtherMeleeTakesTheRest(PartyRole seat, TopP6MeleeLimitBreaks row, TopP6LimitBreakDuty[] duties)
    {
        var plan = Plan(seat, JobId.Ninja, melee: row);
        TopP6LimitBreakDuty[] all = [FirstDiveMelee, SecondDiveMelee, Enrage];

        Assert.That(plan.DutiesOf(seat), Is.EqualTo(duties));
        Assert.That(plan.DutiesOf(Other(seat)), Is.EqualTo(all.Except(duties)));
    }

    [TestCase(RegenHealer, TopP6HealerLimitBreaks.MagicNumber1, MagicNumber1Healer)]
    [TestCase(RegenHealer, TopP6HealerLimitBreaks.MagicNumber2, MagicNumber2Healer)]
    [TestCase(ShieldHealer, TopP6HealerLimitBreaks.MagicNumber1, MagicNumber1Healer)]
    [TestCase(ShieldHealer, TopP6HealerLimitBreaks.MagicNumber2, MagicNumber2Healer)]
    public void TheHealerRowForcesTheHumansMagicNumberAndTheOtherHealerTakesTheOther(PartyRole seat, TopP6HealerLimitBreaks row, TopP6LimitBreakDuty duty)
    {
        var plan = Plan(seat, JobId.Sage, healer: row);
        var other = duty == MagicNumber1Healer ? MagicNumber2Healer : MagicNumber1Healer;

        Assert.That(plan.DutiesOf(seat), Is.EqualTo(new[] { duty }));
        Assert.That(plan.DutiesOf(Other(seat)), Is.EqualTo(new[] { other }));
    }

    // A row only moves the human's own pair.
    [Test]
    public void ARowForAnotherPairChangesNothing()
    {
        var plan = Plan(PhysRangedDps, JobId.Bard, TopP6TankLimitBreaks.MagicNumber2, TopP6MeleeLimitBreaks.Second, TopP6HealerLimitBreaks.MagicNumber2);
        var unforced = Plan(PhysRangedDps, JobId.Bard);

        Assert.That(Enum.GetValues<TopP6LimitBreakDuty>().Select(plan.SeatOf), Is.EqualTo(Enum.GetValues<TopP6LimitBreakDuty>().Select(unforced.SeatOf)));
    }

    // A player's Brilliant Dynamis refills once, so the two dive melees, the two Magic Number tanks and the two Magic
    // Number healers are never one player, whatever is forced, and every duty has exactly one seat.
    [Test]
    public void EverySplitKeepsEachRefillToOnePlayer(
        [Values(MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB)] PartyRole seat,
        [Values(null, TopP6TankLimitBreaks.CosmoMemoryAndMagicNumber1, TopP6TankLimitBreaks.CosmoMemoryAndMagicNumber2,
            TopP6TankLimitBreaks.MagicNumber1, TopP6TankLimitBreaks.MagicNumber2)] TopP6TankLimitBreaks? tank,
        [Values(null, TopP6MeleeLimitBreaks.FirstAndTheEnrage, TopP6MeleeLimitBreaks.SecondAndTheEnrage,
            TopP6MeleeLimitBreaks.First, TopP6MeleeLimitBreaks.Second)] TopP6MeleeLimitBreaks? melee,
        [Values(null, TopP6HealerLimitBreaks.MagicNumber1, TopP6HealerLimitBreaks.MagicNumber2)] TopP6HealerLimitBreaks? healer)
    {
        var plan = Plan(seat, (JobId)PartyPresets.Standard[(int)seat].ClassJob, tank, melee, healer);

        Assert.Multiple(() =>
        {
            Assert.That(plan.SeatOf(FirstDiveMelee), Is.Not.EqualTo(plan.SeatOf(SecondDiveMelee)));
            Assert.That(plan.SeatOf(MagicNumber1Tank), Is.Not.EqualTo(plan.SeatOf(MagicNumber2Tank)));
            Assert.That(plan.SeatOf(MagicNumber1Healer), Is.Not.EqualTo(plan.SeatOf(MagicNumber2Healer)));
            Assert.That(PerRoleSeats().SelectMany(plan.DutiesOf), Is.EquivalentTo(Enum.GetValues<TopP6LimitBreakDuty>()));
        });
    }

    // The seat counts as its bot's job, the run presses its duties, and the human is held to none.
    [TestCase(MainTank, JobId.BlackMage, JobId.Warrior, new[] { CosmoMemory, MagicNumber1Tank })]
    [TestCase(MeleeDpsB, JobId.WhiteMage, JobId.Monk, new[] { SecondDiveMelee })]
    [TestCase(PhysRangedDps, JobId.Dragoon, JobId.Bard, new[] { Meteors })]
    [TestCase(CasterDps, JobId.BlueMage, JobId.BlackMage, new[] { Comets })]
    [TestCase(RegenHealer, JobId.Paladin, JobId.WhiteMage, new[] { MagicNumber1Healer })]
    public void ASeatTheHumansJobCantPressIsTheRuns(PartyRole seat, JobId job, JobId pressedAs, TopP6LimitBreakDuty[] duties)
    {
        var plan = Plan(seat, job);

        Assert.That(plan.HumanFits, Is.False);
        Assert.That(plan.JobOf(seat), Is.EqualTo((uint)pressedAs));
        Assert.That(plan.DutiesOf(seat), Is.EqualTo(duties));
        Assert.That(Enum.GetValues<TopP6LimitBreakDuty>().Any(plan.HumanPresses), Is.False);
    }

    [Test]
    public void ASeatsOwnJobIsWhatItPressesAs()
    {
        var plan = Plan(MeleeDpsB, JobId.Samurai);

        Assert.That(plan.JobOf(MeleeDpsB), Is.EqualTo((uint)JobId.Samurai));
        Assert.That(plan.JobOf(MeleeDpsA), Is.EqualTo((uint)JobId.Dragoon));
    }

    // The Role pick Rotate seats a tank or melee player in either seat of their pair by turns: both fit the job, and the
    // duties follow the jobs against the bot beside them, each the human's to press.
    [TestCase(JobId.Warrior)]
    [TestCase(JobId.DarkKnight)]
    [TestCase(JobId.Paladin)]
    [TestCase(JobId.Gunbreaker)]
    [TestCase(JobId.Monk)]
    [TestCase(JobId.Dragoon)]
    [TestCase(JobId.Ninja)]
    [TestCase(JobId.Samurai)]
    [TestCase(JobId.Reaper)]
    [TestCase(JobId.Viper)]
    public void EachSeatRotateGivesKeepsThePlan(JobId job)
    {
        var rotation = new SeatRotation();
        var seats = new List<PartyRole>();
        for (var run = 0; run < 2; run++)
        {
            var seat = rotation.Next((uint)job);
            rotation.Played(seat);
            seats.Add(seat);
            var plan = Plan(seat, job);
            Assert.That(plan.HumanFits, Is.True, $"{seat}");
            Assert.That(plan.DutiesOf(seat), Is.Not.Empty, $"{seat}");
            Assert.That(plan.DutiesOf(seat).All(plan.HumanPresses), Is.True, $"{seat}");
        }
        Assert.That(seats.Select(Other), Is.EqualTo(seats.AsEnumerable().Reverse()));
    }

    // The settings' Auto shows what it gives the player on their job in the seat their next Start (or this run) gives
    // them, beside the bots: each tank job in either tank seat, so a tank playing Rotate sees its Magic Number change.
    [TestCase(MainTank, JobId.Warrior, "Auto (you: Cosmo Memory and Magic Number 1)")]
    [TestCase(MainTank, JobId.DarkKnight, "Auto (you: Cosmo Memory and Magic Number 1)")]
    [TestCase(MainTank, JobId.Paladin, "Auto (you: Cosmo Memory and Magic Number 1)")]
    [TestCase(MainTank, JobId.Gunbreaker, "Auto (you: Magic Number 2)")]
    [TestCase(OffTank, JobId.Warrior, "Auto (you: Cosmo Memory and Magic Number 1)")]
    [TestCase(OffTank, JobId.DarkKnight, "Auto (you: Magic Number 2)")]
    [TestCase(OffTank, JobId.Paladin, "Auto (you: Magic Number 2)")]
    [TestCase(OffTank, JobId.Gunbreaker, "Auto (you: Magic Number 2)")]
    public void TheTankRowsAutoNamesYourShare(PartyRole seat, JobId job, string label)
        => Assert.That(AutoLabel(seat, job, TopP6LimitBreakKind.Tank), Is.EqualTo(label));

    [TestCase(MeleeDpsA, JobId.Samurai, "Auto (you: First and the enrage)")]
    [TestCase(MeleeDpsA, JobId.Ninja, "Auto (you: Second only)")]
    [TestCase(MeleeDpsB, JobId.Dragoon, "Auto (you: First and the enrage)")]
    [TestCase(MeleeDpsB, JobId.Reaper, "Auto (you: Second only)")]
    public void TheMeleeRowsAutoNamesYourShare(PartyRole seat, JobId job, string label)
        => Assert.That(AutoLabel(seat, job, TopP6LimitBreakKind.Melee), Is.EqualTo(label));

    [TestCase(RegenHealer, JobId.Astrologian, "Auto (you: Magic Number 1)")]
    [TestCase(ShieldHealer, JobId.Sage, "Auto (you: Magic Number 2)")]
    [TestCase(RegenHealer, JobId.Scholar, "Auto (you: Magic Number 1)")]
    public void TheHealerRowsAutoNamesYourShare(PartyRole seat, JobId job, string label)
        => Assert.That(AutoLabel(seat, job, TopP6LimitBreakKind.Healer), Is.EqualTo(label));

    // Plain Auto with no seat known (no character, or hosting), outside the row's seats, and for a job the Role setting put
    // in a seat whose limit break it can't press, which the run presses for.
    [Test]
    public void AutoNamesNothingItDoesntGiveYou()
        => Assert.Multiple(() =>
        {
            Assert.That(TopP6GauntletSettingsWindow.AutoLabel(TopP6GauntletSettingsWindow.YourPlan(null, (uint)JobId.Warrior), TopP6LimitBreakKind.Tank),
                        Is.EqualTo("Auto"));
            Assert.That(TopP6GauntletSettingsWindow.AutoLabel(TopP6GauntletSettingsWindow.YourPlan(MainTank, 0), TopP6LimitBreakKind.Tank), Is.EqualTo("Auto"));
            Assert.That(AutoLabel(MeleeDpsA, JobId.Warrior, TopP6LimitBreakKind.Tank), Is.EqualTo("Auto"));
            Assert.That(AutoLabel(MainTank, JobId.WhiteMage, TopP6LimitBreakKind.Tank), Is.EqualTo("Auto"));
            Assert.That(AutoLabel(MainTank, JobId.Warrior, TopP6LimitBreakKind.Healer), Is.EqualTo("Auto"));
        });

    // Each share Auto shows is the one the run plays: the same plan, built as the run's is from the seats' jobs.
    [TestCaseSource(nameof(TankJobsInEitherSeat))]
    public void TheShareAutoShowsIsTheRunsPlan(PartyRole seat, JobId job, TopP6LimitBreakDuty[] duties)
    {
        var shown = TopP6GauntletLimitBreakPlan.Solo(seat, (uint)job);

        Assert.That(shown.DutiesOf(seat), Is.EqualTo(Plan(seat, job).DutiesOf(seat)).And.EqualTo(duties));
        Assert.That(Plan(seat, job, tank: shown.HumansTankShare).DutiesOf(seat), Is.EqualTo(duties), "forcing the shown share changes nothing");
    }

    private static string AutoLabel(PartyRole seat, JobId job, TopP6LimitBreakKind row)
        => TopP6GauntletSettingsWindow.AutoLabel(TopP6GauntletSettingsWindow.YourPlan(seat, (uint)job), row);

    // A run starting later begins with Spark of Dynamis on whoever already pressed with Brilliant Dynamis.
    [TestCase(FirstDiveMelee, new PartyRole[0])]
    [TestCase(Comets, new[] { MeleeDpsA, MeleeDpsB })]
    [TestCase(MagicNumber1Tank, new[] { MeleeDpsA, MeleeDpsB, CasterDps, PhysRangedDps })]
    [TestCase(Enrage, new[] { MeleeDpsA, MeleeDpsB, CasterDps, PhysRangedDps, MainTank, RegenHealer, OffTank, ShieldHealer })]
    public void SparkedBeforeCountsEveryEarlierPressButCosmoMemorys(TopP6LimitBreakDuty next, PartyRole[] sparked)
        => Assert.That(Plan(PhysRangedDps, JobId.Bard).SparkedBefore(next), Is.EquivalentTo(sparked));

    // The bots' jobs and the human's as the client has it.
    [Test]
    public void ForReadsTheSeatsJobs()
    {
        TopP6GauntletLimitBreakPlan? plan = null;
        var run = TimelineRun.Execute(world => world.Events.Add(1f, () =>
        {
            ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)JobId.Samurai;
            plan = TopP6GauntletLimitBreakPlan.For(world.Party);
        }), new TimelineRunOptions { PlayerRole = MeleeDpsB });

        Assert.That(run.Passed, run.ToString);
        Assert.That(plan!.HumanSeat, Is.EqualTo(MeleeDpsB));
        Assert.That(plan.HumanJob, Is.EqualTo((uint)JobId.Samurai));
        Assert.That(PerRoleSeats().Where(s => s != MeleeDpsB).Select(plan.JobOf),
                    Is.EqualTo(PerRoleSeats().Where(s => s != MeleeDpsB).Select(s => (uint)PartyPresets.Standard[(int)s].ClassJob)));
        Assert.That(plan.SeatOf(Enrage), Is.EqualTo(MeleeDpsB));
    }

    private static void AssertTheHumanPresses(TopP6GauntletLimitBreakPlan plan, PartyRole seat, TopP6LimitBreakDuty[] duties)
    {
        Assert.That(plan.HumanFits, Is.True);
        Assert.That(plan.DutiesOf(seat), Is.EqualTo(duties));
        Assert.That(duties.All(plan.HumanPresses), Is.True);
    }

    private static TopP6GauntletLimitBreakPlan Plan(PartyRole seat, JobId job,
        TopP6TankLimitBreaks? tank = null, TopP6MeleeLimitBreaks? melee = null, TopP6HealerLimitBreaks? healer = null)
    {
        var jobs = Bots();
        jobs[(int)seat] = (uint)job;
        return new TopP6GauntletLimitBreakPlan(jobs, seat, tank, melee, healer);
    }

    private static uint[] Bots() => PartyPresets.Standard.Select(preset => (uint)preset.ClassJob).ToArray();

    private static PartyRole[] PerRoleSeats() => Enum.GetValues<PartyRole>();

    private static PartyRole Other(PartyRole seat) => seat switch
    {
        MainTank => OffTank,
        OffTank => MainTank,
        RegenHealer => ShieldHealer,
        ShieldHealer => RegenHealer,
        MeleeDpsA => MeleeDpsB,
        _ => MeleeDpsA,
    };
}
