using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P1Fatebreaker;
using NUnit.Framework;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.P1Fatebreaker.FruP1Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The LPDU strat's spots, on the phase's clock from the pull: the party on the spread clock 6.5 to 15.5 y out for both
// Cyclonic Breaks (baits 14.79 and 56.87, then the follow-ups 2.05 s apart), 18 y out for the first Burn Mark (40.77),
// on the safe axis' ends for Utopian Sky (Blasting Zone 49.76, Sinbound 50.55), group one at (0, -12) and group two at
// (0, 12) for the west line (65.27) and Burnout (66.97), both 6.5 y toward the small halos, then 5.5 y off the north
// line and thrown 12 y beside the small halos (Blastburn 73.31, Brightfire 75.36) where Bound of Faith's stacks go off
// (79.32). Fall of Faith's first preys stand 5.6 y north and south of him, the next 7.3 y, and its hits come at 106.48,
// 109.58, 112.08 and 114.58. The towers go off at 146.2, the second Burn Mark at 146.81.
public class FruP1FatebreakerScenarioTests
{
    private static NegativeRun<FruP1FatebreakerScenario> Fatebreaker(PartyRole player, Action<FruP1FatebreakerStateOverrides>? tweak = null)
        => Negative<FruP1FatebreakerScenario>(player)
            .Overrides<FruP1FatebreakerStateOverrides>(o =>
            {
                o.FirstCyclonicBreak = FruP1Element.Lightning;
                o.UtopianSky = FruP1Element.Lightning;
                o.SafeAxis = FruP1Axis.NorthSouth;
                o.SecondCyclonicBreak = FruP1Element.Lightning;
                o.TurnOfTheHeavens = FruP1Element.Fire;
                o.SmallHalos = FruP1Side.East;
                o.BurntStrike = FruP1Element.Lightning;
                o.Towers = FruP1Side.East;
                o.BoundOfFaithPin = [MainTank, ShieldHealer];
                o.FallOfFaithPin = [RegenHealer, ShieldHealer, MainTank, OffTank];
                o.FallOfFaithElementsPin = [FruP1Element.Fire, FruP1Element.Fire, FruP1Element.Fire, FruP1Element.Fire];
                o.TowerCountsPin = [2, 2, 2];
                tweak?.Invoke(o);
            });

    [Test]
    public void StandingStillOnItsBaitAsTheFirstFollowUpGoesOffDies()
        => Fatebreaker(MainTank)
            .FreezeAt(14.85f)
            .ShouldKill(P1ActionId.CyclonicBreakFollowUp, MainTank);

    [Test]
    public void SteppingIntoAGapForTheSecondFollowUpDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(17.5f, to: FruLpduSpot(5.5f, 9.5f))
            .ShouldKill(P1ActionId.CyclonicBreakFollowUp, MeleeDpsA);

    [Test]
    public void ASupportLeftWithoutItsPartnerForSinsmokeDies()
        => Fatebreaker(PhysRangedDps, o => o.FirstCyclonicBreak = FruP1Element.Fire)
            .TeleportAt(15.0f, to: FruLpduSpot(4.5f, 15f))
            .ShouldKill(P1ActionId.SinsmokePairs, MainTank);

    [Test]
    public void StandingBesideTheMarkedTankAsBurnMarkGoesOffDies()
        => Fatebreaker(RegenHealer)
            .TeleportAt(39.5f, to: new(1.5f, -18f))
            .ShouldKill(P1ActionId.BurnMark, RegenHealer);

    [Test]
    public void StandingOnAnAxisWithARaisedSwordDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(45.0f, to: new(16f, 0f))
            .ShouldKill(P1ActionId.BlastingZone, MeleeDpsA);

    [Test]
    public void ALightPartyOneShortOfItsSinboundFireStackDies()
        => Fatebreaker(MainTank, o => o.UtopianSky = FruP1Element.Fire)
            .TeleportAt(45.0f, to: new(0f, 18.5f))
            .ShouldKillSomeone(P1ActionId.SinboundFireIII);

    [Test]
    public void StandingStillOnItsBaitAsTheImagesFirstFollowUpGoesOffDies()
        => Fatebreaker(OffTank)
            .FreezeAt(56.95f)
            .ShouldKill(P1ActionId.CyclonicBreakFollowUp, OffTank);

    [Test]
    public void StayingInTheMiddleForTheWestBurntStrikeDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(64.0f, to: new(0f, -3f))
            .ShouldKill(P1ActionId.BurntStrikeLightning, MeleeDpsA);

