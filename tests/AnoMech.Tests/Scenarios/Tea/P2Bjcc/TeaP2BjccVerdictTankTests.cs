using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// What the tanks play in the Verdict part, on the stage (TeaP2BjccStage): each boss held through its bars and the holds
// after them, walking after its tank otherwise, and where the main tank's walks bring Brute Justice.
public class TeaP2BjccVerdictTankTests
{
    // In godmode, the main tank the human from 3.0, put 12 y east of him then.
    [Test]
    public void BruteJusticeHoldsStillThroughVerdictsBarAndItsHold()
    {
        var seen = new List<Vector3>();
        var run = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, GodMode = true }.Run(MainTank, stopAt: 9f, probe: p =>
        {
            foreach (var at in new[] { 2.9f, 8.3f, 8.6f })
                if (p.Crossed(at)) seen.Add(Stage.Fight(p).BruteJustice.Position());
        }, takeovers: new Takeover(3f, Stage.BruteJusticeAtVerdict + new Vector2(12f, 0f)));

        Assert.That(run.Passed, run.ToString);
        Assert.That(seen[1], Is.EqualTo(seen[0]), "held to 8.4");
        Assert.That(seen[2], Is.Not.EqualTo(seen[1]), "then he walks after his tank");
    }

    // Brute Justice where the off tank's ice leaves him on north-south chakrams, 8.4 y from the tornado on B; the main
    // tank on the drag point from 7.0, on the line from the tornado through him, 19.9 y from the tornado: as his hold ends
    // at 8.4 he walks after it and comes to rest 7.9 y short of it, 12 y from the tornado.
    [Test]
    public void TheMainTanksDragBringsBruteJusticeTwelveYalmsFromTheTornado()
    {
        var start = new Vector2(4.4f, -9.3f);
        var dragPoint = Stage.B + 19.9f * Vector2.Normalize(start - Stage.B);
        var (walkedAt, restsFromTheTornado) = (float.NaN, float.NaN);
        var stage = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, BruteJusticeAtTheStart = start };
        var run = stage.Run(MainTank, stopAt: 9.4f, probe: p =>
        {
            var bruteJustice = Stage.Flat(Stage.Fight(p).BruteJustice.Position());
            if (p.Time > 0.1f && float.IsNaN(walkedAt) && Vector2.Distance(bruteJustice, start) > 0.05f) walkedAt = p.Time;
            if (p.Crossed(9.3f)) restsFromTheTornado = Vector2.Distance(bruteJustice, Stage.Flat(Stage.Fight(p).Tornadoes[0].Centre));
        }, takeovers: new Takeover(7f, dragPoint));

        Assert.That(run.Passed, run.ToString);
        Assert.That(walkedAt, Is.InRange(8.4f, 8.5f), "as his hold ends");
        Assert.That(restsFromTheTornado, Is.EqualTo(12f).Within(0.1f));
    }

    // In godmode, the off tank the human from 10.0, put 12 y east of him then, and again at 47.0.
    [Test]
    public void CruiseChaserHoldsStillFromLimitCutThroughWhirlwindsHoldAndThroughPropellerWindAndItsHold()
    {
        var seen = new List<Vector3>();
        var run = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, GodMode = true }.Run(OffTank, stopAt: 56.2f, probe: p =>
        {
            var cruiseChaser = Stage.Fight(p).CruiseChaser;
            if (p.Crossed(47f)) Scenario.Put(p, OffTank, cruiseChaser.Position().X + 12f, cruiseChaser.Position().Z);
            foreach (var at in new[] { 9.9f, 28.5f, 28.8f, 46.8f, 55.7f, 55.95f })
                if (p.Crossed(at)) seen.Add(cruiseChaser.Position());
        }, takeovers: new Takeover(10f, Stage.CruiseChaserDraggedTo + new Vector2(12f, 0f)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen[1], Is.EqualTo(seen[0]), "held from Limit Cut to 28.64");
            Assert.That(seen[2], Is.Not.EqualTo(seen[1]), "then he walks after his tank");
            Assert.That(seen[4], Is.EqualTo(seen[3]), "held from Propeller Wind to 55.79");
            Assert.That(seen[5], Is.Not.EqualTo(seen[4]), "then he walks after it");
        });
    }

    // The main tank walks to its spot beside the line-up at 34.4, 0.97 y east and 1.83 y south of its colour's place:
    // Brute Justice walks after it and comes to rest 7.9 y from it, north-north-east of it.
    [Test]
    public void TheMainTanksSpotBesideTheLineUpBringsBruteJusticeBesideIt()
    {
        var spot = Stage.PlaceOf(TeaP2NisiColour.Alpha) + Stage.TheMainTankBesideItsPlace;
        Vector2 rests = default;
        var run = TeaP2BjccVerdictTests.TheStage.Run(MainTank, stopAt: 36f, probe: p =>
        {
            if (p.Crossed(35.9f)) rests = Stage.Flat(Stage.Fight(p).BruteJustice.Position());
        });

        Assert.That(run.Passed, run.ToString);
        var bearing = (MathF.Atan2(rests.X - spot.X, spot.Y - rests.Y) * 180f / MathF.PI + 360f) % 360f;
        Assert.That(Vector2.Distance(rests, spot), Is.EqualTo(7.9f).Within(0.06f));
        Assert.That(bearing, Is.InRange(0f, 45f), $"north-north-east: {rests}");
    }
}
