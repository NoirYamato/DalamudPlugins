using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP4TestPull;

namespace AnoMech.Tests;

public class TeaP4DeathsPullLogsTests
{
    // Seat 5 takes a helper's Divine Retribution whose effect result leaves it at 0 HP, after an earlier harmless hit.
    [Test]
    public void ADeathIsPutDownToTheHitWhoseEffectResultLeftItsPlayerAtNoHealth()
    {
        var pull = TeaP4TestPull.Of(
        [
            Hit(P(20), Alexander, P4ActionId.FinalWord, Player(5), aoe: true, sequence: 1, damage: 30000),
            EffectResult(P(20.4), Player(5), 1, 60000, Centre),
            Hit(P(29.3), HelperA, P4ActionId.DivineRetributionLight, Player(5), sequence: 2, damage: 60000),
            EffectResult(P(29.7), Player(5), 2, 0, Centre),
        ]);

        var finding = Findings(new TeaP4DeathsPullLogs(), pull).Named("What killed from P 0 on");

        Assert.That(finding.Measured, Does.Contain($"({P4ActionId.DivineRetributionLight}) x1"), string.Join("; ", finding.Details));
    }
}
