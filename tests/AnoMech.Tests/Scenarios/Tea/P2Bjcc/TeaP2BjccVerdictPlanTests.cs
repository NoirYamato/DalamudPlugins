using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2NisiColour;

namespace AnoMech.Tests;

// What LPDU's split strat asks of each seat in the Verdict part, written from the strat's rule: the third pass by the
// Final Judgments, the carriers on their colours' places for Gavel and the others joining them from the side of the line
// they wait on.
public class TeaP2BjccVerdictPlanTests
{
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
