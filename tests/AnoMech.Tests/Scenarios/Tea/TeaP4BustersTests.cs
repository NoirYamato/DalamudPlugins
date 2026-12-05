using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// Ordained Capital Punishment and Ordained Punishment on a real Perfect Alexander, the piece without a scenario: he stands
// in the middle, targetable, on the main tank's seat from 0.5. The main tank stands on its set-1 spot and the off tank
// 2 y east of it, sharing; everyone else 22 y away, south. Bots press nothing unless a test says so.
public class TeaP4BustersTests
{
    private static readonly Vector2 MainTanksSpot = new(-0.2f, -10.3f);
    private static readonly Vector2 SharersSpot = new(1.8f, -10.3f);
    private static readonly Vector2 OffTanksUptimeSpot = new(8.2f, -1.2f);
    private static readonly Vector2 FarSouth = new(0f, 12f);

    // Each set's bar and Punishment's line on each part's clock, as alpha's set 1 and judgment's sets 2 and 3 have them,
    // in a run from the start (58.84, 208.8), a later start (2.0) and a start at 0: the rows the float32 check read.
    private static readonly object[] Sets =
    [
        new object[] { 58.84f, 54.63f, 61.83f }, new object[] { 0f, 54.63f, 61.83f }, new object[] { 2f, 54.63f, 61.83f },
        new object[] { 208.8f, 2f, 9.2f }, new object[] { 0f, 2f, 9.2f }, new object[] { 2f, 2f, 9.2f },
        new object[] { 208.8f, 47.8f, 55f }, new object[] { 0f, 47.8f, 55f }, new object[] { 2f, 47.8f, 55f },
    ];

