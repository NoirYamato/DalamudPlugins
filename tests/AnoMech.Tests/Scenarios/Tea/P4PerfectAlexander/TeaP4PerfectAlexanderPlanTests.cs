using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// What LPDU asks of each seat, written from the strat's rule: Optical Sight's stack groups, north MT, H2, M1 and R2 and
// south-east OT, H1, M2 and R1, with one trade when both markers fall in one group; and each set of busters' duties.
public class TeaP4PerfectAlexanderPlanTests
{
    private static IEnumerable<(PartyRole First, PartyRole Second)> EveryPair()
        => PerRole.All.SelectMany((first, i) => PerRole.All.Skip(i + 1).Select(second => (first, second)));

    [Test]
    public void EveryPairOfMarkersLeavesFourInEachGroupAndOneMarkerInEach()
    {
        Assert.That(EveryPair().Count(), Is.EqualTo(28));
        Assert.Multiple(() =>
        {
            foreach (var (first, second) in EveryPair())
            {
                var groups = TeaP4PerfectAlexanderPlan.StackGroups(first, second);
                Assert.That(groups.North.Concat(groups.SouthEast), Is.EquivalentTo(PerRole.All), $"{first} and {second}: every seat once");
                Assert.That(groups.North, Has.Count.EqualTo(4), $"{first} and {second}");
                Assert.That(groups.North.Count(seat => seat == first || seat == second), Is.EqualTo(1), $"{first} and {second}: one marker north");
            }
        });
    }

    // Six pairs in one group hold its flexer, M1 north or R1 south-east: the two flexers trade.
    [Test]
    public void AMarkedFlexerTradesWithTheOtherFlexer()
    {
        var pairs = new[]
        {
            (MainTank, MeleeDpsA), (ShieldHealer, MeleeDpsA), (MeleeDpsA, CasterDps),
            (OffTank, PhysRangedDps), (RegenHealer, PhysRangedDps), (MeleeDpsB, PhysRangedDps),
        };

        Assert.Multiple(() =>
        {
            foreach (var (first, second) in pairs)
                Assert.That(TeaP4PerfectAlexanderPlan.StackGroups(first, second).Trade, Is.EqualTo((first, second) switch
                {
                    (_, MeleeDpsA) or (MeleeDpsA, _) => (MeleeDpsA, PhysRangedDps),
                    _ => (PhysRangedDps, MeleeDpsA),
                }), $"{first} and {second}");
        });
    }

    // The other six pairs in one group hold no flexer: the later in seat order trades with the other group's flexer.
    [TestCase(MainTank, ShieldHealer, ShieldHealer, PhysRangedDps)]
    [TestCase(MainTank, CasterDps, CasterDps, PhysRangedDps)]
    [TestCase(ShieldHealer, CasterDps, CasterDps, PhysRangedDps)]
    [TestCase(OffTank, RegenHealer, RegenHealer, MeleeDpsA)]
    [TestCase(OffTank, MeleeDpsB, MeleeDpsB, MeleeDpsA)]
    [TestCase(RegenHealer, MeleeDpsB, MeleeDpsB, MeleeDpsA)]
    public void WithNoFlexerMarkedTheLaterSeatTradesWithTheOtherGroupsFlexer(PartyRole first, PartyRole second, PartyRole trades, PartyRole with)
    {
        Assert.That(TeaP4PerfectAlexanderPlan.StackGroups(first, second).Trade, Is.EqualTo((trades, with)));
        Assert.That(TeaP4PerfectAlexanderPlan.StackGroups(second, first).Trade, Is.EqualTo((trades, with)), "whichever is marked first");
    }

    [Test]
    public void SixteenPairsSplitAcrossTheGroupsTradeNothing()
    {
        var north = new[] { MainTank, ShieldHealer, MeleeDpsA, CasterDps };
        var split = EveryPair().Where(pair => north.Contains(pair.First) != north.Contains(pair.Second)).ToList();

        Assert.That(split, Has.Count.EqualTo(16));
        Assert.Multiple(() =>
        {
            foreach (var (first, second) in split)
            {
                var groups = TeaP4PerfectAlexanderPlan.StackGroups(first, second);
                Assert.That(groups.Trade, Is.Null, $"{first} and {second}");
                Assert.That(groups.North, Is.EqualTo(north), $"{first} and {second}");
            }
        });
    }

