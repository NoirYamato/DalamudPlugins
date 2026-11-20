using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// What LPDU's split strat asks of each seat after Gavel, written from the strat's rule: both tanks stack at the west
// wall for Double Rocket Punch, R1 baits Super Jump alone at the east wall and steps along it once he has landed, and
// the other five walk west out of Apocalyptic Ray's reach as Super Jump's bar shows.
public class TeaP2BjccPlanTests
{
    private static readonly Func<TeaP2BjccPart, bool> SuperJumpOnly = part => part == TeaP2BjccPart.SuperJump;

    private static TeaP2BjccPlan Plan(PartyRole seat, JobId job) => new(seat, (uint)job);

    [Test]
    public void TheMainTankIsToldWhereToTakeBruteJusticeAndThatThePunchIsSharedWithTheOffTank()
    {
        var line = Plan(MainTank, JobId.Warrior).ChatLines(SuperJumpOnly).Single();

        Assert.That(line, Is.EqualTo("Your Brute Justice: he stays put while you are within 9 y of him, and beyond that walks after you until he is 8 y from you. "
                                     + "After Gavel take him to the west wall; the off tank stacks on you there, on your inward side. "
                                     + "Double Rocket Punch is a tank buster on you, shared with whoever stands within 3 y: the off tank and nobody else, "
                                     + "and it needs a cooldown up as its bar ends. Stay at the wall after it: Apocalyptic Ray reaches 25.5 y from where he lands"));
    }

    [Test]
    public void TheOffTankIsToldToStandOnTheMainTankForThePunch()
    {
        var line = Plan(OffTank, JobId.Paladin).ChatLines(SuperJumpOnly).Single();

        Assert.That(line, Is.EqualTo("Your Double Rocket Punch: stand on the main tank at the west wall, within 3 y of it as the bar ends: it is shared between the two of you, "
                                     + "and it needs a cooldown up. Cruise Chaser stays put while you are within 8.5 y of him and walks after you beyond that. "
                                     + "Stay at the wall for Apocalyptic Ray"));
    }

    // A human on another job in a tank's seat has none of a tank's cooldowns, and the punch asks it for none.
    [Test]
    public void ATankSeatOnAnotherJobIsAskedForNoCooldown([Values(MainTank, OffTank)] PartyRole seat, [Values(JobId.WhiteMage, JobId.Monk, JobId.Machinist)] JobId job)
    {
        var plan = Plan(seat, job);

        Assert.That(plan.HumanTanks, Is.False);
        Assert.That(plan.ChatLines(SuperJumpOnly).Single(), Does.Not.Contain("cooldown"));
    }

    [Test]
    public void ATankSeatOnATanksJobTanks([Values(MainTank, OffTank)] PartyRole seat, [Values(JobId.Warrior, JobId.DarkKnight, JobId.Paladin, JobId.Gunbreaker)] JobId job)
        => Assert.That(Plan(seat, job).HumanTanks, Is.True);

    [Test]
    public void ATanksJobOutsideATankSeatDoesNotTank([Values(RegenHealer, MeleeDpsA, PhysRangedDps)] PartyRole seat)
        => Assert.That(Plan(seat, JobId.Warrior).HumanTanks, Is.False);

    [Test]
    public void ThePhysicalRangedBaitsSuperJump()
    {
        var plan = Plan(PhysRangedDps, JobId.Bard);

        Assert.That(plan.BaitsSuperJump, Is.EqualTo(PhysRangedDps));
        Assert.That(plan.ChatLines(SuperJumpOnly).Single(), Is.EqualTo(
            "Your Super Jump: cross to the east wall, alone, and be the player farthest from Brute Justice as its bar ends: "
            + "he lands on that player and hits everyone else within 10 y of it. Once he has landed, step 6 to 7 y along the wall, to his side: "
            + "he then fires Apocalyptic Ray back across the arena, a wide cone 25.5 y deep, five times"));
    }

    [Test]
    public void TheOtherFiveAreToldToStayOffTheTanksAndWalkWestAsSuperJumpsBarShows([Values(RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, CasterDps)] PartyRole seat)
        => Assert.That(Plan(seat, JobId.WhiteMage).ChatLines(SuperJumpOnly).Single(), Is.EqualTo(
            "Your Super Jump and Apocalyptic Ray: stay more than 3 y from the tanks for Double Rocket Punch, and leave the east wall to the physical ranged: "
            + "Brute Justice lands on whoever is farthest from him. When Super Jump's bar shows, walk west past the D marker: the ray reaches 25.5 y from where he lands"));

    [Test]
    public void NoLineNamesADutyOfAPartTheRunDoesNotPlay([Values] PartyRole seat)
        => Assert.That(Plan(seat, JobId.Warrior).ChatLines(_ => false), Is.Empty);
}
