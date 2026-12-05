using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP4TestPull;

namespace AnoMech.Tests;

public class TeaP4FinalWordPullLogsTests
{
    private const double Ordain = 24.6;

    // The Final Word's dealing at P 14.9: the light followers 5, 6 and 7, the light beacon 3, the dark followers 1, 2 and 8,
    // the dark beacon 4, each for `lasts` seconds from none.
    private static IEnumerable<string> Dealt(float lasts = 10f) =>
    [
        .. new[] { 5, 6, 7 }.Select(seat => Gains(P(14.9), P4StatusId.ContactProhibition, lasts, ActorIds.None, Player(seat))),
        Gains(P(14.9), P4StatusId.ContactRegulation, lasts, ActorIds.None, Player(3)),
        .. new[] { 1, 2, 8 }.Select(seat => Gains(P(14.9), P4StatusId.EscapeProhibition, lasts, ActorIds.None, Player(seat))),
        Gains(P(14.9), P4StatusId.EscapeDetection, lasts, ActorIds.None, Player(4)),
    ];

    // A dark follower (seat 5) 3 y south of its beacon (seat 3) marching south for 20 y, its walk eased out or steady.
    private static TeaPull March(bool eased) => TeaP4TestPull.Of(
    [
        Gains(P(Ordain), P4StatusId.EscapeProhibitionOrdained, 5f, Player(3), Player(5)),
        Gains(P(Ordain), P4StatusId.EscapeDetectionOrdained, 5f, ActorIds.None, Player(3)),
        .. Stands(3, Vector2.Zero, Ordain - 2, Ordain + 8),
        .. Stands(5, new Vector2(0f, 3f), Ordain - 2, Ordain + P4Duration.MarchStandstill),
        .. Walks(5, new Vector2(0f, 3f), new Vector2(0f, 23f), Ordain + P4Duration.MarchStandstill, Ordain + P4Duration.MarchStandstill + P4Duration.MarchPush,
            eased ? t => 1 - (1 - t) * (1 - t) : null),
        .. Stands(5, new Vector2(0f, 23f), Ordain + P4Duration.MarchStandstill + P4Duration.MarchPush, Ordain + 8),
    ]);

    [Test]
    public void TheFinalWordsDealingAndItsLengthAreHeldToTheSims()
    {
        var findings = Findings(new TeaP4FinalWordPullLogs(), TeaP4TestPull.Of(Dealt(P4Duration.FinalWordStatusesLast)));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("The Final Word's statuses: one beacon").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("The Final Word's statuses' length").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("The Final Word's statuses' source").Verdict, Is.EqualTo(Verdict.Matches));
        });
    }

    // A steady walk covers half its way in the first half of its time, as the sim's push does; an eased one three quarters.
    [TestCase(false, "Matches")]
    [TestCase(true, "Differs")]
    public void TheMarchsSpeedIsToldByTheShareOfItsWayInItsFirstHalf(bool eased, string verdict)
    {
        var finding = Findings(new TeaP4FinalWordPullLogs(), March(eased)).Named("The march's speed");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    [Test]
    public void ASteadyMarchOnTheSimsTimesMatchesItsStandstillPushLengthWayAndSource()
    {
        var findings = Findings(new TeaP4FinalWordPullLogs(), March(eased: false));

        Assert.Multiple(() =>
        {
            foreach (var name in new[] { "The march's standstill", "The march's push", "The march's length", "The march's way", "The Ordained statuses' source" })
                Assert.That(findings.Named(name).Verdict, Is.EqualTo(Verdict.Matches), $"{name}: {findings.Named(name).Measured}");
        });
    }

    // Two dark followers standing still through their march: one 4.0 y from its beacon lives, and one `diesFrom` off dies,
    // past the sim's 4.15 y or inside it.
    [TestCase(4.3f, "Matches")]
    [TestCase(4.1f, "Differs")]
    public void ADarkFollowersReachIsHeldToWhoDiedAsTheMarchWasOrdained(float diesFrom, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            Gains(P(Ordain), P4StatusId.EscapeDetectionOrdained, 5f, ActorIds.None, Player(3)),
            Gains(P(Ordain), P4StatusId.EscapeProhibitionOrdained, 5f, Player(3), Player(5)),
            Gains(P(Ordain), P4StatusId.EscapeProhibitionOrdained, 5f, Player(3), Player(6)),
            .. Stands(3, Vector2.Zero, Ordain - 1, Ordain + 6), .. Stands(5, new Vector2(0f, 4f), Ordain - 1, Ordain + 6),
            .. Stands(6, new Vector2(diesFrom, 0f), Ordain - 1, Ordain + 4.6),
            Hit(P(Ordain + 4.75), HelperA, P4ActionId.DivineRetributionDark, Player(6), At(diesFrom, 0f)),
            UpdateHp(P(Ordain + 4.8), Player(6), 0, At(diesFrom, 0f)),
        ]);

        var finding = Findings(new TeaP4FinalWordPullLogs(), pull).Named("A dark follower's reach");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // The light beacon falls to the first order: its followers are struck at once, as the sim strikes them, or at the
    // march's set-off.
    [TestCase(22.02, "Matches")]
    [TestCase(25.85, "Differs")]
    public void FollowersStruckAsTheirBeaconFallsAreHeldToTheSim(double struckAt, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(), UpdateHp(P(21.98), Player(3), 0, Centre),
            .. new[] { 5, 6, 7 }.Select(seat => Hit(P(struckAt), HelperA, P4ActionId.DivineRetributionLight, Player(seat))),
        ]);

        var findings = Findings(new TeaP4FinalWordPullLogs(), pull);

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("A beacon fallen before its march").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(findings.Named("Which Divine Retribution row").Verdict, Is.EqualTo(Verdict.Matches));
        });
    }

    // A verdict line on seat 5, which stood still the second before it, and on seat 6, which walked.
    [TestCase(P4ActionId.OrdainedStillnessKept, P4ActionId.OrdainedStillnessFailed, "Matches")]
    [TestCase(P4ActionId.OrdainedStillnessFailed, P4ActionId.OrdainedStillnessFailed, "Differs")]
    public void StillnessIsReadOffWhetherThePlayerMovedTheSecondBefore(uint stillOnes, uint walkersOnes, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Stands(5, new Vector2(0f, 5f), 19, 22), .. Walks(6, new Vector2(5f, 0f), new Vector2(5f, 6f), 19, 22),
            Hit(P(21.36), HelperA, stillOnes, Player(5), index: 0, count: 2), Hit(P(21.36), HelperA, walkersOnes, Player(6), index: 1, count: 2),
        ]);

        var finding = Findings(new TeaP4FinalWordPullLogs(), pull).Named("Ordained Stillness");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }
}
