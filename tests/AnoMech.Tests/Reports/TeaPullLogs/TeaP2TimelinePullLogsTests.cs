using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP2TestPull;

namespace AnoMech.Tests;

public class TeaP2TimelinePullLogsTests
{
    // The Chakrams part starts 2 s before J Kick and casts Whirlwind 10.2 s in: K 8.2.
    [TestCase(8.2, "Matches")]
    [TestCase(8.7, "Differs")]
    public void APartsLiteralIsHeldAgainstItsEventOnTheFightsClock(double castAt, string verdict)
    {
        var findings = Findings(new TeaP2TimelinePullLogs(), TeaP2TestPull.Of([Cast(K(castAt), CruiseChaser, P2ActionId.Whirlwind, 3.7f)]));

        Assert.That(findings.Named("Whirlwind, cast").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // Gavel went out early in this pull: its clearing is held to its time after Gavel's own release.
    [Test]
    public void GavelsClearingIsTimedFromGavelsOwnRelease()
    {
        const uint gaol = 0x40000070;
        var pull = TeaP2TestPull.Of(
        [
            Enemy(K(69), gaol, P2BNpcBaseId.GelidGaol, At(0f, -14f), 0f),
            Cast(K(125), BruteJustice, P2ActionId.Gavel, 4.7f), Hit(K(130), BruteJustice, P2ActionId.Gavel, Player(1), aoe: true),
            Removed(K(130 + P2Duration.GavelClearsAfter), gaol, 0),
        ]);

        var finding = Findings(new TeaP2TimelinePullLogs(), pull).Named("Gavel's clearing");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Matches), finding.Measured);
    }

    [Test]
    public void WhenThePartyBreaksTheShieldIsAPick()
    {
        var pull = TeaP2TestPull.Of([Gains(K(88.4), P2StatusId.Invincibility, 9999f, CruiseChaser, CruiseChaser), Loses(K(94), P2StatusId.Invincibility, CruiseChaser, CruiseChaser)]);

        Assert.That(Findings(new TeaP2TimelinePullLogs(), pull).Named("Cruise Chaser's Invincibility ends").Verdict, Is.EqualTo(Verdict.Inconclusive));
    }
}
