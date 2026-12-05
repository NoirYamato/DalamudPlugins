using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP4TestPull;

namespace AnoMech.Tests;

public class TeaP4OpticalSightPullLogsTests
{
    // A stack marked on seat 7 on the middle, hitting it and seats 1 and 3 3 y from it, while seat 5 stands `missed` y off.
    [TestCase(8f, "Matches")]
    [TestCase(5.5f, "Inconclusive")]
    [TestCase(4.5f, "Differs")]
    public void AStacksReachIsHeldToWhoItHitAndWhoItMissed(float missed, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            Cast(P(39.6), Alexander, P4ActionId.OpticalSightStack, 3f), HeadMarker(P(39.6), Player(7), P4LockonId.Stack),
            .. Stands(5, new Vector2(0f, missed), 44, 45),
            Hit(P(44.7), HelperA, P4ActionId.CollectiveReprobation, Player(7), At(0f, 0f), aoe: true, index: 0, count: 3),
            Hit(P(44.7), HelperA, P4ActionId.CollectiveReprobation, Player(1), At(3f, 0f), aoe: true, index: 1, count: 3),
            Hit(P(44.7), HelperA, P4ActionId.CollectiveReprobation, Player(3), At(0f, -3f), aoe: true, index: 2, count: 3),
        ]);

        var finding = Findings(new TeaP4OpticalSightPullLogs(), pull).Named("A stack's reach");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // Seat 8 died before the bar: one marker on each of the seven living matches, and a second on seat 5 differs.
    [TestCase(false, "Matches")]
    [TestCase(true, "Differs")]
    public void TheSpreadMarksEachLivingPlayerOnce(bool secondOnFive, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            UpdateHp(P(30), Player(8), 0, Centre), Cast(P(39.6), Alexander, P4ActionId.OpticalSightSpread, 3f),
            .. Enumerable.Range(1, 7).Select(seat => HeadMarker(P(39.6), Player(seat), P4LockonId.Spread)),
            .. secondOnFive ? [HeadMarker(P(39.6), Player(5), P4LockonId.Spread)] : Array.Empty<string>(),
        ]);

        var finding = Findings(new TeaP4OpticalSightPullLogs(), pull).Named("The spread's markers");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    [Test]
    public void APlayerInBothStacksThatDiesMatches()
    {
        var pull = TeaP4TestPull.Of(
        [
            .. new[] { 1, 3, 5 }.Select((seat, i) => Hit(P(44.7), HelperA, P4ActionId.CollectiveReprobation, Player(seat), aoe: true, index: i, count: 3)),
            .. new[] { 2, 4, 5, 6 }.Select((seat, i) => Hit(P(44.7), HelperB, P4ActionId.CollectiveReprobation, Player(seat), aoe: true, index: i, count: 4)),
            UpdateHp(P(45.3), Player(5), 0, Centre),
        ]);

        var findings = Findings(new TeaP4OpticalSightPullLogs(), pull);

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("A player in both stacks dies").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("A stack of fewer than three").Verdict, Is.EqualTo(Verdict.Inconclusive));
        });
    }

    // Each player a spread hit carries Magic Vulnerability Up for `lasts` seconds.
    [TestCase(3.96f, "Matches")]
    [TestCase(9.96f, "Differs")]
    public void TheReprobationsVulnerabilityIsHeldToItsLength(float lasts, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Enumerable.Range(1, 8).Select(seat => Hit(P(44.7), HelperA, P4ActionId.IndividualReprobation, Player(seat), Centre, aoe: true)),
            .. Enumerable.Range(1, 8).Select(seat => Gains(P(45.3), P4StatusId.MagicVulnerabilityUp, lasts, HelperA, Player(seat))),
        ]);

        var finding = Findings(new TeaP4OpticalSightPullLogs(), pull).Named("The Magic Vulnerability Up each Reprobation leaves");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }
}