    [Test]
    public void StandingInBurnoutsWiderLineDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(65.6f, to: new(6.5f, -8f))
            .ShouldKill(P1ActionId.Burnout, MeleeDpsA);

    [Test]
    public void StandingAmongTheLargeHalosDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(74.5f, to: new(-12f, -5.5f))
            .ShouldKill(P1ActionId.BrightfireLarge, MeleeDpsA);

    [Test]
    public void ALightPartyOneShortOfItsBoundOfFaithStackDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(77.0f, to: new(12.5f, 5.5f))
            .ShouldKillSomeone(P1ActionId.SinsmokeBoundOfFaith);

    [Test]
    public void StandingOutsideAFireFallOfFaithsConeLeavesItsStackShort()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(104.0f, to: new(6f, -3f))
            .ShouldKillSomeone(P1ActionId.Sinblaze);

    [Test]
    public void TwoInOneLightningFallOfFaithsConeDie()
        => Fatebreaker(MeleeDpsB, o => o.FallOfFaithElementsPin = [FruP1Element.Lightning, FruP1Element.Lightning, FruP1Element.Lightning, FruP1Element.Lightning])
            .TeleportAt(104.0f, to: new(2.4f, -5.6f))
            .ShouldKillSomeone(P1ActionId.BowShock);

    [Test]
    public void LeavingItsTowerShortLetsItGoOff()
        => Fatebreaker(RegenHealer)
            .TeleportAt(140.0f, to: new(-11f, 0f))
            .ShouldKillSomeone(P1ActionId.TowerTwoLightning);

    [Test]
    public void AMainTankFarFromTheOffTankLetsTheSecondBurnMarkFindAnotherPlayer()
        => Fatebreaker(MainTank)
            .TeleportAt(145.5f, to: new(-6f, -16f))
            .ShouldKillSomeone(P1ActionId.BurnMark);

    [TestCase(FruP1Element.Fire, P1BNpcBaseId.HaloOfLevin)]
    [TestCase(FruP1Element.Lightning, P1BNpcBaseId.HaloOfFlame)]
    public void TheSmallHalosAreOfTheElementTurnOfTheHeavensIsNot(FruP1Element turn, uint smallHalo)
    {
        uint[]? halosEastToWest = null;
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, 3, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (FruP1FatebreakerStateOverrides)o;
                overrides.TurnOfTheHeavens = turn;
                overrides.SmallHalos = FruP1Side.East;
            },
            Probe = p =>
            {
                if (!p.Crossed(66f)) return;
                var halos = p.World.Children.OfType<SimEnemy>()
                    .Where(enemy => enemy.BNpcBaseId is P1BNpcBaseId.HaloOfFlame or P1BNpcBaseId.HaloOfLevin).ToList();
                halosEastToWest = halos.Where(halo => MathF.Abs(halo.Position.X) > 5f).OrderByDescending(halo => halo.Position.X)
                    .Select(halo => halo.BNpcBaseId).ToArray();
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(halosEastToWest, Is.Not.Null);
        Assert.That(halosEastToWest!.Take(3), Is.All.EqualTo(smallHalo));
        Assert.That(halosEastToWest!.Skip(3), Is.All.Not.EqualTo(smallHalo));
    }

