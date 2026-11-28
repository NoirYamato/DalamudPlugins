using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP2TestPull;

namespace AnoMech.Tests;

public class TeaP2SuperJumpPullLogsTests
{
    [TestCase(1, 2, "Matches")]
    [TestCase(1, 5, "Differs")]
    public void PhotonTwosHitsGoToTheTwoTanks(int first, int second, string verdict)
    {
        var pull = TeaP2TestPull.Of([Hit(K(141.9), HelperA, P2ActionId.PhotonHit, Player(first)), Hit(K(141.9), HelperB, P2ActionId.PhotonHit, Player(second))]);

        Assert.That(Findings(new TeaP2SuperJumpPullLogs(), pull).Named("Photon 2's hits go to the two tanks").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // Brute Justice lands where the healer farthest from him stood as the bar ended.
    [Test]
    public void SuperJumpLandsOnThePlayerFarthestFromBruteJustice()
    {
        var pull = TeaP2TestPull.Of(
        [
            Placed(K(150), BruteJustice, At(0f, -10f), 0f), .. Stands(1, new Vector2(0f, -6f), 150, 158), .. Stands(3, new Vector2(0f, 15f), 150, 158),
            Cast(K(152.5), BruteJustice, P2ActionId.SuperJump, 3.6f),
            Hit(K(156.6), BruteJustice, P2ActionId.SuperJumpLanding, Player(3), aoe: true), AbilityAt(K(156.6), BruteJustice, P2ActionId.SuperJumpLanding, At(0f, 15f), 0f),
        ]);

        Assert.That(Findings(new TeaP2SuperJumpPullLogs(), pull).Named("Super Jump lands on the player farthest").Verdict, Is.EqualTo(Verdict.Matches));
    }
}
