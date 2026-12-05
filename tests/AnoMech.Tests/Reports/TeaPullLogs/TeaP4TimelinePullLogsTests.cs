using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP4TestPull;

namespace AnoMech.Tests;

public class TeaP4TimelinePullLogsTests
{
    // The Final Word part starts 2 s before P 0 and casts the Final Word 12.1 s in: P 10.1.
    [TestCase(10.1, "Matches")]
    [TestCase(10.6, "Differs")]
    public void AFinalWordLineIsHeldAgainstItsEventOnTheFightsClock(double castAt, string verdict)
    {
        var findings = Findings(new TeaP4TimelinePullLogs(), TeaP4TestPull.Of([Cast(P(castAt), Alexander, P4ActionId.FinalWord, 4f)]));

        Assert.That(findings.Named("The Final Word, cast").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // The alpha part starts at P 56.84, 2 s before Fate Projection alpha's cast; the Final Word part's end is that cast less 2 s.
    [TestCase(58.84, "Matches")]
    [TestCase(57.6, "Differs")]
    public void AnAlphaLineIsPutOnTheFightsClockByWhereItsPartStarts(double castAt, string verdict)
    {
        var findings = Findings(new TeaP4TimelinePullLogs(), TeaP4TestPull.Of([Cast(P(castAt), Alexander, P4ActionId.FateProjectionAlpha, 5f)]));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("Fate Projection alpha, cast").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(findings.Named("The Final Word part ends").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
        });
    }

    // A crossing's literals are the line's second and third: the second cross fires at the alpha part's 43.7, P 100.54.
    [Test]
    public void EachCrossIsHeldToItsOwnLiteral()
    {
        var pull = TeaP4TestPull.Of(
        [
            Added(0.2, Clone(1), P4ActorId.PerfectAlexanderBase, At(0f, -3.75f)),
            Hit(P(100.04), Clone(1), P4ActionId.Sacrament, ActorIds.None), Hit(P(100.54), Clone(1), P4ActionId.Sacrament, ActorIds.None),
            Hit(P(101.14), Clone(1), P4ActionId.Sacrament, ActorIds.None),
        ]);

        var findings = Findings(new TeaP4TimelinePullLogs(), pull);

        Assert.That(new[] { "The first cross fires", "The second cross fires", "The third cross fires" }.Select(n => findings.Named(n).Verdict),
            Is.All.EqualTo(Verdict.Matches));
    }

    // The beta part starts at P 131.8, 2 s before Fate Projection beta's cast; its Surety goes off 57.30 s in, P 189.10.
    [TestCase(0.0, "Matches")]
    [TestCase(0.6, "Differs")]
    public void ABetaLineIsPutOnTheFightsClockByWhereItsPartStarts(double late, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            Cast(P(133.8 + late), Alexander, P4ActionId.FateProjectionBeta, 5f),
            Hit(P(189.1 + late), HelperA, AnoMech.Scenarios.Tea.TeaPlaintIds.Surety, Player(2)),
        ]);

        var findings = Findings(new TeaP4TimelinePullLogs(), pull);

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("Fate Projection beta, cast").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(findings.Named("Beta: Plaint of Surety").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
        });
    }

    [Test]
    public void ABarReleasedOnTheSheetsSecondsMatches()
    {
        var pull = TeaP4TestPull.Of([Cast(P(10.1), Alexander, P4ActionId.FinalWord, 4f), Hit(P(14.1), Alexander, P4ActionId.FinalWord, Player(1), aoe: true)]);

        Assert.That(Findings(new TeaP4TimelinePullLogs(), pull).Named("A bar's release").Verdict, Is.EqualTo(Verdict.Matches));
    }
}