    // -- The busters, times on the fight's clock --

    [Test]
    public void TheFirstSetsMainTankHoldsAndTheOffTankSharesThenStepsBackAndProvokes()
    {
        var duty = TeaP4PerfectAlexanderPlan.BusterDuty(1);

        Assert.Multiple(() =>
        {
            Assert.That((duty.Holds, duty.HolderSpot), Is.EqualTo((MainTank, new Vector2(-0.2f, -10.3f))));
            Assert.That((duty.Shares, duty.SharerSpot, duty.SharerGoesAt, duty.SharerStepsBackAt, duty.BackTo),
                Is.EqualTo(((PartyRole?)OffTank, (Vector2?)new Vector2(1.8f, -10.3f), (float?)111.77f, (float?)120.04f, (Vector2?)new Vector2(8.2f, -1.2f))));
            Assert.That((duty.Invulnerable, duty.InvulnerableAt), Is.EqualTo(((PartyRole?)null, (float?)null)));
            Assert.That((duty.Provokes, duty.ProvokesAt), Is.EqualTo((OffTank, 121.14f)));
            Assert.That((duty.HolderStepsOutAt, duty.HolderStepsBackAt), Is.EqualTo(((float?)null, (float?)null)));
        });
    }

    [Test]
    public void TheSecondSetsOffTankStepsOutHoldsUnderItsInvulnerabilityAndStepsBack()
    {
        var duty = TeaP4PerfectAlexanderPlan.BusterDuty(2);

        Assert.Multiple(() =>
        {
            Assert.That((duty.Holds, duty.HolderSpot), Is.EqualTo((OffTank, new Vector2(9.7f, -1.2f))));
            Assert.That((duty.HolderStepsOutAt, duty.HolderStepsBackAt, duty.BackTo),
                Is.EqualTo(((float?)209.1f, (float?)221.5f, (Vector2?)new Vector2(8.2f, -1.2f))));
            Assert.That((duty.Shares, duty.SharerSpot, duty.SharerGoesAt, duty.SharerStepsBackAt),
                Is.EqualTo(((PartyRole?)null, (Vector2?)null, (float?)null, (float?)null)));
            Assert.That((duty.Invulnerable, duty.InvulnerableAt), Is.EqualTo(((PartyRole?)OffTank, (float?)212.0f)));
            Assert.That((duty.Provokes, duty.ProvokesAt), Is.EqualTo((MainTank, 218.5f)));
        });
    }

    [Test]
    public void TheThirdSetsMainTankHoldsUnderItsInvulnerabilityAndTheOffTankProvokes()
    {
        var duty = TeaP4PerfectAlexanderPlan.BusterDuty(3);

        Assert.Multiple(() =>
        {
            Assert.That((duty.Holds, duty.HolderSpot), Is.EqualTo((MainTank, new Vector2(-0.2f, -10.3f))));
            Assert.That((duty.Shares, duty.HolderStepsOutAt, duty.HolderStepsBackAt, duty.BackTo),
                Is.EqualTo(((PartyRole?)null, (float?)null, (float?)null, (Vector2?)null)));
            Assert.That((duty.Invulnerable, duty.InvulnerableAt), Is.EqualTo(((PartyRole?)MainTank, (float?)258.0f)));
            Assert.That((duty.Provokes, duty.ProvokesAt), Is.EqualTo((OffTank, 264.3f)));
        });
    }

    // Each set's Provoke hands him to the other tank, which holds the next set.
    [Test]
    public void EachSetsProvokerHoldsTheNext()
    {
        Assert.That(TeaP4PerfectAlexanderPlan.BusterDuty(1).Provokes, Is.EqualTo(TeaP4PerfectAlexanderPlan.BusterDuty(2).Holds));
        Assert.That(TeaP4PerfectAlexanderPlan.BusterDuty(2).Provokes, Is.EqualTo(TeaP4PerfectAlexanderPlan.BusterDuty(3).Holds));
    }

    [TestCase(0)]
    [TestCase(4)]
    public void ThereAreThreeSets(int set)
        => Assert.That(() => TeaP4PerfectAlexanderPlan.BusterDuty(set), Throws.TypeOf<ArgumentOutOfRangeException>());
}
