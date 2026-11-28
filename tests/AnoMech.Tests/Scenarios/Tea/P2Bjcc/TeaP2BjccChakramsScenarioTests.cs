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

// The Chakrams part as a whole, played with no strat (TeaP2BjccStage, whose header has the timeline): the arrival, each
// cast at its time, the bosses' holds, and the end of a run of the part alone, after which nothing decides.
public class TeaP2BjccChakramsScenarioTests
{
    internal static readonly Stage TheStage = new() { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams };

    [Test]
    public void EveryoneWhereTheFightAsksSurvivesAndTheRunEndsASecondAfterThePartsLastLine()
    {
        var run = TheStage.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(56.4f, 56.7f), "the timeline ends at 55.5, and the run reports a second after");
    }

    // As the part begins each seat is told its clock spot and its duties in it, once each, and nothing of a later part.
    [TestCase(MainTank, "Your clock spot: north, 4 y from the centre", "Your Brute Justice:")]
    [TestCase(OffTank, "Your clock spot: south, 4 y from the centre", "Your Cruise Chaser:")]
    [TestCase(ShieldHealer, "Your clock spot: east, 4 y from the centre", "Stand still for the pass: R2 comes to you")]
    [TestCase(PhysRangedDps, "Your clock spot: south-west, 4 y from the centre", "Your first pass: after Photon walk onto the off tank")]
    public void ThePartsLinesComeAsItBegins(PartyRole seat, string clockSpot, string duties)
    {
        IReadOnlyList<string> chat = [];
        var run = TheStage.Run(seat, stopAt: 0.6f, probe: p => chat = p.Chat.ToList());

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(chat.Count(line => line.Contains(clockSpot)), Is.EqualTo(1), () => string.Join(Environment.NewLine, chat));
            Assert.That(chat.Count(line => line.Contains(duties)), Is.EqualTo(1), () => string.Join(Environment.NewLine, chat));
            Assert.That(chat.Where(line => line.Contains("Super Jump")), Is.Empty, "no later part's line");
        });
    }

    // R1's line as the part begins tells it to leave the north wall for the south wall as its lightning goes off only in a
    // run that plays on into Missile Command, which it baits there, and Missile Command's own lines wait for that part.
    [TestCase(true)]
    [TestCase(false)]
    public void R1IsToldAsThePartBeginsToLeaveForTheSouthWallAsItsLightningGoesOffOnlyWhenMissileCommandFollows(bool missileCommandFollows)
    {
        var stage = missileCommandFollows ? new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.MissileCommand } : TheStage;
        IReadOnlyList<string> chat = [];
        var run = stage.Run(PhysRangedDps, stopAt: 0.6f, probe: p => chat = p.Chat.ToList());

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(chat.Count(line => line.Contains("once it has gone off leave the north wall at once for the south wall")), Is.EqualTo(missileCommandFollows ? 1 : 0),
                () => string.Join(Environment.NewLine, chat));
            Assert.That(chat.Where(line => line.Contains("Missile Command:")), Is.Empty, "no line of Missile Command's yet");
        });
    }

    // Pinned from the Chakrams part to Super Jump, Super Jump's lines come as that part begins, at 138.5 on the run's clock,
    // and not before.
    [Test]
    public void ALaterPartsLinesComeAsThatPartBegins()
    {
        var stage = new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.SuperJump };
        var superJumpStarts = stage.C(TeaP2BjccPart.SuperJump, 0f);
        const string itsDuties = "Your Super Jump: cross to the east wall, alone";
        var (before, after) = (-1, -1);
        var run = stage.Run(PhysRangedDps, stopAt: superJumpStarts + 0.2f, probe: p =>
        {
            if (p.Crossed(superJumpStarts - 0.05f)) before = p.Chat.Count(line => line.Contains(itsDuties));
            if (p.Crossed(superJumpStarts + 0.05f)) after = p.Chat.Count(line => line.Contains(itsDuties));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(superJumpStarts, Is.EqualTo(138.5f).Within(0.001f));
            Assert.That((before, after), Is.EqualTo((0, 1)), "Super Jump's lines just before and just after it begins");
        });
    }

    // With the chakrams north and south, H2's spot at the edge is posted as they appear, at 24.1, and not before.
    [Test]
    public void ThePlayersSpotAtTheEdgeIsPostedAsTheChakramsAppear()
    {
        IReadOnlyList<string> before = [], after = [];
        var run = TheStage.Run(ShieldHealer, stopAt: 24.4f, probe: p =>
        {
            if (p.Crossed(24.05f)) before = p.Chat.ToList();
            if (p.Crossed(24.2f)) after = p.Chat.ToList();
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(before, Has.None.Contains("Chakrams north and south"));
        Assert.That(after.Except(before), Has.One.Contains("Chakrams north and south: your spot is at the edge, east, past 2."));
    }

    [Test]
    public void EachCastComesAtItsTimeFromItsCasterWithItsBar()
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MainTank, probe: watch.See);

        Assert.That(run.Passed, run.ToString);
        var bruteJustice = watch.Spawned(P2BNpcBaseId.BruteJustice).Single();
        var cruiseChaser = watch.Spawned(P2BNpcBaseId.CruiseChaser).Single();
        var chakrams = watch.Spawned(P2BNpcBaseId.SteamChakram);
        var helpers = watch.Spawned(P2BNpcBaseId.Helper);
        Assert.Multiple(() =>
        {
            AssertBars(watch.Bars(P2ActionId.Whirlwind), [(10.2f, cruiseChaser, 3.7f)]);
            AssertBars(watch.Bars(P2ActionId.JudgmentNisi), [(13.2f, bruteJustice, 3.7f)]);
            AssertBars(watch.Bars(P2ActionId.LinkUp), [(20.3f, bruteJustice, 2.7f)]);
            AssertBars(watch.Bars(P2ActionId.EyeOfTheChakram), chakrams.Select(chakram => (26.2f, chakram, 5.7f)).ToArray());
            AssertBars(watch.Bars(P2ActionId.OpticalSight), [(29.3f, cruiseChaser, 1.7f)]);
            Assert.That(watch.Bars(P2ActionId.HawkBlaster).Select(bar => (bar.At, bar.Bar)), Is.EqualTo(Enumerable.Repeat((31.5f, 4.7f), 8))
                .Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.01f));
            Assert.That(watch.Bars(P2ActionId.HawkBlaster).Select(bar => bar.Actor), Is.All.AnyOf(helpers.ToArray()), "the blasters from helpers");
            AssertBars(watch.Bars(P2ActionId.Photon), [(35.4f, cruiseChaser, 2.7f)]);
            AssertBars(watch.Bars(P2ActionId.SpinCrusher), [(45.6f, cruiseChaser, 2.7f)]);
            AssertAbilities(watch, P2ActionId.JKick, [(2.0f, bruteJustice)]);
            AssertAbilities(watch, P2ActionId.CrashingWave, [53.2f]);
            AssertAbilities(watch, P2ActionId.CrashingThunder, [53.2f]);
            Assert.That(watch.Sent("ability", P2ActionId.PhotonHit).Select(hit => hit.At), Is.EqualTo(Enumerable.Repeat(38.76f, 8)).Within(0.05f));
            foreach (var harmless in new[] { P2ActionId.JKick, P2ActionId.Whirlwind })
                Assert.That(watch.Sent("ability", harmless).Single().Hits, Is.EquivalentTo(PerRole.All), $"{harmless} hits everyone, and kills nobody");
            Assert.That(watch.Sent("ability", P2ActionId.PhotonHit).Select(hit => hit.Hits.Single()), Is.EquivalentTo(PerRole.All), "a Photon hit on each, harmless");
            AssertShownUnder(watch, watch.Sent("cast", P2ActionId.HawkBlaster), P2BNpcNameId.CruiseChaser, cruiseChaser, 8, "the blasters");
            AssertShownUnder(watch, watch.Sent("ability", P2ActionId.PhotonHit), P2BNpcNameId.CruiseChaser, cruiseChaser, 8, "Photon's hits");
            AssertShownUnder(watch, watch.Sent("ability", P2ActionId.CrashingWave, P2ActionId.CrashingThunder), P2BNpcNameId.BruteJustice, bruteJustice, 2, "the stacks");
        });
    }

    // Each of `casts` from a pooled helper shown under `nameId` and linked to `boss`, as the client names whose it is.
    internal static void AssertShownUnder(Scenario.Watch watch, IReadOnlyList<Scenario.Sent> casts, uint nameId, string boss, int count, string what)
    {
        Assert.That(casts, Has.Count.EqualTo(count), what);
        Assert.That(casts.Select(cast => watch.ShownFor(cast.Actor, cast.At)), Is.All.EqualTo((nameId, Scenario.Watch.EntityId(boss))), $"{what}, under {boss}'s name");
    }

    private static void AssertBars(IReadOnlyList<(float At, string Actor, float Bar)> bars, (float At, string Actor, float Bar)[] expected)
        => Assert.That(bars, Is.EquivalentTo(expected).Using<(float At, string Actor, float Bar), (float At, string Actor, float Bar)>(
            (a, b) => MathF.Abs(a.At - b.At) < 0.05f && a.Actor == b.Actor && MathF.Abs(a.Bar - b.Bar) < 0.01f));

    private static void AssertAbilities(Scenario.Watch watch, uint actionId, (float At, string Actor)[] expected)
        => Assert.That(watch.Sent("ability", actionId).Select(sent => (sent.At, sent.Actor)), Is.EqualTo(expected)
            .Using<(float At, string Actor), (float At, string Actor)>((a, b) => MathF.Abs(a.At - b.At) < 0.05f && a.Actor == b.Actor), $"{actionId}");

    private static void AssertAbilities(Scenario.Watch watch, uint actionId, float[] expected)
        => Assert.That(watch.Sent("ability", actionId).Select(sent => sent.At), Is.EqualTo(expected).Within(0.05f), $"{actionId}");

    // -- The arrival --

    [Test]
    public void BothArriveUnseenUntilJKickAndTakeTheirTanksAsTheyTurnTargetable()
    {
        var watch = new Scenario.Watch();
        var seen = new List<(bool Hidden, bool Targetable, bool Listed, PartyRole? Target)>();
        Vector3 bruteJustice = default, cruiseChaser = default;
        float bruteJusticeMovedAt = float.NaN, cruiseChaserMovedAt = float.NaN;
        var run = TheStage.Run(MainTank, stopAt: 6.2f, probe: p =>
        {
            watch.See(p);
            var fight = Stage.Fight(p);
            foreach (var at in new[] { 1.9f, 5.05f })
                if (p.Crossed(at))
                    seen.AddRange(new[] { fight.BruteJustice, fight.CruiseChaser }.Select(boss => (
                        boss.Enemy!.SpawnConfig.Visibility == SpawnVisibility.HiddenUntilShown, boss.Enemy.Targetable, boss.Enemy.InEnemyList,
                        Scenario.Seat(boss.Target))));
            if (p.Crossed(4.9f)) (bruteJustice, cruiseChaser) = (fight.BruteJustice.Position(), fight.CruiseChaser.Position());
            if (p.Time < 4.9f) return;
            if (float.IsNaN(bruteJusticeMovedAt) && fight.BruteJustice.Position() != bruteJustice) bruteJusticeMovedAt = p.Time;
            if (float.IsNaN(cruiseChaserMovedAt) && fight.CruiseChaser.Position() != cruiseChaser) cruiseChaserMovedAt = p.Time;
        });

        Assert.That(run.Passed, run.ToString);
        var bruteJusticeActor = watch.Spawned(P2BNpcBaseId.BruteJustice).Single();
        var cruiseChaserActor = watch.Spawned(P2BNpcBaseId.CruiseChaser).Single();
        Assert.Multiple(() =>
        {
            Assert.That(seen, Is.EqualTo(new (bool, bool, bool, PartyRole?)[]
            {
                (true, false, false, null), (true, false, false, null), (true, true, true, MainTank), (true, true, true, OffTank),
            }));
            Assert.That(watch.ActorControls(cruiseChaserActor, 0x197), Is.EqualTo(new[] { (1.95f, $"0x{ActionTimelineId.WarpEnd:X}") })
                .Using<(float, string)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2), "Cruise Chaser warps in");
            Assert.That(watch.ActorControls(bruteJusticeActor, 0x197), Is.Empty, "Brute Justice plays no warp: J Kick shows him");
            Assert.That(watch.MapEffects().Where(effect => effect.At > 0.5f), Is.EqualTo(new[] { (2.0f, P2MapEffect.JKickSlot, P2MapEffect.JKick) })
                .Using<(float, byte, uint)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2 && a.Item3 == b.Item3), "with J Kick");
            Assert.That(watch.EnemyListed(bruteJusticeActor), Is.InRange(5.0f, 6.0f), "Brute Justice on the enemy list");
            Assert.That(watch.EnemyListed(cruiseChaserActor), Is.InRange(5.0f, 6.0f), "Cruise Chaser on the enemy list");
            Assert.That(cruiseChaserMovedAt, Is.InRange(5.0f, 5.1f), "Cruise Chaser walks after the off tank once he takes it");
            Assert.That(bruteJusticeMovedAt, Is.InRange(5.1f, 5.2f), "Brute Justice only once J Kick's hold has ended");
        });
    }

    // -- The holds --
    // In godmode, the tank the human: each boss's tank steps 10 y off once his bar has started, and again after its
    // release.

    [Test]
    public void BruteJusticeStandsStillThroughHisBarsAndTheirHoldsAndThenWalksAfterHisTank()
    {
        var seen = new List<(float At, Vector3 Position, float Rotation)>();
        var run = new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, GodMode = true }.Run(MainTank, stopAt: 26f, probe: p =>
        {
            var boss = Stage.Fight(p).BruteJustice;
            foreach (var at in new[] { 13.3f, 19.2f, 19.5f, 20.4f, 25.3f, 25.6f })
                if (p.Crossed(at)) seen.Add((at, boss.Position(), boss.Enemy!.Rotation));
        }, takeovers: [new Takeover(13.25f, new Vector2(0f, -14f)), new Takeover(20.35f, new Vector2(-12f, 8f))]);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen[1].Position, Is.EqualTo(seen[0].Position), "through Judgment Nisi and 2.1 s after it");
            Assert.That(Scenario.Turn(seen[1].Rotation, seen[0].Rotation), Is.Zero.Within(0.001f));
            Assert.That(seen[2].Position, Is.Not.EqualTo(seen[1].Position), "then he walks");
            Assert.That(seen[4].Position, Is.EqualTo(seen[3].Position), "through Link-up and 2.1 s after it");
            Assert.That(Scenario.Turn(seen[4].Rotation, seen[3].Rotation), Is.Zero.Within(0.001f));
            Assert.That(seen[5].Position, Is.Not.EqualTo(seen[4].Position), "then he walks");
        });
    }

    [Test]
    public void CruiseChaserStandsStillThroughHisBarsAndTheirHoldsAndThenWalksAfterHisTank()
    {
        var seen = new List<(float At, Vector3 Position, float Rotation)>();
        var run = new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, GodMode = true }.Run(OffTank, stopAt: 52f, probe: p =>
        {
            var boss = Stage.Fight(p).CruiseChaser;
            foreach (var at in new[] { 10.3f, 17.2f, 17.5f, 29.4f, 41.4f, 41.7f, 45.7f, 51.6f, 51.9f })
                if (p.Crossed(at)) seen.Add((at, boss.Position(), boss.Enemy!.Rotation));
        }, takeovers: [new Takeover(10.25f, new Vector2(-12f, 10f)), new Takeover(29.35f, new Vector2(12f, 10f)), new Takeover(45.65f, new Vector2(-12f, -8f))]);

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen[1].Position, Is.EqualTo(seen[0].Position), "through Whirlwind and 3.1 s after it");
            Assert.That(Scenario.Turn(seen[1].Rotation, seen[0].Rotation), Is.Zero.Within(0.001f));
            Assert.That(seen[2].Position, Is.Not.EqualTo(seen[1].Position), "then he walks");
            Assert.That(seen[4].Position, Is.EqualTo(seen[3].Position), "from Optical Sight through Photon and 3.1 s after it");
            Assert.That(Scenario.Turn(seen[4].Rotation, seen[3].Rotation), Is.Zero.Within(0.001f));
            Assert.That(seen[5].Position, Is.Not.EqualTo(seen[4].Position), "then he walks");
            Assert.That(seen[7].Position, Is.EqualTo(seen[6].Position), "through Spin Crusher and 3.1 s after it");
            Assert.That(Scenario.Turn(seen[7].Rotation, seen[6].Rotation), Is.Zero.Within(0.001f));
            Assert.That(seen[8].Position, Is.Not.EqualTo(seen[7].Position), "then he walks");
        });
    }

    // -- The end --

    // Played on past its end, the stage's seats left where they are: M1 is put on the tornado at 56.0, and R2, which
    // carries the water from 53.87, past the rim at 60.0. A death freezes the run's clock 5 s on, so the run is stopped
    // 6 s after it. Its first check would have come at 57.89 and every 0.76 s after: a tether is looked for every frame.
    [Test]
    public void NothingDecidesOnceTheTimelineHasEnded()
    {
        var tethered = false;
        var framesOn = 0;
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MainTank, stopAt: 80f, runOn: true, probe: p =>
        {
            watch.See(p);
            var fight = Stage.Fight(p);
            if (p.Crossed(56f)) Scenario.Put(p, MeleeDpsA, fight.Tornadoes[0].Centre.X, fight.Tornadoes[0].Centre.Z);
            tethered |= fight.Tornadoes.Any(tornado => tornado.Tethered is not null);
            if (p.Crossed(60f)) Scenario.Put(p, CasterDps, -21f, 0f);
            if (p.Time >= 60f && ++framesOn >= 360) p.Stop();
        });

        var punishings = watch.Sent("ability", P2ActionId.PunishingWave, P2ActionId.PunishingThunder).Count;
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => (death.Role, death.Time)), Is.EqualTo(new[] { (CasterDps, 60f) })
                .Using<(PartyRole, float)>((a, b) => a.Item1 == b.Item1 && MathF.Abs(a.Item2 - b.Item2) < 0.1f), run.ToString);
            Assert.That(run.Deaths[0].Cause, Does.Contain(TeaZone.WentPastTheRim));
            Assert.That(tethered, Is.False, "the tornado tethers nobody");
            Assert.That(punishings, Is.Zero, "the water's carrier sets off nothing");
        });
    }

    // M1 stands on the tornado from 56.0 to 80.0, and R2, the water's carrier, stands half a yalm from it from 60.0, each
    // carrying its first-pass copy, of two colours.
    [Test]
    public void UnderGodmodeNothingIsReportedOnceTheTimelineHasEnded()
    {
        IReadOnlyList<string> chat = [];
        var countAtTheEnd = -1;
        var run = new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, GodMode = true }.Run(MainTank, stopAt: 80f, runOn: true, probe: p =>
        {
            if (p.Crossed(56f)) Scenario.Put(p, MeleeDpsA, -13.8f, 0f);
            if (p.Crossed(60f)) Scenario.Put(p, CasterDps, -13.3f, 0f);
            if (p.Crossed(55.5f)) countAtTheEnd = p.Chat.Count(line => line.Contains(" died: "));
            chat = p.Chat.ToList();
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(countAtTheEnd, Is.Zero);
        Assert.That(chat.Count(line => line.Contains(" died: ")), Is.Zero, () => string.Join(Environment.NewLine, chat));
    }

    [Test]
    public void GoingPastTheRimKills()
    {
        var run = TheStage.Run(MeleeDpsA, takeovers: new Takeover(8f, new Vector2(0f, 20.5f)));

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, SimCharacterDeathExtensions.Environment, 8f, TeaZone.WentPastTheRim);
    }
}
