using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP2TestPull;

namespace AnoMech.Tests;

public class TeaP2CompressedPullLogsTests
{
    // The water's healer and one more, both whole and standing still beside it, live a Crashing Wave of two.
    [Test]
    public void AWaveOfTwoThatLeftBothAliveDiffersFromTheRuleThatTwoDie()
    {
        var pull = TeaP2TestPull.Of(
        [
            Gains(K(22.11), P2StatusId.CompressedWater, 29f, BruteJustice, Player(3)), Loses(K(51.11), P2StatusId.CompressedWater, BruteJustice, Player(3)),
            .. Stands(3, new Vector2(0f, 10f), 50, 54), .. Stands(4, new Vector2(1f, 10f), 50, 54),
            Placed(K(51.15), HelperA, At(0f, 10f), 0f),
            Hit(K(51.2), HelperA, P2ActionId.CrashingWave, Player(3), sequence: 1, aoe: true), EffectResult(K(51.8), Player(3), 1, 30000, At(0f, 10f)),
            Hit(K(51.2), HelperA, P2ActionId.CrashingWave, Player(4), sequence: 2, aoe: true), EffectResult(K(51.8), Player(4), 2, 30000, At(1f, 10f)),
        ]);

        var finding = Findings(new TeaP2CompressedPullLogs(), pull).Named("Crashing Wave shared by fewer than three kills everyone in it");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Differs), finding.Measured);
    }

    [Test]
    public void ALightningCarrierAloneInItsStackTakesTheLightningBack()
    {
        var pull = TeaP2TestPull.Of(
        [
            Gains(K(22.11), P2StatusId.CompressedLightning, 29f, BruteJustice, Player(5)), Loses(K(51.11), P2StatusId.CompressedLightning, BruteJustice, Player(5)),
            .. Stands(5, new Vector2(0f, -10f), 50, 54), Placed(K(51.15), HelperB, At(0f, -10f), 0f),
            Hit(K(51.2), HelperB, P2ActionId.CrashingThunder, Player(5), sequence: 3, aoe: true), EffectResult(K(51.8), Player(5), 3, 60000, At(0f, -10f)),
            Gains(K(51.82), P2StatusId.LightningResistanceDown, 31f, BruteJustice, Player(5)),
            Gains(K(51.82), P2StatusId.CompressedLightning, 29f, BruteJustice, Player(5)),
        ]);

        var finding = Findings(new TeaP2CompressedPullLogs(), pull).Named("A lightning carrier alone in its stack takes the lightning back");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Matches), finding.Measured);
    }

    // A single Punishing that left the party standing, and one that came with the other element's and left nobody.
    [Test]
    public void APunishingThatLeavesThePartyStandingDiffersFromTheSimsWipe()
    {
        var single = TeaP2TestPull.Of([.. Stands(3, Vector2.Zero, 55, 62), Hit(K(56), HelperA, P2ActionId.PunishingWave, Player(3), aoe: true)]);

        var finding = Findings(new TeaP2CompressedPullLogs(), single).Named("A Punishing wipes the party");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Differs), finding.Measured);
    }
}
