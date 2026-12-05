using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP4TestPull;

namespace AnoMech.Tests;

public class TeaP4AlphaPullLogsTests
{
    // His four clones, joined hidden as P4 begins and placed on their alpha spots `radius` out, facing the middle, as they
    // warp in after Fate Projection alpha's cast.
    private static IEnumerable<string> ClonesShown(float radius = P4Geometry.CloneRadius) =>
    [
        Cast(P(57.6), Alexander, P4ActionId.FateProjectionAlpha, 5f),
        .. P4Geometry.AlphaCloneBearings.SelectMany((bearing, i) => new[]
        {
            Added(0.2, Clone(i + 1), P4ActorId.PerfectAlexanderBase, At(0f, -3.75f)),
            Placed(P(64.9), Clone(i + 1), OnBearing(bearing, radius), FacingTheMiddleFrom(bearing)),
            Timeline(65.0, Clone(i + 1), TeaP4LogIds.WarpEnd),
        }),
    ];

    [TestCase(P4Geometry.CloneRadius, "Matches")]
    [TestCase(P4Geometry.CloneRadius - 3f, "Differs")]
    public void TheClonesStandOnTheirAlphaSpotsFacingTheMiddle(float radius, string verdict)
    {
        var findings = Findings(new TeaP4AlphaPullLogs(), TeaP4TestPull.Of(ClonesShown(radius)));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("The clones' spots").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), findings.Named("The clones' spots").Measured);
            Assert.That(findings.Named("The clones face the middle").Verdict, Is.EqualTo(Verdict.Matches), findings.Named("The clones face the middle").Measured);
        });
    }

    // The sim casts the first tell from the westernmost clone alone.
    [TestCase(1, "Matches")]
    [TestCase(4, "Differs")]
    public void TheClonesFirstTellIsHeldToHowManyClonesCastIt(int clones, string verdict)
    {
        var pull = TeaP4TestPull.Of([.. ClonesShown(), .. Enumerable.Range(1, clones).Select(n => Cast(P(72.07), Clone(n), P4ActionId.CloneFirstTell, 1f))]);

        var finding = Findings(new TeaP4AlphaPullLogs(), pull).Named("The clones' first tell: who casts it");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    // The clones on 292.5, 22.5 and 67.5 fire their crosses in turn, from the west or from the east.
    [TestCase(false, "Matches")]
    [TestCase(true, "Differs")]
    public void TheCrossesAreHeldToFireWestToEast(bool eastFirst, string verdict)
    {
        var order = eastFirst ? new[] { 4, 3, 1 } : [1, 3, 4];
        var pull = TeaP4TestPull.Of([.. ClonesShown(), .. order.Select((n, i) => Hit(P(100.2 + 0.54 * i), Clone(n), P4ActionId.Sacrament, ActorIds.None))]);

        var finding = Findings(new TeaP4AlphaPullLogs(), pull).Named("The crosses fire west to east");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }
}
