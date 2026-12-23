using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The Beta part as a whole, played with no strat (TeaP4PerfectAlexanderStage, whose header has the timeline), from a
// start at Beta unless said: everyone is put where the fight asks, and a test moves one seat into one mistake. By the
// stage's default deal MT and OT hold Restraining Order (light and dark long), H1 and H2 House Arrest (light and dark
// short), M1 the Shared Sentence, M2 nothing, R1 is the light beacon and R2 the dark one; the spread; the
// north-north-west clone stays and the east-north-east one casts Radiant Sacrament. M2, OT and R2 bait the J Jumps from
// the west, south and east walls.
public class TeaP4PerfectAlexanderBetaTests
{
    private static readonly Stage AtBeta = new() { First = Beta, Last = Beta };
    private static readonly Stage Stacks = new() { First = Beta, Last = Beta, BetaOpticalSight = TeaP4OpticalSightKind.Stack };

    private const float Ordain = 50.19f;
    private const float PushStarts = 51.19f;
    private const float PushEnds = 55.19f;
    private const float DarkStruck = 54.91f;
    private const float FuturesOff = 57.21f;
    private const float PlaintsJudged = 57.30f;
    private const float JJumpsLand = 58.29f;
    private const float Reprobation = 64.41f;
    private const float RadiantSacrament = 69.31f;
    private const float TheTimelineEnds = 75.0f;
    private const float WhileEveryoneStandsAfterTheMarch = 56.0f;
    private const float WhileEveryoneStandsForReprobation = 59.0f;

    private static float PlaintsDeathsShow => PlaintsJudged + TeaPlaintRules.DeathShowsAfter;
    private const float JJumpDeathsShow = JJumpsLand + P4Duration.JJumpDeathShowsAfter;

    // -- Nobody dead --

    [Test]
    public void AStartAtBetaPlaysThePartWithNobodyDeadSaysNothingAndEndsASecondAfterItsLastLine()
    {
        IReadOnlyList<string> chat = [];
        var run = AtBeta.Run(MainTank, probe: p => chat = p.Chat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(TheTimelineEnds + 0.9f, TheTimelineEnds + 1.1f), "a second after the part's end");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }

