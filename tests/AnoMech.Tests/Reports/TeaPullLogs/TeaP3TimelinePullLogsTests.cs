using System.Numerics;
using AnoMech.Scenarios.Tea;
using static AnoMech.Scenarios.Tea.TeaP3Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP3TestPull;

namespace AnoMech.Tests;

// A pull of TEA's third phase: Temporal Stasis cast at S 0, the pull's 300 s, by an Alexander Prime standing north, with the
// robots on the west and east cardinals.
internal static class TeaP3TestPull
{
    public const uint Alexander = 0x400000A0, BruteJustice = 0x400000A1, CruiseChaser = 0x400000A2, HelperA = 0x400000A5;
    public const double Zero = 300;

    // The fight's clock S as the pull's seconds.
    public static double S(double s) => Zero + s;

    public static Vector2 At(float x, float z) => Centre + new Vector2(x, z);

    public static string[] Standing =>
    [
        LiquidStands(),
        Enemy(-10, Alexander, P3ActorId.AlexanderPrimeBase, At(0f, -12.5f), 0f),
        Enemy(-10, BruteJustice, P3ActorId.BruteJusticeBase, At(-8.5f, 0f), 0f),
        Enemy(-10, CruiseChaser, P3ActorId.CruiseChaserBase, At(8.5f, 0f), 0f),
        Enemy(-10, HelperA, P3ActorId.Helper, Centre, 0f),
    ];

    public static TeaPull Of(IEnumerable<string> lines, int players = 8, double ends = 700, uint? self = null)
        => TeaTestPull.Of([Cast(Zero, Alexander, P3ActionId.TemporalStasis, 8f), .. lines], Standing, players, ends, self);

    // The seat standing on a spot from one S to another, a status list line every 0.1 s.
    public static IEnumerable<string> Stands(int seat, Vector2 local, double from, double to, int hp = 90000)
    {
        for (var s = from; s <= to + 1e-6; s += 0.1) yield return StatusList(S(s), Player(seat), hp, Centre + local);
    }
}

