using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// Fate Projection's projections and Fate Calibration's clones on a real Perfect Alexander, the pieces without a
// scenario. Every seat stands on a ring 10 y out from 0.1. The client has each spawned actor only some frames after its
// spawn (FakeBattleCharas.PacketSpawnFrames, set at 0.05), as in game, and drops what is sent to it before.
public class TeaP4ProjectionsTests
{
    private const float TethersAt = 3f;
    private const float ShownAt = 4.2f;
    private const float SpawnedAt = TethersAt - P4Duration.SpawnedAheadOfItsShow;
    private const string Tether = "0x23";
    private const string TetherCleared = "0x2F";
    private const string ActionTimeline = "0x197";
    private const string FadeOut = "0x25F";
    private const string Death = "0xE";
    // A leaving projection dies, its body faded a second later and taken away as the fade ends.
    private const float TheBodyGoesAfter = 1f + 1.7f;

    private static readonly PartyRole[] Dealt = [OffTank, CasterDps, MeleeDpsA, MainTank, ShieldHealer, RegenHealer, MeleeDpsB, PhysRangedDps];

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> Ring
        = PerRole.All.ToDictionary(role => role, role => Flat(TeaConstants.Geometry.OnCompass((int)role * 45f, 10f)));

    // Along the safe clone's bearing, 15 y out, where none of the other three crosses reaches.
    private static readonly IReadOnlyDictionary<PartyRole, Vector2> BesideTheSafeCloneNorthNorthWest
        = PerRole.All.ToDictionary(role => role, _ => Flat(TeaConstants.Geometry.OnCompass(337.5f, 15f)));

    // -- The projections --

    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void EachLivingSeatsProjectionIsSpawnedHiddenOnItTwoSecondsBeforeItsTether(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) => fight.Projections.Project(TethersAt, ShownAt, Dealt), (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var spawns = SpawnRows(run, P4ActorId.Projection);
        Assert.That(spawns, Has.Count.EqualTo(8));
        Assert.Multiple(() =>
        {
            for (var nth = 0; nth < 8; nth++)
            {
                var spawn = spawns[nth];
                Assert.That(Time(spawn), Is.EqualTo(SpawnedAt).Within(TimelineRun.FrameLate), "spawned 2.0 s before the tethers");
                Assert.That(Flat(Position(run, spawn)), Is.EqualTo(Ring[Dealt[nth]]).Using<Vector2>(Near),
                    $"{Dealt[nth]}'s, in the dealt order");
                Assert.That(spawn["detail"], Does.Contain("visibility=HiddenUntilShown").And.Contain("battalion=0")
                    .And.Contain("targetable=0").And.Contain("enemy_list=Never"));
            }
        });
    }

    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void EachTetherGoesFromItsPlayerToItsOwnProjectionInTheDealtOrderAtTheTethersTime(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) => fight.Projections.Project(TethersAt, ShownAt, Dealt), (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var projections = run.Result.Spawned(P4ActorId.Projection);
        var tethers = Tethers(run).ToList();
        Assert.That(tethers.Select(tether => run.Seat(tether["actor"])), Is.EqualTo(Dealt), "from each player, in the dealt order");
        Assert.Multiple(() =>
        {
            for (var nth = 0; nth < tethers.Count; nth++)
            {
                Assert.That(Time(tethers[nth]), Is.EqualTo(TethersAt).Within(TimelineRun.FrameLate));
                Assert.That(Target(tethers[nth]), Is.Not.Zero, "the client had the projection by then");
                Assert.That(Target(tethers[nth]), Is.EqualTo(uint.Parse(projections[nth], NumberStyles.HexNumber)), $"{Dealt[nth]}'s own projection");
            }
        });
    }

    // The main tank steps 6 y south-east at 2.0, after its projection was spawned, and 10 y west at 3.5: the projection is
    // stood on it as the tethers are drawn, facing as it faces, and again as every projection shows by a warp-in at 4.2,
    // not before.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void EachProjectionIsStoodOnItsPlayerAsTheTethersAreDrawnAndAgainAsItIsShownByAWarpIn(int fromFrames, int toFrames)
    {
        var facing = 0f;
        var run = Run((world, fight) =>
        {
            fight.Projections.Project(TethersAt, ShownAt, Dealt);
            world.Events.Add(2f, () => TimelineRun.Place(world, MainTank, 5f, 9f));
            world.Events.Add(2.5f, () => facing = world.Party.Get(MainTank)!.Rotation);
            world.Events.Add(3.5f, () => TimelineRun.Place(world, MainTank, -5f, 9f));
        }, (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var mainTanks = run.Result.Spawned(P4ActorId.Projection)[Array.IndexOf(Dealt, MainTank)];
        var stood = run.Result.Rows.Where(row => row["kind"] == "set_pos" && row["actor"] == mainTanks).ToList();
        Assert.That(stood.Select(Time), Is.EqualTo(new[] { TethersAt, ShownAt }).Within(TimelineRun.FrameLate));
        Assert.Multiple(() =>
        {
            Assert.That(Flat(Position(run, stood[0])), Is.EqualTo(new Vector2(5f, 9f)).Using<Vector2>(Near));
            Assert.That(float.Parse(stood[0]["rot"], CultureInfo.InvariantCulture), Is.EqualTo(facing).Within(0.001f));
            Assert.That(Flat(Position(run, stood[1])), Is.EqualTo(new Vector2(-5f, 9f)).Using<Vector2>(Near));
        });
        var warps = run.Result.Rows.Where(row => row["id"] == ActionTimeline && run.Result.Spawned(P4ActorId.Projection).Contains(row["actor"])).ToList();
        Assert.That(warps, Has.Count.EqualTo(8));
        Assert.That(warps.Select(P), Has.All.EqualTo($"0x{ActionTimelineId.WarpEnd:X}"));
        Assert.That(warps.Select(Time), Has.All.EqualTo(ShownAt).Within(TimelineRun.FrameLate));
    }

    // R2 dies at 0.5, before the spawn, and the off tank at 2.0, between the spawn and the tethers.
    [Test]
    public void ASeatDeadBeforeTheSpawnHasNoProjectionAndOneDeadBeforeTheTethersHasItsTakenAway()
    {
        var run = Run((world, fight) =>
        {
            fight.Projections.Project(TethersAt, ShownAt, Dealt);
            world.Events.Add(0.5f, () => Kill(world, CasterDps));
            world.Events.Add(2f, () => Kill(world, OffTank));
        }, (8, 8));

        Assert.That(run.Result.Deaths.Select(death => death.Role), Is.EqualTo(new[] { CasterDps, OffTank }), run.Result.ToString);
        var projections = run.Result.Spawned(P4ActorId.Projection);
        Assert.That(projections, Has.Count.EqualTo(7), "none for R2");
        Assert.That(Tethers(run).Select(tether => run.Seat(tether["actor"])), Is.EqualTo(Dealt.Except([OffTank, CasterDps])));
        var offTanks = projections[0];
        Assert.That(run.Result.Rows.Where(row => row["kind"] == "despawn" && row["actor"] == offTanks).Select(Time),
            Is.EqualTo(new[] { TethersAt }).Within(TimelineRun.FrameLate), "the off tank's, taken away as the tethers are drawn");
    }

    // Nothing arrives within the frames the engine waits: every spawn fails, and nothing is tethered to one or shown.
    [Test]
    public void AProjectionWhoseSpawnFailedTakesNoTether()
    {
        var run = Run((_, fight) => fight.Projections.Project(TethersAt, ShownAt, Dealt), (100, 100));

        Assert.That(run.Result.Passed, run.Result.ToString);
        Assert.That(run.Result.Spawned(P4ActorId.Projection), Has.Count.EqualTo(8));
        Assert.That(Tethers(run), Is.Empty);
        Assert.That(run.Result.Rows.Where(row => row["id"] == ActionTimeline), Is.Empty);
    }

    // Shared Sentence's projection (slot 7) at 6.0, the Assaults' (slots 3-5) at 6.4 and the rest (0-2 and 6) at 8.0, each
    // tether dropped before its projection dies, its body taken away later, with no fade-out.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void TheProjectionsLeaveInThreeGroupsEachTetherFirst(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) =>
        {
            fight.Projections.Project(TethersAt, ShownAt, Dealt);
            fight.Projections.TheSharedSentenceLeaves(6f);
            fight.Projections.TheAssaultsLeave(6.4f);
            fight.Projections.TheRestLeave(8f);
        }, (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var projections = run.Result.Spawned(P4ActorId.Projection);
        var rows = run.Result.Rows.Select((row, index) => (Row: row, Index: index)).ToList();
        Assert.That(rows.Where(row => row.Row["id"] == FadeOut && projections.Contains(row.Row["actor"])), Is.Empty);
        Assert.Multiple(() =>
        {
            foreach (var (slots, at) in new (int[] Slots, float At)[] { ([7], 6f), ([3, 4, 5], 6.4f), ([0, 1, 2, 6], 8f) })
            {
                var seats = slots.Select(slot => Dealt[slot]).ToList();
                var cleared = rows.Where(row => row.Row["id"] == TetherCleared && seats.Contains(run.Seat(row.Row["actor"]))).ToList();
                var leaving = slots.Select(slot => projections[slot]).ToList();
                var died = rows.Where(row => row.Row["kind"] == "ac" && row.Row["id"] == Death && leaving.Contains(row.Row["actor"])).ToList();
                var gone = rows.Where(row => row.Row["kind"] == "despawn" && leaving.Contains(row.Row["actor"])).ToList();
                Assert.That(cleared, Has.Count.EqualTo(slots.Length), $"slots {string.Join(",", slots)}' tethers");
                Assert.That(died, Has.Count.EqualTo(slots.Length), $"slots {string.Join(",", slots)}' projections' deaths");
                Assert.That(gone, Has.Count.EqualTo(slots.Length), $"slots {string.Join(",", slots)}' projections");
                Assert.That(cleared.Concat(died).Select(row => Time(row.Row)), Has.All.EqualTo(at).Within(TimelineRun.FrameLate));
                Assert.That(gone.Select(row => Time(row.Row)), Has.All.EqualTo(at + TheBodyGoesAfter).Within(TimelineRun.FrameLate));
                Assert.That(cleared.Max(row => row.Index), Is.LessThan(died.Min(row => row.Index)));
            }
        });
    }

    // The first order from helpers at every projection, the defamation from a helper on its own (slot 6), Shared Sentence
    // at slot 7's and the Assaults at slots 3-5's, and the second order from helpers at the nothings' (slots 0-2) and the
    // defamation's.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void EachShowComesAtItsSlotsProjections(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) =>
        {
            fight.Projections.Project(TethersAt, ShownAt, Dealt);
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Projections.ShowTheFirstOrder(5f, TeaP4Order.Motion);
            fight.Projections.ShowTheDefamation(6f);
            fight.Projections.ShowTheSharedSentence(7f);
            fight.Projections.ShowTheAggravatedAssaults(8f);
            fight.Projections.ShowTheSecondOrder(9f, TeaP4Order.Stillness);
        }, (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var projections = run.Result.Spawned(P4ActorId.Projection);
        string[] Slots(params int[] slots) => slots.Select(slot => projections[slot]).ToArray();
        var clones = Clones(run).Select(clone => clone["actor"]).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(Targets(run, P4ActionId.ShownFirstMotion, 5f), Is.EquivalentTo(Slots(0, 1, 2, 3, 4, 5, 6, 7)));
            Assert.That(run.Result.Sent("ability", P4ActionId.ShownFirstStillness, P4ActionId.ShownSecondMotion), Is.Empty);
            var defamation = run.Result.Sent("ability", P4ActionId.ShownDefamation).Single();
            Assert.That(Flat(defamation.Position), Is.EqualTo(Flat(Position(run, SpawnRows(run, P4ActorId.Projection)[6]))).Using<Vector2>(Near), "on slot 6's projection");
            Assert.That(defamation.Target, Is.Empty.Or.EqualTo(defamation.Actor), "at itself");
            Assert.That(Targets(run, P4ActionId.ShownSharedSentence, 7f), Is.EquivalentTo(Slots(7)));
            Assert.That(Targets(run, P4ActionId.ShownAssault, 8f), Is.EquivalentTo(Slots(3, 4, 5)));
            var second = run.Result.Sent("ability", P4ActionId.ShownSecondStillness);
            Assert.That(second.Select(sent => sent.Target), Is.EquivalentTo(Slots(0, 1, 2, 6)));
            Assert.That(second.Select(sent => sent.Actor).Intersect(clones), Is.Empty, "from helpers, not a clone");
            Assert.That(second.Select(sent => sent.Time), Has.All.EqualTo(9f).Within(TimelineRun.FrameLate));
        });
    }

