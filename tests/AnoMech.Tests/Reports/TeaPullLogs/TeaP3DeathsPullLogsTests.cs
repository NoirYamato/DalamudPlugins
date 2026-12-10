using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP3TestPull;
using P4 = AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

public class TeaP3DeathsPullLogsTests
{
    // In a pull that reaches P4, P3 ends where Perfect Alexander first turns targetable, S 332 here: a death after it is P4's.
    [TestCase(331.0, "1 deaths from S 0 on")]
    [TestCase(333.0, "0 deaths from S 0 on")]
    public void P3EndsWherePerfectAlexanderTurnsTargetable(double diesAt, string ends)
    {
        var findings = Findings(new TeaP3DeathsPullLogs(), TeaP3TestPull.Of(
        [
            Enemy(S(330), 0x400000C0, P4.P4ActorId.PerfectAlexanderBase, Centre, 0f),
            NameToggle(S(332), 0x400000C0, true),
            UpdateHp(S(diesAt), Player(2), 0, Centre),
        ]));

        Assert.That(findings.Named("How far each pull got").Details.Single(), Does.Contain(ends));
    }
}
