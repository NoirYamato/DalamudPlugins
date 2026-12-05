using System.Globalization;
using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;

namespace AnoMech.Tests;

// A made-up pull that reaches P4: Perfect Alexander turns targetable 300 s into it, with two helpers, and the players named
// by seat, as TeaTestPull has them (1 and 2 the tanks, 3 and 4 the healers).
internal static class TeaP4TestPull
{
    public const uint Alexander = 0x40000080, HelperA = 0x40000085, HelperB = 0x40000086;
    public const double Zero = 300;

    // His clones, 1 to 4, and each seat's projection.
    public static uint Clone(int n) => Alexander + (uint)n;
    public static uint Projection(int seat) => 0x40000090u + (uint)seat;

    // The fight's clock P as the pull's seconds.
    public static double P(double p) => Zero + p;

    public static Vector2 At(float x, float z) => Centre + new Vector2(x, z);

    // A spot a distance out on a compass bearing, north being -z.
    public static Vector2 OnBearing(float bearing, float radius)
        => At(radius * MathF.Sin(float.DegreesToRadians(bearing)), -radius * MathF.Cos(float.DegreesToRadians(bearing)));

    // The heading that faces the middle from a bearing.
    public static float FacingTheMiddleFrom(float bearing) => -float.DegreesToRadians(bearing);

    public static string[] Standing =>
    [
        LiquidStands(),
        Enemy(-10, Alexander, P4ActorId.PerfectAlexanderBase, At(0f, -3.75f), 0f),
        Enemy(-10, HelperA, TeaP4LogIds.Helper, Centre, 0f),
        Enemy(-10, HelperB, TeaP4LogIds.Helper, Centre, 0f),
    ];

    public static TeaPull Of(IEnumerable<string> lines, int players = 8, double ends = 600, uint? self = null)
        => TeaTestPull.Of([NameToggle(Zero, Alexander, true), .. lines], Standing, players, ends, self);

    // An actor joining the client's table by a memory line alone, hidden.
    public static string Added(double p, uint actor, uint bnpcBase, Vector2 at)
        => Memory(P(p), "Add", actor, ("BNpcID", Hex(bnpcBase)), ("PosX", F(at.X)), ("PosY", F(at.Y)), ("ModelStatus", "16384"));

    public static string Timeline(double p, uint actor, uint timeline) => Line(273, P(p), 9, (2, Hex(actor)), (3, "0197"), (4, Hex(timeline)), (5, "0"));

    // The seat standing on a spot from one P to another, a status list line every 0.1 s.
    public static IEnumerable<string> Stands(int seat, Vector2 local, double from, double to, int hp = 90000)
    {
        for (var p = from; p <= to + 1e-6; p += 0.1) yield return StatusList(P(p), Player(seat), hp, Centre + local);
    }

    // The seat walking from one spot to another between two P, `along` giving the share of the way at a share of the time.
    public static IEnumerable<string> Walks(int seat, Vector2 from, Vector2 to, double start, double end, Func<float, float>? along = null)
    {
        for (var p = start; p <= end + 1e-6; p += 0.1)
            yield return StatusList(P(p), Player(seat), 90000, Centre + Vector2.Lerp(from, to, (along ?? (t => t))((float)((p - start) / (end - start)))));
    }

    private static string F(float value) => value.ToString("0.00", CultureInfo.InvariantCulture);
}

public class TeaP4FightTests
{
    [Test]
    public void ThePhasesClockRunsFromHisFirstTargetableLine()
    {
        var fight = TeaP4Fight.Of(TeaP4TestPull.Of([NameToggle(TeaP4TestPull.P(40), TeaP4TestPull.Alexander, true)]))!;

        Assert.Multiple(() =>
        {
            Assert.That(fight.P(Origin.AddSeconds(310)), Is.EqualTo(10).Within(1e-6));
            Assert.That(fight.Alexander, Is.EqualTo(TeaP4TestPull.Alexander));
        });
    }

    [Test]
    public void APullHeNeverTurnsTargetableInHasNoFourthPhase() => Assert.That(TeaP4Fight.Of(Of([])), Is.Null);

    // His clones share his base and may reach the log by memory lines alone, as the projections do.
    [Test]
    public void HisClonesAndTheProjectionsAreToldApartByTheBaseTheirLinesName()
    {
        var fight = TeaP4Fight.Of(TeaP4TestPull.Of(
        [
            TeaP4TestPull.Added(0.2, TeaP4TestPull.Clone(1), P4ActorId.PerfectAlexanderBase, TeaP4TestPull.At(0f, -3.75f)),
            TeaP4TestPull.Added(65.3, TeaP4TestPull.Projection(5), P4ActorId.Projection, TeaP4TestPull.At(0f, 5f)),
        ]))!;

        Assert.Multiple(() =>
        {
            Assert.That(fight.Clones, Is.EqualTo(new[] { TeaP4TestPull.Clone(1) }));
            Assert.That(fight.Projections.Select(p => p.Actor), Is.EqualTo(new[] { TeaP4TestPull.Projection(5) }));
            Assert.That(new[] { TeaP4TestPull.Alexander, TeaP4TestPull.Clone(1), TeaP4TestPull.Projection(5), TeaP4TestPull.HelperA, Player(3) }.Select(fight.Kind),
                Is.EqualTo(new[] { "him", "a clone", "a projection", "a helper", "a player" }));
        });
    }

    [Test]
    public void AFacingIsACompassBearing()
        => Assert.That(new[] { 0.0, Math.PI, Math.PI / 2 }.Select(h => TeaP4Fight.Facing(h)), Is.EqualTo(new[] { 180.0, 0.0, 90.0 }).Within(1e-6));
}
