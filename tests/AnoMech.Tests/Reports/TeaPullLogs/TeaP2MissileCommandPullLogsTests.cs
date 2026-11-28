using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP2TestPull;

namespace AnoMech.Tests;

public class TeaP2MissileCommandPullLogsTests
{
    // Brute Justice at the north wall, two players far south of him and the rest near him; the missiles go under the given
    // seats.
    private static TeaPull TheMissiles(int first, int second) => TeaP2TestPull.Of(
    [
        Placed(K(58.6), BruteJustice, At(0f, -14f), 0f),
        .. Stands(7, new Vector2(-8f, 15f), 58, 61), .. Stands(8, new Vector2(8f, 15f), 58, 61), .. Stands(5, new Vector2(0f, -6f), 58, 61),
        .. Stands(1, new Vector2(0f, -9f), 58, 61),
        Placed(K(59.62), HelperA, At(-8f, 15f), 0f), Placed(K(59.62), HelperB, At(8f, 15f), 0f),
        Cast(K(59.66), HelperA, P2ActionId.EarthMissile, 2.7f), CastAt(K(59.66), HelperA, P2ActionId.EarthMissile, SpotOf(first), 0f),
        Cast(K(59.66), HelperB, P2ActionId.EarthMissile, 2.7f), CastAt(K(59.66), HelperB, P2ActionId.EarthMissile, SpotOf(second), 0f),
    ]);

    private static Vector2 SpotOf(int seat) => seat switch
    {
        7 => At(-8f, 15f),
        8 => At(8f, 15f),
        5 => At(0f, -6f),
        _ => At(0f, -9f),
    };

    [TestCase(7, 8, "Matches")]
    [TestCase(7, 5, "Differs")]
    public void EarthMissileGoesUnderTheTwoFarthestFromBruteJustice(int first, int second, string verdict)
    {
        var finding = Findings(new TeaP2MissileCommandPullLogs(), TheMissiles(first, second)).Named("Earth Missile goes under each of the two living players farthest");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // The logging player's own lines come a second apart: it still stands in the Enumeration beside it, which then holds
    // three.
    [Test]
    public void TheLoggingPlayerCountsInTheEnumerationItStandsIn()
    {
        var pull = TeaP2TestPull.Of(
        [
            HeadMarker(K(61.58), Player(3), P2LockonId.Enumeration),
            .. Stands(3, new Vector2(0f, 10f), 65, 68), .. Stands(4, new Vector2(2f, 10f), 65, 68), .. Stands(5, new Vector2(0f, 18f), 65, 68),
            StatusList(K(65.9), Player(8), 90000, At(-2f, 10f)), StatusList(K(67.5), Player(8), 90000, At(-2f, 10f)),
            Hit(K(66.7), HelperA, P2ActionId.Enumeration, ActorIds.None, aoe: true),
        ], self: Player(8));

        var finding = Findings(new TeaP2MissileCommandPullLogs(), pull).Named("An Enumeration must hold exactly three");

        Assert.That(finding.Measured, Does.StartWith("1 of 1 circles of three killed nobody"));
    }
}
