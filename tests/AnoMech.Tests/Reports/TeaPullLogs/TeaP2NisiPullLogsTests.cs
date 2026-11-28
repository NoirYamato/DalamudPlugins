using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP2TestPull;

namespace AnoMech.Tests;

public class TeaP2NisiPullLogsTests
{
    private static IEnumerable<string> TheNisiLandOnTheDamageDealers(double at = 15.96) =>
    [
        Gains(K(at), P2StatusId.FinalDecreeNisiAlpha, 36f, BruteJustice, Player(5)), Gains(K(at), P2StatusId.FinalDecreeNisiBeta, 36f, BruteJustice, Player(6)),
        Gains(K(at), P2StatusId.FinalDecreeNisiGamma, 36f, BruteJustice, Player(7)), Gains(K(at), P2StatusId.FinalDecreeNisiDelta, 36f, BruteJustice, Player(8)),
    ];

    [Test]
    public void APlayerThatTakesASecondColourDiesOfFinalSentence()
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TheNisiLandOnTheDamageDealers(),
            Gains(K(38.4), P2StatusId.FinalDecreeNisiBeta, 36f, Player(6), Player(5)),
            Hit(K(38.4), Player(5), P2ActionId.FinalSentenceInstant, Player(5), sequence: 0x51), EffectResult(K(39.2), Player(5), 0x51, 0, Centre),
        ]);

        var finding = Findings(new TeaP2NisiPullLogs(), pull).Named("A player that would hold two colours dies at once");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Matches), finding.Measured);
    }

    // The healer without a colour stands 1.2 y from the damage dealer that holds alpha, both still, and takes no copy; the
    // logging player walks in on the one holding gamma, standing still, and takes it 0.95 y from it.
    [Test]
    public void TwoPlayersStandingStillAndTheLoggingPlayerWalkingInBoundTheTouch()
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TheNisiLandOnTheDamageDealers(),
            .. Stands(5, new Vector2(0f, 5f), 17, 22), .. Stands(3, new Vector2(1.2f, 5f), 17, 22),
            .. Stands(7, new Vector2(-6f, 0f), 30, 40), .. Walks(4, new Vector2(-6f, 6f), new Vector2(-6f, 0.95f), 34, 36.0), .. Stands(4, new Vector2(-6f, 0.95f), 36.1, 40),
            Gains(K(36.0), P2StatusId.FinalDecreeNisiGamma, 36f, Player(7), Player(4)),
        ], self: Player(4));

        var finding = Findings(new TeaP2NisiPullLogs(), pull).Named("A touch passes a Nisi on");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Matches), finding.Measured);
    }

    // The logging player's copy comes as it walks away from the one holding gamma, 3.5 y off: a line that came after the
    // touch, which bounds nothing.
    [Test]
    public void TheLoggingPlayerWalkingAwayAsItsCopyComesBoundsNothing()
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TheNisiLandOnTheDamageDealers(),
            .. Stands(7, new Vector2(-6f, 0f), 30, 40), .. Walks(4, new Vector2(-6f, 1f), new Vector2(-6f, 6f), 35, 37), .. Stands(4, new Vector2(-6f, 6f), 37.1, 40),
            Gains(K(36.0), P2StatusId.FinalDecreeNisiGamma, 36f, Player(7), Player(4)),
        ], self: Player(4));

        var finding = Findings(new TeaP2NisiPullLogs(), pull).Named("A touch passes a Nisi on");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.NotInTheseLogs), finding.Measured);
    }

    [Test]
    public void AColourThatRunsOutWithNobodyToHoldItKillsNobodyThen()
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TheNisiLandOnTheDamageDealers(), Loses(K(51.96), P2StatusId.FinalDecreeNisiAlpha, BruteJustice, Player(5)),
            .. Stands(5, new Vector2(0f, 5f), 50, 56),
        ]);

        var finding = Findings(new TeaP2NisiPullLogs(), pull).Named("A colour nobody carries any more kills nobody then");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Matches), finding.Measured);
    }

    // A support dead before Judgment Nisi lands: the fight was seen giving its colour to a damage dealer.
    [Test]
    public void AColourOfADeadMemberOfTheGroupThatGoesToAnotherPlayerDiffers()
    {
        var pull = TeaP2TestPull.Of(
        [
            UpdateHp(K(1.2), Player(4), 0, Centre), Death(K(3.2), Player(4), BruteJustice),
            Gains(K(15.96), P2StatusId.FinalDecreeNisiAlpha, 36f, BruteJustice, Player(1)), Gains(K(15.96), P2StatusId.FinalDecreeNisiBeta, 36f, BruteJustice, Player(2)),
            Gains(K(15.96), P2StatusId.FinalDecreeNisiGamma, 36f, BruteJustice, Player(3)), Gains(K(15.96), P2StatusId.FinalDecreeNisiDelta, 36f, BruteJustice, Player(6)),
        ]);

        var finding = Findings(new TeaP2NisiPullLogs(), pull).Named("A member of the group dead as they land");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Differs), finding.Measured);
    }
}
