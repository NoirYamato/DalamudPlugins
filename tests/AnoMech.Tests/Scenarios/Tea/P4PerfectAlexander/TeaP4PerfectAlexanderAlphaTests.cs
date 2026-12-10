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

// The Alpha part as a whole, played with no strat (TeaP4PerfectAlexanderStage, whose header has the timeline), from a
// start at Alpha unless said: everyone is put where the fight asks, and a test moves one seat into one mistake. By the
// stage's default deal MT, OT and H1 hold nothing, H2, M1 and M2 the Aggravated Assaults, R1 the defamation and R2 the
// Shared Sentence; both orders are Motion and the north-north-west clone is safe, so the crosses fire from 292.5 at
// 43.36, 22.5 at 43.90 and 67.5 at 44.43.
public class TeaP4PerfectAlexanderAlphaTests
{
    private static readonly Stage AtAlpha = new() { First = Alpha, Last = Alpha };
    private static readonly Stage StillSecond = new() { First = Alpha, Last = Alpha, AlphaSecond = TeaP4Order.Stillness };

    private const float FirstOrderResolves = 39.25f;
    private const float ObloquyGoesOff = 42.28f;
    private const float SolidarityGoesOff = 42.82f;
    private const float SeverityGoesOff = 43.36f;
    private const float APlaintsDeathsShowAfter = 0.7f;
    private const float SecondOrderResolves = 43.36f;
    private static readonly float[] CrossesFire = [43.36f, 43.90f, 44.43f];

    // Decided as each fires, its death shown with its damage, the engine's default delay later.
    private const float ACrossDeathShowsAfter = 1.0f;
    private static readonly float[] CapitalPunishmentHits = [60.76f, 61.83f, 62.9f];
    private const float PunishmentDecides = 66.53f;
    private const float PunishmentHits = 66.83f;
    private const float TheTimelineEnds = 74.96f;

    // -- Nobody dead --

