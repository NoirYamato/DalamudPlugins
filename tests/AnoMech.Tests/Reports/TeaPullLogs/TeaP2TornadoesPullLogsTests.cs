using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP2TestPull;

namespace AnoMech.Tests;

public class TeaP2TornadoesPullLogsTests
{
    private const uint Tornado = 0x40000080;
    private const double Wave = 51.2;

    // The water goes off on the regen healer at K 51.2 and the tornado rises on its spot a second later.
    private static IEnumerable<string> TheTornadoRises() =>
    [
        Loses(K(Wave - 0.08), P2StatusId.CompressedWater, BruteJustice, Player(3)),
        Hit(K(Wave), HelperA, P2ActionId.CrashingWave, Player(3), aoe: true),
        Enemy(K(Wave + 1), Tornado, TeaP2LogIds.Tornado, At(0f, -14f), 0f, 3103771, 3103771),
        .. Stands(3, new Vector2(0f, -14f), Wave - 1, Wave + 2),
    ];

    // A player stands still 5.5 y from the tornado from before its first check at the wave + 4.69, and is tethered then,
    // which a strict beat would do as well, or 0.41 s later, which the player standing in its reach all along does not
    // explain.
    [TestCase(4.69, "Inconclusive")]
    [TestCase(5.10, "Differs")]
    public void ATetherOnItsCheckFitsEitherRuleAndOneLaterOnAPlayerInItsReachAllAlongDiffers(double tetheredAfterTheWave, string verdict)
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TheTornadoRises(), .. Stands(5, new Vector2(0f, -8.5f), 54, 58),
            Tether(K(Wave + tetheredAfterTheWave), Tornado, Player(5), TeaP2LogIds.DrainageTether),
        ]);

        var finding = Findings(new TeaP2TornadoesPullLogs(), pull).Named("A tornado tethers as soon as it may");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // A player stands 13 y from the tornado until after its first check at the wave + 4.69 finds nobody, then comes in to
    // 5.5 y, and is tethered there at the wave + 5.10, off a strict beat from the check.
    [Test]
    public void ATetherLaterThanItsCheckOnAPlayerWhoCameInSinceMatches()
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TheTornadoRises(), .. Stands(5, new Vector2(0f, -1f), 54, Wave + 4.9), .. Stands(5, new Vector2(0f, -8.5f), Wave + 5.05, 58),
            Tether(K(Wave + 5.10), Tornado, Player(5), TeaP2LogIds.DrainageTether),
        ]);

        var finding = Findings(new TeaP2TornadoesPullLogs(), pull).Named("A tornado tethers as soon as it may");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Matches), finding.Measured);
    }

    // A player stands 13 y from the tornado until 0.2 s after its first check, then comes in to 5.5 y: tethered at the wave
    // + 5.45, a strict beat's next check, 0.4 s after it came in, which fits that beat, and this rule only if it came in
    // later than the log draws it, so the finding cannot tell them apart.
    [Test]
    public void ALateTetherOnAStrictBeatFitsEitherRule()
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TheTornadoRises(), .. Stands(5, new Vector2(0f, -1f), 54, Wave + 4.9), .. Stands(5, new Vector2(0f, -8.5f), Wave + 5.05, 58),
            Tether(K(Wave + 5.45), Tornado, Player(5), TeaP2LogIds.DrainageTether),
        ]);

        var finding = Findings(new TeaP2TornadoesPullLogs(), pull).Named("A tornado tethers as soon as it may");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Inconclusive), finding.Measured);
    }

    // A player stands 13 y from the tornado through its first check, comes in to 5.5 y at the wave + 5.0, and is tethered
    // only at the wave + 6.0, off a strict beat: half a second before its tether it already stood in the reach.
    [Test]
    public void ALateTetherOnAPlayerInItsReachHalfASecondBeforeDiffers()
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TheTornadoRises(), .. Stands(5, new Vector2(0f, -1f), 54, Wave + 4.9), .. Stands(5, new Vector2(0f, -8.5f), Wave + 5.0, 58),
            Tether(K(Wave + 6.0), Tornado, Player(5), TeaP2LogIds.DrainageTether),
        ]);

        var finding = Findings(new TeaP2TornadoesPullLogs(), pull).Named("A tornado tethers as soon as it may");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Differs), finding.Measured);
    }

    // Two tethers on a player standing still 5.5 y from the tornado: at its first check, then 0.76 s on, which a strict
    // beat would do too, or 0.5 s on, before the tornado may tether again.
    [TestCase(0.76, "Inconclusive", "Matches")]
    [TestCase(0.5, "Differs", "Differs")]
    public void ASecondTetherBeforePointSevenSixSecondsAfterTheFirstDiffers(double secondAfterTheFirst, string asSoonAsItMay, string secondAfterTheFirstOne)
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TheTornadoRises(), .. Stands(5, new Vector2(0f, -8.5f), 54, 58),
            Tether(K(Wave + 4.69), Tornado, Player(5), TeaP2LogIds.DrainageTether),
            Tether(K(Wave + 4.69 + secondAfterTheFirst), Tornado, Player(5), TeaP2LogIds.DrainageTether),
        ]);

        var findings = Findings(new TeaP2TornadoesPullLogs(), pull);
        var (asSoon, second) = (findings.Named("A tornado tethers as soon as it may"), findings.Named("A tornado's second tether after its first"));

        Assert.Multiple(() =>
        {
            Assert.That(asSoon.Verdict, Is.EqualTo(Enum.Parse<Verdict>(asSoonAsItMay)), asSoon.Measured);
            Assert.That(second.Verdict, Is.EqualTo(Enum.Parse<Verdict>(secondAfterTheFirstOne)), second.Measured);
        });
    }

    // A first tether 4.69 s after the wave on a player standing in the reach times the first check; one 0.2 s after it on
    // a player who stood 13 y out as it fell due and came in since says nothing of when it falls due.
    [TestCase(true, "Matches")]
    [TestCase(false, "NotInTheseLogs")]
    public void OnlyAFirstTetherOnAPlayerInTheReachAsItFallsDueTimesTheFirstCheck(bool inTheReach, string verdict)
    {
        string[] stands = inTheReach
            ? [.. Stands(5, new Vector2(0f, -8.5f), 54, 58)]
            : [.. Stands(5, new Vector2(0f, -1f), 54, Wave + 4.75), .. Stands(5, new Vector2(0f, -8.5f), Wave + 4.85, 58)];
        var pull = TeaP2TestPull.Of([.. TheTornadoRises(), .. stands, Tether(K(Wave + (inTheReach ? 4.69 : 4.89)), Tornado, Player(5), TeaP2LogIds.DrainageTether)]);

        var finding = Findings(new TeaP2TornadoesPullLogs(), pull).Named("A tornado's first check");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // At the tornado's first check a player stands still 6 y from it, well within its reach, and is not tethered.
    [Test]
    public void APlayerStandingStillWithinReachWhileItMayTetherAndIsNotTetheredDiffers()
    {
        var pull = TeaP2TestPull.Of([.. TheTornadoRises(), .. Stands(5, new Vector2(0f, -8f), 54, 58)]);

        var finding = Findings(new TeaP2TornadoesPullLogs(), pull).Named("Whom a tornado tethers");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Differs), finding.Measured);
    }

    // Severe Contamination from the tornado, as the sim floods one left standing, or as a burnt one would have left.
    [TestCase(25.73, "Matches")]
    [TestCase(16.94, "Differs")]
    public void ATornadoLeftStandingFloodsTheArenaAfterItsWave(double afterTheWave, string verdict)
    {
        var pull = TeaP2TestPull.Of([.. TheTornadoRises(), Hit(K(Wave + afterTheWave), Tornado, P2ActionId.SevereContamination, Player(5), aoe: true)]);

        var finding = Findings(new TeaP2TornadoesPullLogs(), pull).Named("A tornado left standing floods the arena");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    [Test]
    public void ATornadoRisesOnTheSpotItsCarrierStoodStillOn()
    {
        var finding = Findings(new TeaP2TornadoesPullLogs(), TeaP2TestPull.Of(TheTornadoRises())).Named("A tornado rises on its old carrier's spot");

        Assert.That(finding.Measured, Does.StartWith("1 on a carrier that stood still, 0.00 y"));
    }
}
