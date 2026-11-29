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

    [TestCase(4.69, "Matches")]
    [TestCase(5.10, "Differs")]
    public void ATetherOffTheChecksBeatDiffersFromTheSimsBeat(double tetheredAfterTheWave, string verdict)
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TheTornadoRises(), .. Stands(5, new Vector2(0f, -8.5f), 54, 58),
            Tether(K(Wave + tetheredAfterTheWave), Tornado, Player(5), TeaP2LogIds.DrainageTether),
        ]);

        var finding = Findings(new TeaP2TornadoesPullLogs(), pull).Named("Every tether falls on a check of the beat");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // At the tornado's first check a player stands still 6 y from it, well within its reach, and is not tethered.
    [Test]
    public void APlayerStandingStillWithinReachAtACheckThatTetheredNobodyDiffers()
    {
        var pull = TeaP2TestPull.Of([.. TheTornadoRises(), .. Stands(5, new Vector2(0f, -8f), 54, 58)]);

        var finding = Findings(new TeaP2TornadoesPullLogs(), pull).Named("Whom a check tethers");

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
