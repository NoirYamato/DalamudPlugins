using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP3Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP3TestPull;

namespace AnoMech.Tests;

// Cruise Chaser stands 8.5 y east of the middle and Brute Justice 8.5 y west, as `TeaP3TestPull` stands them; the Stasis's
// first Alpha Sword goes out at S 15.1 and Inception's first Flarethrower at S 77.62.
public class TeaP3ConesPullLogsTests
{
    private const double Sword = 15.1, Flare = 77.62;

    // Seat 3 stands 2.5 y from Cruise Chaser; seat 4 5.5 y off, or 2.9 y, which the logs can't tell from seat 3's.
    [TestCase(3, 3f, "Matches")]
    [TestCase(4, 3f, "Differs")]
    [TestCase(4, 5.6f, "Inconclusive")]
    public void EachConeIsHeldToItsRobotsClosestLivingPlayer(int hitSeat, float fourStandsAtX, string verdict)
    {
        var findings = Findings(new TeaP3ConesPullLogs(), TeaP3TestPull.Of(
        [
            .. Stands(3, new Vector2(6f, 0f), Sword - 0.6, Sword - 0.1),
            .. Stands(4, new Vector2(fourStandsAtX, 0f), Sword - 0.6, Sword - 0.1),
            Hit(S(Sword), CruiseChaser, P3ActionId.AlphaSword, Player(hitSeat)),
        ]));

        Assert.That(findings.Named("Each cone goes at its robot's closest").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // A robot goes at a player only once in a part, so its second cone is held to its closest but that one; seat 3, gone at
    // first, still stands nearest of all, so the second is also counted as going back at it or on to the next.
    [TestCase(4, "2 of 2 at the closest", "went back at it 0 times and on to the next 1")]
    [TestCase(3, "1 of 2 at the closest, 1 at another", "went back at it 1 times and on to the next 0")]
    public void ASecondConeIsHeldToTheClosestItHasNotGoneAt(int secondSeat, string picks, string goneAtNearest)
    {
        var findings = Findings(new TeaP3ConesPullLogs(), TeaP3TestPull.Of(
        [
            .. Stands(3, new Vector2(6f, 0f), Sword - 0.6, Sword + 1.4),
            .. Stands(4, new Vector2(3f, 0f), Sword - 0.6, Sword + 1.4),
            Hit(S(Sword), CruiseChaser, P3ActionId.AlphaSword, Player(3)),
            Hit(S(Sword + 1.0), CruiseChaser, P3ActionId.AlphaSword, Player(secondSeat)),
        ]));

        var measured = findings.Named("Each cone goes at its robot's closest").Measured;
        Assert.Multiple(() =>
        {
            Assert.That(measured, Does.StartWith(picks));
            Assert.That(measured, Does.EndWith($"1 found one it had gone at nearest of all, and {goneAtNearest}"));
        });
    }

    // Cruise Chaser turned west to seat 4, on his centre, whom his sword misses, catching seat 3 behind it: the sword went at
    // seat 4, the closest, read off the hit's own rotation.
    [Test]
    public void AConesPlayerIsReadOffItsRotationThoughItMissedThem()
    {
        var findings = Findings(new TeaP3ConesPullLogs(), TeaP3TestPull.Of(
        [
            .. Stands(3, new Vector2(6f, 0f), Sword - 0.6, Sword - 0.1),
            .. Stands(4, new Vector2(8f, 0f), Sword - 0.6, Sword - 0.1),
            Hit(S(Sword), CruiseChaser, P3ActionId.AlphaSword, Player(3), rotation: 0x4000),
        ]));

        var pick = findings.Named("Each cone goes at its robot's closest");
        Assert.Multiple(() =>
        {
            Assert.That(pick.Measured, Does.StartWith("1 of 1 at the closest"));
            Assert.That(pick.Details.Single(), Does.Contain("whom it missed"));
        });
    }

    // Seat 4, 3 y from Cruise Chaser, caught beside seat 3, his bait, carrying nothing.
    [TestCase(false, "Inconclusive")]
    [TestCase(true, "Differs")]
    public void InTheStasisAConeSparesWhomItCatchesUnhit(bool fourDies, string verdict)
    {
        var findings = Findings(new TeaP3ConesPullLogs(), TeaP3TestPull.Of(
        [
            .. Stands(3, new Vector2(6f, 0f), Sword - 0.6, Sword - 0.1),
            .. Stands(4, new Vector2(3f, 0f), Sword - 0.6, Sword - 0.1),
            Hit(S(Sword), CruiseChaser, P3ActionId.AlphaSword, Player(3), aoe: true),
            Hit(S(Sword), CruiseChaser, P3ActionId.AlphaSword, Player(4), aoe: true),
            .. fourDies ? [UpdateHp(S(Sword + 0.3), Player(4), 0, At(3f, 0f))] : Array.Empty<string>(),
        ]));

        Assert.That(findings.Named("In the Stasis a cone").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // Seat 4, carrying Severity's Physical Vulnerability Up, caught beside seat 3, his bait.
    [TestCase(true, "Matches")]
    [TestCase(false, "Differs")]
    public void InTheStasisAConeKillsWhomItCatchesStillVulnerable(bool fourDies, string verdict)
    {
        var findings = Findings(new TeaP3ConesPullLogs(), TeaP3TestPull.Of(
        [
            Gains(S(13.2), P3StatusId.PhysicalVulnerabilityUp, 9.96f, HelperA, Player(4)),
            .. Stands(3, new Vector2(6f, 0f), Sword - 0.6, Sword - 0.1),
            .. Stands(4, new Vector2(3f, 0f), Sword - 0.6, Sword - 0.1),
            Hit(S(Sword), CruiseChaser, P3ActionId.AlphaSword, Player(3), aoe: true),
            Hit(S(Sword), CruiseChaser, P3ActionId.AlphaSword, Player(4), aoe: true),
            .. fourDies ? [UpdateHp(S(Sword + 0.3), Player(4), 0, At(3f, 0f))] : Array.Empty<string>(),
        ]));

        Assert.That(findings.Named("In the Stasis a cone").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // Severity's Physical Vulnerability Up on the bait, or none.
    [TestCase(true, true, "Matches")]
    [TestCase(true, false, "Differs")]
    [TestCase(false, true, "Differs")]
    [TestCase(false, false, "Inconclusive")]
    public void InTheStasisAConeKillsItsBaitStillVulnerable(bool vulnerable, bool dies, string verdict)
    {
        var findings = Findings(new TeaP3ConesPullLogs(), TeaP3TestPull.Of(
        [
            .. vulnerable ? [Gains(S(13.2), P3StatusId.PhysicalVulnerabilityUp, 9.96f, HelperA, Player(3))] : Array.Empty<string>(),
            .. Stands(3, new Vector2(6f, 0f), Sword - 0.6, Sword - 0.1),
            Hit(S(Sword), CruiseChaser, P3ActionId.AlphaSword, Player(3)),
            .. dies ? [UpdateHp(S(Sword + 0.3), Player(3), 0, At(6f, 0f))] : Array.Empty<string>(),
        ]));

        Assert.That(findings.Named("In the Stasis a cone").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // Inception's Flarethrower burns whoever it covers: seat 6 beside its bait, seat 5, lives unless still burnt.
    [TestCase(false, false, "Inconclusive")]
    [TestCase(false, true, "Differs")]
    [TestCase(true, true, "Matches")]
    [TestCase(true, false, "Differs")]
    public void InInceptionAFlarethrowerKillsOnlyWhomItFindsStillBurnt(bool sixBurnt, bool sixDies, string verdict)
    {
        var findings = Findings(new TeaP3ConesPullLogs(), TeaP3TestPull.Of(
        [
            .. sixBurnt ? [Gains(S(Flare - 2), P3StatusId.FireResistanceDownII, 5.96f, BruteJustice, Player(6))] : Array.Empty<string>(),
            .. Stands(5, new Vector2(-6f, 0f), Flare - 0.6, Flare - 0.1),
            .. Stands(6, new Vector2(-4f, 0f), Flare - 0.6, Flare - 0.1),
            Hit(S(Flare), BruteJustice, P3ActionId.Flarethrower, Player(5), aoe: true),
            Hit(S(Flare), BruteJustice, P3ActionId.Flarethrower, Player(6), aoe: true),
            .. sixDies ? [UpdateHp(S(Flare + 0.3), Player(6), 0, At(-4f, 0f))] : Array.Empty<string>(),
        ]));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("In Inception a Flarethrower").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(findings.Named("In the Stasis a cone").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
        });
    }
}
