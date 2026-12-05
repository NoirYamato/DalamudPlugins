using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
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

    // -- Beta --

    private static readonly TeaP4BetaRole[] Baiters = [TeaP4BetaRole.DarkLong, TeaP4BetaRole.DarkNothing, TeaP4BetaRole.DarkBeacon];

    // The toolbox's spots before the march, each with its distance and bearing from its beacon.
    [TestCase(TeaP4BetaRole.LightBeacon, -6.90f, -15.80f)]
    [TestCase(TeaP4BetaRole.LightLong, 11.63f, -2.40f)]
    [TestCase(TeaP4BetaRole.LightShort, 11.42f, -2.26f)]
    [TestCase(TeaP4BetaRole.LightSharedSentence, 11.28f, -3.03f)]
    [TestCase(TeaP4BetaRole.DarkBeacon, 13.80f, -0.10f)]
    [TestCase(TeaP4BetaRole.DarkLong, 11.28f, 2.75f)]
    [TestCase(TeaP4BetaRole.DarkShort, 11.25f, -2.35f)]
    [TestCase(TeaP4BetaRole.DarkNothing, 10.47f, 0.57f)]
    public void EachRolesSpotBeforeTheMarchIsTheToolboxs(TeaP4BetaRole role, float x, float z)
        => Assert.That(TeaP4PerfectAlexanderPlan.BetaSpotOf(role), Is.EqualTo(new Vector2(x, z)));

    [TestCase(TeaP4BetaRole.LightLong, 22.87f)]
    [TestCase(TeaP4BetaRole.LightShort, 22.78f)]
    [TestCase(TeaP4BetaRole.LightSharedSentence, 22.22f)]
    [TestCase(TeaP4BetaRole.DarkLong, 3.80f)]
    [TestCase(TeaP4BetaRole.DarkShort, 3.40f)]
    [TestCase(TeaP4BetaRole.DarkNothing, 3.40f)]
    public void EachFollowerStandsItsDistanceFromItsBeacon(TeaP4BetaRole role, float distance)
    {
        var beacon = role is TeaP4BetaRole.LightLong or TeaP4BetaRole.LightShort or TeaP4BetaRole.LightSharedSentence
            ? TeaP4BetaRole.LightBeacon : TeaP4BetaRole.DarkBeacon;

        Assert.That(Vector2.Distance(TeaP4PerfectAlexanderPlan.BetaSpotOf(role), TeaP4PerfectAlexanderPlan.BetaSpotOf(beacon)),
            Is.EqualTo(distance).Within(0.01f));
    }

    [TestCase(TeaP4BetaRole.DarkLong, 0.28f, 17.48f)]
    [TestCase(TeaP4BetaRole.DarkBeacon, 16.42f, 0.35f)]
    [TestCase(TeaP4BetaRole.DarkNothing, -15.50f, -0.14f)]
    [TestCase(TeaP4BetaRole.LightShort, 0.00f, -0.21f)]
    [TestCase(TeaP4BetaRole.LightSharedSentence, 0.99f, -14.02f)]
    [TestCase(TeaP4BetaRole.LightBeacon, -7.61f, -11.42f)]
    [TestCase(TeaP4BetaRole.LightLong, 10.22f, -8.88f)]
    [TestCase(TeaP4BetaRole.DarkShort, 1.90f, -7.33f)]
    public void EachRolesSpreadIsTheToolboxs(TeaP4BetaRole role, float x, float z)
        => Assert.That(TeaP4PerfectAlexanderPlan.BetaSpotOf(role, TeaP4OpticalSightKind.Spread), Is.EqualTo(new Vector2(x, z)));

    // The tightest two spreads, the dark short's and the light Shared Sentence's, stand 6.75 y apart, outside each other's
    // 6 y circle.
    [Test]
    public void NoTwoSpreadsStandWithinACircle()
    {
        var spreads = Enum.GetValues<TeaP4BetaRole>().Select(role => TeaP4PerfectAlexanderPlan.BetaSpotOf(role, TeaP4OpticalSightKind.Spread)).ToList();
        var tightest = spreads.SelectMany((a, i) => spreads.Skip(i + 1).Select(b => Vector2.Distance(a, b))).Min();

        Assert.That(tightest, Is.EqualTo(6.75f).Within(0.01f));
        Assert.That(Vector2.Distance(TeaP4PerfectAlexanderPlan.BetaSpotOf(TeaP4BetaRole.DarkShort, TeaP4OpticalSightKind.Spread),
            TeaP4PerfectAlexanderPlan.BetaSpotOf(TeaP4BetaRole.LightSharedSentence, TeaP4OpticalSightKind.Spread)), Is.EqualTo(tightest));
    }

    // The light four stack on (-2.9, -14.9) and the dark four on (0.2, 0.1), 15.32 y apart.
    [Test]
    public void EachColourStacksOnItsCentre()
    {
        Assert.Multiple(() =>
        {
            foreach (var role in Enum.GetValues<TeaP4BetaRole>())
                Assert.That(TeaP4PerfectAlexanderPlan.BetaSpotOf(role, TeaP4OpticalSightKind.Stack),
                    Is.EqualTo(role.ToString().StartsWith("Light", StringComparison.Ordinal) ? new Vector2(-2.9f, -14.9f) : new Vector2(0.2f, 0.1f)), role.ToString());
            Assert.That(Vector2.Distance(new Vector2(-2.9f, -14.9f), new Vector2(0.2f, 0.1f)), Is.EqualTo(15.32f).Within(0.01f));
        });
    }

    [Test]
    public void TheBaitsAreTheThreeWalls()
        => Assert.That(TeaP4PerfectAlexanderPlan.BetaBaits, Is.EquivalentTo(new Dictionary<TeaP4BetaRole, Vector2>
        {
            [TeaP4BetaRole.DarkNothing] = new(-17.34f, -0.21f),
            [TeaP4BetaRole.DarkLong] = new(0.21f, 17.20f),
            [TeaP4BetaRole.DarkBeacon] = new(17.05f, -0.07f),
        }));

    // Every placement of the two healers' roles: a healer that baits no J Jump takes the middle, H2 before H1, and with
    // both baiting (3 of the 28) the light short keeps it. The seat on the middle and the light short trade spreads.
    [Test]
    public void TheMiddleSpreadGoesToAHealerThatDoesNotBait()
    {
        var roles = Enum.GetValues<TeaP4BetaRole>();
        var bothBaiting = 0;
        Assert.Multiple(() =>
        {
            foreach (var h1 in roles)
            foreach (var h2 in roles.Where(role => role != h1))
            {
                var others = roles.Where(role => role != h1 && role != h2).ToList();
                var dealt = new Dictionary<PartyRole, TeaP4BetaRole> { [RegenHealer] = h1, [ShieldHealer] = h2 };
                foreach (var (seat, nth) in PerRole.All.Where(seat => seat is not (RegenHealer or ShieldHealer)).Select((seat, nth) => (seat, nth)))
                    dealt[seat] = others[nth];
                var lightShort = dealt.Single(pair => pair.Value == TeaP4BetaRole.LightShort).Key;
                var expected = !Baiters.Contains(h2) ? ShieldHealer : !Baiters.Contains(h1) ? RegenHealer : lightShort;
                if (Baiters.Contains(h1) && Baiters.Contains(h2) && (int)h1 < (int)h2) bothBaiting++;

                var middle = TeaP4PerfectAlexanderPlan.SpreadMiddle(dealt);
                Assert.That(middle, Is.EqualTo(expected), $"H1 {h1}, H2 {h2}");
                Assert.That(TeaP4PerfectAlexanderPlan.BetaSpotOf(middle, dealt, TeaP4OpticalSightKind.Spread), Is.EqualTo(new Vector2(0f, -0.21f)));
                Assert.That(TeaP4PerfectAlexanderPlan.BetaSpotOf(lightShort, dealt, TeaP4OpticalSightKind.Spread),
                    Is.EqualTo(TeaP4PerfectAlexanderPlan.BetaSpotOf(dealt[middle], TeaP4OpticalSightKind.Spread)), $"H1 {h1}, H2 {h2}: the trade");
                foreach (var seat in PerRole.All.Where(seat => seat != middle && seat != lightShort))
                {
                    Assert.That(TeaP4PerfectAlexanderPlan.BetaSpotOf(seat, dealt, TeaP4OpticalSightKind.Spread),
                        Is.EqualTo(TeaP4PerfectAlexanderPlan.BetaSpotOf(dealt[seat], TeaP4OpticalSightKind.Spread)), $"H1 {h1}, H2 {h2}: {seat}");
                    Assert.That(TeaP4PerfectAlexanderPlan.BetaSpotOf(seat, dealt, TeaP4OpticalSightKind.Stack),
                        Is.EqualTo(TeaP4PerfectAlexanderPlan.BetaSpotOf(dealt[seat], TeaP4OpticalSightKind.Stack)), $"H1 {h1}, H2 {h2}: {seat} stacks");
                }
            }
        });
        Assert.That(bothBaiting, Is.EqualTo(3));
    }

    [TestCase(337.5f, 292.5f, TeaP4RadiantSide.East)]
    [TestCase(337.5f, 22.5f, TeaP4RadiantSide.South)]
    [TestCase(337.5f, 67.5f, TeaP4RadiantSide.West)]
    [TestCase(22.5f, 292.5f, TeaP4RadiantSide.East)]
    [TestCase(22.5f, 337.5f, TeaP4RadiantSide.South)]
    [TestCase(22.5f, 67.5f, TeaP4RadiantSide.West)]
    public void EachJumpersRadiantSacramentGoesOffOnItsSide(float northClone, float jumper, TeaP4RadiantSide side)
        => Assert.That(TeaP4PerfectAlexanderState.RadiantSideOf(jumper, northClone), Is.EqualTo(side));

    [TestCase(337.5f, 337.5f)]
    [TestCase(22.5f, 22.5f)]
    [TestCase(337.5f, 45f)]
    public void TheNorthCloneIsNoJumper(float northClone, float jumper)
        => Assert.That(() => TeaP4PerfectAlexanderState.RadiantSideOf(jumper, northClone), Throws.TypeOf<ArgumentOutOfRangeException>());
}
