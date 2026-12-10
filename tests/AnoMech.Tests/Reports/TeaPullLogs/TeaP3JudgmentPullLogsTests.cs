using static AnoMech.Scenarios.Tea.TeaP3Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP3TestPull;

namespace AnoMech.Tests;

// Divine Judgment's last blow goes out at S 304.98, the Judgment part's j 119.81.
public class TeaP3JudgmentPullLogsTests
{
    private const double Blow = 304.98;

    private static readonly ushort LimitBreakStatus = P3PlayerActionId.TankLimitBreak3.Values.First();

    [TestCase(8f, "Matches")]
    [TestCase(12f, "Differs")]
    public void ATankLimitBreaksStatusIsHeldToItsSeconds(float lasts, string verdict)
    {
        var findings = Findings(new TeaP3JudgmentPullLogs(), TeaP3TestPull.Of(
            Enumerable.Range(1, 8).Select(seat => Gains(S(Blow - 4), LimitBreakStatus, lasts, Player(1), Player(seat)))));

        Assert.That(findings.Named("How long a tank's limit break 3 status lasts").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // Every seat hit by the last blow, the limit break's status up on all of them from `upFor` seconds before it (none when
    // null), and seat 8 dying of it or living.
    [TestCase(4.0, false, "Inconclusive")]
    [TestCase(0.5, false, "Differs")]
    [TestCase(4.0, true, "Differs")]
    [TestCase(null, false, "Differs")]
    public void TheLastBlowIsHeldToALimitBreakUpASecond(double? upFor, bool eightDies, string verdict)
    {
        var findings = Findings(new TeaP3JudgmentPullLogs(), TeaP3TestPull.Of(
        [
            .. upFor is { } up ? Enumerable.Range(1, 8).Select(seat => Gains(S(Blow - up), LimitBreakStatus, 8f, Player(1), Player(seat))) : [],
            .. Enumerable.Range(1, 8).Select(seat => Hit(S(Blow), Alexander, P3ActionId.DivineJudgmentsLastBlow, Player(seat), aoe: true)),
            .. eightDies ? [UpdateHp(S(Blow + 0.2), Player(8), 0, Centre)] : Array.Empty<string>(),
        ]));

        Assert.That(findings.Named("Divine Judgment's last blow").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // With none up, everyone dies: the rule's half that kills, which reads inconclusive alone.
    [Test]
    public void ALastBlowWithNoneUpKillingEveryoneIsInconclusive()
    {
        var findings = Findings(new TeaP3JudgmentPullLogs(), TeaP3TestPull.Of(
        [
            .. Enumerable.Range(1, 8).Select(seat => Hit(S(Blow), Alexander, P3ActionId.DivineJudgmentsLastBlow, Player(seat), aoe: true)),
            .. Enumerable.Range(1, 8).Select(seat => UpdateHp(S(Blow + 0.2), Player(seat), 0, Centre)),
        ]));

        Assert.That(findings.Named("Divine Judgment's last blow").Measured, Does.Contain("8 died with none"));
    }
}