    // -- The clones --

    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void TheClonesAreSpawnedHiddenPastTheRimFacingTheMiddleAndShownByAWarpIn(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) => fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings), (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var clones = Clones(run);
        Assert.That(clones, Has.Count.EqualTo(4));
        Assert.Multiple(() =>
        {
            for (var nth = 0; nth < 4; nth++)
            {
                var clone = clones[nth];
                var spot = Flat(Position(run, clone));
                Assert.That(Time(clone), Is.EqualTo(SpawnedAt).Within(TimelineRun.FrameLate));
                Assert.That(spot, Is.EqualTo(Flat(TeaConstants.Geometry.OnCompass(P4Geometry.AlphaCloneBearings[nth], P4Geometry.CloneRadius)))
                    .Using<Vector2>(Near));
                Assert.That(Forward(Rotation(clone)), Is.EqualTo(-Vector2.Normalize(spot)).Using<Vector2>(Near), "facing the middle");
                Assert.That(clone["detail"], Does.Contain("visibility=HiddenUntilShown").And.Contain("bnpcname=9042")
                    .And.Contain("targetable=0").And.Contain("enemy_list=Never"));
            }
        });
        var warps = run.Result.Rows.Where(row => row["id"] == ActionTimeline && clones.Any(clone => clone["actor"] == row["actor"])).ToList();
        Assert.That(warps.Select(P), Is.EqualTo(Enumerable.Repeat($"0x{ActionTimelineId.WarpEnd:X}", 4)));
        Assert.That(warps.Select(Time), Has.All.EqualTo(TethersAt).Within(TimelineRun.FrameLate));
    }

    // Shown at 3.0, out at 6.0, in at 7.8 and out again at 10.0: each warp's timeline on all four, where they stand.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void TheClonesWarpOutAndInAgainWhereTheyStand(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.WarpOut(6f);
            fight.Clones.WarpIn(7.8f);
            fight.Clones.WarpOut(10f);
        }, (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var clones = Clones(run).Select(clone => clone["actor"]).ToList();
        var warps = run.Result.Rows.Where(row => row["id"] == ActionTimeline && clones.Contains(row["actor"])).ToList();
        string WarpStart = $"0x{ActionTimelineId.WarpStart:X}", WarpEnd = $"0x{ActionTimelineId.WarpEnd:X}";
        Assert.That(warps.Select(row => (P(row), MathF.Round(Time(row), 1))), Is.EqualTo(
            new[] { (WarpEnd, 3f), (WarpStart, 6f), (WarpEnd, 7.8f), (WarpStart, 10f) }.SelectMany(warp => Enumerable.Repeat(warp, 4))));
        Assert.That(run.Result.Rows.Where(row => row["kind"] == "set_pos" && clones.Contains(row["actor"])), Is.Empty);
    }

    [TestCase(337.5f, new[] { 292.5f, 22.5f, 67.5f })]
    [TestCase(22.5f, new[] { 292.5f, 337.5f, 67.5f })]
    public void TheCrossesFireWestToEastLeavingTheSafeClone(float safe, float[] order)
        => Assert.That(TeaP4Clones.FiringOrder(safe), Is.EqualTo(order));

    [TestCase(337.5f, 292.5f)]
    [TestCase(22.5f, 67.5f)]
    public void TheEndCloneBesideTheSafeOneTellsTheFirstOrder(float safe, float teller)
        => Assert.That(P4Geometry.FirstOrdersClone(safe), Is.EqualTo(teller));

    // The end clone beside the safe one tells the first order, the safe one the second, and the three others show their
    // crosses in turn.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void TheClonesTellAndShowFromTheirOwnSpots(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.TellTheFirstOrder(4f, 22.5f);
            fight.Clones.TheSafeOneTells(6f, 22.5f);
            fight.Clones.ShowTheirCrosses(8f, 8.6f, 9.1f, 22.5f);
        }, (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var clones = Clones(run).Select(clone => clone["actor"]).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(run.Result.Sent("cast", P4ActionId.CloneFirstTell).Select(sent => sent.Actor), Is.EqualTo(new[] { clones[3] }));
            Assert.That(run.Result.Sent("cast", P4ActionId.SafeCloneTell).Select(sent => sent.Actor), Is.EqualTo(new[] { clones[2] }));
            var shown = run.Result.Sent("ability", P4ActionId.ShownCross);
            Assert.That(shown.Select(sent => sent.Actor), Is.EqualTo(new[] { clones[0], clones[1], clones[3] }), "west to east");
            Assert.That(shown.Select(sent => sent.Time), Is.EqualTo(new[] { 8f, 8.6f, 9.1f }).Within(TimelineRun.FrameLate));
            Assert.That(run.Result.Sent("cast", P4ActionId.CrossOmen), Is.Empty, "no omen for a cross nobody fires");
        });
    }

    // Each firing clone's cross is drawn from a helper on its spot and facing, its bar ending as the cross fires.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void EachShownCrossIsDrawnFromItsClonesSpotUntilItFires(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) =>
        {
            fight.Clones.CrossOmens = true;
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.ShowTheirCrosses(8f, 8.6f, 9.1f, 337.5f);
            fight.Clones.FireTheirCrosses(26f, 26.5f, 27.1f, 337.5f);
        }, (fromFrames, toFrames), BesideTheSafeCloneNorthNorthWest);

        Assert.That(run.Result.Passed, run.Result.ToString);
        var firing = Clones(run).Where((_, nth) => nth != 1).ToList();
        var bars = run.Result.Rows.Where(row => row["kind"] == "cast" && row["id"] == P4ActionId.CrossOmen.ToString()).ToList();
        var crosses = run.Result.Sent("ability", P4ActionId.CrossOmen);
        Assert.That(bars, Has.Count.EqualTo(3));
        Assert.That(crosses, Has.Count.EqualTo(3));
        Assert.Multiple(() =>
        {
            float[] shows = [8f, 8.6f, 9.1f];
            float[] fires = [26f, 26.5f, 27.1f];
            for (var nth = 0; nth < 3; nth++)
            {
                Assert.That(Time(bars[nth]), Is.EqualTo(shows[nth]).Within(TimelineRun.FrameLate));
                Assert.That(Time(bars[nth]) + BarSeconds(bars[nth]) + 0.3f, Is.EqualTo(fires[nth]).Within(0.01f), "the bar ends 0.3 s before its cross");
                Assert.That(crosses[nth].Time, Is.EqualTo(fires[nth]).Within(TimelineRun.FrameLate));
                Assert.That(Flat(crosses[nth].Position), Is.EqualTo(Flat(Position(run, firing[nth]))).Using<Vector2>(Near), "on its clone");
                Assert.That(crosses[nth].Rotation, Is.EqualTo(Rotation(firing[nth])).Within(0.001f), "along its clone's facing");
                Assert.That(crosses[nth].Hits, Is.Empty, "the omen hits nobody");
            }
        });
        Assert.That(run.Result.Sent("ability", P4ActionId.Sacrament).Select(sent => sent.Time), Is.EqualTo(new[] { 26f, 26.5f, 27.1f })
            .Within(TimelineRun.FrameLate));
    }

    [Test]
    public void ByDefaultOnlyTheClonesShowTheirCrosses()
    {
        var run = Run((_, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.ShowTheirCrosses(8f, 8.6f, 9.1f, 337.5f);
            fight.Clones.FireTheirCrosses(26f, 26.5f, 27.1f, 337.5f);
        }, (8, 8), BesideTheSafeCloneNorthNorthWest);

        Assert.That(run.Result.Passed, run.Result.ToString);
        Assert.That(run.Result.Rows.Where(row => row["id"] == P4ActionId.CrossOmen.ToString()), Is.Empty);
        Assert.That(run.Result.Sent("ability", P4ActionId.ShownCross), Has.Count.EqualTo(3));
        Assert.That(run.Result.Sent("ability", P4ActionId.Sacrament), Has.Count.EqualTo(3));
    }

    [Test]
    public void AClonesWhoseSpawnFailedCastNothing()
    {
        var run = Run((_, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.TellTheFirstOrder(4f, 337.5f);
            fight.Clones.ShowTheirCrosses(8f, 8.6f, 9.1f, 337.5f);
            fight.Clones.FireTheirCrosses(26f, 26.5f, 27.1f, 337.5f);
        }, (100, 100));

        Assert.That(run.Result.Passed, run.Result.ToString);
        Assert.That(run.Result.Rows.Where(row => row["kind"] is "cast" or "ability" && row["id"] != "7"), Is.Empty);
    }

    // With the safe clone north-north-east the crosses fire from 292.5 at 26, 337.5 at 27.5 and 67.5 at 29, inside the 5 s
    // a death leaves the run. M1 stands on the first's forward line across the middle, R2 in the third's side arm beside
    // that clone, and both tanks on the second's forward line, the main tank under Hallowed Ground; the other four stand
    // where no cross reaches. Each death shows a second after its cross.
    [Test]
    public void ACrossKillsWhoeverEitherOfItsArmsHoldsAndSparesAnInvulnerableTank()
    {
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MeleeDpsA] = Flat(TeaConstants.Geometry.OnCompass(112.5f, 18f)),
            [CasterDps] = Flat(TeaConstants.Geometry.OnCompass(67.5f, 17f)) + 9f * Flat(TeaConstants.Geometry.OnCompass(337.5f, 1f)),
            [MainTank] = Flat(TeaConstants.Geometry.OnCompass(157.5f, 15f)),
            [OffTank] = Flat(TeaConstants.Geometry.OnCompass(157.5f, 14f)),
            [RegenHealer] = Flat(TeaConstants.Geometry.OnCompass(22.5f, 15f)),
            [ShieldHealer] = Flat(TeaConstants.Geometry.OnCompass(22.5f, 17f)),
            [MeleeDpsB] = Flat(TeaConstants.Geometry.OnCompass(200f, 18f)),
            [PhysRangedDps] = Flat(TeaConstants.Geometry.OnCompass(205f, 18f)),
        };
        var run = Run((world, fight) =>
        {
            world.Events.Add(0.2f, () => world.Party.Get(MainTank)!.AddStatus(P1StatusId.HallowedGround, 60f));
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.FireTheirCrosses(26f, 27.5f, 29f, 22.5f);
        }, (8, 8), spots);

        Assert.That(run.Result.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(new[] { (MeleeDpsA, TeaP4Actions.CaughtInASacrament), (OffTank, TeaP4Actions.CaughtInASacrament), (CasterDps, TeaP4Actions.CaughtInASacrament) }),
            run.Result.ToString);
        Assert.That(run.Result.Deaths.Select(death => death.Time), Is.EqualTo(new[] { 27f, 28.5f, 30f }).Within(TimelineRun.FrameLate));
        Assert.That(run.Result.Sent("ability", P4ActionId.Sacrament)[1].Hits, Has.Count.EqualTo(2), "the main tank was hit, and lived");
    }

    // -- Beta's projections --

    // Beta's dealing in its slot order: the off tank the light long, R2 the dark long, M1 the light short, the main tank
    // the dark short, H2 the light Shared Sentence, H1 the dark nothing, M2 the light beacon and R1 the dark beacon.
    private static readonly IReadOnlyDictionary<PartyRole, TeaP4BetaRole> BetaRoles
        = Dealt.Select((seat, slot) => (seat, slot)).ToDictionary(pair => pair.seat, pair => TeaP4PerfectAlexanderState.BetaRoleOfSlot(pair.slot));

    private const float BetaProjected = 3f, FuturesAt = 4f, DarkLongShown = 4.4f, DarkShortShown = 4.6f, LightShown = 4.7f,
        SharedSentenceShown = 4.9f, ReprobationShown = 5.5f;

    // Beta's leaves, by group: the dark long's with the shown Reprobation, the pairs' others, the Shared Sentence's, the
    // dark nothing's, then the beacons'.
    private static readonly (TeaP4BetaRole[] Roles, float At)[] BetaLeaves =
    [
        ([TeaP4BetaRole.DarkLong], ReprobationShown),
        ([TeaP4BetaRole.LightLong, TeaP4BetaRole.LightShort, TeaP4BetaRole.DarkShort], 6.0f),
        ([TeaP4BetaRole.LightSharedSentence], 6.5f),
        ([TeaP4BetaRole.DarkNothing], 7.0f),
        ([TeaP4BetaRole.LightBeacon, TeaP4BetaRole.DarkBeacon], 8.0f),
    ];

    private static void Beta(TeaP4PerfectAlexander fight, TeaP4OpticalSightKind kind = TeaP4OpticalSightKind.Spread)
    {
        fight.Projections.Project(BetaProjected, BetaProjected, Dealt);
        fight.Projections.TetherFutures(FuturesAt, BetaRoles);
        fight.Projections.Colour(FuturesAt, BetaRoles);
        fight.Projections.ShowDarkResolve(DarkLongShown, TeaP4BetaRole.DarkLong, BetaRoles);
        fight.Projections.ShowDarkResolve(DarkShortShown, TeaP4BetaRole.DarkShort, BetaRoles);
        fight.Projections.ShowLightResolve(LightShown, BetaRoles);
        fight.Projections.ShowSharedSentence(SharedSentenceShown, BetaRoles);
        fight.Projections.ShowReprobation(ReprobationShown, kind, BetaRoles);
        foreach (var (roles, at) in BetaLeaves) fight.Projections.Leave(at, BetaRoles, roles);
    }

    private static string ProjectionOf(Projected run, TeaP4BetaRole role)
        => run.Result.Spawned(P4ActorId.Projection)[Array.IndexOf(Dealt, BetaRoles.Single(pair => pair.Value == role).Key)];

    // Tethered and shown at once, each on its player: spawned hidden 2.0 s ahead, every tether 98 names its own drawn
    // projection, each projection stood on its player and taking its warp-in then, and none moves again through every
    // show to its leave.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void BetasProjectionsAreTetheredAndShownAtOnceOnTheirPlayersAndNeverMove(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) => Beta(fight), (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var projections = run.Result.Spawned(P4ActorId.Projection);
        Assert.That(projections, Has.Count.EqualTo(8));
        Assert.That(SpawnRows(run, P4ActorId.Projection).Select(Time), Has.All.EqualTo(BetaProjected - P4Duration.SpawnedAheadOfItsShow).Within(TimelineRun.FrameLate));
        var tethers = Tethers(run).ToList();
        Assert.That(tethers.Select(tether => run.Seat(tether["actor"])), Is.EqualTo(Dealt));
        Assert.That(tethers.Select(Target), Is.EqualTo(projections.Select(id => uint.Parse(id, NumberStyles.HexNumber))), "each to its own, drawn");
        Assert.That(tethers.Select(Time), Has.All.EqualTo(BetaProjected).Within(TimelineRun.FrameLate));
        var stood = run.Result.Rows.Where(row => row["kind"] == "set_pos" && projections.Contains(row["actor"])).ToList();
        Assert.That(stood.Select(Time), Has.All.EqualTo(BetaProjected).Within(TimelineRun.FrameLate), "stood at once, and never moved after");
        Assert.Multiple(() =>
        {
            foreach (var (seat, nth) in Dealt.Select((seat, nth) => (seat, nth)))
                Assert.That(stood.Where(row => row["actor"] == projections[nth]).Select(row => Flat(Position(run, row))),
                    Has.All.EqualTo(Ring[seat]).Using<Vector2>(Near), $"{seat}'s, on its player");
        });
        var warps = run.Result.Rows.Where(row => row["id"] == ActionTimeline && projections.Contains(row["actor"])).ToList();
        Assert.That(warps.Select(P), Is.EqualTo(Enumerable.Repeat($"0x{ActionTimelineId.WarpEnd:X}", 8)));
        Assert.That(warps.Select(Time), Has.All.EqualTo(BetaProjected).Within(TimelineRun.FrameLate));
        Assert.That(run.Result.Rows.Where(row => row["kind"] == "move" && projections.Contains(row["actor"])), Is.Empty);
    }

    // House Arrest between the shorts' projections and Restraining Order between the longs', each from the dark one to its
    // drawn light partner; nothing on a player.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void TheFuturesTetherEachDarkProjectionToItsLightPartner(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) => Beta(fight), (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var futures = run.Result.Rows.Where(row => row["id"] == Tether && row["p"].Split(',')[1] is var id
            && (id == $"0x{P4TetherId.HouseArrest:X}" || id == $"0x{P4TetherId.RestrainingOrder:X}")).ToList();
        Assert.That(futures.Select(row => (row["actor"], row["p"].Split(',')[1], Target(row))), Is.EquivalentTo(new[]
        {
            (ProjectionOf(run, TeaP4BetaRole.DarkShort), $"0x{P4TetherId.HouseArrest:X}", uint.Parse(ProjectionOf(run, TeaP4BetaRole.LightShort), NumberStyles.HexNumber)),
            (ProjectionOf(run, TeaP4BetaRole.DarkLong), $"0x{P4TetherId.RestrainingOrder:X}", uint.Parse(ProjectionOf(run, TeaP4BetaRole.LightLong), NumberStyles.HexNumber)),
        }));
        Assert.That(futures.Select(Time), Has.All.EqualTo(FuturesAt).Within(TimelineRun.FrameLate));
    }

    // 2195 with 0x84 on the light four's projections and 0x85 on the dark four's, a beacon's as its followers', each for
    // 4 s from the futures' tethers or until its projection leaves, if sooner (this timeline's leaves come early), and on
    // no player.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void EachProjectionTakesItsColourForFourSeconds(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) => Beta(fight), (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var colours = run.Result.Rows.Where(row => row["kind"] == "status_gain" && row["id"] == P4StatusId.ProjectionColour.ToString()).ToList();
        Assert.That(colours.Select(row => row["actor"]), Is.EquivalentTo(run.Result.Spawned(P4ActorId.Projection)), "on every projection, and no player");
        var lost = run.Result.Rows.Where(row => row["kind"] == "status_lose" && row["id"] == P4StatusId.ProjectionColour.ToString()).ToList();
        Assert.Multiple(() =>
        {
            foreach (var (roles, leaves) in BetaLeaves)
            foreach (var role in roles)
            {
                var projection = ProjectionOf(run, role);
                var colour = colours.Single(row => row["actor"] == projection);
                Assert.That(Time(colour), Is.EqualTo(FuturesAt).Within(TimelineRun.FrameLate), role.ToString());
                Assert.That(colour["detail"], Does.Contain($"param={(role.IsLight() ? P4StatusId.ProjectionLight : P4StatusId.ProjectionDark)}"), role.ToString());
                var seconds = float.Parse(Regex.Match(colour["detail"], @"dur=([0-9.]+)").Groups[1].Value, CultureInfo.InvariantCulture);
                Assert.That(seconds, Is.EqualTo(P4Duration.ProjectionColourLasts).Within(0.01f), $"{role}: for 4 s");
                Assert.That(lost.Where(row => row["actor"] == projection).Select(Time),
                    Has.Some.EqualTo(MathF.Min(FuturesAt + P4Duration.ProjectionColourLasts, leaves)).Within(TimelineRun.FrameLate), $"{role}: gone");
            }
        });
    }

    // 18588 on the dark long's and the dark short's at their own times, 18587 on the light long's and short's, Shared
    // Sentence on the light one's and the Reprobation's show on the two beacons' alone, each from a helper on its
    // projection; no player hit, nothing on a player.
    [TestCase(8, 8, TeaP4OpticalSightKind.Spread)]
    [TestCase(15, 15, TeaP4OpticalSightKind.Spread)]
    [TestCase(8, 8, TeaP4OpticalSightKind.Stack)]
    public void EachOfBetasShowsComesAtItsRolesProjections(int fromFrames, int toFrames, TeaP4OpticalSightKind kind)
    {
        var run = Run((_, fight) => Beta(fight, kind), (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        string[] Of(params TeaP4BetaRole[] roles) => roles.Select(role => ProjectionOf(run, role)).ToArray();
        var (shown, other) = kind == TeaP4OpticalSightKind.Spread
            ? (P4ActionId.ShownIndividualReprobation, P4ActionId.ShownCollectiveReprobation)
            : (P4ActionId.ShownCollectiveReprobation, P4ActionId.ShownIndividualReprobation);
        Assert.Multiple(() =>
        {
            Assert.That(Targets(run, P4ActionId.ShownDarkResolve, DarkLongShown), Is.EquivalentTo(Of(TeaP4BetaRole.DarkLong)));
            Assert.That(Targets(run, P4ActionId.ShownDarkResolve, DarkShortShown), Is.EquivalentTo(Of(TeaP4BetaRole.DarkShort)));
            Assert.That(run.Result.Sent("ability", P4ActionId.ShownDarkResolve), Has.Count.EqualTo(2));
            Assert.That(run.Result.Sent("ability", P4ActionId.ShownLightResolve), Has.Count.EqualTo(2));
            Assert.That(Targets(run, P4ActionId.ShownLightResolve, LightShown), Is.EquivalentTo(Of(TeaP4BetaRole.LightLong, TeaP4BetaRole.LightShort)));
            Assert.That(Targets(run, P4ActionId.ShownSharedSentence, SharedSentenceShown), Is.EquivalentTo(Of(TeaP4BetaRole.LightSharedSentence)));
            Assert.That(Targets(run, shown, ReprobationShown), Is.EquivalentTo(Of(TeaP4BetaRole.LightBeacon, TeaP4BetaRole.DarkBeacon)));
            Assert.That(run.Result.Sent("ability", other), Is.Empty);
            var shows = run.Result.Sent("ability", P4ActionId.ShownDarkResolve, P4ActionId.ShownLightResolve, P4ActionId.ShownSharedSentence, shown);
            Assert.That(shows, Has.Count.EqualTo(7));
            Assert.That(shows.SelectMany(sent => sent.Hits).Intersect(run.Seats.Keys), Is.Empty, "no player hit");
            Assert.That(shows.Select(sent => sent.Actor).Intersect(run.Result.Spawned(P4ActorId.Projection)), Is.Empty, "from helpers");
            var projections = run.Result.Spawned(P4ActorId.Projection).ToList();
            foreach (var sent in shows)
                Assert.That(Flat(sent.Position), Is.EqualTo(Ring[Dealt[projections.IndexOf(sent.Target)]]).Using<Vector2>(Near), "on its projection");
        });
        var seats = run.Seats.Keys.ToList();
        Assert.That(run.Result.Rows.Where(row => row["kind"] == "status_gain" && seats.Contains(row["actor"]) && Time(row) > 0.5f), Is.Empty,
            "nothing on a player");
    }

    // Each group at its time, its tethers first (98 from each player, and a future whichever end leaves first), then its
    // projections dying, their bodies taken away later, with no fade-out; the others still standing.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void BetasProjectionsLeaveByGroupEachTetherFirst(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) => Beta(fight), (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var projections = run.Result.Spawned(P4ActorId.Projection);
        var rows = run.Result.Rows.Select((row, index) => (Row: row, Index: index)).ToList();
        Assert.That(rows.Where(row => row.Row["id"] == FadeOut && projections.Contains(row.Row["actor"])), Is.Empty);
        Assert.Multiple(() =>
        {
            foreach (var (roles, at) in BetaLeaves)
            {
                var seats = BetaRoles.Where(pair => roles.Contains(pair.Value)).Select(pair => pair.Key).ToList();
                var leaving = roles.Select(role => ProjectionOf(run, role)).ToList();
                var cleared = rows.Where(row => row.Row["id"] == TetherCleared && run.Seats.TryGetValue(row.Row["actor"], out var seat)
                    && seats.Contains(seat)).ToList();
                var died = rows.Where(row => row.Row["kind"] == "ac" && row.Row["id"] == Death && leaving.Contains(row.Row["actor"])).ToList();
                Assert.That(cleared, Has.Count.EqualTo(roles.Length), $"{string.Join(",", roles)}: their 98s");
                Assert.That(died, Has.Count.EqualTo(roles.Length), $"{string.Join(",", roles)}: their projections");
                Assert.That(cleared.Concat(died).Select(row => Time(row.Row)), Has.All.EqualTo(at).Within(TimelineRun.FrameLate));
                Assert.That(cleared.Max(row => row.Index), Is.LessThan(died.Min(row => row.Index)), "the tethers first");
                var stillThere = projections.Except(leaving).Where(id => BetaLeaves.First(group => group.Roles.Any(role => ProjectionOf(run, role) == id)).At > at);
                Assert.That(rows.Where(row => row.Row["kind"] == "ac" && row.Row["id"] == Death && stillThere.Contains(row.Row["actor"]) && Time(row.Row) <= at + TimelineRun.FrameLate),
                    Is.Empty, $"{string.Join(",", roles)}: the others still standing");
            }
            // The Restraining Order's future goes with the dark long's projection, House Arrest's with the shorts'.
            var futureCleared = rows.Where(row => row.Row["id"] == TetherCleared && projections.Contains(row.Row["actor"])).ToList();
            Assert.That(futureCleared.Select(row => (row.Row["actor"], MathF.Round(Time(row.Row), 1))), Is.EquivalentTo(new[]
            {
                (ProjectionOf(run, TeaP4BetaRole.DarkLong), ReprobationShown),
                (ProjectionOf(run, TeaP4BetaRole.DarkShort), 6.0f),
            }));
            foreach (var future in futureCleared)
                Assert.That(future.Index, Is.LessThan(rows.Single(row => row.Row["kind"] == "ac" && row.Row["id"] == Death && row.Row["actor"] == future.Row["actor"]).Index));
        });
    }

    // -- Beta's clones --

    // The north clone north-north-west, so the jumpers stand at 292.5, 22.5 and 67.5: Spawn's first, third and fourth.
    private const float North = 337.5f;
    private static readonly float[] JumperBearings = [292.5f, 22.5f, 67.5f];
    private static readonly int[] JumperClones = [0, 2, 3];

    private static Vector2 Compass(float bearing, float radius) => Flat(TeaConstants.Geometry.OnCompass(bearing, radius));

    // Each jumper's farthest player 19 y out across the middle from it, 14.5 y and more from the others, and the other
    // five together 15 y out on the north clone's bearing, nearer every jumper than its own.
    private static Dictionary<PartyRole, Vector2> AcrossFromEachJumper()
    {
        var spots = PerRole.All.ToDictionary(role => role, _ => Compass(North, 15f));
        spots[MainTank] = Compass(112.5f, 19f);
        spots[ShieldHealer] = Compass(202.5f, 19f);
        spots[PhysRangedDps] = Compass(247.5f, 19f);
        return spots;
    }

    private static readonly PartyRole[] LeaptOnto = [MainTank, ShieldHealer, PhysRangedDps];

    private static List<Dictionary<string, string>> RowsOf(Projected run, string actor, string kind)
        => run.Result.Rows.Where(row => row["kind"] == kind && row["actor"] == actor).ToList();

    private static string SeatId(Projected run, PartyRole seat) => run.Seats.Single(pair => pair.Value == seat).Key;

    // A later start's clones: spawned hidden at once where alpha left them, facing the middle, and shown by a warp-in.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void BetasClonesStandHiddenOnTheirBearingsUntilAWarpInShowsThem(int fromFrames, int toFrames)
    {
        var run = Run((world, fight) =>
        {
            world.Events.Add(1f, () => fight.Clones.SpawnHidden(P4Geometry.AlphaCloneBearings));
            fight.Clones.WarpIn(3f);
        }, (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var clones = Clones(run);
        Assert.That(clones, Has.Count.EqualTo(4));
        Assert.Multiple(() =>
        {
            for (var nth = 0; nth < 4; nth++)
            {
                var spot = Flat(Position(run, clones[nth]));
                Assert.That(Time(clones[nth]), Is.EqualTo(1f).Within(TimelineRun.FrameLate));
                Assert.That(spot, Is.EqualTo(Compass(P4Geometry.AlphaCloneBearings[nth], P4Geometry.CloneRadius)).Using<Vector2>(Near));
                Assert.That(Forward(Rotation(clones[nth])), Is.EqualTo(-Vector2.Normalize(spot)).Using<Vector2>(Near), "facing the middle");
                Assert.That(clones[nth]["detail"], Does.Contain("visibility=HiddenUntilShown").And.Contain("targetable=0"));
            }
        });
        var actors = clones.Select(clone => clone["actor"]).ToList();
        var warps = run.Result.Rows.Where(row => row["id"] == ActionTimeline && actors.Contains(row["actor"])).ToList();
        Assert.That(warps.Select(P), Is.EqualTo(Enumerable.Repeat($"0x{ActionTimelineId.WarpEnd:X}", 4)));
        Assert.That(warps.Select(Time), Has.All.EqualTo(3f).Within(TimelineRun.FrameLate));
    }

    // At 5 each jumper shows its leap and stands 18.99 y out straight across the middle, as it faced; at 6 the north clone
    // shows the sight, at 6.5 the Radiant jumper shows its donut where it landed, and at 8 all four stand on their
    // bearings again, facing the middle. Nobody is hit.
    [TestCase(8, 8, TeaP4OpticalSightKind.Spread)]
    [TestCase(15, 15, TeaP4OpticalSightKind.Spread)]
    [TestCase(8, 8, TeaP4OpticalSightKind.Stack)]
    public void TheJumpersShowTheirLeapsAcrossTheMiddleAndTheNorthCloneShowsTheSight(int fromFrames, int toFrames, TeaP4OpticalSightKind kind)
    {
        var run = Run((_, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.ShowJJumps(5f, North);
            fight.Clones.ShowOpticalSight(6f, North, kind);
            fight.Clones.ShowRadiantSacrament(6.5f, 67.5f);
            fight.Clones.ReturnToTheirBearings(8f);
        }, (fromFrames, toFrames));

        Assert.That(run.Result.Passed, run.Result.ToString);
        var clones = Clones(run);
        var actors = clones.Select(clone => clone["actor"]).ToList();
        var (shown, other) = kind == TeaP4OpticalSightKind.Spread
            ? (P4ActionId.ShownOpticalSightSpread, P4ActionId.ShownOpticalSightStack)
            : (P4ActionId.ShownOpticalSightStack, P4ActionId.ShownOpticalSightSpread);
        Assert.Multiple(() =>
        {
            var leaps = run.Result.Sent("ability", P4ActionId.ShownJJump);
            Assert.That(leaps.Select(sent => sent.Actor), Is.EqualTo(JumperClones.Select(nth => actors[nth])), "the three jumpers, west to east");
            Assert.That(leaps.Select(sent => sent.Time), Has.All.EqualTo(5f).Within(TimelineRun.FrameLate));
            Assert.That(leaps.SelectMany(sent => sent.Hits).Intersect(run.Seats.Keys), Is.Empty, "no player hit");
            for (var nth = 0; nth < 3; nth++)
            {
                var stood = RowsOf(run, actors[JumperClones[nth]], "set_pos");
                Assert.That(stood, Has.Count.EqualTo(2), $"{JumperBearings[nth]}: across, then back");
                Assert.That(Time(stood[0]), Is.EqualTo(5f).Within(TimelineRun.FrameLate));
                Assert.That(Flat(Position(run, stood[0])), Is.EqualTo(Compass(JumperBearings[nth] + 180f, P4Geometry.ShownJJumpLandsOut)).Using<Vector2>(Near),
                    $"{JumperBearings[nth]}: straight across the middle");
                Assert.That(Rotation(stood[0]), Is.EqualTo(Rotation(clones[JumperClones[nth]])).Within(0.001f), "as it faced");
            }
            var sight = run.Result.Sent("ability", shown).Single();
            Assert.That(sight.Actor, Is.EqualTo(actors[1]), "the north clone");
            Assert.That(sight.Time, Is.EqualTo(6f).Within(TimelineRun.FrameLate));
            Assert.That(run.Result.Sent("ability", other), Is.Empty);
            var radiant = run.Result.Sent("ability", P4ActionId.ShownRadiantSacrament).Single();
            Assert.That(radiant.Actor, Is.EqualTo(actors[3]));
            Assert.That(radiant.Time, Is.EqualTo(6.5f).Within(TimelineRun.FrameLate));
            Assert.That(Flat(radiant.Position), Is.EqualTo(Compass(247.5f, P4Geometry.ShownJJumpLandsOut)).Using<Vector2>(Near), "where it landed");
            Assert.That(radiant.Hits.Intersect(run.Seats.Keys), Is.Empty);
            for (var nth = 0; nth < 4; nth++)
            {
                var back = RowsOf(run, actors[nth], "set_pos").Last();
                var spot = Compass(P4Geometry.AlphaCloneBearings[nth], P4Geometry.CloneRadius);
                Assert.That(Time(back), Is.EqualTo(8f).Within(TimelineRun.FrameLate));
                Assert.That(Flat(Position(run, back)), Is.EqualTo(spot).Using<Vector2>(Near), "on its bearing again");
                Assert.That(Forward(Rotation(back)), Is.EqualTo(-Vector2.Normalize(spot)).Using<Vector2>(Near), "facing the middle");
            }
            Assert.That(RowsOf(run, actors[1], "set_pos").Select(Time), Has.All.EqualTo(8f).Within(TimelineRun.FrameLate), "the north clone stays");
        });
    }

    // Each jumper is turned 0.1 s ahead to the player farthest from it, leaps onto where it stands at 10 and stays there;
    // the north clone never leaps. Nobody else stands within 10 y of a landing, so nobody dies, and each one landed on
    // shows Physical Vulnerability Up for 4.96 s.
    [TestCase(8, 8)]
    [TestCase(15, 15)]
    public void EachJumperLeapsOntoThePlayerFarthestFromItAndStaysThere(int fromFrames, int toFrames)
    {
        var run = Run((_, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.JJumps(10f, North);
        }, (fromFrames, toFrames), AcrossFromEachJumper());

        Assert.That(run.Result.Passed, run.Result.ToString);
        var clones = Clones(run);
        var actors = clones.Select(clone => clone["actor"]).ToList();
        var spots = AcrossFromEachJumper();
        Assert.Multiple(() =>
        {
            var jumps = run.Result.Sent("ability", P4ActionId.JJump);
            Assert.That(jumps.Select(sent => sent.Actor), Is.EqualTo(JumperClones.Select(nth => actors[nth])), "the three jumpers, west to east");
            Assert.That(jumps.Select(sent => sent.Time), Has.All.EqualTo(10f).Within(TimelineRun.FrameLate));
            for (var nth = 0; nth < 3; nth++)
            {
                var actor = actors[JumperClones[nth]];
                var from = Compass(JumperBearings[nth], P4Geometry.CloneRadius);
                var onto = spots[LeaptOnto[nth]];
                // How it faces once it has been turned: a jumper already facing its pick logs no turn where the turn
                // comes out bit-for-bit the same rotation, which is down to the platform's maths library (Linux: 67.5).
                var turned = run.Result.Rows.Where(row => row["actor"] == actor && row.ContainsKey("rot")
                    && Time(row) <= 10f - P4Duration.CloneTurnsAheadOfAJJump + TimelineRun.FrameLate).TakeLast(1).ToList();
                Assert.That(turned.Select(row => Forward(Rotation(row))), Has.Some.EqualTo(Vector2.Normalize(onto - from)).Using<Vector2>(Near),
                    $"{JumperBearings[nth]}: turned to {LeaptOnto[nth]} 0.1 s ahead");
                var landed = RowsOf(run, actor, "set_pos").Single();
                Assert.That(Time(landed), Is.EqualTo(10f).Within(TimelineRun.FrameLate));
                Assert.That(Flat(Position(run, landed)), Is.EqualTo(onto).Using<Vector2>(Near), $"{JumperBearings[nth]}: onto {LeaptOnto[nth]}");
                Assert.That(Forward(Rotation(landed)), Is.EqualTo(Vector2.Normalize(onto - from)).Using<Vector2>(Near), "facing the way it leapt");
            }
            Assert.That(RowsOf(run, actors[1], "set_pos"), Is.Empty, "the north clone stays");
            var vulnerable = run.Result.Rows.Where(row => row["kind"] == "status_gain" && row["id"] == TeaPlaintIds.PhysicalVulnerabilityUp.ToString()).ToList();
            Assert.That(vulnerable.Select(row => run.Seat(row["actor"])), Is.EquivalentTo(LeaptOnto));
            Assert.That(vulnerable.Select(Time), Has.All.EqualTo(10f).Within(TimelineRun.FrameLate));
            Assert.That(vulnerable.Select(row => float.Parse(Regex.Match(row["detail"], @"dur=([0-9.]+)").Groups[1].Value, CultureInfo.InvariantCulture)),
                Has.All.EqualTo(P4Duration.JJumpVulnerability).Within(0.1f));
        });
    }

    // The main tank steps onto 112.5 at 9.95, after the westmost jumper has turned to the off tank there: the jump reads
    // its player as it goes out, and leaps onto the main tank.
    [Test]
    public void APlayerThatBecomesTheFarthestAfterTheTurnIsTheOneLeaptOnto()
    {
        var spots = AcrossFromEachJumper();
        spots[OffTank] = spots[MainTank];
        spots[MainTank] = Compass(North, 15f);
        var run = Run((world, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.JJumps(10f, North);
            world.Events.Add(9.95f, () =>
            {
                TimelineRun.Place(world, OffTank, Compass(North, 15f).X, Compass(North, 15f).Y);
                TimelineRun.Place(world, MainTank, Compass(112.5f, 19f).X, Compass(112.5f, 19f).Y);
            });
        }, (8, 8), spots);

        Assert.That(run.Result.Passed, run.Result.ToString);
        var westmost = Clones(run)[0]["actor"];
        var from = Compass(292.5f, P4Geometry.CloneRadius);
        var turned = run.Result.Rows.Where(row => row["actor"] == westmost && row.ContainsKey("rot") && Time(row) < 9.95f).ToList();
        Assert.That(Forward(Rotation(turned.Last())), Is.EqualTo(Vector2.Normalize(Compass(112.5f, 19f) - from)).Using<Vector2>(Near),
            "turned to the off tank there");
        var vulnerable = run.Result.Rows.Where(row => row["kind"] == "status_gain" && row["id"] == TeaPlaintIds.PhysicalVulnerabilityUp.ToString())
            .Select(row => run.Seat(row["actor"]));
        Assert.That(vulnerable, Is.EquivalentTo(new[] { MainTank, ShieldHealer, PhysRangedDps }), "the main tank leapt onto, not the off tank");
    }

    // The off tank and M1 on one spot 19 y out across from the westmost jumper, the main tank with the five: of two as far,
    // it leaps onto the earlier seat, and M1 dies of the landing, its death shown P4Duration.JJumpDeathShowsAfter later. Two
    // bots, since the player's own spot is read back from its client.
    [Test]
    public void OfTwoAsFarTheEarlierSeatIsLeaptOntoAndTheOtherDiesOfTheLanding()
    {
        var spots = AcrossFromEachJumper();
        spots[OffTank] = spots[MeleeDpsA] = spots[MainTank];
        spots[MainTank] = Compass(North, 15f);
        var run = Run((_, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.JJumps(10f, North);
        }, (8, 8), spots);

        Assert.That(run.Result.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(new[] { (MeleeDpsA, TeaP4Clones.CaughtInAJJump) }), run.Result.ToString);
        Assert.That(run.Result.Deaths.Single().Time, Is.EqualTo(10f + P4Duration.JJumpDeathShowsAfter).Within(TimelineRun.FrameLate));
        var vulnerable = run.Result.Rows.Where(row => row["kind"] == "status_gain" && row["id"] == TeaPlaintIds.PhysicalVulnerabilityUp.ToString())
            .Select(row => run.Seat(row["actor"]));
        Assert.That(vulnerable, Is.EquivalentTo(new[] { OffTank, MeleeDpsA, ShieldHealer, PhysRangedDps }), "everyone hit, M1 too");
    }

    // The main tank 19 y out on 157.5, the farthest from the two western jumpers (39.3 y), and R2 on 260, the eastern
    // one's (42.3 y); with three the main tank stands on 180, the farthest from all three. Two landings or three on the
    // main tank kill it, but under Hallowed Ground; R2, landed on once, lives. Everyone hit shows the landing's vulnerability.
    [TestCase(2, false)]
    [TestCase(3, false)]
    [TestCase(2, true)]
    [TestCase(3, true)]
    public void TwoOrThreeLandingsOnOnePlayerKillItButATankUnderItsInvulnerability(int landings, bool invulnerable)
    {
        var spots = PerRole.All.ToDictionary(role => role, _ => Compass(North, 15f));
        spots[MainTank] = Compass(landings == 2 ? 157.5f : 180f, 19f);
        if (landings == 2) spots[PhysRangedDps] = Compass(260f, 19f);
        var run = Run((world, fight) =>
        {
            if (invulnerable) world.Events.Add(0.2f, () => world.Party.Get(MainTank)!.AddStatus(P1StatusId.HallowedGround, 60f));
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.JJumps(10f, North);
        }, (8, 8), spots);

        Assert.That(run.Result.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(invulnerable ? [] : new[] { (MainTank, TeaP4Clones.TwoJJumpsOnOne) }), run.Result.ToString);
        var landed = Clones(run).Select(clone => clone["actor"])
            .Select(actor => RowsOf(run, actor, "set_pos").SingleOrDefault()).OfType<Dictionary<string, string>>()
            .Count(row => Vector2.Distance(Flat(Position(run, row)), spots[MainTank]) < 0.02f);
        Assert.That(landed, Is.EqualTo(landings));
        var vulnerable = run.Result.Rows.Where(row => row["kind"] == "status_gain" && row["id"] == TeaPlaintIds.PhysicalVulnerabilityUp.ToString())
            .Select(row => run.Seat(row["actor"])).ToList();
        var expected = new List<PartyRole> { MainTank };
        if (landings == 2) expected.Add(PhysRangedDps);
        Assert.That(vulnerable, Is.EquivalentTo(expected));
    }

    // The off tank on the main tank's line toward the middle: 9.9 y from its landing it dies of it, 10.1 y out it is not hit.
    [TestCase(9.9f, true)]
    [TestCase(10.1f, false)]
    public void WhoeverElseStandsWithinALandingsTenYalmsDies(float apart, bool dies)
    {
        var spots = AcrossFromEachJumper();
        spots[OffTank] = Compass(112.5f, 19f - apart);
        var run = Run((_, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.JJumps(10f, North);
        }, (8, 8), spots);

        Assert.That(run.Result.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(dies ? new[] { (OffTank, TeaP4Clones.CaughtInAJJump) } : []), run.Result.ToString);
        var vulnerable = run.Result.Rows.Where(row => row["kind"] == "status_gain" && row["id"] == TeaPlaintIds.PhysicalVulnerabilityUp.ToString())
            .Select(row => run.Seat(row["actor"]));
        Assert.That(vulnerable, Is.EquivalentTo(dies ? LeaptOnto.Append(OffTank) : LeaptOnto), "everyone hit");
    }

    // The off tank 9.9 y from the main tank's landing under Hallowed Ground, toward the middle: the landing spares it, and
    // it shows the landing's vulnerability for its 4.96 s. A human off tank is thrown 30 y straight away from the landing,
    // through the middle toward 20.9 y out on 292.5, and dies past the rim on its way, unless its Arm's Length was pressed
    // at 9.0; a bot holds its spot.
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void ATankUnderItsInvulnerabilityLivesThroughAnothersLandingThrownStraightAwayFromIt(bool human, bool armsLength)
    {
        var spots = AcrossFromEachJumper();
        spots[OffTank] = Compass(112.5f, 19f - 9.9f);
        float? left = null;
        Vector2? at11p5 = null;
        var run = Run((world, fight) =>
        {
            world.Events.Add(0.2f, () => world.Party.Get(OffTank)!.AddStatus(P1StatusId.HallowedGround, 60f));
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            if (armsLength)
                world.Events.Add(9f, () => ((FakeUserActions)Natives.UserActions).Act(
                    new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, P1PlayerActionId.ArmsLength, 0)));
            fight.Clones.JJumps(10f, North);
            world.Events.Add(10.5f, () => left = world.Party.Get(OffTank)!.FindStatus(TeaPlaintIds.PhysicalVulnerabilityUp)?.RemainingTime);
            world.Events.Add(11.5f, () => at11p5 = Flat(world.Party.Get(OffTank)!.Position));
        }, (8, 8), spots, human: human ? OffTank : null);

        var thrown = human && !armsLength;
        Assert.That(run.Result.Deaths.Select(death => (death.Role, death.Cause)), Is.EqualTo(thrown ? new[] { (OffTank, TeaZone.WentPastTheRim) } : []),
            run.Result.ToString);
        Assert.That(left, Is.EqualTo(P4Duration.JJumpVulnerability - 0.5f).Within(0.1f), "the landing's vulnerability");
        var outOnItsWay = at11p5 is { } spot && Vector2.Distance(spot, Compass(292.5f, 20f)) < 1.5f;
        Assert.That(thrown ? outOnItsWay : at11p5 is { } held && Vector2.Distance(held, spots[OffTank]) < 0.1f, Is.True,
            thrown ? $"thrown straight away from the landing to the rim, at {at11p5}" : $"it holds its spot, at {at11p5}");
    }

    // R2, landed on once, carries Physical Vulnerability Up from before: it dies of the landing, its death shown
    // P4Duration.JJumpDeathShowsAfter later, but under Hallowed Ground.
    [TestCase(false)]
    [TestCase(true)]
    public void ASingleLandingKillsACarrierOfPhysicalVulnerabilityUpButATankUnderItsInvulnerability(bool invulnerable)
    {
        var run = Run((world, fight) =>
        {
            world.Events.Add(0.2f, () => world.Party.Get(PhysRangedDps)!.AddStatus(TeaPlaintIds.PhysicalVulnerabilityUp, 30f));
            if (invulnerable) world.Events.Add(0.2f, () => world.Party.Get(PhysRangedDps)!.AddStatus(P1StatusId.HallowedGround, 60f));
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.JJumps(10f, North);
        }, (8, 8), AcrossFromEachJumper());

        Assert.That(run.Result.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(invulnerable ? [] : new[] { (PhysRangedDps, TeaP4Clones.JJumpOnAVulnerable) }), run.Result.ToString);
        if (!invulnerable)
            Assert.That(run.Result.Deaths.Single().Time, Is.EqualTo(10f + P4Duration.JJumpDeathShowsAfter).Within(TimelineRun.FrameLate));
    }

    // The main tank, the westmost jumper's farthest, dies at 9.5 (a test's death): the jumper leaps onto the off tank,
    // the farthest one living, 12 y out on the same bearing.
    [Test]
    public void AJumperLeapsOntoTheFarthestLivingPlayer()
    {
        var spots = AcrossFromEachJumper();
        spots[OffTank] = Compass(112.5f, 12f);
        var run = Run((world, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            world.Events.Add(9.5f, () => Kill(world, MainTank));
            fight.Clones.JJumps(10f, North);
        }, (8, 8), spots);

        Assert.That(run.Result.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MainTank }), run.Result.ToString);
        var landed = RowsOf(run, Clones(run)[0]["actor"], "set_pos").Single();
        Assert.That(Flat(Position(run, landed)), Is.EqualTo(spots[OffTank]).Using<Vector2>(Near), "onto the off tank");
    }

    // After the jumps everyone but one seat stands on the eastern jumper's landing; at 12 its Radiant Sacrament goes off
    // from there, killing whoever stands more than 8 y from it, but a tank under its invulnerability. The north clone's
    // Optical Sight goes out at 11.
    [TestCase(MeleeDpsB, 7.9f, false, false, TeaP4OpticalSightKind.Spread)]
    [TestCase(MeleeDpsB, 8.1f, true, false, TeaP4OpticalSightKind.Stack)]
    [TestCase(MainTank, 12f, false, true, TeaP4OpticalSightKind.Spread)]
    public void RadiantSacramentKillsWhoeverStandsPastEightYalmsOfItsJumper(PartyRole seat, float apart, bool dies, bool invulnerable,
        TeaP4OpticalSightKind kind)
    {
        Vector3? landed = null, stayed = null;
        var landing = Compass(247.5f, 19f);
        var run = Run((world, fight) =>
        {
            if (invulnerable) world.Events.Add(0.2f, () => world.Party.Get(seat)!.AddStatus(P1StatusId.HallowedGround, 60f));
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.JJumps(10f, North);
            world.Events.Add(10.5f, () =>
            {
                landed = fight.Clones.LandedAt(67.5f);
                stayed = fight.Clones.LandedAt(North);
                foreach (var role in PerRole.All) TimelineRun.Place(world, role, landing.X, landing.Y);
                var off = Compass(247.5f, 19f - apart);
                TimelineRun.Place(world, seat, off.X, off.Y);
            });
            fight.Clones.OpticalSightVisual(11f, North, kind);
            fight.Clones.RadiantSacrament(12f, 67.5f);
        }, (8, 8), AcrossFromEachJumper());

        Assert.That(run.Result.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause))),
            Is.EqualTo(dies ? new[] { (seat, TeaP4Actions.OutsideRadiantSacrament) } : []), run.Result.ToString);
        Assert.That(landed is { } spot ? Flat(spot) : default, Is.EqualTo(landing).Using<Vector2>(Near), "LandedAt: on the ranged it leapt onto");
        Assert.That(stayed is { } north ? Flat(north) : default, Is.EqualTo(Compass(North, P4Geometry.CloneRadius)).Using<Vector2>(Near),
            "LandedAt: the north clone where it stood");
        var actors = Clones(run).Select(clone => clone["actor"]).ToList();
        var radiant = run.Result.Sent("ability", P4ActionId.RadiantSacrament).Single();
        Assert.That(radiant.Actor, Is.EqualTo(actors[3]));
        Assert.That(radiant.Time, Is.EqualTo(12f).Within(TimelineRun.FrameLate));
        Assert.That(Flat(radiant.Position), Is.EqualTo(landing).Using<Vector2>(Near), "from its landing");
        var sight = run.Result.Sent("ability", kind == TeaP4OpticalSightKind.Spread ? P4ActionId.BetaOpticalSightSpread : P4ActionId.BetaOpticalSightStack).Single();
        Assert.That((sight.Actor, MathF.Round(sight.Time, 1)), Is.EqualTo((actors[1], 11f)));
    }

    // A jumper whose spawn failed neither leaps nor shows, and LandedAt has nothing for it.
    [Test]
    public void ClonesWhoseSpawnFailedNeitherLeapNorShow()
    {
        Vector3? landed = Vector3.One;
        var run = Run((world, fight) =>
        {
            fight.Clones.Spawn(TethersAt, P4Geometry.AlphaCloneBearings);
            fight.Clones.ShowJJumps(5f, North);
            fight.Clones.ShowOpticalSight(6f, North, TeaP4OpticalSightKind.Spread);
            fight.Clones.JJumps(10f, North);
            world.Events.Add(10.5f, () => landed = fight.Clones.LandedAt(67.5f));
            fight.Clones.RadiantSacrament(12f, 67.5f);
        }, (100, 100), AcrossFromEachJumper());

        Assert.That(run.Result.Passed, run.Result.ToString);
        Assert.That(run.Result.Rows.Where(row => row["kind"] is "cast" or "ability" && row["id"] != "7"), Is.Empty);
        Assert.That(landed, Is.Null);
    }

    // -- The harness --

    private sealed record Projected(TimelineRunResult Result, IReadOnlyDictionary<string, PartyRole> Seats)
    {
        public PartyRole Seat(string entityId) => Seats[entityId];
    }

    private static Projected Run(Action<SimWorld, TeaP4PerfectAlexander> schedule, (int Min, int Max) spawnFrames,
        IReadOnlyDictionary<PartyRole, Vector2>? spots = null, PartyRole? human = null)
    {
        TeaP4PerfectAlexander? piece = null;
        TeaPresses? presses = null;
        Dictionary<string, PartyRole> seats = [];
        var run = TimelineRun.Execute(world =>
        {
            presses = new TeaPresses(world);
            var fight = piece = new TeaP4PerfectAlexander(world, presses);
            fight.Spawn(targetable: false);
            world.Events.Add(0.05f, () => ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = spawnFrames);
            world.Events.Add(0.1f, () => TimelineRun.Place(world, spots ?? Ring));
            world.Events.Add(0.2f, () => seats = TimelineRun.Seats(world));
            schedule(world, fight);
        }, new TimelineRunOptions { Phase = TeaZone.P4, PlayerRole = human ?? MainTank, HumanPlayer = human is not null, Tick = () => piece?.Tick() });
        presses?.Dispose();
        return new Projected(run, seats);
    }

    private static void Kill(SimWorld world, PartyRole seat)
    {
        var verdicts = new Verdicts();
        verdicts.Kill(world.Party.Get(seat)!, 0, "a test's");
        verdicts.Deal();
    }

    private static List<Dictionary<string, string>> SpawnRows(Projected run, uint bnpcBaseId)
        => run.Result.Rows.Where(row => row["kind"] == "spawn" && row["id"] == bnpcBaseId.ToString()).ToList();

    // Perfect Alexander's own spawn is at 0.
    private static List<Dictionary<string, string>> Clones(Projected run)
        => SpawnRows(run, P4ActorId.PerfectAlexanderBase).Where(row => Time(row) > 0.5f).ToList();

    private static IEnumerable<Dictionary<string, string>> Tethers(Projected run)
        => run.Result.Rows.Where(row => row["id"] == Tether && row["p"].Split(',')[1] == $"0x{P4TetherId.Projection:X}");

    private static uint Target(Dictionary<string, string> tether) => Convert.ToUInt32(tether["p"].Split(',')[2], 16);

    private static IEnumerable<string> Targets(Projected run, uint actionId, float at)
        => run.Result.Sent("ability", actionId).Where(sent => Math.Abs(sent.Time - at) <= TimelineRun.FrameLate).Select(sent => sent.Target);

    private static string P(Dictionary<string, string> row) => row["p"].Split(',')[0];

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Rotation(Dictionary<string, string> row) => float.Parse(row["rot"], CultureInfo.InvariantCulture);

    private static float BarSeconds(Dictionary<string, string> cast)
        => float.Parse(Regex.Match(cast["detail"], @"cast=([0-9.]+)s").Groups[1].Value, CultureInfo.InvariantCulture);

    private static Vector3 Position(Projected run, Dictionary<string, string> row)
        => new(float.Parse(row["x"], CultureInfo.InvariantCulture) - run.Result.Origin.X, 0f,
            float.Parse(row["z"], CultureInfo.InvariantCulture) - run.Result.Origin.Z);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static Vector2 Forward(float rotation) => new(MathF.Sin(rotation), MathF.Cos(rotation));

    private static bool Near(Vector2 a, Vector2 b) => Vector2.Distance(a, b) < 0.02f;
}
