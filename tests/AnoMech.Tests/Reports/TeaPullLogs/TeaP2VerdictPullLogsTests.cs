using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP2TestPull;

namespace AnoMech.Tests;

public class TeaP2VerdictPullLogsTests
{
    private const uint Shield = 0x40000090;

    // Cruise Chaser at (0, 10) facing north (pi) casts Limit Cut; his shield appears 4.25 y ahead of him and 0.3 y to his
    // right, facing as he did. One hit on it from in front does damage, one from behind is nullified.
    private static TeaPull TheShield(float ahead, float right) => TeaP2TestPull.Of(
    [
        Cast(K(85.8), CruiseChaser, P2ActionId.LimitCut, 1.7f), CastAt(K(85.8), CruiseChaser, P2ActionId.LimitCut, At(0f, 10f), MathF.PI),
        Enemy(K(91), Shield, P2BNpcBaseId.PlasmaShield, At(right, 10f - ahead), MathF.PI, 32442, 32442),
        .. Stands(5, new Vector2(right, 10f - ahead - 5f), 92, 94), .. Stands(6, new Vector2(right, 10f - ahead + 5f), 92, 94),
        Hit(K(93), Player(5), 0x7, Shield, damage: 5000), Hit(K(93), Player(6), 0x7, Shield, nullified: true),
    ]);

    [TestCase(4.25f, 0.3f, "Matches")]
    [TestCase(5.25f, 0.3f, "Differs")]
    public void TheShieldStandsAheadOfCruiseChaserAndToHisRight(float ahead, float right, string verdict)
    {
        var finding = Findings(new TeaP2VerdictPullLogs(), TheShield(ahead, right)).Named("The Plasma Shield stands ahead of Cruise Chaser");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    [Test]
    public void AHitFromTheShieldsFrontHurtsItAndOneFromBehindIsNullified()
    {
        var finding = Findings(new TeaP2VerdictPullLogs(), TheShield(4.25f, 0.3f)).Named("Only the shield's front takes damage");

        // The log writes a heading to two places: pi as 3.14.
        Assert.That((finding.Verdict, finding.Measured),
            Is.EqualTo((Verdict.Matches, "damaged from up to 0.1 degrees (n=1); nothing done from 179.9 degrees (n=1). Client positions")));
    }
}
