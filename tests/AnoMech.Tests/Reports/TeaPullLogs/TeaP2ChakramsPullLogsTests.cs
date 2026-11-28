using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP2TestPull;

namespace AnoMech.Tests;

public class TeaP2ChakramsPullLogsTests
{
    private const uint East = 0x40000060, West = 0x40000061;

    // Two chakrams on the east-west axis: the east one facing west along the axis, by a player standing the given distance
    // off it, the west one facing a player 8 y south of the centre.
    private static TeaPull TwoChakrams(float apartFromTheLane) => TeaP2TestPull.Of(
    [
        .. Stands(5, new Vector2(-5f, apartFromTheLane), 21, 24), .. Stands(6, new Vector2(0f, 8f), 21, 24),
        Enemy(K(22.35), East, P2BNpcBaseId.SteamChakram, At(21.5f, 0f), -MathF.PI / 2),
        Enemy(K(22.35), West, P2BNpcBaseId.SteamChakram, At(-21.5f, 0f), MathF.Atan2(21.5f, 8f)),
    ]);

    [TestCase(0.05f, "Matches")]
    [TestCase(1.5f, "Differs")]
    public void ALaneIsLaidThroughAPlayersSpotAsItsChakramSpawns(float off, string verdict)
    {
        var findings = Findings(new TeaP2ChakramsPullLogs(), TwoChakrams(off));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("The Steam Chakrams' ring").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("The two chakrams stand on both ends of one axis").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("Each lane is laid through one living player's spot").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
        });
    }

    [Test]
    public void PhotonLeavesItsTargetAtOneHpWhichTheSimDoesNotPlay()
    {
        var pull = TeaP2TestPull.Of([.. Stands(3, Vector2.Zero, 35, 38), Hit(K(36.79), HelperA, P2ActionId.PhotonHit, Player(3), sequence: 7), EffectResult(K(37.3), Player(3), 7, 1, Centre)]);

        var finding = Findings(new TeaP2ChakramsPullLogs(), pull).Named("Photon leaves each player it hits at 1 HP");

        Assert.That((finding.Verdict, finding.Measured), Is.EqualTo((Verdict.NotInTheSim, "1 of 1 hits left their target at exactly 1 HP")));
    }
}
