using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// What LPDU asks of each seat where Living Liquid leaves a choice, written from the strat's rule: each tank takes the
// Drainage tether from the tornado on its own side (the main tank the east one's, the off tank the west one's) and
// the middle one's when its side has none; each healer cleanses itself, then H1 down the party list and H2 up it. At
// the pull the main tank holds both bosses but for the first hand, and each damage dealer takes the Jagd Doll of its
// own quarter: R1 north-east, M2 south-east, M1 south-west, R2 north-west.
public class TeaP1LivingLiquidPlanTests
{
    private static readonly JobId[] HealerJobs = [JobId.WhiteMage, JobId.Scholar, JobId.Astrologian, JobId.Sage];

    private static TeaP1LivingLiquidPlan Plan(PartyRole seat = MeleeDpsA, JobId job = JobId.Dragoon) => new(seat, (uint)job);

    [Test]
    public void EachHealerCleansesItselfThenH1DownThePartyListAndH2UpIt()
    {
        var plan = Plan();

        Assert.That(plan.CleanseOrder(RegenHealer), Is.EqualTo(new[]
            { RegenHealer, MainTank, OffTank, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps }));
        Assert.That(plan.CleanseOrder(ShieldHealer), Is.EqualTo(new[]
            { ShieldHealer, CasterDps, PhysRangedDps, MeleeDpsB, MeleeDpsA, RegenHealer, OffTank, MainTank }));
    }

    [TestCase(TeaP1Tornado.West, TeaP1Tornado.East, TeaP1Tornado.East, TeaP1Tornado.West)]
    [TestCase(TeaP1Tornado.West, TeaP1Tornado.Middle, TeaP1Tornado.Middle, TeaP1Tornado.West)]
    [TestCase(TeaP1Tornado.Middle, TeaP1Tornado.East, TeaP1Tornado.East, TeaP1Tornado.Middle)]
    public void EachTankTakesItsOwnSidesTetherOrTheMiddleOne(TeaP1Tornado first, TeaP1Tornado second, TeaP1Tornado mainTanks, TeaP1Tornado offTanks)
    {
        var plan = Plan();

        Assert.That(plan.TetherOf(MainTank, [first, second]), Is.EqualTo(mainTanks));
        Assert.That(plan.TetherOf(OffTank, [first, second]), Is.EqualTo(offTanks));
        Assert.That(plan.TetherOf(MainTank, [second, first]), Is.EqualTo(mainTanks), "whatever order they are named in");
    }

    [Test]
    public void NobodyButATankHasATether([Values(RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps)] PartyRole seat)
        => Assert.That(Plan().TetherOf(seat, [TeaP1Tornado.West, TeaP1Tornado.East]), Is.Null);

    [Test]
    public void ATankWhoseTornadoesDoNotTetherHasNone()
    {
        Assert.That(Plan().TetherOf(MainTank, [TeaP1Tornado.West]), Is.Null);
        Assert.That(Plan().TetherOf(OffTank, []), Is.Null);
    }

    [Test]
    public void AHumanCleansesInAHealersSeatOnAHealersJob([Values(RegenHealer, ShieldHealer)] PartyRole seat, [ValueSource(nameof(HealerJobs))] JobId job)
        => Assert.That(Plan(seat, job).HumanCleanses, Is.True);

    [Test]
    public void AHumanOnAJobWithoutEsunaInAHealersSeatCleansesNothing([Values(RegenHealer, ShieldHealer)] PartyRole seat,
        [Values(JobId.Warrior, JobId.Monk, JobId.Bard, JobId.BlackMage)] JobId job)
        => Assert.That(Plan(seat, job).HumanCleanses, Is.False);

    [Test]
    public void AHealerOutsideAHealersSeatCleansesNothing([Values(MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps)] PartyRole seat)
        => Assert.That(Plan(seat, JobId.WhiteMage).HumanCleanses, Is.False);

    // -- The pull --

    [Test]
    public void AHumanTanksInATanksSeatOnATanksJob([Values(MainTank, OffTank)] PartyRole seat,
        [Values(JobId.Warrior, JobId.Paladin, JobId.DarkKnight, JobId.Gunbreaker)] JobId job)
        => Assert.That(Plan(seat, job).HumanTanks, Is.True);

    // Each boss walks after its seat whatever the job in it, but the run presses a tank's buttons for a seat whose job
    // has none of them.
    [Test]
    public void AHumanOnAnotherJobInATanksSeatIsHeldToNoneOfATanksPresses([Values(MainTank, OffTank)] PartyRole seat,
        [Values(JobId.Monk, JobId.WhiteMage, JobId.Bard, JobId.BlackMage)] JobId job)
        => Assert.That(Plan(seat, job).HumanTanks, Is.False);

    [Test]
    public void ATankOutsideATanksSeatTanksNothing([Values(RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps)] PartyRole seat)
        => Assert.That(Plan(seat, JobId.Warrior).HumanTanks, Is.False);

    // With the open quarter north, as the dolls stand whatever the layout: one in each quarter.
    [Test]
    public void EachDamageDealerTakesTheDollOfItsOwnQuarter()
    {
        var plan = Plan();

        Assert.That(new[] { PhysRangedDps, MeleeDpsB, MeleeDpsA, CasterDps }.Select(plan.DollOf),
            Is.EqualTo(new TeaP1Quarter?[] { TeaP1Quarter.Northeast, TeaP1Quarter.Southeast, TeaP1Quarter.Southwest, TeaP1Quarter.Northwest }));
        Assert.That(new[] { MainTank, OffTank, RegenHealer, ShieldHealer }.Select(plan.DollOf), Is.All.Null);
    }
}
