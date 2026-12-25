using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Multiplayer;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;
using AnoMech.Scenarios.Top;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;
using Overrides = AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5KingThordanStateOverrides;
using Part = AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5KingThordanPart;
using StatusId = AnoMech.Scenarios.Dsr.DsrConstants.StatusId;

namespace AnoMech.Tests;

// Every time here is the phase's clock (Incarnation's bar at 0). Pinned (Dealt), Vedrfolnir lands north for Wrath with Ser
// Grinnaux across from him, Ser Guerrique north for Death on Darkscale's side, Thordan south and the Eye north:
//
//   40.34 Twisting Dive down the middle; 40.63 the charges through MT (-9.6,17.7) and OT (9.8,17.6), and the leap on R1
//         (-17.5,-9.6); H1 H2 M1 M2 R2 east. 41.23 twisters under everyone.
//   46.95 the cones: R2 (0,-19.4), M1 M2 H1 H2 round the east, OT, MT and R1 round the west. R1 has Altar Flare and M2
//         Liquid Heaven; M1 and H2 are Thunderstruck.
//   53.5  Cauterize along both sides; 53.78 Empty Dimension round (0,9); 54.25 Chain Lightning on (∓3.8,11.9).
//  105.75 the three dives, 106.29 Lightning Storm: Dooms H1 (-13,0.3) M1 (-12.4,-15.6) OT (12.7,-15.6) R2 (13,-0.1), the
//         others R1 (-20.1,0.1) MT (-12.5,15.6) M2 (12.6,15.6) H2 (20.1,-0.1). 106.75 twisters again.
//  114.27 circles on H1 and R2, triangles on M1 and R1, squares on OT and MT, crosses on M2 and H2.
//  119.1  thrown: H1 W, R2 E, M1 SW, OT SE, R1 NE, MT NW, M2 N, H2 S, 19.6 out for Heavensflame at 121.85.
//
// A death pauses the run 5 s later.
public class DsrP5KingThordanScenarioTests
{
    // Multiplayer fixtures leave their hosting session installed, which would make every seat real here too.
    private MultiplayerManager? leftInstalled;

    [SetUp]
    public void Alone()
    {
        leftInstalled = Plugin.Multiplayer;
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
    }

    [TearDown]
    public void PutBackWhatWasInstalled() => DalamudServices.Install(nameof(Plugin.Multiplayer), leftInstalled!);

    private static void Dealt(Overrides o)
    {
        o.WrathPin = new DsrP5WrathOfTheHeavensState(Direction.N, false, MainTank, OffTank, PhysRangedDps, [MeleeDpsA, ShieldHealer], CasterDps, MeleeDpsB,
            PhysRangedDps);
        o.DeathPin = new DsrP5DeathOfTheHeavensState(Direction.N, Direction.N, Direction.S, Direction.N,
            [PhysRangedDps, MainTank, MeleeDpsB, ShieldHealer, MeleeDpsA, OffTank, RegenHealer, CasterDps]);
    }

    // ---- the timeline

