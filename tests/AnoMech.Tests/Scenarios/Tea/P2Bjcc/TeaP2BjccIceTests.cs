using System.Numerics;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Fight = AnoMech.Scenarios.Tea.TeaP2BruteJusticeAndCruiseChaser;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The ice and the tornado it freezes, on the stage (TeaP2BjccStage), from a start at Missile Command, where the tornado
// stands on D: the ice marker at 8.08, the Ice Missile at 13.2 round its tank, the small puddle from 14.0 and the grown
// one from 18.0, each holding whoever stays in it 2 s; the small one freezing a tornado whose centre stands within 10 y
// of where the ice landed, checked at 15.5, the grown one one within 14 y, at 19.45, the tornado leaving 1.0 s after its
// gaol, and one left standing flooding the arena at 23.43, 25.73 s after the wave that raised it, in a run that plays on
// into the Verdict part. The tornado checks for a player to tether from 2.39 until frozen, 0.76 s after each tether and,
// with nobody in its reach, as a seat comes in.
public class TeaP2BjccIceTests
{
    private static readonly Stage TheStage = TeaP2BjccMissileCommandTests.TheStage;

    // -- The marker and the Ice Missile --

    [TestCase(MainTank)]
    [TestCase(OffTank)]
    public void TheIceMarkerGoesOnTheTankTheStateRolled(PartyRole tank)
    {
        var watch = new Scenario.Watch();
        PartyRole? iceTank = null;
        var run = new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, IceOn = tank }.Run(MainTank, stopAt: 8.5f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(8.2f)) iceTank = Scenario.Seat(Stage.Fight(p).IceTank);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(iceTank, Is.EqualTo(tank));
        Assert.That(watch.ActorControls(watch.ActorOf(tank), 0x22).Where(marker => marker.At > 1f), Is.EqualTo(new[] { (8.08f, $"0x{P2LockonId.IceMissile:X}") })
            .Using<(float, string)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2));
    }

    // The main tank, the player, stands 3 y north of its drop from 10.0: the missile lands round where it stands at 13.2.
    [Test]
    public void TheIceMissileLandsRoundTheIceTankWhereItStandsAsItLands()
    {
        var watch = new Scenario.Watch();
        var north = new Vector2(0f, -3f);
        Vector2 drop = default;
        Vector3? landed = null;
        var run = TheStage.Run(MainTank, stopAt: 13.5f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(10f))
            {
                drop = Stage.IceDrop(p, MainTank);
                Scenario.Put(p, MainTank, drop.X + north.X, drop.Y + north.Y);
            }
            if (p.Crossed(13.25f)) landed = Stage.Fight(p).Ice.LandedOn;
        }, takeovers: new Takeover(9.9f, null));

        Assert.That(run.Passed, run.ToString);
        var missile = watch.Sent("ability", P2ActionId.EarthMissileIce).Single();
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(Stage.Flat(landed!.Value), drop + north), Is.LessThan(0.05f), $"landed on {landed}");
            Assert.That(Vector2.Distance(missile.Position, drop + north), Is.LessThan(0.05f), "from a helper on the tank");
            Assert.That(missile.Hits, Is.EqualTo(new[] { MainTank }));
        });
    }

    // The off tank, the player, stands the given distance west of the main tank's drop from 13.0.
    [TestCase(5.9f, true)]
    [TestCase(6.1f, false)]
    public void TheIceMissileKillsWhoeverElseStandsWithinSixYalmsOfItsTank(float fromIt, bool kills)
    {
        var run = TheStage.Run(OffTank, stopAt: 15f, probe: p =>
        {
            if (!p.Crossed(13f)) return;
            var drop = Stage.IceDrop(p, MainTank);
            Scenario.Put(p, OffTank, drop.X - fromIt, drop.Y);
        }, takeovers: new Takeover(12.9f, null));

        if (kills)
        {
            TeaP1LimitCutScenarioTests.AssertFirstDeath(run, OffTank, P2ActionId.EarthMissileIce, 14.2f, TeaP2Actions.CaughtInTheIceMissile);
            Assert.That(run.Deaths, Has.Count.EqualTo(1), "the ice tank lives");
        }
        else Assert.That(run.Passed, run.ToString);
    }

    // -- The puddles --

    [Test]
    public void TheSmallPuddleSettlesOnTheMissilesSpotAndGrowsOnItsCentre()
    {
        var seen = new List<(bool Small, bool Grown, float Radius, int Obstacles)>();
        Vector2 drop = default;
        Vector3? landed = null;
        var run = TheStage.Run(MainTank, probe: p =>
        {
            var ice = Stage.Fight(p).Ice;
            if (p.Crossed(8.3f)) drop = Stage.IceDrop(p, MainTank);
            if (p.Crossed(13.3f)) landed = ice.LandedOn;
            foreach (var at in new[] { 13.95f, 14.05f, 17.95f, 18.05f, 20.9f, 21.0f })
                if (p.Crossed(at))
                    seen.Add((ice.SmallStands, ice.GrownStands, ice.Radius, p.World.Obstacles.All.OfType<CircleObstacle>().Count(obstacle => Vector2.Distance(obstacle.Center, drop) < 0.05f)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(Stage.Flat(landed!.Value), drop), Is.LessThan(0.05f), "where the main tank stood on its drop");
            Assert.That(seen, Is.EqualTo(new[]
            {
                (false, false, 0f, 0), (true, false, 6f, 1), (true, false, 6f, 1), (true, true, 10f, 2), (true, true, 10f, 2), (false, true, 10f, 1),
            }));
        });
    }

    // The off tank, the player, follows the stage through both mines to 15.0 or 18.5, then steps into the ice where it
    // landed, or the given distance east of that, at `inAt`, and out at `outAt`, if at all: the small puddle holds it within
    // 6 y, before the growth, and the grown one within 10 y.
    [TestCase(15f, 0f, null, 17.0f)]
    [TestCase(15f, 0f, 16.9f, null)]
    [TestCase(15f, 5.9f, null, 17.0f)]
    [TestCase(15f, 6.1f, 17.5f, null)]
    [TestCase(18.5f, 8f, null, 20.5f)]
    [TestCase(18.5f, 8f, 20.4f, null)]
    [TestCase(18.5f, 9.9f, null, 20.5f)]
    [TestCase(18.5f, 10.1f, 20.6f, null)]
    public void WhoeverStaysInTheIceTwoSecondsDies(float inAt, float fromItsCentre, float? outAt, float? diesAt)
    {
        var stage = new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, HumanUntil = inAt };
        var run = stage.Run(OffTank, stopAt: 21.5f, probe: p =>
        {
            var landed = Stage.Fight(p).Ice.LandedOn is { } at ? Stage.Flat(at) : Vector2.Zero;
            if (p.Crossed(inAt)) Scenario.Put(p, OffTank, landed.X + fromItsCentre, landed.Y);
            if (outAt is { } leaves && p.Crossed(leaves)) Scenario.Put(p, OffTank, Stage.OffTanksPassSpot.X, Stage.OffTanksPassSpot.Y);
        });

        if (diesAt is { } dies) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, OffTank, P2ActionId.EarthMissileIce, dies, TeaP2Ice.StoodInTheIce);
        else Assert.That(run.Passed, run.ToString);
    }

    // As above, under Holmgang from a tenth before it steps in: the small puddle and the grown one both spare it.
    [TestCase(15f, 0f, 17.5f)]
    [TestCase(18.5f, 8f, 20.6f)]
    public void TheIceSparesATankUnderItsInvulnerability(float inAt, float fromItsCentre, float outAt)
    {
        var stage = new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, HumanUntil = inAt };
        var run = stage.Run(OffTank, stopAt: 21.5f, probe: p =>
        {
            var landed = Stage.Fight(p).Ice.LandedOn is { } at ? Stage.Flat(at) : Vector2.Zero;
            if (p.Crossed(inAt - 0.1f)) p.Member(OffTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
            if (p.Crossed(inAt)) Scenario.Put(p, OffTank, landed.X + fromItsCentre, landed.Y);
            if (p.Crossed(outAt)) Scenario.Put(p, OffTank, Stage.OffTanksPassSpot.X, Stage.OffTanksPassSpot.Y);
        });

        Assert.That(run.Passed, run.ToString);
    }

    // With the Verdict part pinned on the grown ice leaves at 23.8; with it unplayed it still stands at 24.5, and the off
    // tank, the player, stands in it from 23.0 to 25.5 unharmed: the timeline ended at 22.9.
    [TestCase(true)]
    [TestCase(false)]
    public void TheGrownIceLeavesOnlyInARunThatPlaysTheVerdictPart(bool verdictPlayed)
    {
        var grown = new List<bool>();
        var stage = new Stage { First = TeaP2BjccPart.MissileCommand, Last = verdictPlayed ? TeaP2BjccPart.Verdict : TeaP2BjccPart.MissileCommand };
        var run = stage.Run(OffTank, stopAt: 25.5f, runOn: true, probe: p =>
        {
            if (!verdictPlayed && p.Crossed(23f))
            {
                var landed = Stage.Flat(Stage.Fight(p).Ice.LandedOn!.Value);
                Scenario.Put(p, OffTank, landed.X + 8f, landed.Y);
            }
            foreach (var at in new[] { 23.75f, 23.85f, 24.5f })
                if (p.Crossed(at)) grown.Add(Stage.Fight(p).Ice.GrownStands);
        }, takeovers: verdictPlayed ? [] : [new Takeover(22.95f, null)]);

        Assert.That(run.Passed, run.ToString);
        Assert.That(grown, verdictPlayed ? Is.EqualTo(new[] { true, false, false }) : Is.EqualTo(new[] { true, true, true }));
    }

    // -- The freeze --
    // The main tank, the player, drops the ice the given distance from the tornado, on the strat's bearing, and walks to
    // (8, -14) as the ice lands.

    [Test]
    public void IceThatLandsWithinTenYalmsOfTheTornadoFreezesItAsTheSmallPuddleSettles()
    {
        var freeze = Freeze(9.9f, probe: p =>
        {
            if (p.Crossed(15.9f)) Scenario.Put(p, MeleeDpsA, Stage.D.X + 7f, Stage.D.Y);
        });

        Assert.That(freeze.Run.Passed, freeze.Run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(freeze.GaolAt, Is.EqualTo(15.5f).Within(0.05f));
            Assert.That(Vector2.Distance(freeze.GaolOn, Stage.D), Is.LessThan(0.05f), "on the tornado's centre");
            Assert.That(freeze.FrozenAt, Is.EqualTo(15.5f).Within(0.05f));
            Assert.That(freeze.GoneAt, Is.EqualTo(16.5f).Within(0.05f));
            Assert.That(freeze.TetheredAfter, Is.Empty, "frozen, it tethers M1 7 y from it from 15.9 no more");
        });
    }

    // Past the small puddle's reach the tornado checks on until the grown puddle freezes it at 19.45: with nobody in its
    // reach, it tethers M1 the frame M1 comes in, 7 y from it at 17.0.
    [TestCase(10.1f)]
    [TestCase(13.9f)]
    public void IceThatLandsFartherFreezesItOnlyAsItGrows(float fromTheTornado)
    {
        var aside = Stage.Off(Stage.D, 7f, 200f);
        var freeze = Freeze(fromTheTornado, probe: p =>
        {
            if (p.Crossed(17f)) Scenario.Put(p, MeleeDpsA, aside.X, aside.Y);
        });

        Assert.That(freeze.Run.Failure, Is.Null, freeze.Run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(freeze.GaolAt, Is.EqualTo(19.45f).Within(0.05f));
            Assert.That(freeze.FrozenAt, Is.EqualTo(19.45f).Within(0.05f));
            Assert.That(freeze.GoneAt, Is.EqualTo(20.45f).Within(0.05f));
            Assert.That(freeze.TetheredAfter, Is.EqualTo(new[] { (17.03f, MeleeDpsA) }).Using<(float, PartyRole)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2));
            Assert.That(freeze.Run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Tornado.DrainedByATornado))), Is.EqualTo(new[] { (MeleeDpsA, true) }), freeze.Run.ToString);
        });
    }

    // A run on into the Verdict part, the tornado on D having risen 1.3 s before the part, a second after its wave.
    [Test]
    public void ATornadoTheIceDoesNotReachFloodsTheArenaTwentyFiveSecondsAfterItsWave()
    {
        var watch = new Scenario.Watch();
        var freeze = Freeze(14.1f, probe: watch.See, stage: OnIntoTheVerdict);
        const float floodAt = -2.3f + P2Duration.TornadoFloodsAfterItsWave;

        var run = freeze.Run;
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(freeze.GaolAt, Is.NaN, "no gaol");
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(floodAt).Within(0.05f));
            Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contain(Fight.TheTornadoWasNotFrozen));
            var flood = watch.Sent("ability", P2ActionId.SevereContamination).Single();
            Assert.That(flood.Actor, Is.EqualTo(watch.Spawned(TeaP1Constants.P1BNpcBaseId.LiquidRage).Single()), "from the tornado");
            Assert.That(flood.At, Is.EqualTo(floodAt).Within(0.05f));
        });
    }

    // The same pinned to end with the part, which it does before the flood: nothing kills, and the tornado still stands.
    [Test]
    public void ARunPinnedToMissileCommandEndsBeforeATornadoLeftStandingFloods()
    {
        var watch = new Scenario.Watch();
        var freeze = Freeze(14.1f, probe: watch.See);

        Assert.That(freeze.Run.Passed, freeze.Run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(freeze.GaolAt, Is.NaN, "no gaol");
            Assert.That(freeze.GoneAt, Is.NaN, "it stands");
            Assert.That(watch.Sent("ability", P2ActionId.SevereContamination), Is.Empty);
        });
    }

    private static readonly Stage OnIntoTheVerdict = new() { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.Verdict };

    // The off tank, the ice tank, falls past the rim at 12.0; nothing of the ice comes, and the run freezes at 17.0 with
    // nobody else dead.
    [Test]
    public void AnIceTankDeadBeforeTheMissileLeavesNoIce()
    {
        var watch = new Scenario.Watch();
        (bool Ice, bool Small, bool Gaol) at15p6 = default;
        var run = new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, IceOn = OffTank }
            .Run(OffTank, takeovers: new Takeover(12f, new Vector2(0f, 20.5f)), probe: p =>
            {
                watch.See(p);
                var fight = Stage.Fight(p);
                if (p.Crossed(15.6f)) at15p6 = (fight.Ice.LandedOn is not null, fight.Ice.SmallStands, fight.Gaol.Enemy is not null);
            });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaZone.WentPastTheRim))), Is.EqualTo(new[] { (OffTank, true) }), run.ToString);
            Assert.That(run.Elapsed, Is.EqualTo(17f).Within(0.1f), "frozen 5 s after the death");
            Assert.That(watch.Sent("ability", P2ActionId.EarthMissileIce), Is.Empty);
            Assert.That(at15p6, Is.EqualTo((false, false, false)));
        });
    }

    // -- Its checks from a start here --

    // M1 stands 6.5 y south of it from 1.0, and M2 the given distance farther south.
    [TestCase(6.4f, true)]
    [TestCase(6.6f, false)]
    public void ItTethersTheNearestWithinItsReachFromItsWavesFourPointSixNineAndDrainsEveryoneNearIt(float m2FromM1, bool m2Dies)
    {
        PartyRole? at2p0 = null, at2p45 = null;
        var run = TheStage.Run(MainTank, stopAt: 4f, probe: p =>
        {
            if (p.Crossed(1f))
            {
                Scenario.Put(p, MeleeDpsA, Stage.D.X, 6.5f);
                Scenario.Put(p, MeleeDpsB, Stage.D.X, 6.5f + m2FromM1);
            }
            if (p.Crossed(2f)) at2p0 = Scenario.Seat(Stage.Fight(p).Tornadoes[0].Tethered);
            if (p.Crossed(2.45f)) at2p45 = Scenario.Seat(Stage.Fight(p).Tornadoes[0].Tethered);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That((at2p0, at2p45), Is.EqualTo(((PartyRole?)null, (PartyRole?)MeleeDpsA)), "none before its first check, at 2.39");
            var expected = m2Dies ? new[] { MeleeDpsA, MeleeDpsB } : [MeleeDpsA];
            Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(expected), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(2.69f).Within(0.05f));
        });
    }

    // M1 stands 6 y south of it and M2 6.4 y north from 1.0: M1 is tethered at 2.39, and once it has died M2 at 3.15.
    [Test]
    public void OfTwoWithinItsReachTheNearerIsTetheredAndTheOtherAtTheNextCheck()
    {
        var run = TheStage.Run(MainTank, stopAt: 4f, probe: p =>
        {
            if (!p.Crossed(1f)) return;
            Scenario.Put(p, MeleeDpsA, Stage.D.X, 6f);
            Scenario.Put(p, MeleeDpsB, Stage.D.X, -6.4f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.Time)), Is.EqualTo(new[] { (MeleeDpsA, 2.69f), (MeleeDpsB, 3.45f) })
            .Using<(PartyRole, float)>((a, b) => a.Item1 == b.Item1 && MathF.Abs(a.Item2 - b.Item2) < 0.05f), run.ToString);
    }

    // M1 stands 7.2 y south of it from 1.0 to 6.0.
    [Test]
    public void ASeatJustPastItsReachIsNeverTethered()
    {
        var tethered = false;
        var run = TheStage.Run(MainTank, stopAt: 6f, probe: p =>
        {
            if (p.Crossed(1f)) Scenario.Put(p, MeleeDpsA, Stage.D.X, 7.2f);
            tethered |= p.Time > 1f && Stage.Fight(p).Tornadoes[0].Tethered is not null;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(tethered, Is.False);
    }

    // -- Support --

    private sealed record Frozen(ScenarioRun Run, float GaolAt, Vector2 GaolOn, float FrozenAt, float GoneAt, IReadOnlyList<(float At, PartyRole Seat)> TetheredAfter);

    // The main tank, the player, on its drop `fromTheTornado` from it from 8.25, on the strat's bearing, walking to (8, -14)
    // at 13.3, clear of either puddle; the gaol's standing, the tornado's freeze and leaving, and whom it tethers from 15.0.
    private static Frozen Freeze(float fromTheTornado, Action<ScenarioProbe>? probe = null, Stage? stage = null)
    {
        float gaolAt = float.NaN, frozenAt = float.NaN, goneAt = float.NaN;
        var gaolOn = Vector2.Zero;
        var tethered = new List<(float, PartyRole)>();
        var run = (stage ?? TheStage).Run(MainTank, probe: p =>
        {
            var fight = Stage.Fight(p);
            probe?.Invoke(p);
            if (fight.Tornadoes.FirstOrDefault() is not { } tornado) return;
            if (p.Crossed(8.25f))
            {
                var drop = Stage.Off(Stage.D, fromTheTornado, 22f);
                Scenario.Put(p, MainTank, drop.X, drop.Y);
            }
            if (p.Crossed(13.3f)) Scenario.Put(p, MainTank, 8f, -14f);
            if (float.IsNaN(gaolAt) && fight.Gaol.StandsOn is { } on) (gaolAt, gaolOn) = (p.Time, Stage.Flat(on));
            if (float.IsNaN(frozenAt) && tornado.Frozen) frozenAt = p.Time;
            if (float.IsNaN(goneAt) && tornado.Gone) goneAt = p.Time;
            if (p.Time > 15f && Scenario.Seat(tornado.Tethered) is { } seat && (tethered.Count == 0 || tethered[^1].Item2 != seat)) tethered.Add((p.Time, seat));
        }, takeovers: new Takeover(8.2f, null));
        return new Frozen(run, gaolAt, gaolOn, frozenAt, goneAt, tethered);
    }
}