    // The off tank steps back as the guides have it, 1.4 s after Punishment's line, so Punishment hits nobody else. Each of
    // the three hits goes round the main tank at its time, shared and judged once, Punishment's bar at the main tank
    // as hit 2 goes out, and the main tank takes Physical Vulnerability Up 1.16 s after it hits (0.3 s after the bar's end), for
    // 30 s.
    [TestCaseSource(nameof(Sets))]
    public void TheThreeHitsGoRoundHisTargetAtTheirTimesAndPunishmentLeavesItsTargetVulnerable(float start, float capitalAt, float punishmentAt)
    {
        float castAt = start + capitalAt, punishAt = start + punishmentAt, landsAt = punishAt + 5f + P4Duration.PunishmentVulnerabilityLands;
        var vulnerable = new List<bool>();
        var run = Busters(world =>
        {
            Place(world, SharersSpot);
            world.Events.Add(punishAt + 1.4f, () => TimelineRun.Place(world, OffTank, OffTanksUptimeSpot.X, OffTanksUptimeSpot.Y));
            foreach (var at in new[] { landsAt - 0.1f, landsAt + 0.1f, landsAt + P4Duration.PunishmentVulnerability - 0.1f, landsAt + P4Duration.PunishmentVulnerability + 0.1f })
                world.Events.Add(at, () => vulnerable.Add(world.Party.Get(MainTank)!.HasStatus(TeaPlaintIds.PhysicalVulnerabilityUp)));
        }, (fight, _) =>
        {
            fight.Busters.CapitalPunishment(castAt);
            fight.Busters.Punishment(punishAt);
        }, endsAt: landsAt + 1f + P4Duration.PunishmentVulnerability);

        Assert.That(run.Result.Passed, run.Result.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Result.Sent("cast", P4ActionId.CapitalPunishment).Select(sent => sent.Time), Is.EqualTo(new[] { castAt }).Within(TimelineRun.FrameLate));
            var hits = run.Result.Sent("ability", P4ActionId.CapitalPunishmentHit);
            Assert.That(hits.Select(sent => sent.Time), Is.EqualTo(new[] { castAt + 6.13f, castAt + 7.2f, castAt + 8.27f }).Within(TimelineRun.FrameLate),
                "3.13, 4.2 and 5.27 s after its ability, each once");
            Assert.That(hits.Select(sent => run.Seats[sent.Target]), Has.All.EqualTo(MainTank));
            var punishment = run.Result.Sent("cast", P4ActionId.Punishment).Single();
            Assert.That(punishment.Time, Is.EqualTo(punishAt).Within(TimelineRun.FrameLate));
            Assert.That(run.Seats[punishment.Target], Is.EqualTo(MainTank));
            Assert.That(vulnerable, Is.EqualTo(new[] { false, true, true, false }));
        });
    }

    // The off tank steps away just before hit 2: the main tank takes hits 2 and 3 alone and lives, each hit naming it
    // alone, and Punishment goes to it.
    [TestCaseSource(nameof(Sets))]
    public void ATankTakesAHitAloneAndLives(float start, float capitalAt, float punishmentAt)
    {
        float castAt = start + capitalAt, punishAt = start + punishmentAt;
        var run = Busters(world =>
        {
            Place(world, SharersSpot);
            world.Events.Add(castAt + 6.6f, () => TimelineRun.Place(world, OffTank, OffTanksUptimeSpot.X, OffTanksUptimeSpot.Y));
        }, (fight, _) =>
        {
            fight.Busters.CapitalPunishment(castAt);
            fight.Busters.Punishment(punishAt);
        }, endsAt: punishAt + 6f);

        Assert.That(run.Result.Passed, run.Result.ToString);
        var hits = run.Result.Sent("ability", P4ActionId.CapitalPunishmentHit);
        Assert.That(hits.Select(sent => sent.Hits.Select(hit => run.Seats[hit]).Order().ToArray()),
            Is.EqualTo(new[] { new[] { MainTank, OffTank }, [MainTank], [MainTank] }));
        Assert.That(run.Seats[run.Result.Sent("cast", P4ActionId.Punishment).Single().Target], Is.EqualTo(MainTank));
    }

    // He turns to M1, standing alone, after hit 1: hit 2 kills it, and Punishment, on the same moment, finds it dead and is
    // not cast, whichever of the two lines was added first. Hit 3, its target dead, shows nothing.
    [TestCaseSource(nameof(BothOrders))]
    public void ATargetHit2KillsIsNotCastAtWhicheverLineWasAddedFirst(float start, float capitalAt, float punishmentAt, bool punishmentFirst)
    {
        float castAt = start + capitalAt, punishAt = start + punishmentAt;
        var run = Busters(world => Place(world, SharersSpot), (fight, _) =>
        {
            if (punishmentFirst) fight.Busters.Punishment(punishAt);
            fight.Busters.CapitalPunishment(castAt);
            if (!punishmentFirst) fight.Busters.Punishment(punishAt);
            fight.World.Events.Add(castAt + 6.6f, () =>
            {
                TimelineRun.Place(fight.World, MeleeDpsA, -12f, 0f);
                fight.TakeTarget(MeleeDpsA);
            });
        }, endsAt: punishAt + 6f);

        Assert.That(run.Result.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(new[] { (MeleeDpsA, TeaP4Busters.NonTankInCapitalPunishment) }), run.Result.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Result.Deaths[0].Time, Is.EqualTo(castAt + 7.2f).Within(TimelineRun.FrameLate));
            Assert.That(run.Result.Sent("ability", P4ActionId.CapitalPunishmentHit), Has.Count.EqualTo(2), "hits 1 and 2, each once");
            Assert.That(run.Result.Sent("cast", P4ActionId.Punishment), Is.Empty);
        });
    }

    private static IEnumerable<object[]> BothOrders()
        => Sets.Cast<object[]>().SelectMany(set => new[] { set.Append(true).ToArray(), set.Append(false).ToArray() });

    // Punishment's line 2 ms before hit 2 is not the same moment: it is cast at M1, which hit 2 then kills.
    [Test]
    public void AHitDueMoreThanAMillisecondAfterPunishmentsLineIsLeftToItsOwn()
    {
        const float castAt = 112f;
        var run = Busters(world => Place(world, SharersSpot), (fight, _) =>
        {
            fight.Busters.CapitalPunishment(castAt);
            fight.Busters.Punishment(castAt + 7.2f - 0.002f);
            fight.World.Events.Add(castAt + 6.6f, () =>
            {
                TimelineRun.Place(fight.World, MeleeDpsA, -12f, 0f);
                fight.TakeTarget(MeleeDpsA);
            });
        }, endsAt: castAt + 13f);

        Assert.That(run.Result.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MeleeDpsA }), run.Result.ToString);
        Assert.That(run.Seats[run.Result.Sent("cast", P4ActionId.Punishment).Single().Target], Is.EqualTo(MeleeDpsA));
    }

    // The off tank Provokes him at castAt + 6.5, after hit 1: it takes hold 0.38 s later, and hits 2 and 3 go round the off
    // tank, which the main tank, 2 y away, still shares. Punishment goes to the off tank.
    [Test]
    public void AProvokeInsideTheSetMovesTheHitsStillToCome()
    {
        const float castAt = 112f;
        var run = Busters(world => Place(world, SharersSpot), (fight, presses) =>
        {
            fight.Busters.CapitalPunishment(castAt);
            fight.Busters.Punishment(castAt + 7.2f);
            fight.World.Events.Add(castAt + 6.5f, () => presses.Provoke(fight.World.Party.Get(OffTank)!, fight.Alexander.Enemy!));
            fight.World.Events.Add(castAt + 8.6f, () =>
                TimelineRun.Place(fight.World, MainTank, OffTanksUptimeSpot.X, OffTanksUptimeSpot.Y));
        }, endsAt: castAt + 13f);

        Assert.That(run.Result.Passed, run.Result.ToString);
        Assert.That(run.Result.Sent("ability", P4ActionId.CapitalPunishmentHit).Select(sent => run.Seats[sent.Target]),
            Is.EqualTo(new[] { MainTank, OffTank, OffTank }));
        Assert.That(run.Seats[run.Result.Sent("cast", P4ActionId.Punishment).Single().Target], Is.EqualTo(OffTank));
    }

    // M1 stands 3 y from the main tank as hit 1 goes out.
    [Test]
    public void ANonTankInAHitDies()
    {
        const float castAt = 2f;
        var run = Busters(world =>
        {
            Place(world, SharersSpot);
            world.Events.Add(1f, () => TimelineRun.Place(world, MeleeDpsA, MainTanksSpot.X, MainTanksSpot.Y + 3f));
        }, (fight, _) => fight.Busters.CapitalPunishment(castAt), endsAt: castAt + 9f);

        Assert.That(run.Result.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(new[] { (MeleeDpsA, TeaP4Busters.NonTankInCapitalPunishment) }), run.Result.ToString);
        Assert.That(run.Result.Deaths[0].Time, Is.EqualTo(castAt + 6.1f).Within(TimelineRun.FrameLate));
    }

    // The main tank already carries Physical Vulnerability Up from a Punishment before the part, H1 stands 4.5 y from it
    // and H2 5.5 y: the main tank and H1 die as the bar ends, H2 lives.
    [Test]
    public void PunishmentKillsAVulnerableTargetAndEveryoneElseWithin5y()
    {
        var run = Busters(world =>
        {
            Place(world, OffTanksUptimeSpot);
            world.Events.Add(1f, () =>
            {
                TimelineRun.Place(world, RegenHealer, MainTanksSpot.X + 4.5f, MainTanksSpot.Y);
                TimelineRun.Place(world, ShieldHealer, MainTanksSpot.X - 5.5f, MainTanksSpot.Y);
            });
        }, (fight, _) =>
        {
            fight.World.Events.Add(1f, () => fight.Busters.LeftFromPunishment(fight.World.Party.Get(MainTank)!, 20f));
            fight.Busters.Punishment(2f);
        }, endsAt: 8f);

        Assert.That(run.Result.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EquivalentTo(new[] { (MainTank, TeaP4Busters.PunishmentOnAVulnerableTarget), (RegenHealer, TeaP4Busters.InOrdainedPunishment) }),
            run.Result.ToString);
        Assert.That(run.Result.Deaths.Select(death => death.Time), Has.All.EqualTo(2f + 4.7f).Within(TimelineRun.FrameLate), "as its bar ends");
    }

    // Both tanks under Hallowed Ground, the off tank beside the main tank, which carries the debuff already: neither dies,
    // and the main tank takes a fresh 30 s of it in place of the 40 s it had left.
    [Test]
    public void AnInvulnerableTankIsSparedBothKillsAndStillTakesTheDebuff()
    {
        const float LandsAt = 2f + 5f + P4Duration.PunishmentVulnerabilityLands;
        var left = new List<bool>();
        var run = Busters(world =>
        {
            Place(world, SharersSpot);
            world.Events.Add(1f, () =>
            {
                foreach (var tank in new[] { MainTank, OffTank }) world.Party.Get(tank)!.AddStatus(P1StatusId.HallowedGround, 20f);
            });
            foreach (var at in new[] { LandsAt + P4Duration.PunishmentVulnerability - 0.1f, LandsAt + P4Duration.PunishmentVulnerability + 0.1f })
                world.Events.Add(at, () => left.Add(world.Party.Get(MainTank)!.HasStatus(TeaPlaintIds.PhysicalVulnerabilityUp)));
        }, (fight, _) =>
        {
            fight.World.Events.Add(1f, () => fight.Busters.LeftFromPunishment(fight.World.Party.Get(MainTank)!, P4Duration.PunishmentVulnerability + 10f));
            fight.Busters.Punishment(2f);
        }, endsAt: LandsAt + 1f + P4Duration.PunishmentVulnerability);

        Assert.That(run.Result.Passed, run.Result.ToString);
        Assert.That(left, Is.EqualTo(new[] { true, false }), "30 s from its landing");
    }

    // What a later start leaves of an earlier Punishment, here 1.9 s.
    [Test]
    public void WhatIsLeftFromAPunishmentRunsOutWhenItSays()
    {
        var carries = new List<bool>();
        var run = Busters(world =>
        {
            Place(world, OffTanksUptimeSpot);
            foreach (var at in new[] { 1.05f, 2.85f, 3.05f })
                world.Events.Add(at, () => carries.Add(world.Party.Get(MainTank)!.HasStatus(TeaPlaintIds.PhysicalVulnerabilityUp)));
        }, (fight, _) => fight.World.Events.Add(1f, () => fight.Busters.LeftFromPunishment(fight.World.Party.Get(MainTank)!, 1.9f)),
            endsAt: 4f);

        Assert.That(run.Result.Passed, run.Result.ToString);
        Assert.That(carries, Is.EqualTo(new[] { true, true, false }));
    }

    // -- The harness --

    private sealed record Run(TimelineRunResult Result, IReadOnlyDictionary<string, PartyRole> Seats);

    // The main tank on its spot, the off tank where the test says, everyone else far south, all from 0.1.
    private static void Place(SimWorld world, Vector2 offTank)
        => world.Events.Add(0.1f, () =>
        {
            foreach (var role in PerRole.All) TimelineRun.Place(world, role, FarSouth.X, FarSouth.Y);
            TimelineRun.Place(world, MainTank, MainTanksSpot.X, MainTanksSpot.Y);
            TimelineRun.Place(world, OffTank, offTank.X, offTank.Y);
        });

    private static Run Busters(Action<SimWorld> stage, Action<TeaP4PerfectAlexander, TeaPresses> schedule, float endsAt)
    {
        TeaP4PerfectAlexander? piece = null;
        TeaPresses? presses = null;
        Dictionary<string, PartyRole> seats = [];
        var run = TimelineRun.Execute(world =>
        {
            presses = new TeaPresses(world);
            var fight = piece = new TeaP4PerfectAlexander(world, presses);
            fight.Spawn(targetable: true);
            world.Events.Add(0.2f, () => seats = TimelineRun.Seats(world));
            world.Events.Add(0.5f, () => fight.TakeTarget(MainTank));
            stage(world);
            schedule(fight, presses);
            world.Events.Add(endsAt, () => { });
        }, new TimelineRunOptions { Phase = TeaZone.P4, Tick = () => piece?.Tick() });
        presses?.Dispose();
        return new Run(run, seats);
    }
}
