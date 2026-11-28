using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP2TestPull;

namespace AnoMech.Tests;

public class TeaP2DeathsPullLogsTests
{
    // A death in Limit Cut is P1's to tell, and one after J Kick P2's.
    [Test]
    public void ADeathFromJKickOnIsP2sAndOneBeforeItP1s()
    {
        var pull = TeaP2TestPull.Of(
        [
            Hit(K(-10), HelperA, P1HawkBlaster, Player(6), sequence: 9), EffectResult(K(-9.4), Player(6), 9, 0, Centre),
            .. Stands(3, Vector2.Zero, 55, 57),
            Hit(K(56), HelperA, P2ActionId.PunishingWave, Player(3), sequence: 8, aoe: true), EffectResult(K(56.7), Player(3), 8, 0, Centre),
        ]);

        var p2 = Findings(new TeaP2DeathsPullLogs(), pull).Named("What killed from J Kick on");
        var p1 = Findings(new TeaP1DeathsPullLogs(), pull).Named("What killed");

        Assert.Multiple(() =>
        {
            Assert.That(p2.Measured, Is.EqualTo($"Action ({P2ActionId.PunishingWave}) x1"));
            Assert.That(p1.Measured, Is.EqualTo($"Action ({P1HawkBlaster}) from a helper x1"));
        });
    }

    private const uint P1HawkBlaster = AnoMech.Scenarios.Tea.TeaP1Constants.P1ActionId.HawkBlaster;
}
