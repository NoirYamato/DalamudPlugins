using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// What LPDU's split strat asks of each seat, written from the strat's rule: each damage dealer's partner for the first
// pass, the clock and the spots at the edge for the chakrams, the Enumeration stacks, and whether a human tanks.
public class TeaP2BjccPlanTests
{
    private static TeaP2BjccPlan Plan(PartyRole seat, JobId job) => new(seat, (uint)job);

    // A human on another job in a tank's seat has none of a tank's cooldowns.
    [Test]
    public void ATankSeatOnAnotherJobDoesNotTank([Values(MainTank, OffTank)] PartyRole seat, [Values(JobId.WhiteMage, JobId.Monk, JobId.Machinist)] JobId job)
        => Assert.That(Plan(seat, job).HumanTanks, Is.False);

    [Test]
    public void ATankSeatOnATanksJobTanks([Values(MainTank, OffTank)] PartyRole seat, [Values(JobId.Warrior, JobId.DarkKnight, JobId.Paladin, JobId.Gunbreaker)] JobId job)
        => Assert.That(Plan(seat, job).HumanTanks, Is.True);

    [Test]
    public void ATanksJobOutsideATankSeatDoesNotTank([Values(RegenHealer, MeleeDpsA, PhysRangedDps)] PartyRole seat)
        => Assert.That(Plan(seat, JobId.Warrior).HumanTanks, Is.False);

    // -- The Chakrams part --

    [Test]
    public void EachDamageDealersPartnerIsTheSupportCounterClockwiseOfItOnTheClock()
    {
        var pairs = new[] { (MeleeDpsA, MainTank), (MeleeDpsB, RegenHealer), (PhysRangedDps, OffTank), (CasterDps, ShieldHealer) };

        Assert.Multiple(() =>
        {
            foreach (var (damageDealer, support) in pairs)
            {
                Assert.That((TeaP2BjccPlan.PassPartner(damageDealer), TeaP2BjccPlan.PassPartner(support)), Is.EqualTo((support, damageDealer)));
                Assert.That(Wrap(TeaP2BjccPlan.ClockBearing(damageDealer) - TeaP2BjccPlan.ClockBearing(support)), Is.EqualTo(45f), $"{support} next to {damageDealer}");
            }
        });
    }

    // Every seat 50 degrees or more off both ends of the axis and 12 or more from its neighbours, the melee either side of
    // the main tank; with the chakrams north and south, the main tank 50, M1 62 and M2 74.
    [Test]
    public void EachSeatsSpotAtTheEdgeKeepsOffTheChakramsAxisAndItsNeighbours([Values] TeaP2ChakramAxis axis)
    {
        var bearings = PerRole.All.ToDictionary(seat => seat, seat => TeaP2BjccPlan.WallBearing(seat, axis));
        var ends = new[] { 45f * (int)axis, 45f * (int)axis + 180f };

        Assert.Multiple(() =>
        {
            foreach (var (seat, bearing) in bearings)
            {
                Assert.That(ends.Min(end => Apart(bearing, end)), Is.GreaterThanOrEqualTo(50f), $"{seat} at {bearing}");
                Assert.That(bearings.Where(other => other.Key != seat).Min(other => Apart(bearing, other.Value)), Is.GreaterThanOrEqualTo(12f), $"{seat} at {bearing}");
            }
            Assert.That(Apart(bearings[MeleeDpsA], bearings[MainTank]), Is.EqualTo(12f));
            Assert.That(Apart(bearings[MeleeDpsB], bearings[MainTank]), Is.EqualTo(axis == TeaP2ChakramAxis.NorthSouth ? 24f : 12f));
            if (axis == TeaP2ChakramAxis.NorthSouth)
                Assert.That((bearings[MainTank], bearings[MeleeDpsA], bearings[MeleeDpsB]), Is.EqualTo((50f, 62f, 74f)));
        });
    }

    // -- The Missile Command part --

    // Each seat's stack for each pair of 3.1: H1, M2 and M1 left and H2, R2 and R1 right, M1 and R1 trading for a pair of one
    // stack's damage dealers; the tanks in neither.
    [TestCase(MeleeDpsA, MeleeDpsB, true)]
    [TestCase(MeleeDpsA, PhysRangedDps, false)]
    [TestCase(MeleeDpsA, CasterDps, false)]
    [TestCase(MeleeDpsB, PhysRangedDps, false)]
    [TestCase(MeleeDpsB, CasterDps, false)]
    [TestCase(PhysRangedDps, CasterDps, true)]
    public void EachSeatTakesItsStackForThePair(PartyRole first, PartyRole second, bool trade)
    {
        IReadOnlyList<PartyRole> marked = [first, second];
        var left = TeaP2BjccPlan.Stack.Left;
        var right = TeaP2BjccPlan.Stack.Right;

        Assert.That(PerRole.All.Select(seat => TeaP2BjccPlan.TrioOf(seat, marked)), Is.EqualTo(new TeaP2BjccPlan.Stack?[]
        {
            null, null, left, right, trade ? right : left, left, trade ? left : right, right,
        }));
        Assert.That(marked.Select(seat => TeaP2BjccPlan.TrioOf(seat, marked)).Distinct().Count(), Is.EqualTo(2), "one marked in each stack");
    }

    private static float Wrap(float degrees) => (degrees % 360f + 360f) % 360f;

    private static float Apart(float a, float b)
    {
        var d = Wrap(a - b);
        return d > 180f ? 360f - d : d;
    }
}