public class TeaP3TimelinePullLogsTests
{
    // The Stasis part starts at S -2.0 and plays Temporal Stasis 2.0 s in: S 0, its ability the sheet's 8 s later.
    [TestCase(8.0, "Matches")]
    [TestCase(8.6, "Differs")]
    public void AStasisLineIsHeldAgainstItsEventOnTheFightsClock(double goesOutAt, string verdict)
    {
        var findings = Findings(new TeaP3TimelinePullLogs(), TeaP3TestPull.Of([Hit(S(goesOutAt), Alexander, P3ActionId.TemporalStasis, Player(1), aoe: true)]));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("Temporal Stasis, cast: S 0").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("Temporal Stasis goes out").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
        });
    }

    // The Inception part starts at S 40.03 and casts Inception Formation 2.0 s in: S 42.03.
    [TestCase(42.03, "Matches")]
    [TestCase(42.6, "Differs")]
    public void AnInceptionLineIsPutOnTheFightsClockByWhereItsPartStarts(double castAt, string verdict)
    {
        var findings = Findings(new TeaP3TimelinePullLogs(), TeaP3TestPull.Of([Cast(S(castAt), Alexander, P3ActionId.InceptionFormation, 4f)]));

        Assert.That(findings.Named("Inception Formation, cast").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // Cruise Chaser's swords of the Stasis and of Inception share an id: each is numbered within its part, so Inception's
    // first is its own first even in a pull that shows none of the Stasis's.
    [Test]
    public void EachKindIsNumberedWithinItsPart()
    {
        var swords = new[] { 103.49, 104.56, 105.63 }.Select(s => Hit(S(s), CruiseChaser, P3ActionId.AlphaSword, Player(3)));

        var findings = Findings(new TeaP3TimelinePullLogs(), TeaP3TestPull.Of(swords));

        Assert.Multiple(() =>
        {
            Assert.That(new[] { "Inception's first Alpha Sword", "Inception's second Alpha Sword", "Inception's third Alpha Sword" }
                .Select(n => findings.Named(n).Verdict), Is.All.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("The Stasis's first Alpha Sword").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
        });
    }

    // Wormhole's lines are its local's, on the part's clock from S 132.45: Incinerating Heat cast 40.78 s in, going off the
    // sheet's 5 s later, S 178.23.
    [TestCase(178.23, "Matches")]
    [TestCase(173.23, "Differs")]
    public void AWormholeLineIsReadOffItsLocal(double goesOffAt, string verdict)
    {
        var findings = Findings(new TeaP3TimelinePullLogs(),
            TeaP3TestPull.Of([Hit(S(goesOffAt), Alexander, TeaConstants.ActionId.IncineratingHeat, Player(1), aoe: true)]));

        Assert.That(findings.Named("Incinerating Heat goes off").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // The countdown comes 0.75 s after Divine Judgment's success and the last blow 15.46 s after it, however late the party
    // brought him down.
    [TestCase(0.75, 15.46, "Matches")]
    [TestCase(1.5, 16.2, "Differs")]
    public void TheCountdownAndTheLastBlowAreHeldFromTheSuccess(double countdownAfter, double lastBlowAfter, string verdict)
    {
        const double success = 185.17 + 77.0;
        var findings = Findings(new TeaP3TimelinePullLogs(), TeaP3TestPull.Of(
        [
            Hit(S(success), Alexander, P3ActionId.DivineJudgmentSuccess, ActorIds.None),
            Cast(S(success + countdownAfter), HelperA, P3ActionId.DivineJudgmentCountdown, 9.7f),
            Hit(S(success + lastBlowAfter), HelperA, P3ActionId.DivineJudgmentsLastBlow, Player(1), aoe: true),
        ]));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("The countdown, cast").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(findings.Named("Divine Judgment's last blow").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
        });
    }

    // Whatever id the orbs' tethers carry, they are read off the orbs themselves.
    [TestCase(P3TetherId.Plasmasphere, "Matches")]
    [TestCase((ushort)99, "Differs")]
    public void AnOrbsTetherIsHeldToItsId(ushort id, string verdict)
    {
        const uint orb = 0x400000B5;
        var findings = Findings(new TeaP3TimelinePullLogs(), TeaP3TestPull.Of(
        [
            Enemy(S(53.4), orb, P3ActorId.PlasmasphereBase, At(5f, -18f), 0f),
            Tether(S(53.7), orb, Player(1), id),
        ]));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("The id of the Plasmaspheres' tethers").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(findings.Named("The Plasmaspheres' tethers").Verdict, Is.EqualTo(Verdict.Matches));
        });
    }

    // The orbs show at S 53.44 and are tethered from 53.70 to 60.14: three pulls run past that, and seat 1's orb tether is
    // logged in one, or in two of them, the others logging none. A time the most of them don't show reads inconclusive.
    [TestCase(1, "Inconclusive")]
    [TestCase(2, "Matches")]
    public void TheOrbsTetherIsTimedOnlyWhereMostPullsShowIt(int logged, string verdict)
    {
        TeaPull Pull(int n, bool tethered)
        {
            var orb = 0x400000B5u + (uint)n;
            return TeaP3TestPull.Of(
            [
                Enemy(S(53.4), orb, P3ActorId.PlasmasphereBase, At(5f, -18f), 0f),
                .. tethered ? [Tether(S(53.7), orb, Player(1), P3TetherId.Plasmasphere)] : Array.Empty<string>(),
            ]);
        }

        var findings = Findings(new TeaP3TimelinePullLogs(), [.. Enumerable.Range(0, 3).Select(n => Pull(n, n < logged))]);

        var tethers = findings.Named("The Plasmaspheres' tethers");
        Assert.Multiple(() =>
        {
            Assert.That(tethers.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(tethers.Measured, Does.EndWith($"tether lines on an orb in {logged} of the 3 pulls that ran past them"));
        });
    }

    // Time stands still at S 9.09 and thaws at 18.07, but seat 3 dies of a Plaint at 11.63 and its Temporal Displacement goes
    // with it: a loss on a dying player is no thaw.
    [TestCase(true, "Matches")]
    [TestCase(false, "Differs")]
    public void TheThawIsNotReadOffAPlayerDying(bool threeDies, string verdict)
    {
        var findings = Findings(new TeaP3TimelinePullLogs(), TeaP3TestPull.Of(
        [
            .. Enumerable.Range(1, 8).Select(seat => Gains(S(9.09), P3StatusId.TemporalDisplacement, 8.98f, HelperA, Player(seat))),
            .. threeDies ? [UpdateHp(S(11.6), Player(3), 0, At(0f, 5f)), Death(S(13.6), Player(3), HelperA)] : Array.Empty<string>(),
            Loses(S(11.63), P3StatusId.TemporalDisplacement, HelperA, Player(3)),
            .. Enumerable.Range(1, 8).Where(seat => seat != 3).Select(seat => Loses(S(18.07), P3StatusId.TemporalDisplacement, HelperA, Player(seat))),
        ]));

        Assert.That(findings.Named("The thaw").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // An actor's add line comes 0.1 to 0.45 s after the server made it: Shanoa shows 11.39 s into Inception, S 51.42.
    [TestCase(0.3, "Matches")]
    [TestCase(0.8, "Differs")]
    public void AnAppearingIsHeldToTheAddLinesLag(double late, string verdict)
    {
        var findings = Findings(new TeaP3TimelinePullLogs(), TeaP3TestPull.Of([Enemy(S(51.42 + late), 0x400000B0, P3ActorId.ShanoaBase, At(0f, 21.5f), 0f)]));

        Assert.That(findings.Named("Shanoa appears").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // When he falls is the party's doing: a pick, never a verdict, however far from the sim's.
    [TestCase(0.0)]
    [TestCase(-20.0)]
    public void HisFallIsAPick(double early)
    {
        var findings = Findings(new TeaP3TimelinePullLogs(),
            TeaP3TestPull.Of([Hit(S(185.17 + 104.35 + early), Alexander, P3ActionId.DivineJudgmentSuccess, ActorIds.None)]));

        Assert.That(findings.Named("Divine Judgment's success").Verdict, Is.EqualTo(Verdict.Inconclusive));
    }

    // He warps out after the Stasis at 19.0 s into the part, S 17.0, and in after Wormhole's 49.99, S 182.44: each turn is
    // numbered within its part.
    [Test]
    public void HisTurnsAreHeldPartByPart()
    {
        var pull = TeaP3TestPull.Of([NameToggle(S(17.0), Alexander, false), NameToggle(S(182.44), Alexander, true)]);

        var findings = Findings(new TeaP3TimelinePullLogs(), pull);

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("He warps out after the Stasis").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("He warps in to the middle").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("He warps in on the main tank").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
        });
    }

    [TestCase(5.0, "Matches")]
    [TestCase(5.5, "Differs")]
    public void ABarsReleaseIsHeldToTheSheetsSeconds(double after, string verdict)
    {
        var pull = TeaP3TestPull.Of(
        [
            Cast(S(24.46), Alexander, P3ActionId.ChasteningHeat, 5f, Player(1)),
            Hit(S(24.46 + after), Alexander, P3ActionId.ChasteningHeat, Player(1), aoe: true),
        ]);

        Assert.That(Findings(new TeaP3TimelinePullLogs(), pull).Named("A bar's release").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }
}