    [Test]
    public void AStartAtAlphaPlaysThePartWithNobodyDeadAndEndsASecondAfterItsLastLine()
    {
        var run = AtAlpha.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(TheTimelineEnds + 0.9f, TheTimelineEnds + 1.1f), "a second after the part's end");
    }

    [Test]
    public void ARunFromTheStartPlaysAlphaOnFromTheFinalWord()
    {
        var run = new Stage { First = FinalWord, Last = Alpha }.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(58.84f + TheTimelineEnds + 0.9f, 58.84f + TheTimelineEnds + 1.1f));
    }

    // Each rotation plays one of the four pairs of orders, so the sixteen runs meet every pair on both safe clones.
    [Test]
    public void EveryDealingSurvivesEitherSafeCloneAndEveryPairOfOrders([Range(0, 7)] int rotation, [Values] TeaP4SafeClone safe)
    {
        var stage = new Stage
        {
            First = Alpha, Last = Alpha, AlphaDealing = Stage.AlphaRotation(rotation), SafeClone = safe,
            AlphaFirst = rotation % 2 == 0 ? TeaP4Order.Motion : TeaP4Order.Stillness,
            AlphaSecond = rotation / 2 % 2 == 0 ? TeaP4Order.Motion : TeaP4Order.Stillness,
        };

        var run = stage.Run((PartyRole)rotation);

        Assert.That(run.Passed, run.ToString);
    }

    // -- The casts and the actors --

    [TestCase(TeaP4SafeClone.NorthNorthWest, TeaP4Order.Motion, TeaP4Order.Stillness)]
    [TestCase(TeaP4SafeClone.NorthNorthEast, TeaP4Order.Stillness, TeaP4Order.Motion)]
    public void EachCastComesAtItsTimeFromItsCaster(TeaP4SafeClone safe, TeaP4Order first, TeaP4Order second)
    {
        // The crosses' omens are off by default, as in the game; the second case turns them on to time them.
        var omened = first == TeaP4Order.Stillness;
        var stage = new Stage { First = Alpha, Last = Alpha, SafeClone = safe, AlphaFirst = first, AlphaSecond = second, CrossOmens = omened };
        var watch = new Scenario.Watch();
        var projections = new Dictionary<PartyRole, (string Actor, Vector2 At)>();
        var clones = new Dictionary<float, string>();
        var onTheRing = new Dictionary<PartyRole, Vector2>();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = stage.Run(MainTank, probe: p =>
        {
            watch.See(p);
            rows = p.Fake.Timeline.Rows;
            if (p.Crossed(22f))
                foreach (var seat in PerRole.All)
                    if (Stage.Fight(p).Projections.ProjectionOf(seat) is { } projection)
                        onTheRing[seat] = Stage.Flat(projection.Position);
            if (p.Crossed(15f))
            {
                foreach (var seat in PerRole.All)
                    if (Stage.Fight(p).Projections.ProjectionOf(seat) is { } projection)
                        projections[seat] = (Actor(projection), Stage.Flat(projection.Position));
                foreach (var bearing in P4Geometry.AlphaCloneBearings)
                    if (Stage.Fight(p).Clones.On(bearing) is { } clone) clones[bearing] = Actor(clone);
            }
        });

        Assert.That(run.Passed, run.ToString);
        var alexander = watch.Spawned(P4ActorId.PerfectAlexanderBase).First();
        var helpers = watch.Spawned(TeaReplayData.DutyInitData.HelperPool.BNpcBaseId).ToArray();
        var safeBearing = stage.SafeCloneBearing;
        var firstTeller = safeBearing == 337.5f ? 292.5f : 67.5f;
        var firing = TeaP4Clones.FiringOrder(safeBearing).Select(bearing => clones[bearing]).ToArray();
        var nothings = stage.AlphaDealing.Take(3).Select(seat => projections[seat].Actor).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(projections.Keys, Is.EquivalentTo(PerRole.All), "a projection for every seat");
            Assert.That(clones.Keys, Is.EquivalentTo(P4Geometry.AlphaCloneBearings), "a clone on every bearing");

            AssertBars(watch.Bars(P4ActionId.FateProjectionAlpha), [(2.0f, alexander, 4.7f)], "Fate Projection alpha");
            AssertBars(watch.Bars(P4ActionId.FateCalibrationAlpha), [(10.14f, alexander, 21.7f)], "Fate Calibration alpha");
            Assert.That(watch.Bars(P4ActionId.CloneFirstTell).Select(bar => (bar.At, bar.Actor)),
                Is.EqualTo(new[] { (15.23f, clones[firstTeller]) }).Using<(float, string)>(TimeAndActor), "the first order's tell from the end clone beside the safe one");
            Assert.That(watch.Bars(P4ActionId.SafeCloneTell).Select(bar => (bar.At, bar.Actor)),
                Is.EqualTo(new[] { (23.34f, clones[safeBearing]) }).Using<(float, string)>(TimeAndActor), "the second's from the safe one");

            var shownFirst = Rows(rows, "ability", first == TeaP4Order.Motion ? P4ActionId.ShownFirstMotion : P4ActionId.ShownFirstStillness);
            Assert.That(shownFirst.Select(row => row.At), Is.All.EqualTo(16.31f).Within(0.05f));
            Assert.That(shownFirst.Select(row => row.Target), Is.EquivalentTo(projections.Values.Select(projection => projection.Actor)),
                "the first order at every projection");
            Assert.That(shownFirst.Select(row => row.Actor), Is.All.AnyOf(helpers), "from helpers");

            var defamation = Rows(rows, "ability", P4ActionId.ShownDefamation).Single();
            Assert.That(defamation.At, Is.EqualTo(22.26f).Within(0.05f));
            Assert.That(defamation.Position, Is.EqualTo(onTheRing[stage.AlphaSeat(TeaP4AlphaRole.Defamation)]).Using<Vector2>(Near(0.05f)),
                "the defamation on its projection, where it stands on the ring");
            Assert.That(Rows(rows, "ability", P4ActionId.ShownSharedSentence).Select(row => (row.At, row.Target)),
                Is.EqualTo(new[] { (22.8f, projections[stage.AlphaSeat(TeaP4AlphaRole.SharedSentence)].Actor) }).Using<(float, string)>(TimeAndActor));
            Assert.That(Rows(rows, "ability", P4ActionId.ShownAssault).Select(row => (row.At, row.Target)),
                Is.EquivalentTo(stage.AlphaDealing.Skip(3).Take(3).Select(seat => (23.34f, projections[seat].Actor))).Using<(float, string)>(TimeAndActor));

            var shownSecond = Rows(rows, "ability", second == TeaP4Order.Motion ? P4ActionId.ShownSecondMotion : P4ActionId.ShownSecondStillness);
            Assert.That(shownSecond.Select(row => row.At), Is.All.EqualTo(25.12f).Within(0.05f));
            Assert.That(shownSecond.Select(row => row.Actor), Is.All.AnyOf(helpers), "the second order from helpers");
            Assert.That(shownSecond.Select(row => row.Target),
                Is.EquivalentTo(nothings.Append(projections[stage.AlphaSeat(TeaP4AlphaRole.Defamation)].Actor)), "at the nothings' and the defamation's");

            Assert.That(Rows(rows, "ability", P4ActionId.ShownCross).Select(row => (row.At, row.Actor)),
                Is.EqualTo(new[] { 25.35f, 25.89f, 26.42f }.Zip(firing)).Using<(float, string)>(TimeAndActor), "each firing clone's cross shown, west to east");
            var omens = watch.Bars(P4ActionId.CrossOmen);
            if (!omened) Assert.That(omens, Is.Empty, "no cross drawn ahead of its fire by default");
            else
            {
                Assert.That(omens.Select(omen => omen.At), Is.EqualTo(new[] { 25.35f, 25.89f, 26.42f }).Within(0.05f), "each drawn as it is shown");
                Assert.That(omens.Select(omen => omen.At + omen.Bar), Is.EqualTo(CrossesFire.Select(at => at - 0.3f)).Within(0.05f),
                    "its bar ending 0.3 s before its fire");
                Assert.That(omens.Select(omen => omen.Actor), Is.All.AnyOf(helpers));
            }
            Assert.That(Rows(rows, "ability", P4ActionId.Sacrament).Select(row => (row.At, row.Actor)),
                Is.EqualTo(CrossesFire.Zip(firing)).Using<(float, string)>(TimeAndActor), "and fired, west to east");

            Assert.That(Rows(rows, "ability", first == TeaP4Order.Motion ? P4ActionId.AlphaMotion : P4ActionId.AlphaStillness).Select(row => (row.At, row.Actor)),
                Is.EqualTo(new[] { (FirstOrderResolves, clones[firstTeller]) }).Using<(float, string)>(TimeAndActor),
                "the first order from the end clone beside the safe one");
            Assert.That(Rows(rows, "ability", second == TeaP4Order.Motion ? P4ActionId.AlphaMotion : P4ActionId.AlphaStillness).Select(row => (row.At, row.Actor)),
                Is.EqualTo(new[] { (SecondOrderResolves, clones[safeBearing]) }).Using<(float, string)>(TimeAndActor), "the second from the safe one");

            var obloquy = watch.Sent("ability", TeaPlaintIds.Obloquy);
            var solidarity = watch.Sent("ability", TeaPlaintIds.Solidarity);
            var severity = watch.Sent("ability", TeaPlaintIds.Severity);
            Assert.That(obloquy.Select(sent => sent.At), Is.All.EqualTo(ObloquyGoesOff).Within(0.05f), "the defamation first");
            Assert.That(solidarity.Select(sent => sent.At), Is.All.EqualTo(SolidarityGoesOff).Within(0.05f), "then the Shared Sentence");
            Assert.That(severity.Select(sent => sent.At), Is.All.EqualTo(SeverityGoesOff).Within(0.05f), "then the Assaults");
            Assert.That((obloquy.Count, solidarity.Count, severity.Count), Is.EqualTo((1, 1, 3)));
            Assert.That(obloquy.Concat(solidarity).Concat(severity).Select(sent => sent.Actor), Is.All.AnyOf(helpers), "from helpers");
            Assert.That(obloquy.Concat(solidarity).Concat(severity).Select(sent => watch.ShownFor(sent.Actor, sent.At)),
                Is.All.EqualTo((P4ActorId.PerfectAlexanderName, Scenario.Watch.EntityId(alexander))), "under his name");
            Assert.That(severity.SelectMany(sent => sent.Hits), Is.EquivalentTo(stage.AlphaDealing.Skip(3).Take(3)), "a Severity on each Assault");
            Assert.That(solidarity.Single().Hits, Is.EquivalentTo(stage.AlphaDealing.Take(3).Append(stage.AlphaSeat(TeaP4AlphaRole.SharedSentence))),
                "Solidarity naming all four in it");
            Assert.That(obloquy.Single().Hits, Is.EqualTo(new[] { stage.AlphaSeat(TeaP4AlphaRole.Defamation) }), "Obloquy at its holder, nobody near");

            AssertBars(watch.Bars(P4ActionId.CapitalPunishment), [(54.63f, alexander, 2.7f)], "Ordained Capital Punishment");
            var hits = watch.Sent("ability", P4ActionId.CapitalPunishmentHit);
            Assert.That(hits.Select(hit => hit.At), Is.EqualTo(CapitalPunishmentHits).Within(0.05f), "its three hits");
            Assert.That(hits.Select(hit => hit.Hits), Has.All.EquivalentTo(new[] { MainTank, OffTank }), "each round his target, naming both tanks");
            Assert.That(hits.Select(hit => hit.Actor), Is.All.AnyOf(helpers));
            AssertBars(watch.Bars(P4ActionId.Punishment), [(61.83f, alexander, 4.7f)], "Ordained Punishment");
            Assert.That(Rows(rows, "cast", P4ActionId.Punishment).Single().Target, Is.EqualTo(watch.ActorOf(MainTank)), "at the main tank");
            Assert.That(watch.Gained(MainTank, TeaPlaintIds.PhysicalVulnerabilityUp).Last(), Is.EqualTo((PunishmentHits + P4Duration.PunishmentVulnerabilityLands, P4Duration.PunishmentVulnerability))
                .Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.1f), "which leaves it vulnerable a little after it hits");
            Assert.That(Rows(rows, "ability", P4ActionId.AheadOfAFateProjection).Select(row => (row.At, row.Actor)),
                Is.EqualTo(new[] { (74.14f, alexander) }).Using<(float, string)>(TimeAndActor), "his ability ahead of the next Fate Projection");
        });
    }

    // Each Calibration deals its projections as they spawn, so in a run on into Beta alpha's shows still go on alpha's dealing.
    [Test]
    public void InARunOnIntoBetaAlphasShowsGoOnAlphasDealing()
    {
        var stage = new Stage { First = Alpha, Last = Beta, BetaDealing = Stage.AlphaRotation(3) };
        var projections = new Dictionary<PartyRole, (string Actor, Vector2 At)>();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = stage.Run(MainTank, stopAt: 30f, probe: p =>
        {
            rows = p.Fake.Timeline.Rows;
            if (p.Crossed(22f))
                foreach (var seat in PerRole.All)
                    if (Stage.Fight(p).Projections.ProjectionOf(seat) is { } projection)
                        projections[seat] = (Actor(projection), Stage.Flat(projection.Position));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(stage.BetaDealing, Is.Not.EqualTo(stage.AlphaDealing), "beta dealt otherwise");
        Assert.Multiple(() =>
        {
            Assert.That(Rows(rows, "ability", P4ActionId.ShownDefamation).Single().Position,
                Is.EqualTo(projections[stage.AlphaSeat(TeaP4AlphaRole.Defamation)].At).Using<Vector2>(Near(0.05f)), "the defamation");
            Assert.That(Rows(rows, "ability", P4ActionId.ShownSharedSentence).Select(row => row.Target),
                Is.EqualTo(new[] { projections[stage.AlphaSeat(TeaP4AlphaRole.SharedSentence)].Actor }), "the Shared Sentence");
            Assert.That(Rows(rows, "ability", P4ActionId.ShownAssault).Select(row => row.Target),
                Is.EquivalentTo(stage.AlphaDealing.Skip(3).Take(3).Select(seat => projections[seat].Actor)), "the Assaults");
            Assert.That(Rows(rows, "ability", P4ActionId.ShownSecondMotion).Select(row => row.Target),
                Is.EquivalentTo(stage.AlphaDealing.Take(3).Append(stage.AlphaSeat(TeaP4AlphaRole.Defamation)).Select(seat => projections[seat].Actor)),
                "the second order at the nothings' and the defamation's");
        });
    }


    // The projections spawn hidden on their players, untargetable, unlisted and friendly, are tethered from them and shown,
    // and leave in three groups; the clones spawn hidden 23.5 y out facing the middle, are shown, warp out and in again as
    // the Calibration goes out and out after the crosses, staying for the next.
    [Test]
    public void TheProjectionsAndClonesStandWhereAndWhenTheFightPutsThem()
    {
        var watch = new Scenario.Watch();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var seen = new Dictionary<PartyRole, (string Actor, bool Targetable, bool Listed, bool Hostile)>();
        var clones = new Dictionary<float, (string Actor, Vector2 At, float Rotation)>();
        var projectionsLeft = new List<int>();
        int clonesLeft = -1;
        var run = AtAlpha.Run(MainTank, probe: p =>
        {
            watch.See(p);
            rows = p.Fake.Timeline.Rows;
            if (p.Crossed(30f))
            {
                foreach (var seat in PerRole.All)
                    if (Stage.Fight(p).Projections.ProjectionOf(seat) is { } projection)
                        seen[seat] = (Actor(projection), projection.Targetable, projection.InEnemyList, projection.SpawnConfig.IsHostile);
                foreach (var bearing in P4Geometry.AlphaCloneBearings)
                    if (Stage.Fight(p).Clones.On(bearing) is { } clone) clones[bearing] = (Actor(clone), Stage.Flat(clone.Position), clone.Rotation);
            }
            foreach (var at in new[] { 33.3f, 33.5f, 34.0f, 35.5f })
                if (p.Crossed(at))
                    projectionsLeft.Add(p.World.Children.OfType<SimEnemy>().Count(enemy => enemy.IsActive && !enemy.Dead && enemy.BNpcBaseId == P4ActorId.Projection));
            if (p.Crossed(74.0f))
                clonesLeft = p.World.Children.OfType<SimEnemy>().Count(enemy => enemy.IsActive && enemy.BNpcBaseId == P4ActorId.PerfectAlexanderBase) - 1;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            var spawned = watch.SpawnedAt(P4ActorId.Projection);
            Assert.That(spawned.Select(spawn => spawn.At), Is.All.EqualTo(6.12f).Within(0.05f), "spawned 2 s before their tethers");
            Assert.That(spawned.Select(spawn => spawn.Position), Is.EquivalentTo(PerRole.All.Select(seat => Stage.UptimeLayout[seat]))
                .Using<Vector2>(Near(0.05f)), "on each player");
            Assert.That(seen.Values, Has.All.Matches<(string, bool Targetable, bool Listed, bool Hostile)>(s => !s.Targetable && !s.Listed && !s.Hostile),
                "untargetable, unlisted and friendly");
            foreach (var seat in PerRole.All)
            {
                var tethers = watch.ActorControls(watch.ActorOf(seat), 0x23);
                Assert.That(tethers.Select(row => row.At), Is.EqualTo(new[] { 8.12f }).Within(0.05f), $"{seat} tethered once");
                var arguments = Arguments(rows, watch.ActorOf(seat), 0x23).Single();
                Assert.That((arguments[1], arguments[2]), Is.EqualTo((P4TetherId.Projection, Scenario.Watch.EntityId(seen[seat].Actor))),
                    $"{seat}'s tether 98 to its own projection");
                Assert.That(WarpEnds(rows, seen[seat].Actor), Is.EqualTo(new[] { 8.12f }).Within(0.05f), $"{seat}'s projection shown as it is tethered");
            }

            Assert.That(watch.SpawnedAt(P4ActorId.PerfectAlexanderBase).Skip(1).Select(spawn => spawn.At), Is.All.EqualTo(6.17f).Within(0.05f),
                "the clones 2 s before they show");
            foreach (var bearing in P4Geometry.AlphaCloneBearings)
            {
                var onCompass = TeaConstants.Geometry.OnCompass(bearing, P4Geometry.CloneRadius);
                Assert.That(clones[bearing].At, Is.EqualTo(new Vector2(onCompass.X, onCompass.Z)).Using<Vector2>(Near(0.05f)), $"the clone on {bearing}");
                Assert.That(clones[bearing].Rotation, Is.EqualTo(new Placement(onCompass, 0f).Face(Vector3.Zero).Rotation).Within(0.01f), "facing the middle");
                Assert.That(WarpEnds(rows, clones[bearing].Actor), Is.EqualTo(new[] { 8.17f, 32.24f }).Within(0.05f), $"the clone on {bearing} shown, and again");
                Assert.That(WarpStarts(rows, clones[bearing].Actor), Is.EqualTo(new[] { 30.45f, 48.46f }).Within(0.05f), $"the clone on {bearing} warping out");
            }
            Assert.That(projectionsLeft, Is.EqualTo(new[] { 8, 7, 4, 0 }), "standing: the Shared Sentence's dies at 33.37, the Assaults' at 33.76, the rest at 35.43");
            Assert.That(clonesLeft, Is.EqualTo(4), "the clones stay");
        });
    }

    // The arena's slots 1, 4 and 5 and his model state 4 through the Calibration, and back.
    [Test]
    public void TheArenaAndHisModelTakeTheCalibrationsLookAndGiveItBack()
    {
        var watch = new Scenario.Watch();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = AtAlpha.Run(MainTank, stopAt: 36f, runOn: true, probe: p =>
        {
            watch.See(p);
            rows = p.Fake.Timeline.Rows;
        });

        Assert.That(run.Passed, run.ToString);
        var effects = rows.Where(row => row["kind"] == "map_effect" && Float(row["t"]) > 1f)
            .Select(row => (At: Float(row["t"]), Slot: byte.Parse(row["id"], CultureInfo.InvariantCulture),
                Flags: Convert.ToUInt32(row["detail"].Split("flags=")[1], 16)))
            .ToList();
        var expected = P4MapEffect.Calibrating.Select(effect => (At: 8.08f, effect.Slot, Flags: effect.State))
            .Concat(P4MapEffect.AfterACalibration.Select(effect => (At: 33.22f, effect.Slot, Flags: effect.State)));
        Assert.That(effects, Is.EqualTo(expected).Using<(float At, byte Slot, uint Flags)>(
            (a, b) => MathF.Abs(a.At - b.At) < 0.05f && a.Slot == b.Slot && a.Flags == b.Flags));
        var alexander = watch.Spawned(P4ActorId.PerfectAlexanderBase).First();
        Assert.That(Arguments(rows, alexander, 0x3F).Select(arguments => arguments.FirstOrDefault()), Is.EqualTo(new uint[] { P4ModelState.Calibrating, P4ModelState.Standing }));
        Assert.That(rows.Where(row => row["kind"] is "ac" or "ac_self" && row["actor"] == alexander && row["id"] == "0x3F").Select(row => Float(row["t"])),
            Is.EqualTo(new[] { 8.12f, 33.27f }).Within(0.05f));
    }

    // -- His facing --

    // On his target until Fate Projection alpha, cast facing south at 2.0, south and still from then until he warps out
    // at 35.19, whatever the main tank does, and back on his target once he is back at 49.44.
    [Test]
    public void HeFacesSouthFromFateProjectionAlphaUntilHeWarpsOutAndHisTargetOnceBack()
    {
        var watch = new Scenario.Watch();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var off = new Dictionary<float, float>();
        var south = new Dictionary<float, float>();
        Vector2? spotAtTheBar = null, spotAway = null;
        var mainTanksSpot = Vector2.Zero;
        var run = AtAlpha.Run(MainTank, probe: p =>
        {
            watch.See(p);
            rows = p.Fake.Timeline.Rows;
            var him = Stage.Fight(p).Alexander;
            if (p.Crossed(2.1f)) spotAtTheBar = Stage.Flat(him.Enemy!.Position);
            if (p.Crossed(20f))
            {
                mainTanksSpot = Stage.Flat(p.Member(MainTank)!.Position);
                TimelineRun.Place(p.World, MainTank, 12f, 0f);
            }
            if (p.Crossed(25f)) TimelineRun.Place(p.World, MainTank, mainTanksSpot.X, mainTanksSpot.Y);
            if (p.Crossed(35.1f)) spotAway = Stage.Flat(him.Enemy!.Position);
            foreach (var at in new[] { 1.9f, 52f })
                if (p.Crossed(at) && him.Enemy is { } enemy && him.Target is { } target)
                    off[at] = Turn(enemy.Rotation, new Placement(enemy.Position, 0f).Face(target.Position).Rotation);
            foreach (var at in new[] { 2.1f, 10f, 21f, 30f, 35.1f })
                if (p.Crossed(at)) south[at] = Turn(him.Enemy!.Rotation, P4Geometry.AlexanderFacesForAFateProjection);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(off, Has.Count.EqualTo(2));
            Assert.That(off.Values, Is.All.EqualTo(0f).Within(0.05f), "on his target before the bar and once back");
            Assert.That(south.Keys, Is.EqualTo(new[] { 2.1f, 10f, 21f, 30f, 35.1f }));
            Assert.That(south.Values, Is.All.EqualTo(0f).Within(0.01f), "south from the bar to the warp-out");
            Assert.That(spotAway, Is.EqualTo(spotAtTheBar), "on his spot");
            var alexander = watch.Spawned(P4ActorId.PerfectAlexanderBase).First();
            var bar = rows.Single(row => row["kind"] == "cast" && row["actor"] == alexander && row["id"] == P4ActionId.FateProjectionAlpha.ToString());
            Assert.That(Turn(Float(bar["rot"]), P4Geometry.AlexanderFacesForAFateProjection), Is.EqualTo(0f).Within(0.01f), "the bar cast facing south");
        });
    }

    private static float Turn(float from, float to) => MathF.Abs(MathF.IEEERemainder(to - from, MathF.Tau));

    // -- The warps --

    // The player, a human off tank on the stage, presses Provoke as he is away and again once he is back.
    [Test]
    public void AwayHeIsUntargetableAndUnlistedAndHearsNoProvokeAndBackHeTakesTheMainTank()
    {
        var watch = new Scenario.Watch();
        (bool Targetable, bool Listed) away = (true, true), back = (false, false);
        PartyRole? targetAway = null, targetBack = null, targetAfterTheProvoke = null;
        var run = new Stage { First = Alpha, Last = Alpha, HumanUntil = 200f }.Run(OffTank, stopAt: 51f, probe: p =>
        {
            watch.See(p);
            var him = Stage.Fight(p).Alexander;
            if (p.Crossed(35.25f)) away = (him.Enemy!.Targetable, him.Enemy.InEnemyList);
            if (p.Crossed(39.4f)) Provoke(p);
            if (p.Crossed(40.0f)) targetAway = Seat(p, him.Target);
            if (p.Crossed(49.5f))
            {
                back = (him.Enemy!.Targetable, him.Enemy.InEnemyList);
                targetBack = Seat(p, him.Target);
            }
            if (p.Crossed(49.6f)) Provoke(p);
            if (p.Crossed(49.6f + P4Duration.ProvokeTakesHold + 0.05f)) targetAfterTheProvoke = Seat(p, him.Target);
        });

        Assert.That(run.Passed, run.ToString);
        var alexander = watch.Spawned(P4ActorId.PerfectAlexanderBase).First();
        var timelines = watch.ActorControls(alexander, 0x197);
        Assert.Multiple(() =>
        {
            Assert.That(timelines.Where(row => Convert.ToUInt32(row.Argument, 16) == ActionTimelineId.WarpStart).Select(row => row.At),
                Is.EqualTo(new[] { 35.28f }).Within(0.05f), "he warps out, after turning untargetable at 35.19");
            Assert.That(timelines.Where(row => Convert.ToUInt32(row.Argument, 16) == ActionTimelineId.WarpEnd).Select(row => row.At),
                Is.EqualTo(new[] { 49.44f }).Within(0.05f), "and in, after turning targetable at 49.35");
            Assert.That(away, Is.EqualTo((false, false)), "untargetable and off the enemy list while away");
            Assert.That(targetAway, Is.EqualTo(MainTank), "a Provoke while away is not heard");
            Assert.That(back, Is.EqualTo((true, true)), "targetable and listed once back");
            Assert.That(targetBack, Is.EqualTo(MainTank), "on the main tank");
            Assert.That(targetAfterTheProvoke, Is.EqualTo(OffTank), "a Provoke once back is heard");
        });
    }

    // -- The Plaints --

    // The defamation, R1, on its spot; MT, which holds nothing, is put 29.9 or 30.1 y from it at 40.0 and back on its
    // clump at 42.5, after the defamation went off: decided at the hit, its death shows 0.7 s later wherever it stands then.
    [TestCase(29.9f, true)]
    [TestCase(30.1f, false)]
    public void ANothingWithin30YalmsOfTheDefamationDiesAsItGoesOff(float apart, bool dies)
    {
        var stage = StillSecond;
        bool? aliveJustBefore = null;
        var run = stage.Run(MeleeDpsB, probe: p =>
        {
            if (p.Crossed(ObloquyGoesOff + APlaintsDeathsShowAfter - 0.1f)) aliveJustBefore = p.Member(MainTank)!.IsAlive();
        }, takeovers: [new Takeover(40f, AwayFromTheDefamation(stage, apart), Bot: MainTank), new Takeover(42.5f, stage.SharedSentencesSpot, Bot: MainTank)]);

        if (!dies)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(aliveJustBefore, Is.True, "alive until its death shows");
        Assert.That(Deaths(run), Is.EqualTo(new[] { (MainTank, (uint?)TeaPlaintIds.Obloquy, ObloquyGoesOff + APlaintsDeathsShowAfter, TeaPlaints.CaughtInADefamation) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // H2, an Assault, is put 3.9 or 4.1 y from R2, the Shared Sentence, toward its own clump at 40.0, and back on its clump
    // at 43.0, after the Shared Sentence and before its own Severity: it dies of the Shared Sentence, ahead of its own.
    [TestCase(3.9f, true)]
    [TestCase(4.1f, false)]
    public void AnAssaultInTheSharedSentenceDiesOfItsSecondHit(float apart, bool dies)
    {
        var stage = StillSecond;
        var at = stage.SharedSentencesSpot + apart * Vector2.Normalize(stage.AssaultsSpot - stage.SharedSentencesSpot);
        var run = stage.Run(MeleeDpsB, takeovers: [new Takeover(40f, at, Bot: ShieldHealer), new Takeover(43f, stage.AssaultsSpot, Bot: ShieldHealer)]);

        if (!dies)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(Deaths(run), Is.EqualTo(new[] { (ShieldHealer, (uint?)TeaPlaintIds.Solidarity, SolidarityGoesOff + APlaintsDeathsShowAfter, TeaPlaints.AggravatedAssaultHitAgain) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // H2, an Assault, 29.9 y from the defamation: the Obloquy check comes first.
    [Test]
    public void AnAssaultNearTheDefamationDiesOfIt()
    {
        var stage = StillSecond;
        var run = stage.Run(MeleeDpsB, takeovers: [new Takeover(40f, AwayFromTheDefamation(stage, 29.9f), Bot: ShieldHealer),
            new Takeover(42.5f, stage.AssaultsSpot, Bot: ShieldHealer)]);

        Assert.That(Deaths(run), Is.EqualTo(new[] { (ShieldHealer, (uint?)TeaPlaintIds.Obloquy, ObloquyGoesOff + APlaintsDeathsShowAfter, TeaPlaints.CaughtInADefamation) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // The nothings MT, OT and H1 stand with R2, the Shared Sentence: two of them are put on the Assaults' clump at 40.0,
    // or one, or one with the off tank under its invulnerability making the third, and back at 43.0, after it went off.
    [TestCase(2, false, true)]
    [TestCase(1, false, false)]
    [TestCase(1, true, false)]
    public void TheSharedSentenceNeedsThree(int leave, bool invulnerableThird, bool dies)
    {
        var stage = StillSecond;
        var takeovers = new[] { MainTank, RegenHealer }.Take(leave)
            .SelectMany(seat => new[] { new Takeover(40f, stage.AssaultsSpot, Bot: seat), new Takeover(43f, stage.SharedSentencesSpot, Bot: seat) })
            .OrderBy(takeover => takeover.At).ToArray();
        var run = stage.Run(MeleeDpsB, probe: p =>
        {
            if (invulnerableThird && p.Crossed(40f)) Stage.Scenario(p).Presses!.Invulnerability(p.Member(OffTank)!);
        }, takeovers: takeovers);

        if (!dies)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(Deaths(run), Is.EquivalentTo(new[] { OffTank, CasterDps }
                .Select(seat => (seat, (uint?)TeaPlaintIds.Solidarity, SolidarityGoesOff + APlaintsDeathsShowAfter, TeaPlaints.SharedSentenceTooFew)))
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // A holder dead by the Plaints takes its own with it: R1 the defamation, with MT 20 y from it; R2 the Shared Sentence,
    // with only MT left by it; or H2, an Assault, beside R2. The stage kills it at 41.5, so the run freezes after the
    // Plaints' deaths would show.
    [TestCase(TeaP4AlphaRole.Defamation)]
    [TestCase(TeaP4AlphaRole.SharedSentence)]
    [TestCase(TeaP4AlphaRole.AggravatedAssault)]
    public void ADeadHoldersPlaintGoesOffForNobody(TeaP4AlphaRole role)
    {
        var stage = StillSecond;
        var holder = stage.AlphaSeat(role);
        Takeover[] takeovers = role switch
        {
            TeaP4AlphaRole.Defamation => [new Takeover(40f, AwayFromTheDefamation(stage, 20f), Bot: MainTank), new Takeover(42.5f, stage.SharedSentencesSpot, Bot: MainTank)],
            TeaP4AlphaRole.SharedSentence => new[] { OffTank, RegenHealer }.Select(seat => new Takeover(40f, stage.AssaultsSpot, Bot: seat)).ToArray(),
            _ => [new Takeover(40f, stage.SharedSentencesSpot, Bot: holder)],
        };
        var watch = new Scenario.Watch();
        var run = stage.Run(MeleeDpsB, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(41.5f)) p.Member(holder)!.Die(SimCharacterDeathExtensions.Environment, "the test");
        }, takeovers: takeovers);

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { holder }), run.ToString);
        var plaint = role switch
        {
            TeaP4AlphaRole.Defamation => TeaPlaintIds.Obloquy,
            TeaP4AlphaRole.SharedSentence => TeaPlaintIds.Solidarity,
            _ => TeaPlaintIds.Severity,
        };
        Assert.That(watch.Sent("ability", plaint), Has.Count.EqualTo(role == TeaP4AlphaRole.AggravatedAssault ? 2 : 0), "none for the dead holder");
    }

    // Physical Vulnerability Up for 10.96 s and Magic Vulnerability Up for 3.96 s on the defamation, on the four in the
    // Shared Sentence and on each Assault, each as its own Plaint goes off; and nothing on anyone before the first.
    [Test]
    public void ThePlaintsLeaveTheirVulnerabilitiesOnTheirHolders()
    {
        var stage = AtAlpha;
        var watch = new Scenario.Watch();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = stage.Run(MainTank, stopAt: 50f, probe: p =>
        {
            watch.See(p);
            rows = p.Fake.Timeline.Rows;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var seat in PerRole.All)
            {
                var at = stage.AlphaRoleOf(seat) switch
                {
                    TeaP4AlphaRole.Defamation => ObloquyGoesOff,
                    TeaP4AlphaRole.AggravatedAssault => SeverityGoesOff,
                    _ => SolidarityGoesOff,
                };
                Assert.That(watch.Gained(seat, TeaPlaintIds.PhysicalVulnerabilityUp),
                    Is.EqualTo(new[] { (at, TeaPlaintRules.SeverityPhysicalVulnerability) }).Using<(float, float)>(TimeAndSeconds), $"{seat}'s 695");
                Assert.That(watch.Gained(seat, TeaPlaintIds.MagicVulnerabilityUp),
                    Is.EqualTo(new[] { (at, TeaPlaintRules.SeverityMagicVulnerability) }).Using<(float, float)>(TimeAndSeconds), $"{seat}'s 1138");
            }
            var seats = PerRole.All.Select(watch.ActorOf).ToHashSet();
            Assert.That(rows.Where(row => row["kind"] == "status_gain" && seats.Contains(row["actor"]) && Float(row["t"]) is > 1f and < ObloquyGoesOff - 0.05f),
                Is.Empty, "no status on anyone before the Plaints");
        });
    }

    // -- The crosses --

    // MT is put, after the Plaints, 7.9 or 8.1 y off the first or second firing clone's line, in no other cross; or, after
    // the second has fired, 7.9 or 8.1 y off the third's line, or into the second's side arm (7.5 y along its facing from
    // it, 9 y off its line) after the first has fired.
    [TestCase(0, 7.9f, true)]
    [TestCase(0, 8.1f, false)]
    [TestCase(1, 7.9f, true)]
    [TestCase(1, 8.1f, false)]
    [TestCase(2, 7.9f, true)]
    [TestCase(2, 8.1f, false)]
    public void ASeatWithinEightYalmsOfAFiringClonesLineDiesAsItFires(int nth, float off, bool dies)
    {
        var stage = StillSecond;
        var bearing = TeaP4Clones.FiringOrder(stage.SafeCloneBearing)[nth];
        var along = Stage.OnBearing(1f, bearing);
        var normal = new Vector2(-along.Y, along.X);
        var at = nth switch
        {
            0 => -13f * along - off * normal,
            1 => -13f * along + off * normal,
            _ => off * normal,
        };
        var putAt = nth == 2 ? 44.0f : 42.5f;
        var run = stage.Run(MeleeDpsB, takeovers: new Takeover(putAt, at, Bot: MainTank));

        if (!dies)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(Deaths(run), Is.EqualTo(new[] { (MainTank, (uint?)P4ActionId.Sacrament, CrossesFire[nth] + ACrossDeathShowsAfter, TeaP4Actions.CaughtInASacrament) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    [Test]
    public void ASeatInAFiringClonesSideArmDiesAsItFires()
    {
        var stage = StillSecond;
        var bearing = TeaP4Clones.FiringOrder(stage.SafeCloneBearing)[1];
        var along = Stage.OnBearing(1f, bearing);
        var run = stage.Run(MeleeDpsB, takeovers: new Takeover(43.5f, 16f * along + 9f * new Vector2(-along.Y, along.X), Bot: MainTank));

        Assert.That(Deaths(run), Is.EqualTo(new[] { (MainTank, (uint?)P4ActionId.Sacrament, CrossesFire[1] + ACrossDeathShowsAfter, TeaP4Actions.CaughtInASacrament) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    [Test]
    public void ASeatOnTheSafeClonesLineLives()
    {
        var stage = StillSecond;
        var run = stage.Run(MeleeDpsB, takeovers: new Takeover(42.5f, Stage.OnBearing(13f, stage.SafeCloneBearing), Bot: MainTank));

        Assert.That(run.Passed, run.ToString);
    }

    // MT, under its invulnerability from 40.0, stands in the middle, in every cross and 17.2 y from the defamation.
    [Test]
    public void ATankUnderItsInvulnerabilityLivesThroughTheDefamationAndTheCrosses()
    {
        var run = StillSecond.Run(MeleeDpsB, probe: p =>
        {
            if (p.Crossed(40f)) Stage.Scenario(p).Presses!.Invulnerability(p.Member(MainTank)!);
        }, takeovers: new Takeover(40.05f, Vector2.Zero, Bot: MainTank));

        Assert.That(run.Passed, run.ToString);
    }

    // -- The orders --

    // The player, MT, stands still from 38.0 under the first Motion; the bots stop where they are at 39.0 too.
    [Test]
    public void ThePlayerStandingStillUnderTheFirstMotionDiesAndTheBotsNever()
    {
        var run = AtAlpha.Run(MainTank, probe: p =>
        {
            if (!p.Crossed(39.0f)) return;
            foreach (var seat in PerRole.All.Where(seat => seat != MainTank)) p.Member(seat)!.StopMoving();
        }, takeovers: new Takeover(38f, null));

        Assert.That(Deaths(run), Is.EqualTo(new[] { (MainTank, (uint?)P4ActionId.OrdainedMotionFailed, FirstOrderResolves, TeaP4Ordained.StoodStillUnderMotion) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // The player, H2, holds its movement key from 42.5 under the second Stillness.
    [Test]
    public void ThePlayerMovingUnderTheSecondStillnessDies()
    {
        var run = StillSecond.Run(ShieldHealer, probe: p =>
        {
            if (p.Crossed(42.5f)) p.HoldMovementInput();
        }, takeovers: new Takeover(42f, null));

        Assert.That(Deaths(run), Is.EqualTo(new[] { (ShieldHealer, (uint?)P4ActionId.OrdainedStillnessFailed, SecondOrderResolves, TeaP4Ordained.MovedUnderStillness) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // -- The first busters --

    // H1 is put 1.5 y south of the main tank before the first hit.
    [Test]
    public void ANonTankInCapitalPunishmentDiesAlone()
    {
        var run = AtAlpha.Run(MeleeDpsB, takeovers: new Takeover(60f, Stage.UptimeLayout[MainTank] + new Vector2(0f, 1.5f), Bot: RegenHealer));

        Assert.That(Deaths(run), Is.EqualTo(new[] { (RegenHealer, (uint?)P4ActionId.CapitalPunishmentHit, CapitalPunishmentHits[0], TeaP4Busters.NonTankInCapitalPunishment) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // The off tank is put 4.1 y east of the main tank: the main tank takes every hit alone, each naming it alone, and lives.
    [Test]
    public void AMainTankLeftAloneInTheHitsLives()
    {
        var watch = new Scenario.Watch();
        var run = AtAlpha.Run(MeleeDpsB, probe: watch.See, takeovers: new Takeover(55f, Stage.UptimeLayout[MainTank] + new Vector2(4.1f, 0f), Bot: OffTank));

        Assert.That(run.Passed, run.ToString);
        Assert.That(watch.Sent("ability", P4ActionId.CapitalPunishmentHit).Select(hit => hit.Hits).ToList(), Has.Count.EqualTo(3).And.All.EqualTo(new[] { MainTank }));
    }

    private static Stage HumanTank(bool userActions = true, bool mitigation = true)
        => new() { First = Alpha, Last = Alpha, HumanUntil = 200f, UserActionsEnabled = userActions, Configure = config => config.EnableTankMitigation = mitigation };

    // The player, a human main tank on its warrior, presses nothing for the first busters.
    [Test]
    public void AHumanMainTankShortOfMitigationDiesAtTheFirstHit()
    {
        var run = HumanTank().Run(MainTank);

        Assert.That(Deaths(run), Is.EqualTo(new[] { (MainTank, (uint?)P4ActionId.CapitalPunishmentHit, CapitalPunishmentHits[0], TeaP4Busters.CapitalPunishmentWithoutMitigation) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // The player, a human off tank on its paladin, presses nothing: it dies at the first hit, and the main tank takes the
    // later two alone and lives, Punishment going to it; from the start too.
    [TestCase(Alpha)]
    [TestCase(FinalWord)]
    public void AHumanOffTankShortOfMitigationLeavesTheMainTankAloneInTheLaterHits(TeaP4PerfectAlexanderPart first)
    {
        var stage = new Stage { First = first, Last = Alpha, HumanUntil = 300f, UserActionsEnabled = true, Configure = config => config.EnableTankMitigation = true };
        var watch = new Scenario.Watch();
        var run = stage.Run(OffTank, probe: watch.See);

        var start = stage.C(Alpha, 0f);
        Assert.That(Deaths(run), Is.EqualTo(new[]
        {
            (OffTank, (uint?)P4ActionId.CapitalPunishmentHit, start + CapitalPunishmentHits[0], TeaP4Busters.CapitalPunishmentWithoutMitigation),
        }).Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
        Assert.That(watch.Sent("ability", P4ActionId.CapitalPunishmentHit).Skip(1).Select(hit => hit.Hits), Has.All.EqualTo(new[] { MainTank }));
        Assert.That(watch.Bars(P4ActionId.Punishment), Has.Count.EqualTo(1), "Punishment at the main tank");
    }

    // The same human main tank on another job, with "Require tank mitigation" off, or with "Resolve your own actions" off.
    [TestCase(JobId.WhiteMage, true, true)]
    [TestCase(JobId.Warrior, false, true)]
    [TestCase(JobId.Warrior, true, false)]
    public void AHumanMainTankIsNotAskedForMitigationOffItsJobOrWithASettingOff(JobId job, bool mitigation, bool userActions)
    {
        var run = HumanTank(userActions, mitigation).Run(MainTank, probe: p =>
        {
            if (p.Crossed(0.5f)) p.Fake.BattleCharas.Player.ClassJob = (byte)job;
        });

        Assert.That(run.Passed, run.ToString);
    }

    // The human main tank, on a dark knight under The Blackest Night alone, lives the first hit and dies at the second, its
    // shield spent; under Rampart it lives all three.
    [TestCase(JobId.DarkKnight, (ushort)1178, true)]
    [TestCase(JobId.Warrior, (ushort)1191, false)]
    public void AShieldCarriesOneHitAndRampartAllThree(JobId job, ushort status, bool dies)
    {
        var run = HumanTank().Run(MainTank, probe: p =>
        {
            if (p.Crossed(0.5f)) p.Fake.BattleCharas.Player.ClassJob = (byte)job;
            if (p.Crossed(60f)) p.Member(MainTank)!.AddStatus(status, 20f);
        });

        if (!dies)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(Deaths(run), Is.EqualTo(new[] { (MainTank, (uint?)P4ActionId.CapitalPunishmentHit, CapitalPunishmentHits[1], TeaP4Busters.CapitalPunishmentWithoutMitigation) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // The player, a human main tank on its warrior, presses nothing but its invulnerability, at 59.0, and the off tank is
    // put 10 y east of it: alone and short of mitigation, it lives every hit.
    [Test]
    public void AnInvulnerableHumanMainTankAloneAndShortOfMitigationLives()
    {
        var run = HumanTank().Run(MainTank, probe: p =>
        {
            if (p.Crossed(59f)) Stage.Scenario(p).Presses!.Invulnerability(p.Member(MainTank)!);
        }, takeovers: new Takeover(59f, Stage.UptimeLayout[MainTank] + new Vector2(10f, 0f), Bot: OffTank));

        Assert.That(run.Deaths.Where(death => death.Time < PunishmentDecides), Is.Empty, run.ToString);
    }

    // The off tank Provokes at 60.9, between the first hit and the second: the second and third go round it, and
    // Punishment is cast at it.
    [Test]
    public void AProvokeInsideTheSetMovesTheHitsStillToComeAndPunishment()
    {
        var watch = new Scenario.Watch();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = AtAlpha.Run(MeleeDpsB, probe: p =>
        {
            watch.See(p);
            rows = p.Fake.Timeline.Rows;
            if (p.Crossed(60.9f)) Stage.Scenario(p).Presses!.Provoke(p.Member(OffTank)!, Stage.Fight(p).Alexander.Enemy!);
        });

        Assert.That(run.Passed, run.ToString);
        var hits = Rows(rows, "ability", P4ActionId.CapitalPunishmentHit);
        Assert.That(hits.Select(hit => watch.SeatOf(hit.Target)), Is.EqualTo(new[] { MainTank, OffTank, OffTank }), "the hits still to come round the off tank");
        Assert.That(watch.SeatOf(Rows(rows, "cast", P4ActionId.Punishment).Single().Target), Is.EqualTo(OffTank), "and Punishment at it");
    }

    // H1 is put 4.9 or 5.1 y south of the main tank as Punishment's bar runs.
    [TestCase(4.9f, true)]
    [TestCase(5.1f, false)]
    public void ASeatNearPunishmentsTargetDies(float apart, bool dies)
    {
        var run = AtAlpha.Run(MeleeDpsB, takeovers: new Takeover(65f, Stage.UptimeLayout[MainTank] + new Vector2(0f, apart), Bot: RegenHealer));

        if (!dies)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(Deaths(run), Is.EqualTo(new[] { (RegenHealer, (uint?)P4ActionId.Punishment, PunishmentDecides, TeaP4Busters.InOrdainedPunishment) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // The stage gives the main tank Physical Vulnerability Up at 65.0.
    [Test]
    public void PunishmentKillsAVulnerableTarget()
    {
        var run = AtAlpha.Run(MeleeDpsB, probe: p =>
        {
            if (p.Crossed(65f)) p.Member(MainTank)!.AddStatus(TeaPlaintIds.PhysicalVulnerabilityUp, 10f);
        });

        Assert.That(Deaths(run), Is.EqualTo(new[] { (MainTank, (uint?)P4ActionId.Punishment, PunishmentDecides, TeaP4Busters.PunishmentOnAVulnerableTarget) })
            .Using<(PartyRole, uint?, float, string)>(SameDeath), run.ToString);
    }

    // The main tank is killed at 61.5, before Punishment's line (no bar), or at 64.0, inside its bar (nothing decided: H1
    // 3 y from it lives, and nobody takes the debuff).
    [TestCase(61.5f)]
    [TestCase(64.0f)]
    public void PunishmentAtADeadTargetDecidesNothing(float killedAt)
    {
        var watch = new Scenario.Watch();
        var run = AtAlpha.Run(MeleeDpsB, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(killedAt)) p.Member(MainTank)!.Die(SimCharacterDeathExtensions.Environment, "the test");
        }, takeovers: new Takeover(65f, Stage.UptimeLayout[MainTank] + new Vector2(0f, 3f), Bot: RegenHealer));

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MainTank }), run.ToString);
        Assert.That(watch.Bars(P4ActionId.Punishment), killedAt < 61.83f ? Is.Empty : Has.Count.EqualTo(1));
        Assert.That(PerRole.All.SelectMany(seat => watch.Gained(seat, TeaPlaintIds.PhysicalVulnerabilityUp)).Where(gained => gained.At > 50f), Is.Empty,
            "nobody takes the debuff");
    }

    // -- The client --

    // A spawned actor arrives that many frames on, as the engine's: each projection and clone was spawned 2 s ahead, so
    // each is tethered and shown on time.
    [TestCase(8)]
    [TestCase(15)]
    public void AClientThatHasTheActorsLateStillShowsEveryProjectionAndClone(int frames)
    {
        var watch = new Scenario.Watch();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var projections = new Dictionary<PartyRole, string>();
        var clones = new List<string>();
        var drawn = new List<(string Actor, float At, bool Drawn)>();
        var run = AtAlpha.Run(MainTank, probe: p =>
        {
            watch.See(p);
            rows = p.Fake.Timeline.Rows;
            if (p.Crossed(1f)) p.Fake.BattleCharas.PacketSpawnFrames = (frames, frames);
            if (p.Crossed(8.3f))
            {
                foreach (var seat in PerRole.All)
                    if (Stage.Fight(p).Projections.ProjectionOf(seat) is { } projection)
                        projections[seat] = Actor(projection);
                clones.AddRange(P4Geometry.AlphaCloneBearings.Select(bearing => Stage.Fight(p).Clones.On(bearing)).OfType<SimEnemy>().Select(Actor));
            }
            foreach (var (at, actors) in new[] { (8.12f, (IEnumerable<SimEnemy?>)PerRole.All.Select(Stage.Fight(p).Projections.ProjectionOf)),
                         (8.17f, P4Geometry.AlphaCloneBearings.Select(Stage.Fight(p).Clones.On)) })
                foreach (var after in new[] { 0.02f, 0.02f + ScenarioRun.FrameSeconds })
                    if (p.Crossed(at + after))
                        drawn.AddRange(actors.OfType<SimEnemy>().Select(enemy => (Actor(enemy), at + after, enemy.Proxy?.IsDrawObjectVisible ?? false)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(projections.Keys, Is.EquivalentTo(PerRole.All), "every projection there by its tether");
            foreach (var seat in PerRole.All)
            {
                var arguments = Arguments(rows, watch.ActorOf(seat), 0x23).Single();
                Assert.That(arguments[2], Is.EqualTo(Scenario.Watch.EntityId(projections[seat])).And.Not.Zero, $"{seat}'s tether names its own projection");
                Assert.That(WarpEnds(rows, projections[seat]), Is.EqualTo(new[] { 8.12f }).Within(0.05f), $"{seat}'s projection shown");
            }
            Assert.That(clones, Has.Count.EqualTo(4));
            foreach (var clone in clones) Assert.That(WarpEnds(rows, clone).First(), Is.EqualTo(8.17f).Within(0.05f), "each clone shown");
            Assert.That(drawn, Has.Count.EqualTo(2 * (8 + 4)));
            Assert.That(drawn, Has.All.Matches<(string, float, bool Drawn)>(d => d.Drawn), "drawn by then and a frame later");
        });
    }

    // -- Helpers --

    private sealed record Row(float At, string Actor, string Target, Vector2 Position);

    private static IReadOnlyList<Row> Rows(IReadOnlyList<Dictionary<string, string>> rows, string kind, uint actionId)
    {
        var origin = TeaZone.Instance.Origin;
        return rows.Where(row => row["kind"] == kind && row["id"] == actionId.ToString(CultureInfo.InvariantCulture))
            .Select(row => new Row(Float(row["t"]), row["actor"], row.GetValueOrDefault("target", ""),
                new Vector2(Float(row["x"]) - origin.X, Float(row["z"]) - origin.Z)))
            .ToList();
    }

    // Each ActorControl of `category` sent to `actor`, its arguments in order.
    private static IEnumerable<uint[]> Arguments(IReadOnlyList<Dictionary<string, string>> rows, string actor, uint category)
        => rows.Where(row => row["kind"] is "ac" or "ac_self" && row["actor"] == actor && row["id"] == $"0x{category:X}")
            .Select(row => row["p"].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(argument => Convert.ToUInt32(argument, 16)).ToArray());

    private static IEnumerable<float> WarpEnds(IReadOnlyList<Dictionary<string, string>> rows, string actor) => Timelines(rows, actor, ActionTimelineId.WarpEnd);

    private static IEnumerable<float> WarpStarts(IReadOnlyList<Dictionary<string, string>> rows, string actor) => Timelines(rows, actor, ActionTimelineId.WarpStart);

    private static IEnumerable<float> Timelines(IReadOnlyList<Dictionary<string, string>> rows, string actor, ushort timeline)
        => rows.Where(row => row["kind"] is "ac" or "ac_self" && row["actor"] == actor && row["id"] == "0x197"
                             && Convert.ToUInt32(row["p"].Split(',')[0], 16) == timeline)
            .Select(row => Float(row["t"]));

    private static string Actor(SimCharacter character) => character.EntityId.ToString("X8");

    private static PartyRole? Seat(ScenarioProbe p, SimCharacter? target)
        => PerRole.All.Where(seat => target is not null && ReferenceEquals(p.Member(seat), target)).Select(seat => (PartyRole?)seat).FirstOrDefault();

    private static void Provoke(ScenarioProbe p)
        => p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.Provoke,
            (ulong)Stage.Fight(p).Alexander.Enemy!.GameObjectId));

    // On the line from the defamation's spot through the middle.
    private static Vector2 AwayFromTheDefamation(Stage stage, float apart)
        => stage.DefamationsSpot - apart * Vector2.Normalize(stage.DefamationsSpot);

    private static void AssertBars(IReadOnlyList<(float At, string Actor, float Bar)> bars, (float At, string Actor, float Bar)[] expected, string what)
        => Assert.That(bars, Is.EqualTo(expected).Using<(float, string, float)>(
            (a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2 && MathF.Abs(a.Item3 - b.Item3) < 0.05f), what);

    private static IEnumerable<(PartyRole Seat, uint? ActionId, float At, string Reason)> Deaths(ScenarioRun run)
        => run.Deaths.Select(death => (death.Role, death.ActionId, death.Time, TeaP4OrdainedTests.Reason(death.Cause)));

    private static bool SameDeath((PartyRole, uint?, float, string) a, (PartyRole, uint?, float, string) b)
        => a.Item1 == b.Item1 && a.Item2 == b.Item2 && MathF.Abs(a.Item3 - b.Item3) < 0.1f && a.Item4 == b.Item4;

    private static bool TimeAndActor((float At, string Actor) a, (float At, string Actor) b) => MathF.Abs(a.At - b.At) < 0.05f && a.Actor == b.Actor;

    private static bool TimeAndSeconds((float At, float Seconds) a, (float At, float Seconds) b)
        => MathF.Abs(a.At - b.At) < 0.05f && MathF.Abs(a.Seconds - b.Seconds) < 0.1f;

    private static Func<Vector2, Vector2, bool> Near(float within) => (a, b) => Vector2.Distance(a, b) < within;

    private static float Float(string value) => float.Parse(value, CultureInfo.InvariantCulture);
}