    // Every bar (its start) and every hit, on a whole run with the tanks swapping.
    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (P5ActionId.Incarnation, true, [0f]),
        (P5ActionId.Incarnation, false, [3.92f]),
        (P5ActionId.TheDragonsEye, true, [7.09f]),
        (P5ActionId.TheDragonsEye, false, [10.07f]),
        (ActionId.ThordanJumps, false, [20.55f, 80.84f]),
        (ActionId.KnightsOfTheRound, false, [21.67f, 81.95f]),
        (ActionId.WrathOfTheHeavens, true, [24.78f]),
        (ActionId.WrathOfTheHeavens, false, [28.76f]),
        (ActionId.TwistingDive, true, [34.64f, 100.11f]),
        (ActionId.TwistingDive, false, [40.63f, 106.08f]),
        (ActionId.ChainLightning, false, [38.24f]),
        (ActionId.SkywardLeap, false, [40.68f]),
        (ActionId.SpiralPierce, false, [40.69f, 40.69f]),
        (ActionId.AscalonsMercyRevealed, true, [42.88f]),
        (ActionId.AscalonsMercyRevealed, false, [46.16f]),
        (ActionId.AltarFlare, true, [46.94f]),
        (ActionId.AltarFlareHit, true, [46.94f, 48.45f, 49.97f, 51.49f]),
        (ActionId.AltarFlareHit, false, [50.93f, 52.44f, 53.95f, 55.46f]),
        (ActionId.LiquidHeaven, false, [47.01f, 48.17f, 49.33f, 50.48f, 51.64f]),
        (ActionId.Cauterize, true, [47.83f, 100.11f]),
        (ActionId.Cauterize, false, [53.81f, 106.08f]),
        (ActionId.VidofnirCauterize, true, [47.83f]),
        (ActionId.VidofnirCauterize, false, [53.81f]),
        (ActionId.EmptyDimension, true, [49.05f]),
        (ActionId.EmptyDimension, false, [54.03f]),
        (ActionId.ChainLightningHit, false, [54.28f, 54.28f]),
        (ActionId.DeathOfTheHeavens, true, [85.08f]),
        (ActionId.DeathOfTheHeavens, false, [89.05f]),
        (ActionId.Deathstorm, false, [96.00f]),
        (ActionId.HeavyImpact, true, [98.24f]),
        (ActionId.HeavyImpactHit, false, [104.21f]),
        (ActionId.LightningStorm, true, [100.11f]),
        (ActionId.SpearOfTheFury, true, [100.11f]),
        (ActionId.SpearOfTheFury, false, [106.08f]),
        (ActionId.WingsOfSalvation, true, [100.11f]),
        (ActionId.HeavyImpactRings[0], false, [106.13f]),
        (ActionId.WingsOfSalvationHit, true, [106.19f, 106.19f, 106.19f, 106.19f]),
        (ActionId.WingsOfSalvationHit, false, [116.16f, 116.16f, 116.16f, 116.16f]),
        (ActionId.HeavyImpactRings[1], false, [108.00f]),
        (ActionId.HeavyImpactRings[2], false, [109.87f]),
        (ActionId.HeavyImpactRings[3], false, [111.75f]),
        (ActionId.DragonsGaze, true, [114.25f]),
        (ActionId.Heavensflame, true, [114.25f]),
        (ActionId.FaithUnmoving, true, [115.36f]),
        (ActionId.FaithUnmoving, false, [119.33f]),
        (ActionId.HolyMeteor, true, [115.36f]),
        (ActionId.HolyMeteor, false, [123.34f]),
        (ActionId.DragonsGazeHit, false, [119.37f]),
        (ActionId.DragonsGlory, false, [119.37f]),
        // The second round comes on his return, 2.19 s before its Quaga.
        (ActionId.AncientQuaga, true, [55.11f, 138.05f]),
        (ActionId.AncientQuaga, false, [61.08f, 144.04f]),
        (ActionId.ThordanAttack, false, [14.29f, 17.40f, 65.50f, 148.15f, 163.45f]),
        (ActionId.HeavenlyHeel, true, [67.54f, 150.25f]),
        (ActionId.HeavenlyHeel, false, [71.50f, 154.25f]),
        (ActionId.AscalonsMight, false, [74.66f, 76.31f, 77.96f, 157.35f, 158.95f, 160.65f]),
        (P5ActionId.AethericBurst, true, [165.49f]),
        (P5ActionId.Yields, false, [169.05f]),
    ];

    [Test]
    public void EveryCastAndHitComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), o => o.TankPlan = DsrP5TankPlan.Swap);
        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.1f), $"{Natives.Data.ActionName(action)} {action:X}, {(bar ? "bar" : "hit")}");
            Assert.That(Times(run, "ability", ActionId.AscalonsMercyRevealedHit), Has.Count.EqualTo(8).And.All.EqualTo(46.97f).Within(0.1f));
            Assert.That(Times(run, "ability", ActionId.LightningStormHit), Has.Count.EqualTo(8).And.All.EqualTo(106.28f).Within(0.1f));
            Assert.That(Times(run, "ability", ActionId.HeavensflameHit), Has.Count.EqualTo(8).And.All.EqualTo(121.87f).Within(0.1f));
            Assert.That(Times(run, "ability", ActionId.HolyChain), Is.Empty, "every chain broken");
            Assert.That(Times(run, "ability", P5ActionId.AethericBurst), Is.Empty, "he yields before it is cast");
            Assert.That(Times(run, "ability", P5ActionId.MeteorImpact), Is.Empty);
        });
    }

    [Test]
    public void MarkersTethersAndStatusesComeAtTheirTimes()
    {
        var run = Play(null, Random.Shared.Next(), Dealt);
        Assert.Multiple(() =>
        {
            Assert.That(Tethers(run, P5TetherId.TheDragonsServe), Has.Count.EqualTo(3).And.All.EqualTo(-0.15f).Within(0.1f), "the dragons");
            Assert.That(Tethers(run, TetherId.SpiralPierce), Has.Count.EqualTo(2).And.All.EqualTo(34.55f).Within(0.1f), "Spiral Pierce");
            Assert.That(Tethers(run, TetherId.BurningChains), Has.Count.EqualTo(4).And.All.EqualTo(118.17f).Within(0.1f), "Burning Chains");
            Assert.That(Marks(run, LockonId.SkywardLeap), Is.EqualTo(new[] { 34.55f }).Within(0.1f), "the blue marker");
            Assert.That(Marks(run, LockonId.Cauterize), Is.EqualTo(new[] { 40.69f }).Within(0.1f), "Cauterize");
            foreach (var symbol in Enumerable.Range(0, 4))
                Assert.That(Marks(run, LockonId.Circle + (uint)symbol), Is.EqualTo(new[] { 114.16f, 114.16f }).Within(0.1f), $"symbol {symbol}");
            Assert.That(Gains(run, StatusId.LightOfAscalon), Is.EqualTo(new[] { 10.70f }).Within(0.1f));
            Assert.That(Gains(run, StatusId.Thunderstruck), Is.EqualTo(new[] { 39.2f, 39.2f }).Within(0.1f));
            Assert.That(Gains(run, StatusId.MagicVulnerabilityUp), Is.EqualTo(new[] { 40.68f, 40.68f, 40.68f }).Within(0.1f));
            Assert.That(Gains(run, StatusId.Doom), Has.Count.EqualTo(4).And.All.EqualTo(97.09f).Within(0.1f));
            Assert.That(Gains(run, StatusId.SlashingResistanceDown), Is.EqualTo(new[] { 72.4f, 155.1f }).Within(0.15f));
            Assert.That(Losses(run, StatusId.Thunderstruck), Is.EqualTo(new[] { 54.28f, 54.28f }).Within(0.15f));
            Assert.That(Losses(run, StatusId.BurningChains), Has.Count.EqualTo(8).And.All.InRange(119.5f, 122.5f), "broken by walking out");
            Assert.That(Losses(run, StatusId.Doom), Has.Count.EqualTo(4).And.All.InRange(119.5f, 122.5f), "washed off");
            Assert.That(run.Rows.Where(r => r["kind"] == "map_effect").Select(r => (r["id"], Time(r) + run.StartsAt)),
                Is.EqualTo(new[] { ("0", 95.94f), ("0", 119.32f), ("0", 120.26f) }).Using<(string, float)>((a, b) => a.Item1 == b.Item1 && MathF.Abs(a.Item2 - b.Item2) < 0.12f),
                "the Eye opens north, glares and closes");
            Assert.That(run.Rows.Where(r => r["kind"] == "bgm").Select(r => (r["id"], MathF.Round(Time(r) + run.StartsAt))).Skip(2),
                Is.EqualTo(new[] { ("925", -1f), ("1", 183f) }), "his music in as he lands and out after he yields");
        });
    }

    // He turns to nobody from the moment he calls his knights, the first time or the second, until the Heavens are over.
    [Test]
    public void HeFacesTheTankHeWasOnAsHeCallsHisKnights([Values] DsrP5TankPlan plan)
    {
        var tanks = new List<Vector2>();
        var faces = new List<Vector2>();
        Play(null, Random.Shared.Next(), o => o.TankPlan = plan, Part.Death, stopAt: 85.5f, probe: p =>
        {
            var king = Scenario(p).State!.King!;
            if (new[] { 20.5f, 80.8f }.Any(at => p.Crossed(In(Part.Opening, at)))) tanks.Add(Vector2.Normalize(Flat(king.Target!.Position)));
            if (new[] { 24.7f, 85f }.Any(at => p.Crossed(In(Part.Opening, at)))) faces.Add(new(MathF.Sin(king.Enemy!.Rotation), MathF.Cos(king.Enemy!.Rotation)));
        });
        Assert.That(tanks, Has.Count.EqualTo(2));
        Assert.That(faces.Zip(tanks, Vector2.Dot), Is.All.GreaterThan(MathF.Cos(15f * MathF.PI / 180f)));
    }

    // ---- LPDU's spots at each hit

    [Test]
    public void ThePartyStandsOnItsSpotsForWrath()
    {
        Dictionary<PartyRole, Vector2> leap = [], cones = [], hole = [];
        Play(Part.Wrath, Random.Shared.Next(), Dealt, Part.Wrath, stopAt: 54.1f, probe: p =>
        {
            if (p.Crossed(In(Part.Wrath, 40.5f))) leap = Party(p);
            if (p.Crossed(In(Part.Wrath, 46.9f))) cones = Party(p);
            if (p.Crossed(In(Part.Wrath, 53.75f))) hole = Party(p);
        });
        Assert.Multiple(() =>
        {
            Standing(leap, (MainTank, -9.6f, 17.7f), (OffTank, 9.8f, 17.6f), (PhysRangedDps, -17.5f, -9.6f), (MeleeDpsA, 17.3f, -9.5f), (MeleeDpsB, 18.7f, -5.5f),
                (RegenHealer, 18.7f, 0.1f), (ShieldHealer, 18.3f, 4.2f), (CasterDps, 16.7f, 8.9f));
            Standing(cones, (CasterDps, 0f, -19.4f));
            Bearings(cones, (MeleeDpsA, 45f), (MeleeDpsB, 74f), (RegenHealer, 103f), (ShieldHealer, 134f), (OffTank, 232f - 0f), (MainTank, 269f), (PhysRangedDps, 313f));
            Standing(hole, (ShieldHealer, -3.8f, 11.9f), (MeleeDpsA, 3.8f, 11.9f));
            foreach (var seat in hole.Keys) Assert.That(Vector2.Distance(hole[seat], new(0f, 9f)), Is.LessThan(5.9f), $"{seat} in Grinnaux's ring");
        });
    }

    [Test]
    public void ThePartyStandsOnItsSpotsForDeath()
    {
        Dictionary<PartyRole, Vector2> line = [], storm = [], thrown = [], flames = [];
        Play(Part.Death, Random.Shared.Next(), Dealt, Part.Doom, probe: p =>
        {
            if (p.Crossed(In(Part.Death, 96.5f))) line = Party(p);
            if (p.Crossed(In(Part.Death, 106.2f))) storm = Party(p);
            if (p.Crossed(In(Part.Death, 119f))) thrown = Party(p);
            if (p.Crossed(In(Part.Death, 121.8f))) flames = Party(p);
        });
        Assert.Multiple(() =>
        {
            Standing(line, (RegenHealer, -13.2f, 0f), (PhysRangedDps, -10.2f, 0f), (MeleeDpsA, -6.9f, 0f), (MainTank, -4f, 0f), (OffTank, 4.1f, 0f),
                (MeleeDpsB, 7.1f, 0f), (CasterDps, 10.2f, 0f), (ShieldHealer, 13.3f, 0f));
            Standing(storm, (RegenHealer, -13f, 0.3f), (MeleeDpsA, -12.4f, -15.6f), (OffTank, 12.7f, -15.6f), (CasterDps, 13f, -0.1f), (PhysRangedDps, -20.1f, 0.1f),
                (MainTank, -12.5f, 15.6f), (MeleeDpsB, 12.6f, 15.6f), (ShieldHealer, 20.1f, -0.1f));
            foreach (var seat in thrown.Keys) Assert.That(thrown[seat].Length(), Is.EqualTo(2.1f).Within(0.5f), $"{seat} waits to be thrown");
            Bearings(flames, (MeleeDpsB, 0f), (PhysRangedDps, 39f), (CasterDps, 90f), (OffTank, 141f), (ShieldHealer, 180f), (MeleeDpsA, 219f), (RegenHealer, 270f), (MainTank, 321f));
            foreach (var seat in flames.Keys) Assert.That(flames[seat].Length(), Is.EqualTo(19.9f).Within(0.6f), $"{seat} is out");
        });
    }

    // The two hands of LPDU's plan that move with the roll: the marked player's and the stack's follow Ser Grinnaux, and the
    // east, blue and the tethers stay where they are.
    [Test]
    public void OnlyTheMarkedPlayerAndTheStackFollowGrinnaux()
    {
        Dictionary<PartyRole, Vector2> cones = [], hole = [];
        Play(Part.Wrath, Random.Shared.Next(), o =>
        {
            Dealt(o);
            var usual = o.WrathPin!;
            o.WrathPin = new DsrP5WrathOfTheHeavensState(Direction.N, true, usual.IgnasseTether, usual.VellguineTether, usual.SkywardLeap, usual.Thunderstruck, usual.Cauterize,
                usual.LiquidHeaven, usual.AltarFlare);
        }, Part.Wrath, stopAt: 54.1f, probe: p =>
        {
            if (p.Crossed(In(Part.Wrath, 46.9f))) cones = Party(p);
            if (p.Crossed(In(Part.Wrath, 53.75f))) hole = Party(p);
        });
        Assert.Multiple(() =>
        {
            Standing(cones, (CasterDps, 0f, 19.4f));
            Bearings(cones, (MeleeDpsA, 45f), (MeleeDpsB, 74f), (RegenHealer, 103f), (ShieldHealer, 134f), (OffTank, 232f), (MainTank, 269f), (PhysRangedDps, 313f));
            foreach (var seat in hole.Keys) Assert.That(Vector2.Distance(hole[seat], new(0f, -9f)), Is.LessThan(5.9f), $"{seat} in Grinnaux's ring");
        });
    }

    // Lightning Storm's eight spots on every roll that moves a dive or a knight.
    [Test]
    public void TheStormsSpotsAreFiveApartAndClearOfEveryDive([Values] DsrP5Cardinal darkscale, [Values] bool guerriqueNear)
    {
        Dictionary<PartyRole, Vector2> storm = [];
        DsrP5KingThordanState? state = null;
        var run = Play(Part.Death, Random.Shared.Next(), o => (o.Darkscale, o.GuerriqueNearDarkscale) = (darkscale, guerriqueNear), Part.Death, stopAt: 106.5f, probe: p =>
        {
            state ??= Scenario(p).State;
            if (p.Crossed(In(Part.Death, 105.7f))) storm = Party(p);
        });
        var frame = state!.Death.Darkscale;
        var spots = storm.Values.ToList();
        Assert.Multiple(() =>
        {
            foreach (var (at, i) in spots.Select((spot, i) => (spot, i)))
            {
                Assert.That(spots.Where((_, j) => j != i).Min(other => Vector2.Distance(other, at)), Is.GreaterThan(5.5f), $"{at} beside another");
                Assert.That(Aside(at, frame, new(0f, -23f), Vector2.UnitY), Is.GreaterThan(10.3f), $"{at} beside Cauterize");
                Assert.That(Aside(at, frame, new(19.92f, -11.5f), new(-0.866f, 0.5f)), Is.GreaterThan(5.3f), $"{at} beside Spear of the Fury");
                Assert.That(Aside(at, frame, new(19.92f, 11.5f), new(-0.866f, -0.5f)), Is.GreaterThan(5.3f), $"{at} beside Twisting Dive");
            }
            var rings = run.Rows.Where(r => r["kind"] == "ability" && ActionId.HeavyImpactRings.Prepend(ActionId.HeavyImpactHit).Any(id => r["id"] == $"{id}")).ToList();
            var guerrique = state.Death.Guerrique.Apply(new Vector3(0f, 0f, -9f));
            Assert.That(rings, Is.Not.Empty);
            foreach (var ring in rings) Assert.That(Vector2.Distance(Spot(ring), new(guerrique.X, guerrique.Z)), Is.LessThan(0.1f), "the rings run from Guerrique");
        });
    }

    // ---- the gauge and the meteors

    [Test]
    public void TheGaugeIsFullOnlyOnceEveryoneHasTakenHeavensflameAndTheLimitBreakTakesTheNorthThree()
    {
        var gauges = new List<float>();
        var left = new List<string>();
        var run = Play(null, Random.Shared.Next(), seat: MainTank, probe: p =>
        {
            foreach (var at in new[] { -1f, 53.7f, 53.9f, 121.7f, 122f, 129f })
                if (p.Crossed(In(Part.Opening, at))) gauges.Add(Scenario(p).State!.LimitBreaks!.Gauge);
            foreach (var at in new[] { 124.1f, 128.9f, 129.7f, 131.2f, 132.7f, 134.3f, 135.9f })
                if (p.Crossed(In(Part.Opening, at)))
                    left.Add(string.Concat(Scenario(p).State!.Meteors.Select((meteor, point) => meteor is null ? "." : $"{point}")));
        });
        Assert.Multiple(() =>
        {
            Assert.That(gauges, Is.EqualTo(new[] { 0.22f, 0.59f, 0.84f, 1.51f, 3f, 0f }).Within(0.05f));
            Assert.That(left, Is.EqualTo(new[] { "01234567", "..23456.", "...3456.", "....456.", ".....56.", "......6.", "........" }), "north first, then one by one");
            Assert.That(Times(run, "ability", 205), Is.EqualTo(new[] { 128.73f }).Within(0.1f), "the caster's Meteor");
        });
    }

    // The picks the menu doesn't open on: a swap for the Mights, and the physical ranged's limit break.
    [Test]
    public void ASwapAndTheRangedsLimitBreakLoseNobodyEither()
    {
        for (var seed = 0; seed < 12; seed++)
        {
            var landed = 0f;
            var run = Play(null, seed, o => (o.TankPlan, o.MeteorLimitBreak) = (DsrP5TankPlan.Swap, DsrP5MeteorLimitBreak.PhysicalRanged), probe: p =>
            {
                if (landed == 0f && Scenario(p).State!.Meteors is [null, null, _, _, _, not null, _, null]) landed = p.World.Events.Elapsed - 2.5f;
            });
            Assert.That(landed, Is.InRange(127f, 133.5f), $"seed {seed}: all three at once");
            Assert.That(run.State.ReturnedAt, Is.EqualTo(135.87f).Within(0.1f), $"seed {seed}");
        }
    }

    [Test]
    public void WithoutTheLimitBreakAMeteorIsLeftAndWipesTheParty()
        => From(Part.Meteors, CasterDps)
            .FreezeAt(In(Part.Meteors, 122.6f))
            .ShouldKill(P5ActionId.MeteorImpact, PerRole.All);

    // ---- one mistake at a time

    [Test]
    public void StandingInTwistingDiveDies()
        => From(Part.Wrath, MeleeDpsA)
            .TeleportAt(In(Part.Wrath, 40.2f), to: new(0f, 18.5f))
            .ShouldKill(ActionId.TwistingDive, MeleeDpsA);

    [Test]
    public void StandingInAChargesLineDies()
        => From(Part.Wrath, MeleeDpsA)
            .TeleportAt(In(Part.Wrath, 40.45f), to: new(7.1f, -12.05f))
            .ShouldKill(ActionId.SpiralPierce, MeleeDpsA);

    [Test]
    public void TheBlueMarkerWithinTwentyFourOfATetherKillsItsHolder()
        => From(Part.Wrath, PhysRangedDps)
            .TeleportAt(In(Part.Wrath, 40.45f), to: new(-17f, 3f))
            .ShouldKill(ActionId.SkywardLeap, MainTank);

    [Test]
    public void StayingOnTheTwisterDies([Values(Part.Wrath, Part.Death)] Part part)
        => From(part, RegenHealer)
            .FreezeAt(In(part, part == Part.Wrath ? 41f : 106.4f))
            .ShouldKill(ActionId.Twister, RegenHealer);

    [Test]
    public void TwoInOneConeBothDie()
        => From(Part.Wrath, RegenHealer)
            .TeleportAt(In(Part.Wrath, 46.6f), to: Bearing(74f) * 14f)
            .ShouldKill(ActionId.AscalonsMercyRevealedHit, RegenHealer, MeleeDpsB);

    [Test]
    public void StayingInLiquidHeavensPuddleBurns()
        => From(Part.Wrath, MeleeDpsB)
            .FreezeAt(In(Part.Wrath, 47.5f))
            .ShouldDieOfStatus(StatusId.Burns, MeleeDpsB);

    // Where nobody can die: once for each stay in one, not on every frame of it.
    [Test]
    public void LiquidHeavenIsSaidOnceOfAStayInItsPuddle()
    {
        var run = Broken(Part.Wrath, MeleeDpsB, until: 57f, godMode: true,
            moves: [(47.5f, null, null), (52f, new(-14f, 0f), null), (53f, Bearing(74f) * 15f, null), (54f, new(-14f, 0f), null)]);
        Assert.That(run.Warnings.Count(warning => warning.Contains($"{MeleeDpsB}") && warning.Contains("Liquid Heaven puddle")), Is.EqualTo(2), run.ToString);
    }

    // Both dragons aim at where the marked player stands at 47.83.
    [Test]
    public void TheMarkedPlayerStayingAtTheRimDies()
        => From(Part.Wrath, CasterDps)
            .FreezeAt(In(Part.Wrath, 47.9f))
            .ShouldKill(ActionId.Cauterize, CasterDps);

    [Test]
    public void StandingOutsideGrinnauxsRingDies()
        => From(Part.Wrath, RegenHealer)
            .TeleportAt(In(Part.Wrath, 53.6f), to: new(0f, 1f))
            .ShouldKill(ActionId.EmptyDimension, RegenHealer);

    [Test]
    public void StandingBesideAThunderstruckPlayerDies()
        => From(Part.Wrath, RegenHealer)
            .TeleportAt(In(Part.Wrath, 53.2f), to: new(3.5f, 9.5f))
            .ShouldKill(ActionId.ChainLightningHit, RegenHealer);

    [Test]
    public void ATankBesideAThunderstruckPlayerIsParalysedAndWeakened()
    {
        List<ushort> held = [];
        var run = Broken(Part.Wrath, OffTank, until: 55f, moves: [(53.2f, new(3.5f, 9.5f), null)],
            probe: p => { if (p.Crossed(In(Part.Wrath, 54.9f))) held.AddRange(p.Member(OffTank)!.ActiveStatusSnapshot.Select(status => status.StatusId)); });
        CostsADamageDown(run, "OT", "Thunderstruck");
        Assert.That(held, Has.Member(StatusId.Paralysis).And.Member(StatusId.DamageDown));
    }

    [Test]
    public void AHumanTankWithoutACooldownDiesToHeavenlyHeel()
        => From(Part.Quaga, MainTank)
            .WithMitigationChecks()
            .FreezeAt(In(Part.Quaga, 63.5f))
            .ShouldKill(ActionId.HeavenlyHeel, MainTank);

    // Its status ids, for Heavenly Heel and then for the Mights, which a shield is spent on the first of.
    private static readonly TestCaseData[] LpdusTankSheet =
    [
        new TestCaseData(new ushort[] { 3829, 2674, 2675 }, Array.Empty<ushort>()).SetName("{m}(Sentinel and Holy Sheltron)"),
        new TestCaseData(new ushort[] { 1832, 2683, 2684 }, Array.Empty<ushort>()).SetName("{m}(Camouflage and Heart of Corundum)"),
        new TestCaseData(new ushort[] { 1191, 2678, 2679 }, new ushort[] { 2680 }).SetName("{m}(Rampart and Bloodwhetting)"),
        new TestCaseData(new ushort[] { 87, 2678, 2679 }, new ushort[] { 2680 }).SetName("{m}(Thrill of Battle and Bloodwhetting)"),
        new TestCaseData(new ushort[] { 1191, 2682 }, new ushort[] { 1178 }).SetName("{m}(Rampart, Oblation and The Blackest Night)"),
    ];

    [TestCaseSource(nameof(LpdusTankSheet))]
    public void EachSetOfLpdusTankSheetLivesThroughTheBusters(ushort[] cooldowns, ushort[] shields)
        => Assert.Multiple(() =>
        {
            Assert.That(Mitigation.Effective([.. cooldowns, .. shields], new DamageType(1, 0)), Is.GreaterThan(DsrActions.HeavenlyHeelMitigation));
            Assert.That(Mitigation.Effective(cooldowns, new DamageType(1, 0)), Is.GreaterThan(DsrActions.AscalonsMightMitigation));
        });

    [Test]
    public void WithoutASwapTheTankWhoTookHeavenlyHeelDiesToTheMights()
        => From(Part.Quaga, OffTank, o => o.TankPlan = DsrP5TankPlan.Swap)
            .FreezeAt(In(Part.Quaga, 64f))
            .ShouldKill(ActionId.AscalonsMight, MainTank);

    [Test]
    public void TheSecondMightsNeedASwapToo()
        => From(Part.SecondBusters, MainTank)
            .FreezeAt(In(Part.SecondBusters, 147f))
            .ShouldKill(ActionId.AscalonsMight, OffTank);

    [Test]
    public void StandingInFrontOfAMightDies()
        => From(Part.Quaga, MeleeDpsA)
            .TeleportAt(In(Part.Quaga, 74f), to: new(0f, 8f))
            .ShouldKill(ActionId.AscalonsMight, MeleeDpsA);

    [Test]
    public void HisSwingAtAnyoneButATankFailsTheRunAndKillsNobody()
    {
        var run = Broken(Part.Quaga, MeleeDpsA, until: 67f, moves: [(64f, new(0f, 6f), null)]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty, run.ToString);
            Assert.That(run.MechanicFailures.Select(failure => failure.Reason), Is.EqualTo(new[] { $"M1: {DsrActions.ThordanAttack.DeathExplanation}" }), run.ToString);
        });
    }

    [TestCase(3f, 10f, ActionId.Cauterize)]
    [TestCase(15f, -8.7f, ActionId.SpearOfTheFury)]
    [TestCase(15f, 8.7f, ActionId.TwistingDive)]
    public void StandingInADiveDies(float x, float z, uint dive)
        => From(Part.Death, MeleeDpsB)
            .TeleportAt(In(Part.Death, 105.6f), to: new(x, z))
            .ShouldKill(dive, MeleeDpsB);

    [Test]
    public void TwoOfLightningStormsSpreadsOverlappingKillBoth()
        => From(Part.Death, ShieldHealer)
            .TeleportAt(In(Part.Death, 106f), to: new(15.5f, 2f))
            .ShouldKill(ActionId.LightningStormHit, ShieldHealer, CasterDps);

    [Test]
    public void ADoomNotWashedOffKills()
        => From(Part.Doom, RegenHealer)
            .TeleportAt(In(Part.Doom, 120.2f), to: new(-18.5f, 3f))
            .ShouldDieOfStatus(StatusId.Doom, RegenHealer);

    [Test]
    public void TwoOfHeavensflamesSpreadsOverlappingKillBoth()
        => From(Part.Doom, MeleeDpsB)
            .TeleportAt(In(Part.Doom, 121.4f), to: new(0.5f, 19f))
            .ShouldKill(ActionId.HeavensflameHit, MeleeDpsB, ShieldHealer);

    // Holy Chain weakens both and Heavensflame kills them.
    [Test]
    public void AChainHeldThroughTheKnockbackKillsThePair()
    {
        var run = Broken(Part.Doom, MeleeDpsB, until: 122.6f, moves: [(118.5f, new(0f, 2.1f), 1.5f), (121f, Vector2.Zero, null)]);
        Assert.Multiple(() =>
        {
            Assert.That(run.MechanicFailures.Select(failure => failure.Reason), Has.Some.StartsWith("H2, M2: Burning Chains"), run.ToString);
            Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), Is.EquivalentTo(new (PartyRole, uint?)[]
                { (MeleeDpsB, ActionId.HeavensflameHit), (ShieldHealer, ActionId.HeavensflameHit) }), run.ToString);
        });
    }

    // Bound well apart, the pair is thrown the usual 36 y apart and the chain still holds.
    [Test]
    public void AChainBoundFartherApartHasToStretchFarther()
    {
        var run = Broken(Part.Doom, MeleeDpsB, until: 122.6f, moves: [(118f, new(0f, -11f), null), (118.5f, new(0f, -2.1f), 1.5f)]);
        Assert.Multiple(() =>
        {
            Assert.That(run.MechanicFailures.Select(failure => failure.Reason), Has.Some.StartsWith("H2, M2: Burning Chains"), run.ToString);
            Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), Is.EquivalentTo(new (PartyRole, uint?)[]
                { (MeleeDpsB, ActionId.HeavensflameHit), (ShieldHealer, ActionId.HeavensflameHit) }), run.ToString);
        });
    }

    // ---- mistakes that cost a Damage Down and no life

    [Test]
    public void StayingInAltarFlareCostsADamageDown()
        => CostsADamageDown(Broken(Part.Wrath, PhysRangedDps, until: 53.6f, moves: [(46.5f, null, null), (52.6f, new(-3f, 6f), null)]), "R1", "Altar Flare");

    // The first circle, and the third ring round it.
    [TestCase(103.5f, 105.1f, 3f, -9f)]
    [TestCase(109.4f, 110.7f, 4f, 10.5f)]
    public void AHeavyImpactRingCostsADamageDown(float from, float to, float x, float z)
        => CostsADamageDown(Broken(Part.Death, MeleeDpsB, until: to, moves: [(from, new(x, z), null)]), "M2", "Heavy Impact");

    // The second ring comes while Lightning Storm's hit still tells.
    [TestCase(MeleeDpsB, true)]
    [TestCase(OffTank, false)]
    public void TheRingBehindLightningStormKillsAllButATank(PartyRole seat, bool kills)
    {
        var run = Broken(Part.Death, seat, until: 109f, moves: [(107f, new(4f, 5f), null)]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), kills ? Is.EqualTo(new[] { (seat, (uint?)ActionId.HeavyImpactRings[1]) }) : Is.Empty, run.ToString);
            Assert.That(run.MechanicFailures.Any(failure => failure.Reason.Contains("Heavy Impact")), Is.EqualTo(!kills), run.ToString);
        });
    }

    // South towards Thordan, or north towards the Eye.
    [TestCase(0f)]
    [TestCase(MathF.PI)]
    public void LookingAtEitherGazeCostsADamageDown(float facing)
        => CostsADamageDown(Broken(Part.Doom, CasterDps, until: 121f, moves: [(119f, new(2.1f, 0f), facing)]), "R2", "gaze");

    // ---- what is rolled

    [Test]
    public void EveryDealKeepsToTheFightsLimits()
    {
        var struckAndMarked = 0;
        var struckAndCauterized = 0;
        var struck = PerRole.All.ToDictionary(seat => seat, _ => 0);
        var altarOnTheMarkedPlayer = 0;
        var eyes = new HashSet<int>();
        for (var seed = 0; seed < 1500; seed++)
        {
            var rng = new Rng(seed);
            var wrath = DsrP5Deal.Wrath(rng, MainTank, new Overrides(), out var held);
            Assert.That(held);
            PartyRole[] outer = [wrath.IgnasseTether, wrath.VellguineTether, wrath.SkywardLeap];
            Assert.That(outer.Append(wrath.Cauterize).Append(wrath.LiquidHeaven).Distinct().Count(), Is.EqualTo(5), "five jobs on five players");
            Assert.That(wrath.Thunderstruck.Distinct().Count(), Is.EqualTo(2));
            Assert.That(outer.Append(wrath.Cauterize), Does.Contain(wrath.AltarFlare));
            Assert.That(wrath.Thunderstruck, Does.Not.Contain(wrath.AltarFlare).And.Not.Contain(wrath.LiquidHeaven));
            if (wrath.Thunderstruck.Any(outer.Contains)) struckAndMarked++;
            if (wrath.Thunderstruck.Contains(wrath.Cauterize)) struckAndCauterized++;
            foreach (var seat in wrath.Thunderstruck) struck[seat]++;
            if (wrath.AltarFlare == wrath.Cauterize) altarOnTheMarkedPlayer++;

            var line = DsrP5Deal.Line(MainTank, new Overrides());
            var death = DsrP5Deal.Death(rng, MainTank, new Overrides(), line, out held);
            Assert.That(held);
            Assert.That(death.Doomed, Has.Count.EqualTo(4));
            Assert.That(death.Guerrique, Is.AnyOf(death.Darkscale, death.Darkscale.Flip()));
            var off = (death.Eye.Index() - death.Thordan.Flip().Index() + 8) % 8;
            Assert.That(off, Is.AnyOf(0, 1, 7), "the Eye within an eighth of opposite");
            eyes.Add(off);
            var inLine = line.Where(death.IsDoomed).ToList();
            var marks = death.Markers([inLine[0], inLine[^1]]);
            Assert.That(marks.GroupBy(mark => mark.Value).Select(pair => pair.Count()), Is.All.EqualTo(2));
            Assert.That(marks.Where(mark => mark.Value == PlaystationMarker.Cross).All(mark => !death.IsDoomed(mark.Key)));
            Assert.That(marks.Where(mark => mark.Value is PlaystationMarker.Triangle or PlaystationMarker.Square).GroupBy(mark => mark.Value)
                .All(pair => pair.Count(mark => death.IsDoomed(mark.Key)) == 1), "a Doom and one without on each");
        }
        Assert.Multiple(() =>
        {
            // Any two of the eight: 1 - C(5,2)/C(8,2), and 2 in 8.
            Assert.That(struckAndMarked / 1500f, Is.EqualTo(0.643f).Within(0.04f), "Thunderstruck on a tether or the blue marker");
            Assert.That(struckAndCauterized / 1500f, Is.EqualTo(0.25f).Within(0.04f), "Thunderstruck on the Cauterize player");
            Assert.That(struck.Values.Select(times => times / 1500f), Is.All.EqualTo(0.25f).Within(0.04f), "Thunderstruck on each seat");
            Assert.That(altarOnTheMarkedPlayer / 1500f, Is.EqualTo(0.25f).Within(0.04f), "Altar Flare on the Cauterize player");
            Assert.That(eyes, Has.Count.EqualTo(3));
        });
    }

    [Test]
    public void EveryPickHolds()
    {
        for (var seed = 0; seed < 60; seed++)
        {
            var at = seed;
            var role = PerRole.All[seed % 8];
            var other = PerRole.All[(seed + 3) % 8];
            var o = new Overrides
            {
                Vedrfolnir = (DsrP5Cardinal)(at % 4), GrinnauxNearVedrfolnir = at % 2 == 0, Darkscale = (DsrP5Cardinal)(at / 2 % 4), GuerriqueNearDarkscale = at % 3 == 0,
                Thordan = (DsrP5Compass)(at % 8), Eye = (DsrP5Eye)(at % 3),
            };
            o.WrathJob[role] = (DsrP5WrathJob)(at % 6);
            o.Thunderstruck[other] = at % 2 == 0;
            o.Doomed[other] = at % 3 != 0;
            o.Symbol[role] = (PlaystationMarker)(at % 4);
            o.LinePlace[role] = 2 + at % 6;
            if (WithSeats(o.Validate).Any) continue;
            var state = Rolled(o, seed);
            Assert.Multiple(() =>
            {
                Assert.That(state.Wrath.Vedrfolnir, Is.EqualTo(Direction.Cardinal[at % 4]));
                Assert.That(state.Wrath.GrinnauxNearVedrfolnir, Is.EqualTo(at % 2 == 0));
                Assert.That(JobOf(state.Wrath, role), Is.EqualTo((DsrP5WrathJob)(at % 6)));
                Assert.That(state.Wrath.IsThunderstruck(other), Is.EqualTo(at % 2 == 0));
                Assert.That(state.Death.Darkscale, Is.EqualTo(Direction.Cardinal[at / 2 % 4]));
                Assert.That(state.Death.Guerrique, Is.EqualTo(at % 3 == 0 ? state.Death.Darkscale : state.Death.Darkscale.Flip()));
                Assert.That(state.Death.Thordan, Is.EqualTo(Direction.All[at % 8]));
                Assert.That(state.Death.Eye, Is.EqualTo(state.Death.Thordan.Flip().Rotate((at % 3) switch { 1 => 1, 2 => -1, _ => 0 })));
                Assert.That(state.Death.IsDoomed(other), Is.EqualTo(at % 3 != 0));
                Assert.That(state.Line[1 + at % 6], Is.EqualTo(role));
                var doomed = state.Line.Where(state.Death.IsDoomed).ToList();
                Assert.That(state.Death.Markers([doomed[0], doomed[^1]])[role], Is.EqualTo((PlaystationMarker)(at % 4)));
            });
        }
    }

    // Alone, whatever the player asks for of its own is reported or holds, on every seat.
    [Test]
    public void WhateverOnePlayerAsksForHoldsUnlessItIsReported()
    {
        static T?[] OrAuto<T>(params T[] values) where T : struct => [null, .. values.Select(value => (T?)value)];
        var broken = new List<string>();
        foreach (var job in OrAuto(Enum.GetValues<DsrP5WrathJob>()))
            foreach (var struck in OrAuto(true, false))
                foreach (var altar in OrAuto(true, false))
                {
                    var o = new Overrides();
                    (o.WrathJob.Mine, o.Thunderstruck.Mine, o.AltarFlare.Mine) = (job, struck, altar);
                    var reported = o.Validate().Any;
                    foreach (var seat in PerRole.All)
                    {
                        var wrath = DsrP5Deal.Wrath(new Rng(5), seat, o, out var held);
                        var holds = held && (job is null || JobOf(wrath, seat) == job) && (struck is null || wrath.IsThunderstruck(seat) == struck)
                            && (altar is null || wrath.AltarFlare == seat == altar);
                        if (holds == reported) broken.Add($"{seat}: {job}, Thunderstruck {struck}, Altar Flare {altar}: {(reported ? "reported, yet it holds" : "lost and not said")}");
                    }
                }
        foreach (var doomed in OrAuto(true, false))
            foreach (var symbol in OrAuto(PlaystationMarker.Circle, PlaystationMarker.Triangle, PlaystationMarker.Square, PlaystationMarker.Cross))
                foreach (var place in OrAuto(1, 2, 3, 4, 5, 6, 7, 8))
                {
                    var o = new Overrides();
                    (o.Doomed.Mine, o.Symbol.Mine, o.LinePlace.Mine) = (doomed, symbol, place);
                    var reported = o.Validate().Any;
                    foreach (var seat in PerRole.All)
                    {
                        var line = DsrP5Deal.Line(seat, o);
                        var death = DsrP5Deal.Death(new Rng(5), seat, o, line, out var held);
                        var dooms = line.Where(death.IsDoomed).ToList();
                        var holds = held && line.Distinct().Count() == 8 && (doomed is null || death.IsDoomed(seat) == doomed) && (place is null || line[place.Value - 1] == seat)
                            && (symbol is null || death.Markers([dooms[0], dooms[^1]])[seat] == symbol);
                        if (holds == reported) broken.Add($"{seat}: Doom {doomed}, {symbol}, place {place}: {(reported ? "reported, yet it holds" : "lost and not said")}");
                    }
                }
        Assert.That(broken, Is.Empty);
    }

    private static readonly (string What, Action<Overrides> Pick)[] Impossible =
    [
        ("two blue markers", o => (o.WrathJob[MainTank], o.WrathJob[OffTank]) = (DsrP5WrathJob.SkywardLeap, DsrP5WrathJob.SkywardLeap)),
        ("three Thunderstruck", o => (o.Thunderstruck[MainTank], o.Thunderstruck[OffTank], o.Thunderstruck[CasterDps]) = (true, true, true)),
        ("Altar Flare on a Thunderstruck player", o => (o.AltarFlare[MainTank], o.Thunderstruck[MainTank]) = (true, true)),
        ("Altar Flare on a player with nothing", o => (o.AltarFlare[MainTank], o.WrathJob[MainTank]) = (true, DsrP5WrathJob.Nothing)),
        ("Liquid Heaven on a Thunderstruck player", o => (o.WrathJob[MainTank], o.Thunderstruck[MainTank]) = (DsrP5WrathJob.LiquidHeaven, true)),
        ("five Dooms", o => { foreach (var seat in PerRole.All.Take(5)) o.Doomed[seat] = true; }),
        ("a circle without Doom", o => (o.Symbol[MainTank], o.Doomed[MainTank]) = (PlaystationMarker.Circle, false)),
        ("a cross with Doom", o => (o.Symbol[MainTank], o.Doomed[MainTank]) = (PlaystationMarker.Cross, true)),
        ("two in one place", o => (o.LinePlace[MainTank], o.LinePlace[OffTank]) = (4, 4)),
        ("a circle between two other Dooms", o =>
        {
            (o.Doomed[MainTank], o.Doomed[OffTank], o.Doomed[CasterDps]) = (true, true, true);
            (o.LinePlace[MainTank], o.LinePlace[OffTank], o.LinePlace[CasterDps]) = (1, 4, 8);
            o.Symbol[OffTank] = PlaystationMarker.Circle;
        }),
    ];

    [Test]
    public void PicksNoDealCanGiveAreReported()
        => Assert.Multiple(() =>
        {
            Assert.That(WithSeats(new Overrides().Validate).Any, Is.False);
            foreach (var (what, pick) in Impossible)
            {
                var o = new Overrides();
                Assert.That(WithSeats(o.Validate).Any, Is.False);
                pick(o);
                Assert.That(WithSeats(o.Validate).Any, what);
                Assert.That(WithSeats(o.Validate).Any, $"{what}, asked again");
                foreach (var setting in new IPerRoleSetting[] { o.WrathJob, o.Thunderstruck, o.AltarFlare, o.Doomed, o.Symbol, o.LinePlace }) setting.Clear();
                Assert.That(WithSeats(o.Validate).Any, Is.False, $"{what}, taken back");
            }
        });

    // ---- Start from

    private static readonly Part[] LaterParts = [.. DsrP5KingThordanParts.All.Skip(1)];

    // Out of sight after Wrath, and in the enemy list 2 s longer.
    private static readonly string[] Dragons = [$"{DsrKnights.Vedrfolnir.BNpcBaseId}", $"{DsrKnights.Vidofnir.BNpcBaseId}", $"{DsrKnights.Darkscale.BNpcBaseId}"];

    // Compared 0.4 s in: who can be targeted and where they stand, whom he is on, the statuses, the gauge, the puddles, the
    // enemy list, his music and the Eye, with the party within a few steps of where the whole run has it then, but for a
    // seat its limit break still holds where it pressed it: a later start has it walked on.
    [Test]
    public void ALaterStartIsSetUpAsTheWholeRunIsByThen([ValueSource(nameof(LaterParts))] Part part, [Values] DsrP5TankPlan plan)
    {
        var seed = Random.Shared.Next();
        var starts = DsrP5KingThordanParts.FightClock(part);
        Stood? whole = null, later = null;
        var wholeRun = Play(null, seed, o => o.TankPlan = plan, stopAt: starts + 0.5f, probe: p => { if (p.Crossed(In(Part.Opening, starts + 0.4f))) whole = Look(p, part); });
        var laterRun = Play(part, seed, o => o.TankPlan = plan, stopAt: starts + 0.5f, probe: p => { if (p.Crossed(0.4f)) later = Look(p, part); });
        Assert.Multiple(() =>
        {
            Assert.That(Rolls(laterRun.State), Is.EqualTo(Rolls(wholeRun.State)));
            Assert.That(later!.Targetable, Is.EqualTo(whole!.Targetable), "who can be targeted");
            Assert.That(later.Listed, Is.EqualTo(whole.Listed), "the enemy list");
            Assert.That(later.Holder, Is.EqualTo(whole.Holder), "whom he is on");
            Assert.That(later.Gauge, Is.EqualTo(whole.Gauge).Within(0.03f), "the gauge");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses), "statuses");
            Assert.That(later.HisStatuses, Is.EqualTo(whole.HisStatuses), "his statuses");
            Assert.That(later.Puddles, Is.EqualTo(whole.Puddles), "puddles");
            Assert.That(later.Bars, Is.EqualTo(whole.Bars), "bars");
            Assert.That(later.Left, Is.EqualTo(whole.Left).Within(0.15f), "how long the party's statuses still run");
            Assert.That(Vector2.Dot(later.Faces, whole.Faces), Is.GreaterThan(MathF.Cos(20f * MathF.PI / 180f)), $"he faces {later.Faces} for {whole.Faces}");
            Assert.That(later.Music, Is.EqualTo(whole.Music), "his music");
            foreach (var (who, spot) in whole.Shown.Where(entry => part != Part.Quaga || !Dragons.Contains(entry.Key)))
                Assert.That(later.Shown.TryGetValue(who, out var at) ? Vector2.Distance(at, spot) : 99f, Is.LessThan(1f), $"{who} for {spot}");
            foreach (var role in PerRole.All.Except(whole.Held))
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(4f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
        });
    }

    [Test]
    public void ALaterStartPlaysOnTheWholePhasesTimes([ValueSource(nameof(LaterParts))] Part part)
    {
        var starts = DsrP5KingThordanParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), o => o.TankPlan = DsrP5TankPlan.Swap);
        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
            {
                // Found under way, their bars started before the run did.
                if (bar && UnderWay.Contains((part, action))) continue;
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at.Where(t => t >= starts)).Within(0.1f),
                    $"{Natives.Data.ActionName(action)} {action:X}, {(bar ? "bar" : "hit")}");
            }
        });
    }

    private static readonly (Part Part, uint Action)[] UnderWay =
        [(Part.Quaga, ActionId.AltarFlareHit), (Part.Doom, ActionId.WingsOfSalvationHit), (Part.Meteors, ActionId.HolyMeteor)];

    // The client has each actor some frames after its spawn packet and drops a cast sent before.
    [TestCase(Part.Quaga, ActionId.AltarFlareHit, 1, 55.46f)]
    [TestCase(Part.Doom, ActionId.WingsOfSalvationHit, 4, 116.16f)]
    [TestCase(Part.Meteors, ActionId.HolyMeteor, 1, 123.34f)]
    public void WhatALaterStartFindsUnderWayShowsWithTheClientsSpawnsLanding(Part part, uint action, int bars, float hitAt)
    {
        var shown = Play(part, Random.Shared.Next(), stopAt: hitAt + 0.5f, spawnFrames: (2, 6));
        Assert.Multiple(() =>
        {
            Assert.That(Times(shown, "cast", action), Has.Count.EqualTo(bars).And.All.LessThan(shown.StartsAt + 0.4f));
            Assert.That(Times(shown, "ability", action), Has.Count.EqualTo(bars).And.All.EqualTo(hitAt).Within(0.3f));
        });
    }

    private sealed record Stood(List<string> Targetable, List<string> Listed, PartyRole? Holder, float Gauge, List<string> Statuses, List<string> HisStatuses,
        List<float> Left, Vector2 Faces, string Puddles, List<string> Bars, string Music, Dictionary<string, Vector2> Shown, Dictionary<PartyRole, Vector2> Party, List<PartyRole> Held);

    private static Stood Look(ScenarioProbe p, Part part)
    {
        var state = Scenario(p).State!;
        var enemies = p.World.Children.OfType<SimEnemy>().Where(e => e.IsActive && !e.Dead).ToList();
        // Those nobody sees stand wherever they left.
        var seen = enemies.Where(e => e.Targetable || e.InEnemyList).ToList();
        return new Stood(
            enemies.Where(e => e.Targetable).Select(Named).Order().ToList(),
            enemies.Where(e => e.InEnemyList).Select(Named).Order().ToList(),
            state.King!.Enemy!.Targetable ? (state.King.Target as ISimPartyMember)?.Role : null,
            state.LimitBreaks!.Gauge,
            PerRole.All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Where(s => s.StatusId != Sprint).Select(s => $"{role} {s.StatusId}")).Order().ToList(),
            state.King.Enemy!.ActiveStatusSnapshot.Select(s => $"{s.StatusId}").Order().ToList(),
            PerRole.All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Where(s => s.StatusId != Sprint).OrderBy(s => s.StatusId).Select(s => s.RemainingTime)).ToList(),
            new Vector2(MathF.Sin(state.King.Enemy.Rotation), MathF.Cos(state.King.Enemy.Rotation)),
            string.Join(", ", p.World.Children.OfType<SimEventObject>().Where(o => o.IsAlive && o.EObjRowId != Spent(part)).GroupBy(o => o.EObjRowId).OrderBy(g => g.Key).Select(g => $"{g.Count()} of {g.Key}")),
            enemies.Where(e => e.IsCasting).Select(Named).Order().ToList(),
            p.Fake.Timeline.Rows.Last(r => r["kind"] == "bgm")["id"],
            seen.GroupBy(Named).ToDictionary(g => g.Key, g => Flat(g.First().Position)),
            Party(p),
            PerRole.All.Where(role => p.Member(role)!.HeldByLimitBreak).ToList());
    }

    // Doom's puddles, washed in and fading as the meteors come, are left out of a start there.
    private static uint? Spent(Part part) => part == Part.Meteors ? EObjId.WingsOfSalvationPuddle : null;

    private const ushort Sprint = 50;

    private static string Named(SimEnemy enemy) => $"{enemy.BNpcBaseId}";

    private static string Rolls(DsrP5KingThordanState s)
        => $"{s.Wrath.Vedrfolnir} {s.Wrath.GrinnauxNearVedrfolnir} {s.Wrath.IgnasseTether} {s.Wrath.VellguineTether} {s.Wrath.SkywardLeap} {s.Wrath.Cauterize} "
            + $"{s.Wrath.LiquidHeaven} {s.Wrath.AltarFlare} {string.Join(" ", s.Wrath.Thunderstruck)} {s.Death.Darkscale} {s.Death.Guerrique} {s.Death.Thordan} {s.Death.Eye} "
            + string.Join(" ", s.Death.Order) + " " + string.Join(" ", s.Line);

    // ---- helpers

    private sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, float StartsAt, DsrP5KingThordanState State);

    // `probe` and `stopAt` run with the phase's clock where they name a time through In.
    private static Played Play(Part? from, int seed, Action<Overrides>? set = null, Part last = Part.SecondBusters, float? stopAt = null, Action<ScenarioProbe>? probe = null,
        PartyRole? seat = null, (int, int) spawnFrames = default)
    {
        SimTimeline? timeline = null;
        DsrP5KingThordanState? state = null;
        var starts = DsrP5KingThordanParts.FightClock(from ?? Part.Opening);
        var run = ScenarioRun.Execute(typeof(DsrP5KingThordanScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            StopAt = stopAt - starts,
            SpawnFrames = spawnFrames,
            Overrides = overrides =>
            {
                var o = (Overrides)overrides;
                set?.Invoke(o);
                if (last == Part.SecondBusters) o.StartFrom = from;
                else o.Parts = (from ?? Part.Opening, last);
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                state ??= Scenario(p).State;
                probe?.Invoke(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return new Played(timeline!.Rows, starts, state!);
    }

    private static NegativeRun<DsrP5KingThordanScenario> From(Part part, PartyRole player, Action<Overrides>? tweak = null)
        => Negative<DsrP5KingThordanScenario>(player).Overrides<Overrides>(o =>
        {
            Dealt(o);
            o.StartFrom = part;
            tweak?.Invoke(o);
        });

    // The player put wrong on purpose, on the phase's clock: a move without a place takes it off the strat where it stands.
    private static ScenarioRun Broken(Part part, PartyRole seat, float until, (float At, Vector2? To, float? Facing)[] moves, bool godMode = false,
        Action<ScenarioProbe>? probe = null)
        => ScenarioRun.Execute(typeof(DsrP5KingThordanScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            StopAt = In(part, until),
            GodMode = godMode,
            Overrides = overrides =>
            {
                Dealt((Overrides)overrides);
                ((Overrides)overrides).StartFrom = part;
            },
            Takeovers = [.. moves.Select(move => new Takeover(In(part, move.At), move.To, move.Facing))],
            Probe = probe,
        });

    private static void CostsADamageDown(ScenarioRun run, string who, string why)
        => Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty, run.ToString);
            Assert.That(run.MechanicFailures, Is.Not.Empty, run.ToString);
            Assert.That(run.MechanicFailures.Select(failure => failure.Reason), Has.Some.Contains(why).IgnoreCase.And.All.StartsWith($"{who}: "), run.ToString);
        });

    private static float In(Part part, float at) => at - DsrP5KingThordanParts.FightClock(part);

    private static DsrP5KingThordanScenario Scenario(ScenarioProbe p) => (DsrP5KingThordanScenario)p.Game.ActiveScenario!;

    private static Dictionary<PartyRole, Vector2> Party(ScenarioProbe p) => PerRole.All.ToDictionary(role => role, role => Flat(p.Member(role)!.Position));

    private static void Standing(IReadOnlyDictionary<PartyRole, Vector2> party, params (PartyRole Seat, float X, float Z)[] spots)
    {
        foreach (var (seat, x, z) in spots) Assert.That(Vector2.Distance(party[seat], new(x, z)), Is.LessThan(0.8f), $"{seat} at {party[seat]} for ({x}, {z})");
    }

    private static void Bearings(IReadOnlyDictionary<PartyRole, Vector2> party, params (PartyRole Seat, float Degrees)[] bearings)
    {
        foreach (var (seat, degrees) in bearings)
            Assert.That(Vector2.Dot(Vector2.Normalize(party[seat]), Bearing(degrees)), Is.GreaterThan(MathF.Cos(3f * MathF.PI / 180f)), $"{seat} at {party[seat]} for {degrees}");
    }

    // How far `at` stands from a line through `from`, both turned by the dragons' frame.
    private static float Aside(Vector2 at, Direction frame, Vector2 from, Vector2 along)
    {
        var (start, way) = (Turned(from), Turned(along));
        var to = at - start;
        return MathF.Abs(to.X * way.Y - to.Y * way.X);

        Vector2 Turned(Vector2 spot) => Flat(frame.Apply(new Vector3(spot.X, 0f, spot.Y)));
    }

    private static DsrP5WrathJob JobOf(DsrP5WrathOfTheHeavensState wrath, PartyRole seat)
        => seat == wrath.IgnasseTether ? DsrP5WrathJob.IgnasseTether
            : seat == wrath.VellguineTether ? DsrP5WrathJob.VellguineTether
            : seat == wrath.SkywardLeap ? DsrP5WrathJob.SkywardLeap
            : seat == wrath.Cauterize ? DsrP5WrathJob.Cauterize
            : seat == wrath.LiquidHeaven ? DsrP5WrathJob.LiquidHeaven : DsrP5WrathJob.Nothing;

    private static T WithSeats<T>(Func<T> of)
    {
        PerRole.ForceSeats = true;
        try
        {
            return of();
        }
        finally
        {
            PerRole.ForceSeats = false;
        }
    }

    private static DsrP5KingThordanState Rolled(Overrides o, int seed)
    {
        DsrP5KingThordanState? state = null;
        ScenarioRun.Execute(typeof(DsrP5KingThordanScenario), 0, seed, new ScenarioRunOptions
        {
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Overrides = overrides =>
            {
                var into = (Overrides)overrides;
                foreach (var property in typeof(Overrides).GetProperties().Where(property => property.CanWrite)) property.SetValue(into, property.GetValue(o));
            },
            Probe = p => state ??= Scenario(p).State,
        });
        return state!;
    }

    private static List<float> Times(Played run, string kind, uint actionId) => At(run, r => r["kind"] == kind && r["id"] == $"{actionId}");

    private static List<float> Gains(Played run, ushort status) => At(run, r => r["kind"] == "status_gain" && r["id"] == $"{status}");

    private static List<float> Losses(Played run, ushort status) => At(run, r => r["kind"] == "status_lose" && r["id"] == $"{status}");

    // Each marker 0x22 puts up.
    private static List<float> Marks(Played run, uint icon) => At(run, r => r["kind"] is "ac" or "ac_self" or "ac_target" && r["id"] == "0x22" && r["p"].StartsWith($"0x{icon:X},"));

    // Each tether 0x23 draws.
    private static List<float> Tethers(Played run, uint tether)
        => At(run, r => r["kind"] is "ac" or "ac_self" or "ac_target" && r["id"] == "0x23" && r["p"].Split(',')[1] == $"0x{tether:X}");

    private static List<float> At(Played run, Func<Dictionary<string, string>, bool> row) => run.Rows.Where(row).Select(r => Time(r) + run.StartsAt).Order().ToList();

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static Vector2 Spot(Dictionary<string, string> row)
        => new(float.Parse(row["x"], CultureInfo.InvariantCulture) - 100f, float.Parse(row["z"], CultureInfo.InvariantCulture) - 100f);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }
}
