using AnoMech.Scenarios.Tea;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP4TestPull;

namespace AnoMech.Tests;

public class TeaP4BustersPullLogsTests
{
    private const double BarEnds = 114.47;

    // Ordained Capital Punishment's bar and its three hits on the sim's times after it, the first two on both tanks and the
    // third on seat 1 alone, which it leaves at `aloneLeaves` hit points.
    private static TeaPull CapitalPunishment(int aloneLeaves = 21516) => TeaP4TestPull.Of(
    [
        Cast(P(BarEnds - 3), Alexander, P4ActionId.CapitalPunishment, 3f),
        .. P4Duration.CapitalPunishmentHits.Take(2).SelectMany((after, i) => new[]
        {
            Hit(P(BarEnds + after), Alexander, P4ActionId.CapitalPunishmentHit, Player(1), aoe: true, index: 0, count: 2, sequence: (uint)(10 + 2 * i), damage: 20000),
            Hit(P(BarEnds + after), Alexander, P4ActionId.CapitalPunishmentHit, Player(2), aoe: true, index: 1, count: 2, sequence: (uint)(11 + 2 * i), damage: 20000),
        }),
        Hit(P(BarEnds + P4Duration.CapitalPunishmentHits[2]), Alexander, P4ActionId.CapitalPunishmentHit, Player(1), aoe: true, sequence: 20, damage: 16601),
        EffectResult(P(BarEnds + P4Duration.CapitalPunishmentHits[2] + 0.4), Player(1), 20, aloneLeaves, Centre),
    ]);

    [Test]
    public void EachHitIsHeldToItsTimeAfterTheBar()
    {
        var findings = Findings(new TeaP4BustersPullLogs(), CapitalPunishment());

        Assert.That(Enumerable.Range(1, 3).Select(i => findings.Named($"Ordained Capital Punishment's hit {i}").Verdict), Is.All.EqualTo(Verdict.Matches));
    }

    [TestCase(21516, "Matches")]
    [TestCase(0, "Differs")]
    public void AHitTakenAloneIsHeldToLeaveItsTankStanding(int aloneLeaves, string verdict)
    {
        var finding = Findings(new TeaP4BustersPullLogs(), CapitalPunishment(aloneLeaves)).Named("Ordained Capital Punishment taken alone kills nobody");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    // Ordained Punishment cast at seat 1 and hitting it, its Physical Vulnerability Up gained `lands` s after the hit for
    // `lasts` s. With `alreadyVulnerable` seat 1 carries the debuff from before, and the hit is left out of both findings.
    private static TeaPull Punishment(double lands, float lasts, bool alreadyVulnerable = false) => TeaP4TestPull.Of(
    [
        .. alreadyVulnerable ? new[] { Gains(P(110), TeaPlaintIds.PhysicalVulnerabilityUp, 30f, Alexander, Player(1)) } : [],
        Cast(P(118.41), Alexander, P4ActionId.Punishment, 4.7f, target: Player(1)),
        Hit(P(123.38), Alexander, P4ActionId.Punishment, Player(1), damage: 20000),
        Gains(P(123.38 + lands), TeaPlaintIds.PhysicalVulnerabilityUp, lasts, Alexander, Player(1)),
    ]);

    [TestCase(P4Duration.PunishmentVulnerabilityLands, P4Duration.PunishmentVulnerability, false, "Matches", "Matches")]
    [TestCase(P4Duration.PunishmentVulnerabilityLands, 10f, false, "Matches", "Differs")]
    [TestCase(0.0, P4Duration.PunishmentVulnerability, false, "Differs", "Matches")]
    [TestCase(P4Duration.PunishmentVulnerabilityLands, P4Duration.PunishmentVulnerability, true, "NotInTheseLogs", "NotInTheseLogs")]
    public void PunishmentsVulnerabilityIsHeldToWhenItLandsAndHowLongItRuns(double lands, float lasts, bool alreadyVulnerable, string landsVerdict,
        string lastsVerdict)
    {
        var findings = Findings(new TeaP4BustersPullLogs(), Punishment(lands, lasts, alreadyVulnerable));
        var landing = findings.Named("Ordained Punishment's debuff lands after its hit");
        var length = findings.Named("Ordained Punishment's Physical Vulnerability Up");

        Assert.Multiple(() =>
        {
            Assert.That(landing.Verdict, Is.EqualTo(Enum.Parse<Verdict>(landsVerdict)), landing.Measured);
            Assert.That(length.Verdict, Is.EqualTo(Enum.Parse<Verdict>(lastsVerdict)), $"{length.Measured}; {string.Join("; ", length.Details)}");
            Assert.That(landing.Constant, Does.Not.Contain(":?"));
        });
    }

    // Seat 2 Provokes him off seat 1, and his own target line shows seat 2 `after` seconds on: each such line is only an
    // upper bound on when the Provoke took hold.
    [TestCase(0.3, "Differs")]
    [TestCase(0.9, "Inconclusive")]
    public void AProvokeIsHeldToWhenHisTargetLineShowsThePresser(double after, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            Memory(P(40), "Change", Alexander, ("NPCTargetID", Hex(Player(1)))),
            Hit(P(47), Player(2), TeaLogIds.Provoke, Alexander),
            Memory(P(47 + after), "Change", Alexander, ("NPCTargetID", Hex(Player(2)))),
        ]);

        var finding = Findings(new TeaP4BustersPullLogs(), pull).Named("A Provoke on him takes hold");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }
}
