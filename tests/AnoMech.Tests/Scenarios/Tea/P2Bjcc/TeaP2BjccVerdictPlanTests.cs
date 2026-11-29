using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2NisiColour;

namespace AnoMech.Tests;

// What LPDU's split strat asks of each seat in the Verdict part, written from the strat's rule: the third pass by the
// Final Judgments, melee from the west and ranged from the east, the carriers on their colours' places for Gavel and
// the others joining them from the side of the line they wait on.
public class TeaP2BjccVerdictPlanTests
{
    private static readonly Func<TeaP2BjccPart, bool> VerdictOnly = part => part == TeaP2BjccPart.Verdict;

    private static TeaP2BjccPlan Plan(PartyRole seat, JobId job = JobId.Warrior) => new(seat, (uint)job);

    // The split strat board's roll, and three others that put each seat on each colour in turn.
    private static readonly IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)>[] Judgments =
    [
        TeaP2BjccStage.TheBoardsVerdict,
        [(MainTank, Beta), (OffTank, Alpha), (RegenHealer, Delta), (ShieldHealer, Gamma), (MeleeDpsA, Gamma), (MeleeDpsB, Alpha), (PhysRangedDps, Delta), (CasterDps, Beta)],
        [(MainTank, Gamma), (OffTank, Beta), (RegenHealer, Alpha), (ShieldHealer, Delta), (MeleeDpsA, Beta), (MeleeDpsB, Delta), (PhysRangedDps, Alpha), (CasterDps, Gamma)],
        [(MainTank, Delta), (OffTank, Gamma), (RegenHealer, Beta), (ShieldHealer, Alpha), (MeleeDpsA, Alpha), (MeleeDpsB, Gamma), (PhysRangedDps, Beta), (CasterDps, Delta)],
    ];

    // Each seat of the first Nisi's group holds its own first colour, the Chakrams stage's: MT blue, OT orange, H1 green,
    // H2 purple on the supports, M1 blue, M2 orange, R1 purple, R2 green on the damage dealers.
    private static Func<PartyRole, TeaP2NisiColour?> GroupAHolds(bool onTheSupports) => seat => (onTheSupports, seat) switch
    {
        (true, MainTank) or (false, MeleeDpsA) => Alpha,
        (true, OffTank) or (false, MeleeDpsB) => Beta,
        (true, RegenHealer) or (false, CasterDps) => Delta,
        (true, ShieldHealer) or (false, PhysRangedDps) => Gamma,
        _ => null,
    };

    [Test]
    public void ThePartsLinesComeWithNoOtherPartsAndNoneOfAnother([Values] PartyRole seat)
    {
        var lines = Plan(seat).ChatLines(VerdictOnly);

        Assert.That(lines, Has.Count.EqualTo(3));
        Assert.Multiple(() =>
        {
            Assert.That(lines[0], Does.StartWith("Verdict: as it lands your Final Judgment shows a colour. Gavel, at the end, needs every living player"));
            Assert.That(lines[2], Does.StartWith("Gavel's line-up, after the third stacks, carriers first"));
            Assert.That(lines, Has.None.Contain("Super Jump").And.None.Contain("clock spot"), "nothing of another part");
        });
    }

    [Test]
    public void ARunOfEveryPartWithALineGivesEachPartsLinesInTheFightsOrder([Values] PartyRole seat)
    {
        var lines = Plan(seat).ChatLines(part => part is TeaP2BjccPart.Chakrams or TeaP2BjccPart.Verdict or TeaP2BjccPart.SuperJump);

        Assert.That(lines, Has.Count.EqualTo(6));
        Assert.That(lines[0], Does.StartWith("Your clock spot"));
        Assert.That(lines[2], Does.StartWith("Verdict:"));
        Assert.That(lines[5], Is.EqualTo(Plan(seat).ChatLines(part => part == TeaP2BjccPart.SuperJump).Single()));
    }

    [TestCase(MainTank, "Your Flarethrower: stay at the north wall until the second lightning has gone off")]
    [TestCase(OffTank, "Your Cruise Chaser: now, as this part begins")]
    [TestCase(RegenHealer, "Your stacks. If you took the first water: take the second lightning beside the main tank")]
    [TestCase(MeleeDpsA, "Second water: if it is on you (you took it from the first), stay on B until the tornado rises under you")]
    [TestCase(MeleeDpsB, "Second water: if it is on you (you took it from the first), stay on B until the tornado rises under you")]
    [TestCase(PhysRangedDps, "Second water on B")]
    public void EachSeatIsToldItsOwnDutiesAsThePartBegins(PartyRole seat, string starts)
        => Assert.That(Plan(seat).ChatLines(VerdictOnly)[1], Does.StartWith(starts));

    [TestCase(MeleeDpsA, 5)]
    [TestCase(MeleeDpsB, 8)]
    public void AMeleeWithoutTheSecondWaterIsToldToStayOutOfItAndWhereItStandsForFlarethrower(PartyRole seat, int fromHisCentre)
        => Assert.That(Plan(seat).ChatLines(VerdictOnly)[1],
            Does.Contain($"if not, stay out of the second water and lightning. As Flarethrower's bar begins, stand west of Brute Justice, {fromHisCentre} y"));

    // The first water's healer takes the third lightning and keeps out of the third water; only the healer that did not
    // take the first water is told where it stands in the third water.
    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    public void OnlyTheHealerThatDidNotTakeTheFirstWaterIsToldItsSpotInTheThird(PartyRole seat)
    {
        var line = Plan(seat).ChatLines(VerdictOnly)[1];
        var split = line.IndexOf("If you did not:", StringComparison.Ordinal);

        Assert.That(split, Is.GreaterThan(0), line);
        Assert.Multiple(() =>
        {
            Assert.That(line[..split], Does.Contain("keep out of the third water").And.Not.Contain("otherwise stand"));
            Assert.That(line[split..], Does.Contain("then the third water: if it is on you").And.Contain("otherwise stand south of its carrier"));
        });
    }

    [Test]
    public void TheMainTankIsToldToBaitTheConeTowardTheTornadoAndBringBruteJusticeBesideTheLineUp()
    {
        var line = Plan(MainTank).ChatLines(VerdictOnly)[1];

        Assert.That(line, Does.Contain("about 3 y from his centre on the tornado's side, and never within 8 y of the tornado")
            .And.Contain("If Brute Justice stands east of A, first walk to halfway between A and D")
            .And.Contain("walk to just south-east of your colour's place in the line-up"));
    }

    [Test]
    public void TheOffTankIsToldToDragCruiseChaserAtOnceAndTurnHimToTheMiddle()
    {
        var line = Plan(OffTank).ChatLines(VerdictOnly)[1];

        Assert.That(line, Does.Contain("set off within about four seconds, or sprint")
            .And.Contain("as Limit Cut's bar begins he must face the middle (anywhere between due north and due east of him)")
            .And.Contain("Leave him only as Propeller Wind's bar shows"));
    }

    [TestCase(ShieldHealer, "north")]
    [TestCase(RegenHealer, "south")]
    public void EachHealerIsToldItsPlaceInTheLine(PartyRole seat, string side)
        => Assert.That(Plan(seat).ChatLines(VerdictOnly)[1], Does.Contain($"your place in the line, {side} of the middle"));

    [TestCase(MeleeDpsA, "west", "north-west")]
    [TestCase(MeleeDpsB, "west", "west")]
    [TestCase(PhysRangedDps, "east", "south")]
    [TestCase(CasterDps, "east", "south")]
    public void EachDamageDealerIsToldItsSideForThePassAndItsSpotInTheThirdWater(PartyRole seat, string comesFrom, string ofTheCarrier)
    {
        var line = Plan(seat).ChatLines(VerdictOnly)[1];

        Assert.That(line, Does.Contain($"walk onto your support from the {comesFrom}, straight in at its place in the line, not along it"));
        Assert.That(line, Does.Contain($"otherwise stand {ofTheCarrier} of its carrier, 4 to 6 y from it"));
    }

    // None of the part's lines names a reach nobody measured as the fight's own.
    [Test]
    public void NoLineNamesAnUnmeasuredReachAsTheFightsRule([Values] PartyRole seat)
    {
        var lines = Plan(seat).ChatLines(VerdictOnly);

        Assert.That(lines, Has.None.Contain("7.6").And.None.Contain("6.5").And.None.Contain("2.88").And.None.Contain("45 degrees"));
    }

    // -- The third pass --

    [Test]
    public void WithTheNisiOnTheSupportsEachDamageDealerWalksOntoTheSupportHoldingItsOwnColour()
    {
        foreach (var judgments in Judgments)
        {
            var holds = GroupAHolds(onTheSupports: true);
            foreach (var dealer in TeaP2BjccPlan.DamageDealers)
            {
                var own = judgments.Single(judged => judged.Seat == dealer).Colour;
                var support = TeaP2BjccPlan.ThirdPassPartner(dealer, judgments, holds);
                Assert.That(holds(support!.Value), Is.EqualTo(own), $"{dealer} onto the support holding its {own}");
                Assert.That(TeaP2BjccPlan.ThirdPassPartner(support.Value, judgments, holds), Is.EqualTo(dealer), $"{support} walked onto by {dealer}");
            }
        }
    }

    [Test]
    public void WithTheNisiOnTheDamageDealersEachWalksOntoTheSupportJudgedTheColourItHolds()
    {
        foreach (var judgments in Judgments)
        {
            var holds = GroupAHolds(onTheSupports: false);
            foreach (var dealer in TeaP2BjccPlan.DamageDealers)
            {
                var support = TeaP2BjccPlan.ThirdPassPartner(dealer, judgments, holds);
                Assert.That(judgments.Single(judged => judged.Seat == support).Colour, Is.EqualTo(holds(dealer)), $"{dealer} onto the support judged its {holds(dealer)}");
            }
        }
    }

    // H1's green was never given back: M1, judged green, has nobody to walk onto, and H1 nobody coming.
    [Test]
    public void AColourHeldByNobodyLeavesItsPairNobodyToPassWith()
    {
        Func<PartyRole, TeaP2NisiColour?> holds = seat => seat == RegenHealer ? null : GroupAHolds(onTheSupports: true)(seat);

        Assert.That(TeaP2BjccPlan.ThirdPassPartner(MeleeDpsA, TeaP2BjccStage.TheBoardsVerdict, holds), Is.Null);
        Assert.That(TeaP2BjccPlan.ThirdPassPartner(RegenHealer, TeaP2BjccStage.TheBoardsVerdict, holds), Is.Null);
    }

    // -- The line-up --

    // The board's roll: with the Nisi on the supports the damage dealers carry, and each support joins its own colour's;
    // the main tank from the south, from its spot beside the line-up, the lightning's healer (H2) and the second water's
    // carrier from the south, everyone else from the north.
    [TestCase(true, MainTank, CasterDps, false)]
    [TestCase(true, OffTank, MeleeDpsA, true)]
    [TestCase(true, RegenHealer, PhysRangedDps, true)]
    [TestCase(true, ShieldHealer, MeleeDpsB, false)]
    [TestCase(false, MeleeDpsA, OffTank, true)]
    [TestCase(false, MeleeDpsB, ShieldHealer, true)]
    [TestCase(false, PhysRangedDps, RegenHealer, true)]
    [TestCase(false, CasterDps, MainTank, false)]
    public void EachOfTheFirstGroupJoinsTheCarrierOfItsOwnColourFromItsSide(bool onTheSupports, PartyRole seat, PartyRole carrier, bool fromTheNorth)
    {
        var state = State(onTheSupports);
        var stacks = new TeaP2BjccThirdStacks(ShieldHealer, CasterDps, RegenHealer);

        var role = TeaP2BjccPlan.LineUpRole(seat, state, stacks);

        Assert.That((role.JoinsCarrier, role.FromTheNorth), Is.EqualTo(((PartyRole?)carrier, fromTheNorth)));
        Assert.That(TeaP2BjccPlan.LineUpRole(carrier, state, stacks).JoinsCarrier, Is.Null, "its carrier carries");
    }

    // -- The Final Judgment line --

    // With the Nisi on the supports, M1, judged green, holds nothing, and H1 holds green.
    [Test]
    public void TheJudgmentLineNamesTheSupportThatHoldsTheColourAndTheCarrier()
    {
        var line = Plan(MeleeDpsA).JudgmentLine(State(onTheSupports: true), GroupAHolds(onTheSupports: true), new TeaP2BjccThirdStacks(ShieldHealer, CasterDps, RegenHealer));

        Assert.That(line, Is.EqualTo("Your Final Judgment: green. Third pass, once the shield is down: walk onto H1, which holds green, from the west, straight in at "
                                     + "its place in the line. Gavel's line-up, east of the ice block, blue nearest it, then purple, orange and green, 3 y apart: "
                                     + "stand on green's place: come to it along your side of the line, 4 y off it, then step straight onto it; the Nisi is yours to carry"));
    }

    // With the Nisi on the damage dealers, a human M2 that gave its orange to the main tank in the first pass, and took the
    // main tank's blue in the second: it is told to give the blue it holds to the support judged blue, never the roll's pair.
    [Test]
    public void TheJudgmentLineReadsTheLiveTableNotTheRoll()
    {
        Func<PartyRole, TeaP2NisiColour?> holds = seat => seat == MeleeDpsB ? Alpha : seat == MeleeDpsA ? Beta : GroupAHolds(onTheSupports: false)(seat);

        var line = Plan(MeleeDpsB).JudgmentLine(State(onTheSupports: false), holds, new TeaP2BjccThirdStacks(ShieldHealer, CasterDps, RegenHealer));

        Assert.That(line, Does.StartWith("Your Final Judgment: orange. Third pass, once the shield is down: give your blue to the main tank, judged blue: "
                                          + "walk onto it from the west"));
        Assert.That(line, Does.EndWith("H2 carries orange: once it stands on or near its place, step onto it from the north, never along the line"));
    }

    [Test]
    public void TheJudgmentLineNamesNoHolderOfAColourNobodyHolds()
    {
        Func<PartyRole, TeaP2NisiColour?> holds = seat => seat == RegenHealer ? null : GroupAHolds(onTheSupports: true)(seat);

        var line = Plan(MeleeDpsA).JudgmentLine(State(onTheSupports: true), holds, new TeaP2BjccThirdStacks(ShieldHealer, CasterDps, RegenHealer));

        Assert.That(line, Does.Contain("walk onto the support that holds green from the west"));
    }

    // With the Nisi on the supports, H1 holds green and was judged purple: M1, judged green, comes to it, and R1 carries
    // purple.
    [Test]
    public void ASupportIsToldWhoComesToItAndWhichCarrierItJoins()
    {
        var line = Plan(RegenHealer).JudgmentLine(State(onTheSupports: true), GroupAHolds(onTheSupports: true), new TeaP2BjccThirdStacks(ShieldHealer, CasterDps, RegenHealer));

        Assert.That(line, Is.EqualTo("Your Final Judgment: purple. Third pass, once the shield is down: stand still: M1, judged green, comes to you. Gavel's line-up, "
                                     + "east of the ice block, blue nearest it, then purple, orange and green, 3 y apart: R1 carries purple: once it stands on or "
                                     + "near its place, step onto it from the north, never along the line"));
    }

    // The board's roll, the first Nisi on the supports or on the damage dealers.
    private static TeaP2BjccState State(bool onTheSupports)
    {
        var overrides = new TeaP2BjccStateOverrides
        {
            FirstNisi = onTheSupports
                ? [(MainTank, Alpha), (OffTank, Beta), (RegenHealer, Delta), (ShieldHealer, Gamma)]
                : [(MeleeDpsA, Alpha), (MeleeDpsB, Beta), (PhysRangedDps, Gamma), (CasterDps, Delta)],
            VerdictColours = TeaP2BjccStage.TheBoardsVerdict,
        };
        return new TeaP2BjccState(new Rng(1), new SimParty(), overrides);
    }
}
