using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// Flarethrower on the stage (TeaP2BjccStage): Brute Justice on (-2.75, -9.65), the main tank 3 y from him toward the
// tornado on B from 5.65, M1 5.11 y west of him. Its bar starts at 9.44 and ends at 13.04, when he picks the closest; the
// cone goes out at 13.70 and burns the tornado it reaches, which leaves at 14.94. One it misses floods the arena at 30.26.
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

    // The main tank walks past the rim at 13.5, after the pick: the cone goes at M1, the closest living then, west of him,
    // and so misses the tornado east of him, which is left standing. The run freezes 5 s after the main tank's death, long
    // before that tornado would flood the arena, 25.73 s after its wave.
    [Test]
    public void APickThatHasDiedLeavesTheConeToTheClosestLiving()
    {
        var watch = new Scenario.Watch();
        Vector2 m1 = default;
        (bool Frozen, bool Gone)? tornado = null;
        var run = TheStage.Run(MainTank, takeovers: new Takeover(13.5f, new Vector2(0f, -21f)), probe: p =>
        {
            watch.See(p);
            if (p.Crossed(13.6f)) m1 = Stage.Flat(p.Member(MeleeDpsA)!.Position);
            if (p.Crossed(15f) && Stage.Fight(p).Tornadoes is [.., var standing]) tornado = (standing.Frozen, standing.Gone);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaZone.WentPastTheRim))), Is.EqualTo(new[] { (MainTank, true) }), run.ToString);
            Assert.That(Scenario.Turn(watch.Sent("ability", P2ActionId.FlarethrowerCone).Single().Rotation, Scenario.Facing(BruteJustice, m1)), Is.Zero.Within(0.01f));
            Assert.That(tornado, Is.EqualTo((false, false)), "the tornado left standing at 15.0");
            Assert.That(watch.Sent("ability", P2ActionId.SevereContamination), Is.Empty);
        });
    }

    // M2 is put 7 y from the tornado at 14.0: the cone burnt it, so it tethers nobody and leaves at 14.94; or, with the
    // main tank baiting from 12.0 on his west side, the cone goes west and misses it, and, with nobody in its reach
    // before, it tethers M2 the frame it comes in and drains it 0.3 s later.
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
            TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsB, P2ActionId.Drainage, 14.35f, TeaP2Tornado.DrainedByATornado);
            Assert.That((frozenAt, goneAt), Is.EqualTo((float.NaN, float.NaN)), "it stands, unfrozen");
        }
    }

    // The main tank, the pick, is put at 12.5 3 y north-north-east of him, so that the tornado's centre stands a degree
    // inside or a degree past the cone's reach of its 4 y hitbox: 45 degrees and asin(4 / d) off the cone's axis, d its
    // distance from him, 59.9 degrees with d 15.6 y. Burnt, it leaves at 14.94 and nobody dies; missed, it checks on,
    // tethering nobody kept out of its reach, and floods the arena at 30.26, 25.73 s after the wave that raised it:
    // everyone dies, with Severe Contamination from it.
    [TestCase(-1f, true)]
    [TestCase(1f, false)]
    public void TheConeBurnsATornadoItsHitboxReachesAndOneItDoesNotFloodsTheArena(float pastTheReach, bool burnt)
    {
        var watch = new Scenario.Watch();
        var goneAt = float.NaN;
        var outOfItsReach = KeepsEveryoneOutOfTheTornadosReach();
        var run = TheStage.Run(MainTank, stopAt: burnt ? 18f : 32f, probe: p =>
        {
            watch.See(p);
            outOfItsReach(p);
            if (Stage.Fight(p).Tornadoes is not [.., var tornado]) return;
            if (p.Crossed(12.5f)) PutTheMainTankOffTheTornadosBearing(p, tornado, pastTheReach);
            if (float.IsNaN(goneAt) && tornado.Gone) goneAt = p.Time;
        });

        if (burnt)
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(goneAt, Is.EqualTo(14.94f).Within(0.05f));
            Assert.That(watch.Sent("ability", P2ActionId.SevereContamination), Is.Empty);
            return;
        }
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(goneAt, Is.NaN, "it stands");
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
            Assert.That(run.Deaths.Select(death => (death.Time, death.Cause.Contains(TeaP2BruteJusticeAndCruiseChaser.TheTornadoWasNotBurnt))), Is.All.EqualTo((TheFloodAt, true))
                .Using<(float, bool)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2));
            var flood = watch.Sent("ability", P2ActionId.SevereContamination).Single();
            Assert.That(flood.Actor, Is.EqualTo(watch.Spawned(TeaP1Constants.P1BNpcBaseId.LiquidRage).Single()), "from the tornado");
            Assert.That(flood.At, Is.EqualTo(TheFloodAt).Within(0.05f));
        });
    }

    // The same miss under godmode, played on to 32.0: the flood is heard once for each player.
    [Test]
    public void UnderGodmodeATornadoLeftStandingFloodsTheArenaOnce()
    {
        IReadOnlyList<string> chat = [];
        var watch = new Scenario.Watch();
        var outOfItsReach = KeepsEveryoneOutOfTheTornadosReach();
        var run = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, GodMode = true }.Run(MainTank, stopAt: 32f, probe: p =>
        {
            watch.See(p);
            outOfItsReach(p);
            chat = p.Chat.ToList();
            if (p.Crossed(12.5f) && Stage.Fight(p).Tornadoes is [.., var tornado]) PutTheMainTankOffTheTornadosBearing(p, tornado, 1f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(chat.Count(line => line.Contains(TeaP2BruteJusticeAndCruiseChaser.TheTornadoWasNotBurnt)), Is.EqualTo(8), () => string.Join(Environment.NewLine, chat));
        Assert.That(watch.Sent("ability", P2ActionId.SevereContamination), Has.Count.EqualTo(1));
    }

    // The second water's wave at 4.53, and its tornado's flood 25.73 s after it.
    private const float TheFloodAt = 4.53f + P2Duration.TornadoFloodsAfterItsWave;

    // The stage's third stacks at 20.5 send the third water's seats beside B, where a tornado left standing would tether
    // them: whoever they would put within its reach is put back where it stood just before, so nothing but the flood kills.
    // From 20.45, every frame, puts a seat the stage has put within a yalm of the standing tornado's reach back where it
    // last stood outside, in the frame the stage put it there, before the tornado, which tethers whoever comes in, can see
    // it.
    private static Action<ScenarioProbe> KeepsEveryoneOutOfTheTornadosReach()
    {
        var outside = new Dictionary<PartyRole, Vector2>();
        return p =>
        {
            if (p.Time < 20.45f || Stage.Fight(p).Tornadoes.LastOrDefault(each => !each.Gone) is not { } tornado) return;
            foreach (var seat in PerRole.All)
            {
                if (p.Member(seat) is not { } member || !member.IsAlive()) continue;
                var at = Stage.Flat(member.Position);
                if (Vector2.Distance(at, Stage.Flat(tornado.Centre)) >= P2Geometry.BotsKeepOutOfATornado + 1f) outside[seat] = at;
                else if (outside.TryGetValue(seat, out var spot)) Scenario.Put(p, seat, spot.X, spot.Y);
            }
        };
    }

    private static void PutTheMainTankOffTheTornadosBearing(ScenarioProbe p, TeaP2Tornado tornado, float pastTheReach)
    {
        var bruteJustice = Stage.Flat(Stage.Fight(p).BruteJustice.Position());
        var centre = Stage.Flat(tornado.Centre);
        var reach = 45f + MathF.Asin(P2Geometry.TornadoHitbox / Vector2.Distance(bruteJustice, centre)) * 180f / MathF.PI;
        var spot = Stage.Off(bruteJustice, 3f, Bearing(bruteJustice, centre) - reach - pastTheReach);
        Scenario.Put(p, MainTank, spot.X, spot.Y);
    }

    private static float Bearing(Vector2 from, Vector2 to) => MathF.Atan2(to.X - from.X, from.Y - to.Y) * 180f / MathF.PI;
}
