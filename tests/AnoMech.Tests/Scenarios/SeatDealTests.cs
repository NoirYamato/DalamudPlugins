using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class SeatDealTests
{
    private enum Card { One, Two, Three }

    private static readonly Card[] Cards = [Card.One, Card.Two, Card.Two, Card.Three];

    private static List<string> Deal(int count, IReadOnlyList<(PartyRole, Card)>? picks = null, Func<PartyRole, Card, bool>? canHold = null)
        => Enumerable.Range(0, count)
            .Select(seed => SeatDeal.Of(new Rng(seed), PartySeats.Light, Cards, picks ?? [], canHold))
            .Select(deal => string.Join(" ", PartySeats.Light.Roles.Select(role => deal[role]))).ToList();

    // Twelve ways to lay a one, two twos and a three on four seats.
    [Test]
    public void EveryDealIsAsLikelyAsTheNext()
    {
        var counted = Deal(6000).CountBy(deal => deal).ToList();

        Assert.That(counted, Has.Count.EqualTo(12));
        Assert.That(counted.Select(deal => deal.Value), Has.All.EqualTo(500).Within(25).Percent);
    }

    [Test]
    public void ASeatNeverGetsACardItCantHold()
        => Assert.That(Deal(200, canHold: (role, card) => role != MainTank || card == Card.Two), Has.All.StartWith("Two "));

    [Test]
    public void APickIsKeptAndOneNoDealCanGiveIsLeftOut()
    {
        var dealt = Deal(200, [(MainTank, Card.Three), (RegenHealer, Card.Three)]);

        Assert.That(dealt, Has.All.StartWith("Three "));
        Assert.That(dealt.Distinct().Count(), Is.EqualTo(3));
    }

    [Test]
    public void TheSeatsSetToACardAreItsHolders()
    {
        var setting = new PerRoleSetting<Card> { [MainTank] = Card.Two, [PhysRangedDps] = Card.Two, [OffTank] = Card.Two, [MeleeDpsA] = Card.One };

        Assert.That(setting.Held(PartySeats.Light, Card.Two), Is.EqualTo(new[] { MainTank, PhysRangedDps }));
        Assert.That(setting.Held(PartySeats.Light, Card.Three), Is.Empty);
    }
}
