using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// Flarethrower on the stage (TeaP2BjccStage): Brute Justice on (-2.75, -9.65), the main tank 3 y from him toward the
// tornado on B from 5.65, M1 5.11 y west of him. Its bar starts at 9.44 and ends at 13.04, when he picks the closest; the
// cone goes out at 13.70 and burns the tornado it reaches, which leaves at 14.94.
public class TeaP2BjccFlarethrowerTests
{
    private static readonly Stage TheStage = TeaP2BjccVerdictTests.TheStage;
    private static readonly Vector2 BruteJustice = Stage.BruteJusticeAtVerdict;

    // In godmode, the main tank the human: it steps 2 y aside at 10.0, inside the bar, and 12 y east of him at 14.5,
    // inside the cone's hold.
    [Test]
    public void HeHoldsStillFromTheBarToTheConesOwnHoldAndTurnsOnlyForTheCone()
    {
        var seen = new List<(float At, Vector3 Position, float Rotation)>();
        var bait = Vector2.Zero;
        var run = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, GodMode = true, HumanUntil = 6f }.Run(MainTank, stopAt: 17f, probe: p =>
        {
            var boss = Stage.Fight(p).BruteJustice;
            if (p.Crossed(9.5f)) bait = Stage.Flat(p.Member(MainTank)!.Position);
            if (p.Crossed(10f)) Scenario.Put(p, MainTank, bait.X, bait.Y + 2f);
            if (p.Crossed(14.5f)) Scenario.Put(p, MainTank, BruteJustice.X + 12f, BruteJustice.Y);
            foreach (var at in new[] { 9.5f, 13.5f, 13.65f, 15.75f, 15.95f })
                if (p.Crossed(at)) seen.Add((at, boss.Position(), boss.Enemy!.Rotation));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen[1].Position, Is.EqualTo(seen[0].Position), "through the bar");
            Assert.That(Scenario.Turn(seen[1].Rotation, seen[0].Rotation), Is.Zero.Within(0.001f), "his facing kept through the bar");
            Assert.That(Scenario.Turn(seen[2].Rotation, Scenario.Facing(BruteJustice, bait + new Vector2(0f, 2f))), Is.Zero.Within(0.01f),
                "turned to the pick for the cone");
            Assert.That(seen[3].Position, Is.EqualTo(seen[0].Position), "held to 15.8 by the cone's own lock");
            Assert.That(seen[4].Position, Is.Not.EqualTo(seen[0].Position), "then he walks after his tank");
        });
    }

    // M1 is put 2.5 y west of him, nearer than the main tank's 3 y, at 13.0 or at 13.1.
    [TestCase(13.0f, MeleeDpsA)]
    [TestCase(13.1f, MainTank)]
    public void ItGoesAtTheClosestAsItsBarEnds(float putAt, PartyRole picked)
    {
        PartyRole? pick = null;
        var watch = new Scenario.Watch();
        Vector2 stood = default;
        var run = TheStage.Run(MainTank, stopAt: 14f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(putAt)) Scenario.Put(p, MeleeDpsA, BruteJustice.X - 2.5f, BruteJustice.Y);
            if (p.Crossed(13.65f)) (pick, stood) = (Scenario.Seat(Stage.Fight(p).FlarethrowerPick), Stage.Flat(p.Member(picked)!.Position));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(pick, Is.EqualTo(picked));
        Assert.That(Scenario.Turn(watch.Sent("ability", P2ActionId.FlarethrowerCone).Single().Rotation, Scenario.Facing(BruteJustice, stood)), Is.Zero.Within(0.01f),
            "along it");
    }

    // The main tank, the pick, walks 3 y south at 13.3: he is turned to where it stands at 13.6, and the cone goes out
    // along that at 13.7.
    [Test]
    public void TheConeFollowsThePickToWhereItStandsAsItGoesOut()
    {
        var watch = new Scenario.Watch();
        Vector2 walkedTo = default;
        var turned = float.NaN;
        var run = TheStage.Run(MainTank, stopAt: 14f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(13.3f))
            {
                walkedTo = Stage.Flat(p.Member(MainTank)!.Position) + new Vector2(0f, 3f);
                Scenario.Put(p, MainTank, walkedTo.X, walkedTo.Y);
            }
            if (p.Crossed(13.65f)) turned = Stage.Fight(p).BruteJustice.Enemy!.Rotation;
        });

        Assert.That(run.Passed, run.ToString);
        var toIt = Scenario.Facing(BruteJustice, walkedTo);
        Assert.Multiple(() =>
        {
            Assert.That(Scenario.Turn(turned, toIt), Is.Zero.Within(0.01f), "turned to it ahead of the cone");
            Assert.That(Scenario.Turn(watch.Sent("ability", P2ActionId.FlarethrowerCone).Single().Rotation, toIt), Is.Zero.Within(0.01f), "the cone along it");
        });
    }

    // H1 is put 10 y from him 44 degrees off the cone's line at 13.65, and H2 46 degrees off the other way: H1 and the main
    // tank on its line carry Fire Resistance Down II, H2 does not, and nobody dies.
    [Test]
    public void TheConeLeavesFireResistanceDownOnWhomItCoversAndKillsNobody()
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MainTank, stopAt: 20.5f, probe: p =>
        {
            watch.See(p);
            if (!p.Crossed(13.65f)) return;
            var line = Bearing(BruteJustice, Stage.Flat(p.Member(MainTank)!.Position));
            var h1 = Stage.Off(BruteJustice, 10f, line - 44f);
            var h2 = Stage.Off(BruteJustice, 10f, line + 46f);
            Scenario.Put(p, RegenHealer, h1.X, h1.Y);
            Scenario.Put(p, ShieldHealer, h2.X, h2.Y);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var seat in new[] { MainTank, RegenHealer })
                Assert.That(watch.Gained(seat, P2StatusId.FireResistanceDownII), Is.EqualTo(new[] { (13.7f, 5.96f) })
                    .Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.1f), $"{seat}");
            Assert.That(watch.Gained(ShieldHealer, P2StatusId.FireResistanceDownII), Is.Empty);
        });
    }

    // The main tank walks past the rim at 13.5, after the pick: the cone goes at M1, the closest living then.
    [Test]
    public void APickThatHasDiedLeavesTheConeToTheClosestLiving()
    {
        var watch = new Scenario.Watch();
        Vector2 m1 = default;
        var run = TheStage.Run(MainTank, takeovers: new Takeover(13.5f, new Vector2(0f, -21f)), probe: p =>
        {
            watch.See(p);
            if (p.Crossed(13.6f)) m1 = Stage.Flat(p.Member(MeleeDpsA)!.Position);
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MainTank }), run.ToString);
        Assert.That(Scenario.Turn(watch.Sent("ability", P2ActionId.FlarethrowerCone).Single().Rotation, Scenario.Facing(BruteJustice, m1)), Is.Zero.Within(0.01f));
    }

    // M2 is put 7 y from the tornado at 14.0: the cone burnt it, so it tethers nobody and leaves at 14.94; or, with the
    // main tank baiting from 12.0 on his west side, the cone goes west and misses it, and it tethers M2 at its check of
    // 14.54 and drains it 0.3 s later.
    [TestCase(true)]
    [TestCase(false)]
    public void TheConeBurnsATornadoItReachesAndOneItMissesChecksOn(bool reaches)
    {
        var (frozenAt, goneAt) = (float.NaN, float.NaN);
        var run = TheStage.Run(MainTank, stopAt: 16f, takeovers: reaches ? [] : [new Takeover(12f, BruteJustice - new Vector2(3f, 0f))], probe: p =>
        {
            if (Stage.Fight(p).Tornadoes is not [.., var tornado]) return;
            if (p.Crossed(14f)) Scenario.Put(p, MeleeDpsB, tornado.Centre.X, tornado.Centre.Z + 7f);
            if (float.IsNaN(frozenAt) && tornado.Frozen) frozenAt = p.Time;
            if (float.IsNaN(goneAt) && tornado.Gone) goneAt = p.Time;
        });

        if (reaches)
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That((frozenAt, goneAt), Is.EqualTo((13.7f, 14.94f)).Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.05f));
        }
        else
        {
            TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsB, P2ActionId.Drainage, 14.84f, TeaP2Tornado.DrainedByATornado);
            Assert.That((frozenAt, goneAt), Is.EqualTo((float.NaN, float.NaN)), "it stands, unfrozen");
        }
    }

    private static float Bearing(Vector2 from, Vector2 to) => MathF.Atan2(to.X - from.X, from.Y - to.Y) * 180f / MathF.PI;
}