    [Test]
    public void ARunFromAlphaPlaysBetaOnFromIt()
    {
        var run = new Stage { First = Alpha, Last = Beta }.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(74.96f + TheTimelineEnds + 0.9f, 74.96f + TheTimelineEnds + 1.1f));
    }

    // Every jumper of both north clones casts Radiant Sacrament on either Optical Sight, each case on its own dealing
    // from its own seat.
    [Test]
    public void EveryRadiantSideEachNorthCloneAndEitherOpticalSightLoseNobody(
        [Values(337.5f, 22.5f)] float northClone, [Range(0, 2)] int jumper, [Values] TeaP4OpticalSightKind kind)
    {
        var rotation = (jumper * 2 + (kind == TeaP4OpticalSightKind.Stack ? 1 : 0) + (northClone == 22.5f ? 3 : 0)) % 8;
        var stage = new Stage
        {
            First = Beta, Last = Beta, BetaDealing = Stage.AlphaRotation(rotation), BetaOpticalSight = kind, NorthClone = northClone,
            RadiantJumper = TeaP4Clones.Jumpers(northClone)[jumper],
        };

        var run = stage.Run((PartyRole)rotation);

        Assert.That(run.Passed, run.ToString);
    }

    // -- The casts and the actors --

    [TestCase(TeaP4OpticalSightKind.Spread, 337.5f, 67.5f)]
    [TestCase(TeaP4OpticalSightKind.Stack, 22.5f, 337.5f)]
    public void EachCastComesAtItsTimeFromItsCaster(TeaP4OpticalSightKind kind, float northClone, float radiantJumper)
    {
        var stage = new Stage { First = Beta, Last = Beta, BetaOpticalSight = kind, NorthClone = northClone, RadiantJumper = radiantJumper };
        var watch = new Scenario.Watch();
        var clones = new Dictionary<float, string>();
        var run = stage.Run(MeleeDpsA, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(1f))
                foreach (var bearing in P4Geometry.AlphaCloneBearings)
                    if (Stage.Fight(p).Clones.On(bearing) is { } clone) clones[bearing] = Actor(clone);
        });

        Assert.That(run.Passed, run.ToString);
        var alexander = watch.Spawned(P4ActorId.PerfectAlexanderBase).First();
        var helpers = watch.Spawned(TeaReplayData.DutyInitData.HelperPool.BNpcBaseId).ToArray();
        var roles = stage.BetaRoles;
        Assert.Multiple(() =>
        {
            Assert.That(clones.Keys, Is.EquivalentTo(P4Geometry.AlphaCloneBearings), "the four clones stand hidden from the start");
            AssertBars(watch.Bars(P4ActionId.FateProjectionBeta), [(2.0f, alexander, 4.7f)], "Fate Projection beta");
            AssertBars(watch.Bars(P4ActionId.FateCalibrationBeta), [(10.13f, alexander, 34.7f)], "Fate Calibration beta");

            var surety = watch.Sent("ability", TeaPlaintIds.Surety);
            Assert.That(surety.Select(sent => sent.At), Is.All.EqualTo(PlaintsJudged).Within(0.05f));
            Assert.That(surety.Select(sent => sent.Hits.OrderBy(seat => seat).ToArray()),
                Is.EquivalentTo(new[] { new[] { MainTank, OffTank }, new[] { RegenHealer, ShieldHealer }.OrderBy(seat => seat).ToArray() }),
                "one Surety a pair, on both its members");
            var solidarity = watch.Sent("ability", TeaPlaintIds.Solidarity).Single();
            Assert.That(solidarity.At, Is.EqualTo(PlaintsJudged).Within(0.05f));
            Assert.That(solidarity.Hits, Does.Contain(stage.BetaSeat(TeaP4BetaRole.LightSharedSentence)), "Solidarity at its holder");
            Assert.That(surety.Append(solidarity).Select(sent => sent.Actor), Is.All.AnyOf(helpers), "from helpers");

            var jumps = watch.Sent("ability", P4ActionId.JJump);
            Assert.That(jumps.Select(jump => jump.At), Is.All.EqualTo(JJumpsLand).Within(0.05f));
            Assert.That(jumps.Select(jump => jump.Actor), Is.EquivalentTo(TeaP4Clones.Jumpers(northClone).Select(bearing => clones[bearing])),
                "one from each clone but the north one");

            var visual = watch.Sent("ability", kind == TeaP4OpticalSightKind.Spread ? P4ActionId.BetaOpticalSightSpread : P4ActionId.BetaOpticalSightStack);
            Assert.That(visual.Select(sent => (sent.At, sent.Actor)), Is.EqualTo(new[] { (62.31f, clones[northClone]) }).Using<(float, string)>(TimeAndActor),
                "Optical Sight's visual from the north clone");

            var reprobations = watch.Sent("ability", P4ActionId.IndividualReprobation, P4ActionId.CollectiveReprobation);
            Assert.That(reprobations.Select(sent => sent.At), Is.All.EqualTo(Reprobation).Within(0.05f));
            if (kind == TeaP4OpticalSightKind.Spread)
                Assert.That(reprobations.Select(sent => sent.ActionId).ToList(), Has.Count.EqualTo(8).And.All.EqualTo(P4ActionId.IndividualReprobation), "a spread on everyone");
            else
                Assert.That(reprobations.Select(sent => sent.ActionId).ToList(), Has.Count.EqualTo(2).And.All.EqualTo(P4ActionId.CollectiveReprobation), "a stack on each beacon");

            Assert.That(watch.Sent("ability", P4ActionId.RadiantSacrament).Select(sent => (sent.At, sent.Actor)),
                Is.EqualTo(new[] { (RadiantSacrament, clones[radiantJumper]) }).Using<(float, string)>(TimeAndActor), "Radiant Sacrament from its jumper");
            Assert.That(roles.Values, Is.EquivalentTo(Enum.GetValues<TeaP4BetaRole>()));
        });
    }

    // The arena's slots 1, 4 and 5 and his model state 4 through the Calibration, and back.
    [Test]
    public void TheArenaAndHisModelTakeTheCalibrationsLookAndGiveItBack()
    {
        var watch = new Scenario.Watch();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = AtBeta.Run(MainTank, stopAt: 49f, runOn: true, probe: p =>
        {
            watch.See(p);
            rows = p.Fake.Timeline.Rows;
        });

        Assert.That(run.Passed, run.ToString);
        var effects = watch.MapEffects().Where(effect => effect.At > 1f).ToList();
        var expected = P4MapEffect.Calibrating.Select(effect => (At: 8.08f, effect.Slot, Flags: effect.State))
            .Concat(P4MapEffect.AfterACalibration.Select(effect => (At: 46.25f, effect.Slot, Flags: effect.State)));
        Assert.That(effects, Is.EqualTo(expected).Using<(float At, byte Slot, uint Flags)>(
            (a, b) => MathF.Abs(a.At - b.At) < 0.05f && a.Slot == b.Slot && a.Flags == b.Flags));
        var alexander = watch.Spawned(P4ActorId.PerfectAlexanderBase).First();
        var states = rows.Where(row => row["kind"] is "ac" or "ac_self" && row["actor"] == alexander && row["id"] == "0x3F").ToList();
        Assert.That(states.Select(row => row["p"].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(argument => Convert.ToUInt32(argument, 16)).FirstOrDefault()), Is.EqualTo(new uint[] { P4ModelState.Calibrating, P4ModelState.Standing }));
        Assert.That(states.Select(row => Float(row["t"])), Is.EqualTo(new[] { 8.12f, 46.29f }).Within(0.05f));
    }

    // The projections spawn on their players and walk to where their futures play out by 20 s, the beacons staying there
    // until they step in at 32.25; the clones show at 8.17, stand on their shown
    // landings from 25.27, back on alpha's bearings from 45.13, warp out and in again, and stand on their landings after
    // the jumps, the north one still on its bearing.
    [Test]
    public void TheProjectionsAndClonesStandWhereAndWhenTheFightPutsThem()
    {
        var stage = AtBeta;
        var watch = new Scenario.Watch();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var projections = new Dictionary<PartyRole, (string Actor, List<Vector2> At)>();
        var clones = new Dictionary<float, (string Actor, Dictionary<float, Vector2> At)>();
        var looks = new[] { 20f, 30f, 44f, 50f, 60f, 72f };
        var run = stage.Run(MainTank, probe: p =>
        {
            watch.See(p);
            rows = p.Fake.Timeline.Rows;
            foreach (var at in new[] { 9f, 20f, 30f, 32.5f })
                if (p.Crossed(at))
                    foreach (var seat in PerRole.All)
                        if (Stage.Fight(p).Projections.ProjectionOf(seat) is { } projection)
                        {
                            if (!projections.ContainsKey(seat)) projections[seat] = (Actor(projection), []);
                            projections[seat].At.Add(Stage.Flat(projection.Position));
                        }
            foreach (var at in looks)
                if (p.Crossed(at))
                    foreach (var bearing in P4Geometry.AlphaCloneBearings)
                        if (Stage.Fight(p).Clones.On(bearing) is { } clone)
                        {
                            if (!clones.ContainsKey(bearing)) clones[bearing] = (Actor(clone), []);
                            clones[bearing].At[at] = Stage.Flat(clone.Position);
                        }
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(projections.Keys, Is.EquivalentTo(PerRole.All));
            var mirror = P4Geometry.BetaMirror(stage.NorthClone);
            foreach (var (seat, (_, at)) in projections)
            {
                var role = stage.BetaRoles[seat];
                var future = P4Geometry.BetaRoleSpot(role) is var spot ? spot with { X = spot.X * mirror } : default;
                Assert.That(at, Has.Count.EqualTo(4), $"{seat}'s projection there throughout");
                Assert.That(at[0], Is.EqualTo(Stage.UptimeLayout[seat]).Using<Vector2>(Near(0.05f)), $"{seat}'s projection on its player");
                Assert.That(at[1], Is.EqualTo(future).Using<Vector2>(Near(0.05f)), $"{seat}'s projection where its future plays out");
                if (role is not (TeaP4BetaRole.LightBeacon or TeaP4BetaRole.DarkBeacon)) continue;
                Assert.That(at[2], Is.EqualTo(future).Using<Vector2>(Near(0.05f)), $"{seat}'s projection, a beacon, still there");
                Assert.That(at[3].Length(), Is.LessThan(at[2].Length() - 1f), $"{seat}'s projection, a beacon, stepping in");
            }
            foreach (var bearing in P4Geometry.AlphaCloneBearings)
            {
                var (actor, at) = clones[bearing];
                var onBearing = Flat(TeaConstants.Geometry.OnCompass(bearing, P4Geometry.CloneRadius));
                var jumper = bearing != stage.NorthClone;
                var shown = jumper ? Flat(TeaConstants.Geometry.OnCompass(bearing + 180f, P4Geometry.ShownJJumpLandsOut)) : onBearing;
                Assert.That(at.Keys, Is.EqualTo(looks));
                Assert.That(at[20f], Is.EqualTo(onBearing).Using<Vector2>(Near(0.05f)), $"{bearing} on its bearing");
                Assert.That(at[30f], Is.EqualTo(shown).Using<Vector2>(Near(0.05f)), $"{bearing} on its shown landing");
                Assert.That(at[44f], Is.EqualTo(shown).Using<Vector2>(Near(0.05f)), $"{bearing} still there as it warps out");
                Assert.That(at[50f], Is.EqualTo(onBearing).Using<Vector2>(Near(0.05f)), $"{bearing} back on its bearing");
                Assert.That(at[60f], Is.EqualTo(at[72f]).Using<Vector2>(Near(0.05f)), $"{bearing} where it landed, staying");
                if (!jumper) Assert.That(at[60f], Is.EqualTo(onBearing).Using<Vector2>(Near(0.05f)), "the north clone never leaps");
                Assert.That(Timelines(rows, actor, ActionTimelineId.WarpEnd), Is.EqualTo(new[] { 8.17f, 45.26f }).Within(0.05f), $"{bearing} shown, and again");
                Assert.That(Timelines(rows, actor, ActionTimelineId.WarpStart), Is.EqualTo(new[] { 41.33f, 73.32f }).Within(0.05f), $"{bearing} warping out");
            }
            var landed = TeaP4Clones.Jumpers(stage.NorthClone).Select(bearing => clones[bearing].At[60f]).ToList();
            var baits = TeaP4PerfectAlexanderPlan.BetaBaits.Values.ToList();
            Assert.That(landed, Is.EquivalentTo(baits).Using<Vector2>(Near(0.05f)), "each jumper on one of the three baiters");
        });
    }

    // -- His absence --

    // The player, a human main tank on the stage, presses Provoke as he is away and again once he is back.
    [Test]
    public void AwayHeIsUntargetableAndUnlistedAndHearsNoProvokeAndBackHeTakesTheOffTank()
    {
        var watch = new Scenario.Watch();
        (bool Targetable, bool Listed) before = (false, false), away = (true, true), back = (false, false);
        PartyRole? targetAway = null, targetBack = null, targetAfterTheProvoke = null;
        var run = new Stage { First = Beta, Last = Beta, HumanUntil = 200f }.Run(MainTank, stopAt: 76f, probe: p =>
        {
            watch.See(p);
            var him = Stage.Fight(p).Alexander;
            if (p.Crossed(48.1f)) before = (him.Enemy!.Targetable, him.Enemy.InEnemyList);
            if (p.Crossed(48.3f)) away = (him.Enemy!.Targetable, him.Enemy.InEnemyList);
            if (p.Crossed(60f)) Provoke(p);
            if (p.Crossed(61f)) targetAway = Seat(p, him.Target);
            if (p.Crossed(74.5f))
            {
                back = (him.Enemy!.Targetable, him.Enemy.InEnemyList);
                targetBack = Seat(p, him.Target);
            }
            if (p.Crossed(74.6f)) Provoke(p);
            if (p.Crossed(74.6f + P4Duration.ProvokeTakesHold + 0.05f)) targetAfterTheProvoke = Seat(p, him.Target);
        });

        Assert.That(run.Passed, run.ToString);
        var alexander = watch.Spawned(P4ActorId.PerfectAlexanderBase).First();
        Assert.Multiple(() =>
        {
            Assert.That(WarpTimelines(watch, alexander, ActionTimelineId.WarpStart), Is.EqualTo(new[] { 48.31f }).Within(0.05f),
                "he warps out, after turning untargetable at 48.22");
            Assert.That(WarpTimelines(watch, alexander, ActionTimelineId.WarpEnd), Is.EqualTo(new[] { 74.40f }).Within(0.05f),
                "and in, after turning targetable at 74.31");
            Assert.That(before, Is.EqualTo((true, true)), "targetable and listed until he warps out");
            Assert.That(away, Is.EqualTo((false, false)), "untargetable and off the enemy list while away");
            Assert.That(targetAway, Is.EqualTo(OffTank), "a Provoke while away is not heard");
            Assert.That(back, Is.EqualTo((true, true)), "targetable and listed once back");
            Assert.That(targetBack, Is.EqualTo(OffTank), "on the off tank");
            Assert.That(targetAfterTheProvoke, Is.EqualTo(MainTank), "a Provoke once back is heard");
        });
    }

    // -- The march --

    // M1, a light follower, is put 15 y from its beacon on its spot's line at 49.0: the push brings it within a yalm.
    [Test]
    public void ALightFollowerMarchedThroughItsBeaconDies()
    {
        var beacon = TeaP4PerfectAlexanderPlan.BetaSpotOf(TeaP4BetaRole.LightBeacon);
        var spot = TeaP4PerfectAlexanderPlan.BetaSpotOf(TeaP4BetaRole.LightSharedSentence);
        var run = AtBeta.Run(MainTank, takeovers: new Takeover(49f, beacon + 15f * Vector2.Normalize(spot - beacon), Bot: MeleeDpsA));

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P4ActionId.DivineRetributionLight, PushStarts + TeaP4FinalWordTests.TouchesAfter(15f),
            TeaP4March.TouchedItsLightBeacon);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // M2, the dark nothing, is put 4.2 or 4.1 y from its beacon on its spot's line at 49.0: the reach is read as the march
    // is ordained. With M2 dead its clone leaps on to the next farthest, OT, so the run that kills is stopped before the jumps.
    [TestCase(4.2f, true)]
    [TestCase(4.1f, false)]
    public void ADarkFollowerFartherThanItsReachFromItsBeaconAsTheMarchIsOrdainedIsStruck(float apart, bool dies)
    {
        var run = AtBeta.Run(MainTank, stopAt: dies ? JJumpsLand - 0.1f : null, runOn: dies,
            takeovers: new Takeover(49f, FromTheDarkBeacon(TeaP4BetaRole.DarkNothing, apart), Bot: MeleeDpsB));

        if (!dies)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsB, P4ActionId.DivineRetributionDark, DarkStruck, TeaP4March.TooFarFromItsDarkBeacon);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // M2 is put 1.5 y east of its beacon at 49.0: pushed 20 y away from it, east, it leaves the arena during the push.
    [Test]
    public void ADarkFollowerPushedPastTheRimDiesThere()
    {
        var beacon = TeaP4PerfectAlexanderPlan.BetaSpotOf(TeaP4BetaRole.DarkBeacon);
        var run = AtBeta.Run(MainTank, takeovers: new Takeover(49f, beacon + new Vector2(1.5f, 0f), Bot: MeleeDpsB));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths[0].Role, Is.EqualTo(MeleeDpsB));
            Assert.That(run.Deaths[0].Time, Is.InRange(PushStarts, PushEnds), run.ToString);
            Assert.That(TeaP4OrdainedTests.Reason(run.Deaths[0].Cause), Is.EqualTo(TeaZone.WentPastTheRim));
        });
    }

    // R2, the dark beacon, is killed during the push: its three followers die with it at once, before any Plaint.
    [Test]
    public void ABeaconKilledInTheMarchTakesItsFollowers()
    {
        const float killedAt = 52f;
        var run = AtBeta.Run(MainTank, probe: p =>
        {
            if (p.Crossed(killedAt)) p.Member(CasterDps)!.Die(SimCharacterDeathExtensions.Environment, "the test");
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { CasterDps, OffTank, ShieldHealer, MeleeDpsB }), run.ToString);
        Assert.That(Deaths(run).Where(death => death.Seat != CasterDps), Is.EquivalentTo(new[] { OffTank, ShieldHealer, MeleeDpsB }
                .Select(seat => (seat, (uint?)P4ActionId.DivineRetributionDark, killedAt, TeaP4March.ItsBeaconFell)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // -- The Plaints --

    // H1 and H2, House Arrest, are put `apart` y apart east to west at 56.0, after the march, and H2 back beside H1 at 57.5:
    // decided at the hit, their deaths show 0.7 s later wherever they stand then.
    [TestCase(5.1f, true)]
    [TestCase(4.9f, false)]
    public void HouseArrestPulledApartKillsBoth(float apart, bool dies)
    {
        var h1 = Stage.WhereTheBetaMarchLeaves(TeaP4BetaRole.LightShort);
        bool? aliveJustBefore = null;
        var run = AtBeta.Run(CasterDps, probe: p =>
        {
            if (p.Crossed(PlaintsDeathsShow - 0.1f)) aliveJustBefore = p.Member(ShieldHealer)!.IsAlive();
        }, takeovers:
        [
            new Takeover(WhileEveryoneStandsAfterTheMarch, h1, Bot: RegenHealer),
            new Takeover(WhileEveryoneStandsAfterTheMarch, h1 + new Vector2(apart, 0f), Bot: ShieldHealer),
            new Takeover(57.5f, h1 + new Vector2(1f, 0f), Bot: ShieldHealer),
        ]);

        if (!dies)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(aliveJustBefore, Is.True, "alive until its death shows");
        Assert.That(Deaths(run), Is.EquivalentTo(new[] { RegenHealer, ShieldHealer }
                .Select(seat => (seat, (uint?)TeaPlaintIds.Surety, PlaintsDeathsShow, TeaPlaints.HouseArrestPulledApart)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // OT, Restraining Order, is put `apart` y from MT on the line to its wall at 56.0. A pair that dies leaves the J Jump
    // on it to the next farthest, so the run that kills is stopped before the jumps.
    [TestCase(29.9f, true)]
    [TestCase(30.1f, false)]
    public void RestrainingOrderHeldTooCloseKillsBoth(float apart, bool dies)
    {
        var mainTank = Stage.WhereTheBetaMarchLeaves(TeaP4BetaRole.LightLong);
        var wall = TeaP4PerfectAlexanderPlan.BetaBaits[TeaP4BetaRole.DarkLong];
        var run = AtBeta.Run(CasterDps, stopAt: dies ? JJumpsLand - 0.1f : null, runOn: dies,
            takeovers: new Takeover(WhileEveryoneStandsAfterTheMarch, mainTank + apart * Vector2.Normalize(wall - mainTank), Bot: OffTank));

        if (!dies)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(Deaths(run), Is.EquivalentTo(new[] { MainTank, OffTank }
                .Select(seat => (seat, (uint?)TeaPlaintIds.Surety, PlaintsDeathsShow, TeaPlaints.RestrainingOrderHeldTooClose)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // H1 and H2 step out of the Shared Sentence together at 56.0, leaving M1 with MT and R1 in it; with R1 out too, only
    // MT is left beside M1. UNVERIFIED that a Solidarity's death shows when a Surety's does.
    [TestCase(false, false)]
    [TestCase(true, true)]
    public void SharedSentenceTakenByFewerThanThreeKillsThem(bool beaconOut, bool dies)
    {
        List<Takeover> takeovers =
        [
            new(WhileEveryoneStandsAfterTheMarch, new Vector2(2f, -10f), Bot: RegenHealer),
            new(WhileEveryoneStandsAfterTheMarch, new Vector2(2f, -11f), Bot: ShieldHealer),
        ];
        if (beaconOut) takeovers.Add(new Takeover(WhileEveryoneStandsAfterTheMarch, new Vector2(8f, -12f), Bot: PhysRangedDps));
        var run = AtBeta.Run(CasterDps, takeovers: [.. takeovers]);

        if (!dies)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(Deaths(run), Is.EquivalentTo(new[] { MainTank, MeleeDpsA }
                .Select(seat => (seat, (uint?)TeaPlaintIds.Solidarity, PlaintsDeathsShow, TeaPlaints.SharedSentenceTooFew)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // House Arrest on H1 and H2 and Restraining Order on MT and OT from the Ordain, each pair tethered from its light
    // member, all of it off 0.09 s before the judgment; nothing on the others.
    [Test]
    public void ThePairsCarryTheirFuturesAndTethersFromTheOrdainToJustBeforeTheJudgment()
    {
        var looks = new[] { Ordain - 0.1f, Ordain + 0.1f, FuturesOff - 0.05f, FuturesOff + 0.05f };
        var statuses = new Dictionary<float, HashSet<(PartyRole, ushort)>>();
        var tethers = new Dictionary<float, HashSet<(PartyRole, PartyRole, ushort)>>();
        var run = AtBeta.Run(CasterDps, probe: p =>
        {
            foreach (var at in looks.Where(p.Crossed))
            {
                statuses[at] = PerRole.All.SelectMany(seat => new[] { TeaPlaintIds.HouseArrest, TeaPlaintIds.RestrainingOrder }
                    .Where(status => p.Member(seat)!.FindStatus(status) is not null).Select(status => (seat, status))).ToHashSet();
                tethers[at] = p.World.Children.OfType<SimTether>()
                    .Where(tether => tether.IsActive && tether.TetherId is TeaPlaintIds.HouseArrestTether or TeaPlaintIds.RestrainingOrderTether)
                    .Select(tether => (Seat(p, tether.A)!.Value, Seat(p, tether.B)!.Value, tether.TetherId)).ToHashSet();
            }
        });

        Assert.That(run.Passed, run.ToString);
        var carried = new HashSet<(PartyRole, ushort)>
        {
            (RegenHealer, TeaPlaintIds.HouseArrest), (ShieldHealer, TeaPlaintIds.HouseArrest),
            (MainTank, TeaPlaintIds.RestrainingOrder), (OffTank, TeaPlaintIds.RestrainingOrder),
        };
        var tethered = new HashSet<(PartyRole, PartyRole, ushort)>
        {
            (RegenHealer, ShieldHealer, TeaPlaintIds.HouseArrestTether), (MainTank, OffTank, TeaPlaintIds.RestrainingOrderTether),
        };
        Assert.Multiple(() =>
        {
            Assert.That(statuses[looks[0]], Is.Empty, "nothing before the Ordain");
            Assert.That(tethers[looks[0]], Is.Empty);
            Assert.That(statuses[looks[1]], Is.EquivalentTo(carried), "from the Ordain");
            Assert.That(tethers[looks[1]], Is.EquivalentTo(tethered), "each from its light member");
            Assert.That(statuses[looks[2]], Is.EquivalentTo(carried), "until just before the judgment");
            Assert.That(tethers[looks[2]], Is.EquivalentTo(tethered));
            Assert.That(statuses[looks[3]], Is.Empty, "off 0.09 s before it");
            Assert.That(tethers[looks[3]], Is.Empty);
        });
    }

    // H2 is killed before the Ordain: its partner alone carries House Arrest, with no tether.
    [Test]
    public void APairMemberDeadAtTheOrdainLeavesItsPartnerTheFutureAndNoTether()
    {
        HashSet<(PartyRole, ushort)> statuses = [];
        HashSet<ushort> tethers = [];
        var run = AtBeta.Run(CasterDps, probe: p =>
        {
            if (p.Crossed(49f)) p.Member(ShieldHealer)!.Die(SimCharacterDeathExtensions.Environment, "the test");
            if (p.Crossed(Ordain + 0.1f))
            {
                statuses = PerRole.All.SelectMany(seat => new[] { TeaPlaintIds.HouseArrest, TeaPlaintIds.RestrainingOrder }
                    .Where(status => p.Member(seat)!.FindStatus(status) is not null).Select(status => (seat, status))).ToHashSet();
                tethers = p.World.Children.OfType<SimTether>().Where(tether => tether.IsActive).Select(tether => tether.TetherId).ToHashSet();
            }
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { ShieldHealer }), run.ToString);
        Assert.That(statuses, Is.EquivalentTo(new[] { (RegenHealer, TeaPlaintIds.HouseArrest), (MainTank, TeaPlaintIds.RestrainingOrder), (OffTank, TeaPlaintIds.RestrainingOrder) }));
        Assert.That(tethers, Does.Not.Contain(TeaPlaintIds.HouseArrestTether).And.Contain(TeaPlaintIds.RestrainingOrderTether));
    }

    // H2 is killed during the push, short of where the march takes H1: H1 is judged against where H2 fell, more than 5 y
    // off, and dies of House Arrest (the family's rule; one sighting speaks against it, UNVERIFIED).
    [Test]
    public void APairMemberThatFellInTheMarchIsJudgedWhereItFell()
    {
        const float killedAt = 53.5f;
        var run = AtBeta.Run(CasterDps, probe: p =>
        {
            if (p.Crossed(killedAt)) p.Member(ShieldHealer)!.Die(SimCharacterDeathExtensions.Environment, "the test");
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { ShieldHealer, RegenHealer }), run.ToString);
        Assert.That(Deaths(run).Skip(1), Is.EqualTo(new[] { (RegenHealer, (uint?)TeaPlaintIds.Surety, PlaintsDeathsShow, TeaPlaints.HouseArrestPulledApart) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // -- The J Jumps --

    // M2, the dark nothing, waits in the middle instead of on the west wall: the north-north-east and east-north-east clones
    // both leap onto OT on the south wall.
    [Test]
    public void TheDarkNothingInTheMiddleLeavesTwoLandingsOnTheDarkLong()
    {
        var run = AtBeta.Run(CasterDps, takeovers: new Takeover(WhileEveryoneStandsAfterTheMarch, Vector2.Zero, Bot: MeleeDpsB));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EqualTo(new[] { (OffTank, (uint?)P4ActionId.JJump, JJumpDeathsShow, TeaP4Clones.TwoJJumpsOnOne) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // R1 stands 3 y in from R2 on the east wall.
    [Test]
    public void APlayerBesideABaiterDiesOfItsLanding()
    {
        var east = TeaP4PerfectAlexanderPlan.BetaBaits[TeaP4BetaRole.DarkBeacon];
        var run = AtBeta.Run(CasterDps, takeovers: new Takeover(WhileEveryoneStandsAfterTheMarch, east - new Vector2(3f, 0f), Bot: PhysRangedDps));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EqualTo(new[] { (PhysRangedDps, (uint?)P4ActionId.JJump, JJumpDeathsShow, TeaP4Clones.CaughtInAJJump) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // OT, the dark long, carries Physical Vulnerability Up from before as the one landing on it comes down: it dies, unless
    // its invulnerability is up.
    [TestCase(false)]
    [TestCase(true)]
    public void ASingleLandingKillsACarrierOfPhysicalVulnerabilityUp(bool invulnerable)
    {
        var run = AtBeta.Run(CasterDps, probe: p =>
        {
            if (p.Crossed(57.6f)) p.Member(OffTank)!.AddStatus(TeaPlaintIds.PhysicalVulnerabilityUp, TeaPlaintRules.SeverityPhysicalVulnerability);
            if (invulnerable && p.Crossed(57.7f)) Stage.Scenario(p).Presses!.Invulnerability(p.Member(OffTank)!);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        if (invulnerable) Assert.That(run.Deaths, Is.Empty, run.ToString);
        else
            Assert.That(Deaths(run), Is.EqualTo(new[] { (OffTank, (uint?)P4ActionId.JJump, JJumpDeathsShow, TeaP4Clones.JJumpOnAVulnerable) })
                .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // MT stands 9.5 y in from R2's landing on the east wall under its invulnerability: it lives, and carries the landing's
    // Physical Vulnerability Up for its 4.96 s.
    [Test]
    public void AnInvulnerableTankCaughtInAnothersLandingLivesAndCarriesItsVulnerability()
    {
        var east = TeaP4PerfectAlexanderPlan.BetaBaits[TeaP4BetaRole.DarkBeacon];
        float? left = null;
        var run = AtBeta.Run(CasterDps, probe: p =>
        {
            if (p.Crossed(57.7f)) Stage.Scenario(p).Presses!.Invulnerability(p.Member(MainTank)!);
            if (p.Crossed(JJumpsLand + 0.2f)) left = p.Member(MainTank)!.FindStatus(TeaPlaintIds.PhysicalVulnerabilityUp)?.RemainingTime;
        }, takeovers: new Takeover(58.1f, east - new Vector2(9.5f, 0f), Bot: MainTank));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(left, Is.EqualTo(P4Duration.JJumpVulnerability - 0.2f).Within(0.1f), "the landing's vulnerability");
    }

    // The human MT stands 6 y north of R2's landing on the east wall under its invulnerability: thrown 30 y north,
    // straight away from the landing, it dies past the rim, unless its Arm's Length is up, when it lives where it stood
    // to 2 s after the landings (left there, Radiant Sacrament would take it later).
    [TestCase(false)]
    [TestCase(true)]
    public void AHumanTankUnderItsInvulnerabilityIsThrownOutOfTheArenaByAnothersLanding(bool armsLength)
    {
        var spot = TeaP4PerfectAlexanderPlan.BetaBaits[TeaP4BetaRole.DarkBeacon] - new Vector2(0f, 6f);
        Vector2? after = null;
        var run = AtBeta.Run(MainTank, probe: p =>
        {
            if (p.Crossed(57.7f)) Stage.Scenario(p).Presses!.Invulnerability(p.Member(MainTank)!);
            if (armsLength && p.Crossed(57.8f))
                p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.ArmsLength, 0));
            if (p.Crossed(JJumpsLand + 1.5f)) after = Flat(p.Member(MainTank)!.Position);
        }, stopAt: JJumpsLand + 2f, takeovers: new Takeover(58.1f, spot));

        Assert.That(run.Failure, Is.Null, run.ToString);
        if (armsLength)
        {
            Assert.That(run.Deaths, Is.Empty, run.ToString);
            Assert.That(after, Is.EqualTo(spot).Using<Vector2>(Near(0.1f)), "it holds its spot");
            return;
        }
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths[0].Role, Is.EqualTo(MainTank));
            Assert.That(run.Deaths[0].Time, Is.InRange(JJumpsLand, JJumpsLand + 0.3f), run.ToString);
            Assert.That(TeaP4OrdainedTests.Reason(run.Deaths[0].Cause), Is.EqualTo(TeaZone.WentPastTheRim));
        });
    }

    // -- The Reprobations --

    // M1 stands 4 y west of H1's spread spot.
    [Test]
    public void TwoInOneSpreadBothDie()
    {
        var h1 = AtBeta.OnBetasReprobation()[RegenHealer];
        var run = AtBeta.Run(CasterDps, takeovers: new Takeover(WhileEveryoneStandsForReprobation, h1 - new Vector2(4f, 0f), Bot: MeleeDpsA));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EquivalentTo(new[] { RegenHealer, MeleeDpsA }
                .Select(seat => (seat, (uint?)P4ActionId.IndividualReprobation, Reprobation, TeaP4OpticalSight.InAnotherSpread)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    [Test]
    public void AStackOnABeaconTakenAloneWipesEveryone()
    {
        var run = Stacks.Run(CasterDps, takeovers: new Takeover(WhileEveryoneStandsForReprobation, new Vector2(8f, -12f), Bot: PhysRangedDps));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EquivalentTo(PerRole.All.Select(seat => (seat, (uint?)P4ActionId.Faithlessness, Reprobation, TeaP4OpticalSight.AStackTakenAlone)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // R1, the light beacon, takes its stack off with MT alone.
    [Test]
    public void AStackOfTwoKillsBoth()
    {
        var run = Stacks.Run(CasterDps, takeovers:
        [
            new Takeover(WhileEveryoneStandsForReprobation, new Vector2(8f, -12f), Bot: PhysRangedDps),
            new Takeover(WhileEveryoneStandsForReprobation, new Vector2(8f, -11f), Bot: MainTank),
        ]);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EquivalentTo(new[] { MainTank, PhysRangedDps }
                .Select(seat => (seat, (uint?)P4ActionId.CollectiveReprobation, Reprobation, TeaP4OpticalSight.TooFewInAStack)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // R2, the dark beacon, takes its stack onto the light one: the five there stand in both.
    [Test]
    public void EveryoneInBothStacksDies()
    {
        var light = TeaP4PerfectAlexanderPlan.BetaSpotOf(TeaP4BetaRole.LightBeacon, TeaP4OpticalSightKind.Stack);
        var run = Stacks.Run(OffTank, takeovers: new Takeover(WhileEveryoneStandsForReprobation, light, Bot: CasterDps));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run), Is.EquivalentTo(new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps, CasterDps }
                .Select(seat => (seat, (uint?)P4ActionId.CollectiveReprobation, Reprobation, TeaP4OpticalSight.InBothStacks)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // -- A beacon dead before the stacks --

    // One beacon is killed at 61.1, 3.31 s before the stacks: one stack goes out, on the other beacon, taking its four (who
    // carry its vulnerability after it), and the dead beacon's three, in no stack, live.
    [TestCase(CasterDps, PhysRangedDps, new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps })]
    [TestCase(PhysRangedDps, CasterDps, new[] { OffTank, ShieldHealer, MeleeDpsB, CasterDps })]
    public void ABeaconDeadBeforeTheStacksLeavesOneStackAtTheOther(PartyRole killed, PartyRole living, PartyRole[] inTheStack)
    {
        var watch = new Scenario.Watch();
        var vulnerable = new List<PartyRole>();
        var run = Stacks.Run(MainTank, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(61.1f)) p.Member(killed)!.Die(SimCharacterDeathExtensions.Environment, "the test");
            if (p.Crossed(Reprobation + 0.2f))
                vulnerable = PerRole.All.Where(seat => p.Member(seat)!.FindStatus(P4StatusId.MagicVulnerabilityUp) is not null).ToList();
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { killed }), run.ToString);
        var stacks = watch.Sent("ability", P4ActionId.CollectiveReprobation);
        Assert.That(stacks.Select(stack => stack.At), Is.EqualTo(new[] { Reprobation }).Within(0.05f), "one stack");
        Assert.That(stacks.Single().Hits[0], Is.EqualTo(living), "on the living beacon");
        Assert.That(stacks.Single().Hits, Is.EquivalentTo(inTheStack), "and the four in it");
        Assert.That(vulnerable, Is.EquivalentTo(inTheStack), "its four in it");
        Assert.That(watch.Sent("ability", P4ActionId.Faithlessness), Is.Empty, "no Faithlessness");
    }

    // The dark beacon is killed at 61.1, and the light three stand 8 y east of their beacon at 61.5: the one stack holds
    // its target alone, and Faithlessness wipes everyone, MT under its invulnerability too.
    [Test]
    public void TheLoneStackTakenAloneStillWipesEveryone()
    {
        var off = TeaP4PerfectAlexanderPlan.BetaSpotOf(TeaP4BetaRole.LightBeacon, TeaP4OpticalSightKind.Stack) + new Vector2(8f, 0f);
        var run = Stacks.Run(OffTank, probe: p =>
        {
            if (p.Crossed(61.1f)) p.Member(CasterDps)!.Die(SimCharacterDeathExtensions.Environment, "the test");
            if (p.Crossed(62f)) Stage.Scenario(p).Presses!.Invulnerability(p.Member(MainTank)!);
        }, takeovers:
        [
            new Takeover(61.5f, off, Bot: MainTank), new Takeover(61.5f, off, Bot: RegenHealer), new Takeover(61.5f, off, Bot: MeleeDpsA),
        ]);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run).Where(death => death.Seat != CasterDps), Is.EquivalentTo(PerRole.All.Where(seat => seat != CasterDps)
                .Select(seat => (seat, (uint?)P4ActionId.Faithlessness, Reprobation, TeaP4OpticalSight.AStackTakenAlone)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // As above, with MT left in the stack beside R1: two in one, both die.
    [Test]
    public void TheLoneStackWithTwoInItKillsBoth()
    {
        var off = TeaP4PerfectAlexanderPlan.BetaSpotOf(TeaP4BetaRole.LightBeacon, TeaP4OpticalSightKind.Stack) + new Vector2(8f, 0f);
        var run = Stacks.Run(OffTank, probe: p =>
        {
            if (p.Crossed(61.1f)) p.Member(CasterDps)!.Die(SimCharacterDeathExtensions.Environment, "the test");
        }, takeovers: [new Takeover(61.5f, off, Bot: RegenHealer), new Takeover(61.5f, off, Bot: MeleeDpsA)]);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(Deaths(run).Where(death => death.Seat != CasterDps), Is.EquivalentTo(new[] { MainTank, PhysRangedDps }
                .Select(seat => (seat, (uint?)P4ActionId.CollectiveReprobation, Reprobation, TeaP4OpticalSight.TooFewInAStack)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // -- Radiant Sacrament --

    // H1 stands across the arena from the Radiant point, on the east wall.
    [Test]
    public void APlayerOnTheWrongSideOfRadiantSacramentDiesAlone()
    {
        var run = AtBeta.Run(CasterDps, takeovers: new Takeover(65f, new Vector2(16f, 0f), Bot: RegenHealer));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That((run.Deaths[0].Role, run.Deaths[0].ActionId), Is.EqualTo((RegenHealer, (uint?)P4ActionId.RadiantSacrament)));
            Assert.That(run.Deaths[0].Time, Is.InRange(RadiantSacrament, RadiantSacrament + 1.1f), run.ToString);
            Assert.That(TeaP4OrdainedTests.Reason(run.Deaths[0].Cause), Is.EqualTo(TeaP4Actions.OutsideRadiantSacrament));
        });
    }

    // -- Helpers --

    private static Vector2 FromTheDarkBeacon(TeaP4BetaRole follower, float apart)
    {
        var beacon = TeaP4PerfectAlexanderPlan.BetaSpotOf(TeaP4BetaRole.DarkBeacon);
        return beacon + apart * Vector2.Normalize(TeaP4PerfectAlexanderPlan.BetaSpotOf(follower) - beacon);
    }

    private static IEnumerable<float> Timelines(IReadOnlyList<Dictionary<string, string>> rows, string actor, ushort timeline)
        => rows.Where(row => row["kind"] is "ac" or "ac_self" && row["actor"] == actor && row["id"] == "0x197"
                             && Convert.ToUInt32(row["p"].Split(',')[0], 16) == timeline)
            .Select(row => Float(row["t"]));

    private static IEnumerable<float> WarpTimelines(Scenario.Watch watch, string actor, ushort timeline)
        => watch.ActorControls(actor, 0x197).Where(row => Convert.ToUInt32(row.Argument, 16) == timeline).Select(row => row.At);

    private static string Actor(SimCharacter character) => character.EntityId.ToString("X8");

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static PartyRole? Seat(ScenarioProbe p, SimCharacter? target)
        => PerRole.All.Where(seat => target is not null && ReferenceEquals(p.Member(seat), target)).Select(seat => (PartyRole?)seat).FirstOrDefault();

    private static void Provoke(ScenarioProbe p)
        => p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.Provoke,
            (ulong)Stage.Fight(p).Alexander.Enemy!.GameObjectId));

    private static void AssertBars(IReadOnlyList<(float At, string Actor, float Bar)> bars, (float At, string Actor, float Bar)[] expected, string what)
        => Assert.That(bars, Is.EqualTo(expected).Using<(float, string, float)>(
            (a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2 && MathF.Abs(a.Item3 - b.Item3) < 0.05f), what);

    private static IEnumerable<(PartyRole Seat, uint? ActionId, float At, string Reason)> Deaths(ScenarioRun run)
        => run.Deaths.Select(death => (death.Role, death.ActionId, death.Time, TeaP4OrdainedTests.Reason(death.Cause)));

    private static bool SameDeath((PartyRole, uint?, float, string) a, (PartyRole, uint?, float, string) b)
        => a.Item1 == b.Item1 && a.Item2 == b.Item2 && MathF.Abs(a.Item3 - b.Item3) < 0.1f && a.Item4 == b.Item4;

    private static bool TimeAndActor((float At, string Actor) a, (float At, string Actor) b) => MathF.Abs(a.At - b.At) < 0.05f && a.Actor == b.Actor;

    private static Func<Vector2, Vector2, bool> Near(float within) => (a, b) => Vector2.Distance(a, b) < within;

    private static float Float(string value) => float.Parse(value, CultureInfo.InvariantCulture);
}