    [Test]
    public void TheMainTankTakesTheFirstPowderMarkTrailAndTheOffTankTheSecond()
    {
        PartyRole? first = null;
        PartyRole? second = null;
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, 5, new ScenarioRunOptions
        {
            Probe = p =>
            {
                if (p.Crossed(30f)) first = Marked(p);
                if (p.Crossed(140f)) second = Marked(p);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(first, Is.EqualTo(MainTank));
        Assert.That(second, Is.EqualTo(OffTank));
    }

    // Utopian Sky's images come hidden in its fog: the player sees only the one beside them, and loses it on walking
    // away. The caster spreads east for Burn Mark, then goes to a safe end of the north-south axis. The client has each
    // image only some frames after its spawn, as in game, and drops a show sent to it before.
    private static readonly (int Min, int Max) SpawnFrames = (2, 6);

    [TestCase(MainTank, 0f, 0f)]
    [TestCase(CasterDps, 90f, 180f)]
    public void OnlyTheImageBesideThePlayerShows(PartyRole player, float atBurnMark, float atTheSafeEnd)
    {
        var shown = new Dictionary<float, float[]>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 49f,
            Overrides = o =>
            {
                var overrides = (FruP1FatebreakerStateOverrides)o;
                overrides.UtopianSky = FruP1Element.Lightning;
                overrides.SafeAxis = FruP1Axis.NorthSouth;
                ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = SpawnFrames;
            },
            Probe = p =>
            {
                foreach (var at in new[] { 35.45f, 40.0f, 48.0f })
                    if (p.Crossed(at)) shown[at] = ShownImageBearings(p.World);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(shown[35.45f], Is.Empty, "before they come");
            Assert.That(shown[40.0f], Is.EqualTo(new[] { atBurnMark }), "at Burn Mark");
            Assert.That(shown[48.0f], Has.Length.EqualTo(1), "at the safe end");
            Assert.That(shown[48.0f], Is.EqualTo(new[] { 0f }).Or.EqualTo(new[] { 180f }), "at the safe end");
            if (atBurnMark != 0f) Assert.That(shown[48.0f], Does.Not.Contain(atBurnMark), "the Burn Mark one, left behind");
        });
    }

    private static float[] ShownImageBearings(SimWorld world)
        => world.Children.OfType<SimEnemy>()
            .Where(e => e.BNpcBaseId == P1BNpcBaseId.FatebreakersImage && e.Proxy?.IsDrawObjectVisible == true)
            .Select(e => MathF.Round((MathF.Atan2(e.Position.X, -e.Position.Z) * 180f / MathF.PI + 360f) % 360f))
            .Order()
            .ToArray();

    // Utopian Sky's leap takes him out of sight; he comes back into it as he turns targetable for Burnished Glory.
    [Test]
    public void FatebreakerComesBackAsHeTurnsTargetable()
    {
        var rows = new List<Dictionary<string, string>>();
        string? boss = null;
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 82f,
            Probe = p =>
            {
                boss ??= p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == P1BNpcBaseId.Fatebreaker)?.EntityId.ToString("X8");
                if (p.Crossed(81.5f)) rows.AddRange(p.Fake.Timeline.Rows);
            },
        });
        Assert.That(run.Passed, run.ToString);
        var returns = rows.Where(r => r["kind"] == "ac" && r["id"] == "0x197" && r["actor"] == boss
                                      && r["p"].StartsWith($"0x{ActionTimelineId.WarpEnd:X}"))
            .Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture))
            .ToArray();
        Assert.That(returns, Has.Length.EqualTo(1));
        Assert.That(returns[0], Is.EqualTo(80.64f).Within(0.05f));
    }

    // The client plays a cone along its caster's facing, so each protean's helper turns to the player it is aimed at.
    [Test]
    public void EachCyclonicBreakProteanIsDrawnTowardItsPlayer()
    {
        var aims = new List<float>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), AimsOf(P1ActionId.CyclonicBreakProtean, aims, 57.4f));
        Assert.That(run.Passed, run.ToString);
        Assert.That(aims, Has.Count.EqualTo(16), "both Cyclonic Breaks' proteans");
        Assert.That(aims, Is.All.LessThan(0.05f));
    }

    // Lightning's three cones go from the prey's spot, each toward one of the three beside it.
    [Test]
    public void EachBowShockIsDrawnTowardItsPlayer()
    {
        var aims = new List<float>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), AimsOf(P1ActionId.BowShock, aims, 116f, o =>
        {
            var overrides = (FruP1FatebreakerStateOverrides)o;
            overrides.FallOfFaithElementsPin = [FruP1Element.Lightning, FruP1Element.Lightning, FruP1Element.Lightning, FruP1Element.Lightning];
        }));
        Assert.That(run.Passed, run.ToString);
        Assert.That(aims, Has.Count.EqualTo(12));
        Assert.That(aims, Is.All.LessThan(0.05f));
    }

    // Each ActionEffect of `actionId`, by how far its rotation is off the bearing from where it went off to the player it
    // names, taken as it goes out.
    private static ScenarioRunOptions AimsOf(uint actionId, List<float> aims, float stopAt, Action<object>? overrides = null)
    {
        var seen = 0;
        return new ScenarioRunOptions
        {
            StopAt = stopAt,
            Overrides = overrides,
            Probe = p =>
            {
                var rows = p.Fake.Timeline.Rows;
                for (; seen < rows.Count; seen++)
                {
                    var row = rows[seen];
                    if (row["kind"] != "ability" || row["id"] != actionId.ToString()) continue;
                    var member = p.World.Party.ActiveMembers().First(m => m.EntityId.ToString("X8") == row["target"]);
                    var to = p.World.Coordinates.ToGlobal(member.Position);
                    var bearing = MathF.Atan2(to.X - Number(row["x"]), to.Z - Number(row["z"]));
                    aims.Add(MathF.Abs(MathF.IEEERemainder(Number(row["rot"]) - bearing, MathF.Tau)));
                }
            },
        };
    }

    [Test]
    public void AHiddenHitLandsOnHisOwnFallOfFaithPreyJustBeforeHisFetters()
    {
        var rows = new List<Dictionary<string, string>>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 104.5f,
            Probe = p =>
            {
                if (p.Crossed(104f)) rows.AddRange(p.Fake.Timeline.Rows);
            },
        });
        Assert.That(run.Passed, run.ToString);
        var hits = rows.Where(r => r["kind"] == "ability" && r["id"] == $"{P1ActionId.FettersHit}").ToList();
        var fetters = rows.Where(r => r["kind"] == "ability" && r["id"] == $"{P1ActionId.FloatingFetters}" && Number(r["t"]) > 100f)
                          .MinBy(r => Number(r["t"]));
        Assert.That(hits, Has.Count.EqualTo(1));
        Assert.That(fetters, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(hits[0]["target"], Is.EqualTo(fetters!["target"]));
            Assert.That(Number(fetters["t"]) - Number(hits[0]["t"]), Is.EqualTo(0.07f).Within(0.02f));
        });
    }

    // Bound of Faith's two preys and then each of Fall of Faith's, from their fetters' hit until the fetters end.
    [Test]
    public void FloatingFettersLiftTheirPreyAndHoldItFreeToAct()
    {
        var held = new List<(PartyRole Seat, float From, float To)>();
        var since = new Dictionary<PartyRole, (float At, Vector3 Spot)>();
        var strayed = 0f;
        var heldFromActing = false;
        IReadOnlyList<PartyRole> preys = [];
        var lifts = new List<string>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 116f,
            Probe = p =>
            {
                preys = ((FruP1FatebreakerScenario)p.Game.ActiveScenario!).State!.FallOfFaith;
                foreach (var seat in PerRole.All)
                {
                    var member = p.World.Party.Get(seat)!;
                    heldFromActing |= member.ActionsLocked;
                    if (member.MovementLocked)
                    {
                        since.TryAdd(seat, (p.Time, member.Position));
                        strayed = MathF.Max(strayed, Vector3.Distance(since[seat].Spot, member.Position));
                    }
                    else if (since.Remove(seat, out var began)) held.Add((seat, began.At, p.Time));
                }
                Assert.That(Natives.PlayerInput.MovementHeld, Is.EqualTo(p.World.Party.Player!.MovementLocked));
                Assert.That(Natives.PlayerConditions.StatusAffliction, Is.False);
                if (p.Crossed(115.9f))
                    lifts.AddRange(p.Fake.Timeline.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{P1StatusId.FloatingFetters}").Select(r => r["detail"]));
            },
        });

        Assert.That(run.Passed, run.ToString);
        held = [.. held.OrderBy(hold => hold.From)];
        Assert.Multiple(() =>
        {
            Assert.That(held.Select(hold => hold.From), Is.EqualTo(new[] { 76.53f, 76.53f, 103.69f, 106.79f, 109.29f, 111.79f }).Within(0.05f));
            Assert.That(held.Select(hold => hold.To), Is.EqualTo(new[] { 79.93f, 79.93f, 107.09f, 110.19f, 112.69f, 115.19f }).Within(0.05f));
            Assert.That(held.Skip(2).Select(hold => hold.Seat), Is.EqualTo(preys));
            Assert.That(strayed, Is.LessThan(0.01f));
            Assert.That(heldFromActing, Is.False);
            Assert.That(lifts, Has.Count.EqualTo(6).And.All.Contains("200"));
        });
    }

    // Held, a bot drops the order to go.
    [Test]
    public void EveryoneIsBackOnTheClockOnceTheLastPreyIsLetGo()
    {
        var howFarOut = new List<float>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 119f,
            Probe = p => { if (p.Crossed(118.9f)) howFarOut.AddRange(PerRole.All.Select(seat => p.World.Party.Get(seat)!.Position.Length())); },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(howFarOut, Has.Count.EqualTo(8).And.All.EqualTo(6.5f).Within(0.5f));
    }

    [Test]
    public void APauseKeepsAFetteredPlayerHeldAndTheRunsEndLetsThemGo()
    {
        var held = new List<bool>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 17f,
            Overrides = o =>
            {
                var overrides = (FruP1FatebreakerStateOverrides)o;
                overrides.StartFrom = FruP1FatebreakerPart.FallOfFaith;
                overrides.FallOfFaithPin = [MainTank, OffTank, RegenHealer, ShieldHealer];
            },
            Probe = p =>
            {
                p.PauseFor(16.5f, 60);
                if (p.Time > 16.4f) held.Add(Natives.PlayerInput.MovementHeld);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(held, Has.Count.GreaterThan(60).And.All.True);
        Assert.That(Natives.PlayerInput.MovementHeld, Is.False);
    }

    // A frozen run counts nothing down, so the fetters would keep them there until a Retry.
    [Test]
    public void TheFreezeAfterADeathLetsAFetteredPlayerGo()
    {
        var held = new Dictionary<bool, bool>();
        ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            RunUntilStopped = true,
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                var overrides = (FruP1FatebreakerStateOverrides)o;
                overrides.StartFrom = FruP1FatebreakerPart.FallOfFaith;
                overrides.FallOfFaithPin = [MainTank, OffTank, RegenHealer, ShieldHealer];
            },
            Probe = p =>
            {
                if (p.Crossed(11.6f)) p.Member(CasterDps)!.Die(P1ActionId.Sinblaze);
                var frozen = p.World.Party.Player!.IsAlive() && p.Game.Status == SessionStatus.Frozen;
                held[frozen] = Natives.PlayerInput.MovementHeld;
                if (frozen) p.Stop();
            },
        });

        Assert.That(held, Is.EqualTo(new Dictionary<bool, bool> { [false] = true, [true] = false }));
    }

    // Counted from the fetters on the prey, which fall 0.73 s after the tether's bar.
    [Test]
    public void FallOfFaithsHitsLandWhileThePreyIsStillFettered([Values] FruP1Element element)
    {
        var rows = new List<Dictionary<string, string>>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 116f,
            Overrides = o => ((FruP1FatebreakerStateOverrides)o).FallOfFaithElementsPin = [element, element, element, element],
            Probe = p => { if (p.Crossed(115.9f)) rows.AddRange(p.Fake.Timeline.Rows); },
        });
        Assert.That(run.Passed, run.ToString);

        float[] fetters = [103.09f, 106.19f, 108.69f, 111.19f];
        Assert.That(TimesOf(P1ActionId.FloatingFetters), Is.EqualTo(fetters).Within(0.05f));
        if (element == FruP1Element.Fire)
            Assert.That(TimesOf(P1ActionId.Sinblaze), Is.EqualTo(fetters.Select(at => at + 3.39f)).Within(0.05f));
        else
            Assert.Multiple(() =>
            {
                Assert.That(TimesOf(P1ActionId.SinsmiteFallOfFaith), Is.EqualTo(fetters.Select(at => at + 3.39f)).Within(0.05f));
                Assert.That(TimesOf(P1ActionId.BowShock), Is.EqualTo(fetters.SelectMany(at => Enumerable.Repeat(at + 3.7f, 3))).Within(0.05f));
            });

        float[] TimesOf(uint action) => [.. rows.Where(r => r["kind"] == "ability" && r["id"] == $"{action}").Select(r => Number(r["t"])).Where(at => at > 100f)];
    }

    private static float Number(string value) => float.Parse(value, CultureInfo.InvariantCulture);

    // The images after the fog bar their casts as they come: the middle one's Cyclonic Break, Turn of the Heavens' and
    // the two Burnt Strikes', each blade lit with its element. The client has an image only some frames after its spawn.
    [Test]
    public void TheImagesBarsReachTheClient()
    {
        var bars = new Dictionary<uint, float>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 64.5f,
            Overrides = o =>
            {
                var overrides = (FruP1FatebreakerStateOverrides)o;
                overrides.SecondCyclonicBreak = FruP1Element.Fire;
                overrides.TurnOfTheHeavens = FruP1Element.Lightning;
                ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = SpawnFrames;
            },
            Probe = p =>
            {
                if (!p.Crossed(64f)) return;
                foreach (var row in p.Fake.Timeline.Rows.Where(r => r["kind"] == "cast"))
                    bars.TryAdd(uint.Parse(row["id"], CultureInfo.InvariantCulture), Number(row["t"]));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(bars, Does.ContainKey(P1ActionId.ImageCyclonicBreakFire));
            Assert.That(bars, Does.ContainKey(P1ActionId.TurnOfTheHeavensLightning));
            Assert.That(bars, Does.ContainKey(P1ActionId.BurntStrikeLightning));
            Assert.That(bars, Does.ContainKey(P1ActionId.BurntStrikeFire));
        });
    }

    private static PartyRole? Marked(ScenarioProbe p) =>
        PerRole.All.Cast<PartyRole?>().FirstOrDefault(seat => p.Member(seat!.Value)?.HasStatus(P1StatusId.PowderMarkTrail) == true);

    private static System.Numerics.Vector2 FruLpduSpot(float eighths, float ring) => AnoMech.Scenarios.Fru.FruLpdu.Direction(eighths) * ring;
}
