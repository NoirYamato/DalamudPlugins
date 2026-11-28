using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP2TestPull;

namespace AnoMech.Tests;

public class TeaP2BossesPullLogsTests
{
    // Cruise Chaser at (4, 0) facing south releases Whirlwind at K 12.2 with his tank north of him, which needs a turn at
    // once: his first own line that turns him times his hold.
    [TestCase(15.4, "Matches")]
    [TestCase(13.0, "Differs")]
    public void AHoldIsTimedByTheFirstMoveAfterAReleaseItsTargetNeeded(double turnsAt, string verdict)
    {
        var pull = TeaP2TestPull.Of(
        [
            .. Stands(2, new Vector2(4f, -8f), 8, 20),
            Hit(K(9), CruiseChaser, TeaP2LogIds.AutoAttacks[1], Player(2)),
            Cast(K(8.2), CruiseChaser, P2ActionId.Whirlwind, 3.7f), CastAt(K(8.2), CruiseChaser, P2ActionId.Whirlwind, At(4f, 0f), 0f),
            Hit(K(12.2), CruiseChaser, P2ActionId.Whirlwind, Player(1), aoe: true),
            Moved(K(turnsAt), CruiseChaser, At(4f, 0f), MathF.PI),
        ]);

        var finding = Findings(new TeaP2BossesPullLogs(), pull).Named("The hold after a release: Cruise Chaser after Whirlwind");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // Five Provokes, each turning Brute Justice's own target line to its tank 0.4 s later.
    [Test]
    public void AProvokeTakesHoldAsTheBossesTargetLineShowsTheTank()
    {
        var pulls = Enumerable.Range(0, 5).Select(_ => TeaP2TestPull.Of(
        [
            Memory(K(3.1), "Change", BruteJustice, ("NPCTargetID", Hex(Player(3)))),
            Hit(K(4.5), Player(1), TeaLogIds.Provoke, BruteJustice),
            Memory(K(4.9), "Change", BruteJustice, ("NPCTargetID", Hex(Player(1)))),
        ])).ToArray();

        var finding = Findings(new TeaP2BossesPullLogs(), pulls).Named("A Provoke takes hold");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Matches), finding.Measured);
    }

    [Test]
    public void EachBossIsPlacedWhereTheSimStandsItAsJKickComes()
    {
        var pull = TeaP2TestPull.Of([Placed(K(-0.09), BruteJustice, At(-6f, 0f), 0f), Placed(K(-0.13), CruiseChaser, At(4f, 0f), 0f)]);
        var findings = Findings(new TeaP2BossesPullLogs(), pull);

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("Brute Justice's spot and facing").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("Cruise Chaser's spot and facing").Verdict, Is.EqualTo(Verdict.Matches));
        });
    }
}
