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

    // A still player logs no move: its last sample stands. The healer that stood still out west was the farthest, and the
    // landing's own hit names it, though a damage dealer stood nearer the spot as drawn.
    [Test]
    public void TheOneLandedOnIsTheLandingsOwnHitAndAStillPlayerCountsFromItsLastSample()
    {
        var pull = TeaP2TestPull.Of(
        [
            Placed(K(150), BruteJustice, At(0f, -10f), 0f), .. Stands(1, new Vector2(0f, -6f), 150, 158), .. Stands(3, new Vector2(0f, 15f), 150, 150),
            .. Stands(5, new Vector2(1.5f, 13f), 150, 158),
            Cast(K(152.5), BruteJustice, P2ActionId.SuperJump, 3.6f),
            Hit(K(156.6), BruteJustice, P2ActionId.SuperJumpLanding, Player(3), targetAt: At(0f, 15f), aoe: true),
            AbilityAt(K(156.6), BruteJustice, P2ActionId.SuperJumpLanding, At(1.2f, 13.4f), 0f),
        ]);
        var finding = Findings(new TeaP2SuperJumpPullLogs(), pull).Named("Super Jump lands on the player farthest");

        Assert.Multiple(() =>
        {
            Assert.That(finding.Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(finding.Details.Single(), Does.Contain("landed on WhiteMage"));
        });
    }

    // P3's Wormhole plays its own Super Jump by P2's ids once Alexander Prime has cast: no P2 finding reads it.
    [Test]
    public void ASuperJumpAfterAlexanderPrimesFirstCastIsP3sAndLeftOut()
    {
        var pull = TeaP2TestPull.Of(
        [
            Enemy(K(160), AlexanderPrime, AnoMech.Scenarios.Tea.TeaConstants.BNpcBaseId.AlexanderPrime, At(0f, 0f), 0f),
            Cast(K(170), AlexanderPrime, 0x4A8B, 5f),
            Placed(K(280), BruteJustice, At(0f, -10f), 0f), .. Stands(1, new Vector2(0f, -6f), 280, 288), .. Stands(3, new Vector2(0f, 15f), 280, 288),
            Cast(K(282.5), BruteJustice, P2ActionId.SuperJump, 3.6f),
            Hit(K(286.6), BruteJustice, P2ActionId.SuperJumpLanding, Player(1), aoe: true), AbilityAt(K(286.6), BruteJustice, P2ActionId.SuperJumpLanding, At(0f, -6f), 0f),
        ], ends: 400);

        Assert.That(Findings(new TeaP2SuperJumpPullLogs(), pull).Named("Super Jump lands on the player farthest").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
    }

    // Landed on the east wall, he fires the ray west, at the player farthest from him, and not at the one nearer north of
    // him; turned north instead it goes at the nearer one.
    [TestCase((ushort)16384, "Matches")]
    [TestCase((ushort)65535, "Differs")]
    public void TheRayGoesAtThePlayerFarthestFromBruteJustice(ushort heading, string verdict)
    {
        var pull = TeaP2TestPull.Of(
        [
            Placed(K(158), BruteJustice, At(18f, 0f), 0f), .. Stands(1, new Vector2(-17f, 0f), 158, 166), .. Stands(3, new Vector2(18f, -15f), 158, 166),
            Hit(K(159.1), BruteJustice, P2ActionId.ApocalypticRay, ActorIds.None, sourceAt: At(18f, 0f), rotation: heading, aoe: true),
        ]);

        Assert.That(Findings(new TeaP2SuperJumpPullLogs(), pull).Named("The ray's direction").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    private const uint AlexanderPrime = 0x40000060;
}
