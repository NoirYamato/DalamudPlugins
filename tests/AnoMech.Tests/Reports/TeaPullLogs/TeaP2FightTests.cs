using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;

namespace AnoMech.Tests;

// A made-up pull that reaches P2: J Kick 150 s into it, Brute Justice and Cruise Chaser standing where it places them,
// and the players named by seat, as TeaTestPull has them (1 and 2 the tanks, 3 and 4 the healers).
internal static class TeaP2TestPull
{
    public const uint BruteJustice = 0x40000050, CruiseChaser = 0x40000051, HelperA = 0x40000052, HelperB = 0x40000053;
    public const double JKick = 150;

    // The fight's clock K as the pull's seconds.
    public static double K(double k) => JKick + k;

    public static Vector2 At(float x, float z) => Centre + new Vector2(x, z);

    public static string[] Standing =>
    [
        LiquidStands(),
        Enemy(-10, BruteJustice, P2BNpcBaseId.BruteJustice, At(-6f, 0f), 0f),
        Enemy(-10, CruiseChaser, P2BNpcBaseId.CruiseChaser, At(4f, 0f), 0f),
        Enemy(-10, HelperA, P2BNpcBaseId.Helper, Centre, 0f),
        Enemy(-10, HelperB, P2BNpcBaseId.Helper, Centre, 0f),
    ];

    public static TeaPull Of(IEnumerable<string> lines, int players = 8, double ends = 300, uint? self = null)
        => TeaTestPull.Of([Hit(JKick, BruteJustice, P2ActionId.JKick, Player(1), aoe: true), .. lines], Standing, players, ends, self);

    // The seat standing on a spot from one K to another, a status list line every 0.1 s, at 90 % of its hit points.
    public static IEnumerable<string> Stands(int seat, Vector2 local, double from, double to, int hp = 90000)
    {
        for (var k = from; k <= to + 1e-6; k += 0.1) yield return StatusList(K(k), Player(seat), hp, Centre + local);
    }

    // The seat walking straight from one spot to another between two K.
    public static IEnumerable<string> Walks(int seat, Vector2 from, Vector2 to, double start, double end, int hp = 90000)
    {
        for (var k = start; k <= end + 1e-6; k += 0.1)
            yield return StatusList(K(k), Player(seat), hp, Centre + Vector2.Lerp(from, to, (float)((k - start) / (end - start))));
    }
}

public class TeaP2FightTests
{
    [Test]
    public void ThePhasesClockRunsFromJKicksAbilityLine()
    {
        var fight = TeaP2Fight.Of(TeaP2TestPull.Of([]))!;

        Assert.Multiple(() =>
        {
            Assert.That(fight.K(Origin.AddSeconds(160)), Is.EqualTo(10).Within(1e-6));
            Assert.That(fight.BruteJustice, Is.EqualTo(TeaP2TestPull.BruteJustice));
            Assert.That(fight.CruiseChaser, Is.EqualTo(TeaP2TestPull.CruiseChaser));
        });
    }

    [Test]
    public void APullThatEndsBeforeJKickHasNoSecondPhase() => Assert.That(TeaP2Fight.Of(Of([])), Is.Null);

    // P2's tornado rises alone after J Kick: it is P2's, with the wave that raised it, and no P1 set of three.
    [Test]
    public void ATornadoAfterJKickIsP2sWithTheWaveThatRaisedIt()
    {
        var pull = TeaP2TestPull.Of(
        [
            Hit(TeaP2TestPull.K(51.2), TeaP2TestPull.HelperA, P2ActionId.CrashingWave, Player(3), aoe: true),
            Enemy(TeaP2TestPull.K(52.2), RageNorth, TeaP2LogIds.Tornado, TeaP2TestPull.At(0f, -14f), 0f, 3103771, 3103771),
        ]);
        var tornado = TeaP2Fight.Of(pull)!.Tornadoes.Single();

        Assert.Multiple(() =>
        {
            Assert.That(pull.TornadoSets, Is.Empty);
            Assert.That(tornado.Wave, Is.EqualTo(Origin.AddSeconds(TeaP2TestPull.K(51.2))));
        });
    }

    // The client draws a walker late: one still in the drawing before a moment and on its way after it was not still around it.
    [Test]
    public void APlayerStillBeforeAMomentAndWalkingAfterItIsNotStillAroundIt()
    {
        var pull = TeaP2TestPull.Of([.. TeaP2TestPull.Stands(5, new Vector2(0f, 5f), 20, 30), .. TeaP2TestPull.Walks(6, new Vector2(3f, 5f), new Vector2(3f, 5f), 20, 30),
                                     .. TeaP2TestPull.Stands(7, new Vector2(-3f, 5f), 20, 25), .. TeaP2TestPull.Walks(7, new Vector2(-3f, 5f), new Vector2(-3f, 10f), 25.1, 27)]);
        var fight = TeaP2Fight.Of(pull)!;
        var at = Origin.AddSeconds(TeaP2TestPull.K(25));

        Assert.Multiple(() =>
        {
            Assert.That(fight.StillAround(Player(5), at), Is.Not.Null);
            Assert.That(fight.StillAt(Player(7), at, 0.5, 0.15f), Is.Not.Null);
            Assert.That(fight.StillAround(Player(7), at), Is.Null);
        });
    }

    [Test]
    public void APlayerJustRaisedOrHurtIsNotWhole()
    {
        var pull = TeaP2TestPull.Of(
        [
            .. TeaP2TestPull.Stands(3, Vector2.Zero, 40, 52), .. TeaP2TestPull.Stands(4, Vector2.Zero, 40, 52, hp: 40000),
            .. TeaP2TestPull.Stands(5, Vector2.Zero, 40, 52), Gains(TeaP2TestPull.K(45), 43, 100f, Player(5), Player(5)),
        ]);
        var fight = TeaP2Fight.Of(pull)!;
        var at = Origin.AddSeconds(TeaP2TestPull.K(51.2));

        Assert.That(new[] { 3, 4, 5 }.Select(seat => fight.Whole(Player(seat), at)), Is.EqualTo(new[] { true, false, false }));
    }
}
