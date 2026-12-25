using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amt.Pari;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins every roll a mistake below stands by: her right
// arm throughout, the western wall second and a spread at Fireflight; the north-western corner and a spread at the Wheel; the front
// twice and then the rear at Four Long Nights and Charmed Flight, the baits near, near, far and far; the healer and the melee
// burning at Pari's Curse, whose ice ends in the east; the stains that leave the north and then the east; and the tank chained to
// the healer.
public class AmtPariScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AmtPariStateOverrides o)
    {
        (o.FireflightArm, o.FireflightSide, o.FireflightShare) = (AmtArm.Right, AmtSide.West, AmtShare.Spread);
        (o.WheelArm, o.WheelCorner, o.WheelShare) = (AmtArm.Right, AmtCorner.NorthWest, AmtShare.Spread);
        (o.NightsArm, o.NightsFirst, o.NightsChange, o.NightsBaits) = (AmtArm.Right, AmtHalf.Front, AmtChange.AfterTheSecond, AmtBaits.NearNearFarFar);
        (o.Burning, o.Shuffle) = (AmtBurning.BothSolitudes, 1);
        (o.Curses[MainTank], o.Curses[RegenHealer], o.Curses[MeleeDpsA], o.Curses[PhysRangedDps]) =
            (AmtCurse.Stack, AmtCurse.FirstSolitude, AmtCurse.SecondSolitude, AmtCurse.Beside);
        (o.Stains, o.Chained) = (AmtStains.NorthThenEast, AmtChained.TankWithHealer);
        o.Pillars = [PhysRangedDps, RegenHealer, MainTank, MeleeDpsA, RegenHealer, PhysRangedDps, MeleeDpsA, MainTank];
        (o.Doubles, o.TowersBySideWalls, o.Kindled) = (AmtDoubles.NorthAndEast, 0, 0);
        (o.Flames[MainTank], o.Flames[RegenHealer]) = (AmtFlame.Marked, AmtFlame.Marked);
        (o.CharmedArm, o.CharmedFirst, o.CharmedChange, o.Baubles) = (AmtArm.Right, AmtHalf.Front, AmtChange.AfterTheSecond, 0);
    }

    // ---- the timeline

    private static float[] Times(int count, params float[] at) => [.. at.SelectMany(time => Enumerable.Repeat(time, count))];

    private static uint[] ByArm(uint rightArms) => [rightArms, rightArms + 1];

    private static readonly uint[] HalfCuts = [.. AmtPariActions.HalfCuts.Values.Select(action => action.ActionId)];

    private static readonly (string What, uint[] Actions, bool Bar, float[] At)[] Casts =
    [
        ("Heat Burst", [ActionId.HeatBurst], true, [8.90f, 310.20f]),
        ("she warps off", [ActionId.WarpAway], false, [22.11f, 46.66f, 81.71f, 163.63f, 271.52f, 321.90f]),
        ("Fireflight", [.. ByArm(ActionId.FireflightSpread), .. ByArm(ActionId.FireflightStack)], true, [24.02f]),
        ("a ride's burning side", ByArm(ActionId.CarpetRidesHalf), true, [34.72f, 36.77f, 38.83f, 156.06f]),
        ("she or a clone rides", ByArm(ActionId.CarpetRide), false, [36.12f, 38.17f, 40.22f, 157.57f, .. Times(2, 247.50f, 254.40f)]),
        ("Sun Circlet", [ActionId.SunCirclet], true, [42.54f]),
        ("Fireflight's circles", [ActionId.FireflightsCircle], false, Times(4, 45.63f)),
        ("Wheel of Fableflight", ByArm(ActionId.WheelOfFableflight), true, Times(4, 53.45f)),
        ("Scattered Kindling", [ActionId.ScatteredKindling], true, [58.36f]),
        ("its circles", [ActionId.KindlingsCircle], false, Times(4, 66.43f)),
        ("half the floor", HalfCuts, false, [.. Times(4, 66.60f), 102.58f, 105.66f, 108.73f, 111.81f, 293.87f, 296.93f, 300.02f, 303.09f]),
        ("Fire of Victory", [ActionId.FireOfVictory], true, [71.51f]),
        ("Four Long Nights", ByArm(ActionId.FourLongNights), true, [83.50f]),
        ("Fell Firework", [ActionId.FellFirework], false, [102.62f, 105.69f, 108.78f, 111.85f]),
        ("Fire Well", [ActionId.FireWell], false, [102.62f, 105.69f, 108.78f, 111.85f]),
        ("Pari's Curse", [ActionId.ParisCurse], true, [121.02f]),
        ("the icy bauble comes", [ActionId.CharmingBaublesOfIce], true, [131.18f]),
        ("the clone's strip", ByArm(ActionId.ClonesLongFableflight), true, [131.26f]),
        ("Thieves' Weave", [ActionId.ThievesWeave], true, [136.26f]),
        ("the carpets come down", [ActionId.CarpetsCover], true, Times(3, 139.89f)),
        ("they fly", [ActionId.CarpetTakesOff], false, Times(3, 143.99f, 146.60f, 149.22f)),
        ("fiery baubles", [ActionId.CharmingBaubles], false, [148.42f, 257.17f]),
        ("the carpets unravel", [ActionId.Unravel], true, Times(3, 151.78f)),
        ("Burning Gleam", [ActionId.BurningGleam], true, [.. Times(2, 151.17f), .. Times(3, 259.94f), .. Times(2, 286.91f, 289.94f, 292.96f, 295.94f)]),
        ("Chilling Gleam", [ActionId.ChillingGleam], true, [156.25f]),
        ("Fire Powder", [ActionId.FirePowder], false, Times(2, 158.66f)),
        ("High Fire Powder", [ActionId.HighFirePowder], false, [158.66f]),
        ("Spurning Flames", [ActionId.SpurningFlames], true, [165.43f]),
        ("Impassioned Sparks", [ActionId.ImpassionedSparks], true, [177.59f]),
        ("she throws sparks", [ActionId.SheThrowsSparks], false, [185.68f, 188.75f, 191.81f]),
        ("they fall", [ActionId.ASparkFalls], true, Times(4, 184.67f, 187.75f, 190.82f, 193.88f)),
        ("their stains", [ActionId.Stain], true, Times(4, 187.12f, 190.20f, 193.28f, 196.35f)),
        ("Burning Pillar", [ActionId.BurningPillar], true, Times(2, 192.61f, 197.63f, 202.63f, 207.64f)),
        ("Hot Foot", [ActionId.HotFoot], false, Times(4, 215.63f)),
        ("Scouring Scorn", [ActionId.ScouringScorn], true, [216.96f]),
        ("Doubling", [ActionId.Doubling], true, [230.18f]),
        ("the first two clones' strips", ByArm(ActionId.FirstFableflight), true, Times(2, 237.43f)),
        ("the other two's", ByArm(ActionId.SecondFableflight), true, Times(2, 237.43f)),
        ("the towers", [ActionId.Tower], true, Times(4, 239.46f, 246.48f)),
        ("a clone's burning side", ByArm(ActionId.DoublingsHalf), true, Times(2, 246.06f, 252.97f)),
        ("Kindled Flame", [ActionId.KindledFlameAgain], true, [261.31f]),
        ("its stacks", [ActionId.FlamesStackAgain], false, Times(2, 266.39f)),
        ("Charmed Flight", ByArm(ActionId.CharmedFlight), true, [274.28f]),
        ("the last Spurning Flames", [ActionId.LastSpurningFlames], true, [323.61f]),
    ];

    [Test]
    public void EveryCastComesAtItsTime([Values(0, 1)] int strat)
    {
        var run = Play(null, Random.Shared.Next(), Spreads, strat: strat);

        Assert.Multiple(() =>
        {
            foreach (var (what, actions, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", actions), Is.EqualTo(at).Within(0.12f), what);
            Assert.That(Times(run, "ability", ActionId.UtterImmolation, ActionId.BurningChains, ActionId.TowerLeftEmpty), Is.Empty, "what only a mistake sets off");
        });
    }

    private static void Spreads(AmtPariStateOverrides o) => o.FireflightShare = o.WheelShare = AmtShare.Spread;

    [Test]
    public void EitherFireCanBeStacksInstead()
    {
        var run = Play(null, Random.Shared.Next(), o => o.FireflightShare = o.WheelShare = AmtShare.Stack, stopAt: 80f);

        Assert.That(Times(run, "ability", ActionId.FireflightsStack), Is.EqualTo(new[] { 45.63f }).Within(0.07f));
        Assert.That(Times(run, "cast", ActionId.KindledFlame), Is.EqualTo(new[] { 58.36f }).Within(0.07f));
        Assert.That(Times(run, "ability", ActionId.FlamesStack), Is.EqualTo(Times(2, 66.43f)).Within(0.07f));
        Assert.That(Times(run, "ability", ActionId.FireflightsCircle, ActionId.KindlingsCircle), Is.Empty);
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.FireResistanceDown}").Select(Time), Is.EqualTo(Times(4, 66.43f)).Within(0.07f),
            "Fireflight's stack leaves none");
    }

    [TestCase(false, TestName = "Fireflight's stack goes at the healer")]
    [TestCase(true, TestName = "With the healer down Fireflight's stack goes at one of the others")]
    public void FireflightsStackGoesAtTheHealer(bool healerDown)
    {
        var run = Play(AmtPariPart.Pull, Random.Shared.Next(), o => o.FireflightShare = AmtShare.Stack, stopAt: 46f, dies: p =>
        {
            if (healerDown && p.Crossed(43f)) p.Member(RegenHealer)!.Die(TheEnvironment, "the test");
        });
        var stack = run.Rows.Single(r => r["kind"] == "ability" && r["id"] == $"{ActionId.FireflightsStack}");
        Assert.That(run.Seats[stack["target"]] == RegenHealer, Is.EqualTo(!healerDown));
    }

    // The tank never leaves her reach but as she leaves it.
    [Test]
    public void SheSwingsAtHerTimes([Values(0, 1)] int strat)
    {
        var swings = Times(Play(null, Random.Shared.Next(), strat: strat), "ability", ActionId.Attack);

        Assert.That(swings, Is.EqualTo(new[]
        {
            0.75f, 3.77f, 6.80f, 14.87f, 17.89f, 20.92f, 48.17f, 51.21f, 54.24f, 57.27f, 78.55f, 81.58f, 117.87f, 120.88f, 128.93f, 135.00f, 141.06f, 144.09f,
            147.12f, 150.16f, 153.18f, 156.20f, 161.47f, 226.02f, 229.04f, 259.20f, 270.36f, 306.11f, 309.13f, 317.18f, 320.23f,
        }).Within(0.2f));
    }

    private static readonly uint[] HerArms = [LockonId.HerFrontLeftArm, LockonId.HerRearLeftArm, LockonId.HerRearRightArm, LockonId.HerFrontRightArm];
    private static readonly uint[] ItsArms = [LockonId.ItsFrontLeftArm, LockonId.ItsRearLeftArm, LockonId.ItsRearRightArm, LockonId.ItsFrontRightArm];

    private static readonly (string What, uint[] Icons, float[] At)[] Markers =
    [
        ("which half each clone of the Wheel cuts", ItsArms, Times(4, 54.42f)),
        ("Fire of Victory", [LockonId.TankBuster], [71.51f]),
        ("which half she cuts", HerArms, [85.43f, 89.46f, 93.47f, 97.49f, 276.20f, 280.20f, 284.20f, 288.30f]),
        ("the letters light up", [LockonId.LettersLightUp], Times(4, 208.37f)),
        ("the chains to come", [LockonId.ChainsToCome], Times(4, 210.51f)),
        ("a clone is on you", [LockonId.ACloneIsOnYou], Times(2, 239.38f, 246.39f)),
        ("Kindled Flame's two", [LockonId.FlamesStack], Times(2, 261.22f)),
    ];

    [Test]
    public void EveryMarkerShowsAtItsTime()
    {
        var shown = Shown(Play(null, Random.Shared.Next()), HeadMarker);

        Assert.Multiple(() =>
        {
            foreach (var (what, icons, at) in Markers)
                Assert.That(shown.Where(one => icons.Contains(one.Id)).Select(one => one.At).Order(), Is.EqualTo(at).Within(0.07f), what);
            Assert.That(shown, Has.Count.EqualTo(Markers.Sum(one => one.At.Length)), "and no other");
        });
    }

    [Test]
    public void EveryTetherShowsAtItsTime()
    {
        var shown = Shown(Play(null, Random.Shared.Next()), TetherLine);

        Assert.Multiple(() =>
        {
            foreach (var (what, tether, at) in new (string, uint, float[])[]
                     {
                         ("the rugs", TetherId.Rug, [24.96f, 28.02f, 31.07f, 132.25f]),
                         ("the chains", TetherId.Chains, Times(2, 211.38f)),
                         ("Doubling's clones", TetherId.ClonesTarget, Times(4, 239.38f)),
                     })
                Assert.That(shown.Where(one => one.Id == tether).Select(one => one.At).Order(), Is.EqualTo(at).Within(0.07f), what);
            Assert.That(shown, Has.Count.EqualTo(10), "and no other");
        });
    }

    private const string HeadMarker = "0x22", TetherLine = "0x23";

    private static List<(float At, uint Id)> Shown(Played run, string control)
        => run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == control)
            .Select(r => (Time(r), Convert.ToUInt32(r["p"].Split(',')[control == HeadMarker ? 0 : 1], 16))).ToList();

    // A client drops what is sent to an actor that has not landed yet.
    [Test]
    public void ARugsEndsLieThereBeforeItsLineShows()
    {
        var run = Play(null, Random.Shared.Next());
        var lines = run.Rows.Where(r => r["kind"] == "ac" && r["id"] == TetherLine && Convert.ToUInt32(r["p"].Split(',')[1], 16) == TetherId.Rug).ToList();

        Assert.That(lines, Has.Count.EqualTo(4));
        Assert.That(lines.Select(line => Time(line) - Time(run.Rows.Last(r => r["kind"] == "spawn" && r["actor"] == line["actor"] && Time(r) <= Time(line)))), Is.All.EqualTo(1f).Within(0.07f));
    }

    // She is gone from sight, and stays who she was.
    [Test]
    public void SheIsOneThroughDoubling()
    {
        HashSet<SimEnemy> her = [];
        var turns = new List<float>();
        var could = false;
        Play(null, Random.Shared.Next(), Rolled, probe: p =>
        {
            if (State(p).Pari is not { } pari) return;
            her.Add(pari);
            if (pari.Targetable != could) turns.Add(p.Time);
            could = pari.Targetable;
        });

        Assert.That(her, Has.Count.EqualTo(1));
        Assert.That(turns.Where(at => at is > 1f and < 320f), Is.EqualTo(new[] { 237.26f, 255.43f }).Within(0.07f));
    }

    [Test]
    public void ABaubleLightsUpBeforeItsStatus()
    {
        var run = Play(null, Random.Shared.Next());
        var lights = run.Rows.Where(r => r["kind"] == "ac" && r["id"] == "0x197" && Convert.ToUInt32(r["p"].Split(',')[0], 16) == TimelineId.BaubleLightsUp).ToList();
        var statuses = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.Shows}" && r["detail"].Contains($"{StatusParam.Lit}")).ToList();

        Assert.That(statuses, Is.Not.Empty);
        Assert.That(lights.Select(r => (r["actor"], Time(r))).Order(), Is.EqualTo(statuses.Select(r => (r["actor"], Time(r) - 0.4f)).Order())
            .Using<(string Actor, float At)>((one, other) => one.Actor == other.Actor && MathF.Abs(one.At - other.At) < 0.07f));
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.FireResistanceDown, 45.63f, 1.96f, 4),
        (StatusId.FireResistanceDown, 66.43f, 1.96f, 4),
        (StatusId.MagicVulnerabilityUp, 102.62f, 1.96f, 3),
        (StatusId.DarkResistanceDown, 102.62f, 9.96f, 1),
        (StatusId.MagicVulnerabilityUp, 105.69f, 1.96f, 3),
        (StatusId.DarkResistanceDown, 105.69f, 9.96f, 1),
        (StatusId.MagicVulnerabilityUp, 108.78f, 1.96f, 3),
        (StatusId.DarkResistanceDown, 108.78f, 9.96f, 1),
        (StatusId.MagicVulnerabilityUp, 111.85f, 1.96f, 3),
        (StatusId.DarkResistanceDown, 111.85f, 9.96f, 1),
        (StatusId.CurseOfSolitude, 126.59f, 32f, 2),
        (StatusId.CurseOfCompanionship, 126.59f, 32f, 1),
        (StatusId.CurseOfImmolation, 126.59f, 36f, 2),
        (StatusId.MagicVulnerabilityUp, 158.66f, 1.96f, 4),
        (StatusId.ChainsOfPassionAlpha, 173.35f, 38.03f, 2),
        (StatusId.ChainsOfPassionBeta, 173.35f, 38.03f, 2),
        (StatusId.BurningChains, 211.38f, 14f, 4),
        (StatusId.FireResistanceDown, 215.63f, 1.96f, 4),
        (StatusId.Prey, 239.38f, 6f, 2),
        (StatusId.Prey, 239.38f, 13f, 2),
        (StatusId.FireResistanceDown, 266.39f, 1.96f, 4),
    ];

    [Test]
    public void EveryStatusComesAtItsTimeForAsLong([Values(0, 1)] int strat)
    {
        var run = Play(null, Random.Shared.Next(), o =>
        {
            Spreads(o);
            o.Burning = AmtBurning.BothSolitudes;
        }, strat: strat);
        var gains = run.Rows.Where(r => r["kind"] == "status_gain" && run.Seats.ContainsKey(r["actor"])).ToList();

        Assert.Multiple(() =>
        {
            foreach (var (status, at, lasts, holders) in Statuses)
                Assert.That(gains.Count(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.07f && MathF.Abs(Lasts(r) - lasts) < 0.25f), Is.EqualTo(holders), $"{status} at {at} for {lasts}");
            Assert.That(gains.Count(r => Statuses.Any(one => r["id"] == $"{one.Status}")), Is.EqualTo(Statuses.Sum(one => one.Holders)), "and no other");
        });
    }

    // Beside a stack that burns the one who shares it burns too.
    [Test]
    public void ThreeBurnWithTheStack()
    {
        var run = Play(AmtPariPart.Curse, Random.Shared.Next(), o =>
        {
            Rolled(o);
            o.Burning = AmtBurning.TheStackAndASolitude;
        }, stopAt: 10f);
        var burning = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.CurseOfImmolation}").Select(r => run.Seats[r["actor"]]);
        Assert.That(burning, Is.EquivalentTo(new[] { MainTank, PhysRangedDps, RegenHealer }), "the stack, the one beside it and the first solitude");
    }

    // The signs over her head: which bait each cut of Four Long Nights comes with.
    [Test]
    public void SheShowsEachBaitWithItsHalf()
    {
        List<(float At, ushort Param)> shown = [];
        ushort? last = null;
        var starts = AmtPariParts.FightClock(AmtPariPart.LongNights);
        Play(AmtPariPart.LongNights, Random.Shared.Next(), Rolled, stopAt: 20f, probe: p =>
        {
            var now = State(p).Pari!.FindStatus(StatusId.Bait)?.StatusParam;
            if (now is { } param && last is null) shown.Add((p.Time + starts, param));
            last = now;
        });

        Assert.That(shown.Select(one => one.At), Is.EqualTo(new[] { 85.43f, 89.45f, 93.46f, 97.47f }).Within(0.07f));
        Assert.That(shown.Select(one => one.Param), Is.EqualTo(new[] { StatusParam.BaitNear, StatusParam.BaitNear, StatusParam.BaitFar, StatusParam.BaitFar }));
    }

    // Her arm glows for the rides and each set of cuts, and a clone's or a bauble's as it goes off.
    [Test]
    public void WhateverBurnsNextGlows()
    {
        var hers = new List<(float At, bool On)>();
        var lit = new Dictionary<float, int>();
        var on = false;
        float[] looks = [66f, 138f, 145f, 152f, 157f, 247f, 254f, 262f, 275.9f, 278f, 282f, 286f, 290f, 296f, 299f, 302f, 305f];
        Play(null, Random.Shared.Next(), Rolled, probe: p =>
        {
            var now = State(p).Pari?.HasStatus(StatusId.Shows) == true;
            if (now != on) hers.Add((p.Time, on = now));
            foreach (var at in looks)
                if (p.Crossed(at)) lit[at] = p.World.Children.OfType<SimEnemy>().Count(one => one.IsActive && one.BNpcBaseId != BNpcBaseId.Pari && one.HasStatus(StatusId.Shows));
        });

        Assert.That(hers.Select(one => one.At), Is.EqualTo(new[] { 34.59f, 40.98f, 101.06f, 112.25f, 292.35f, 303.54f }).Within(0.07f));
        Assert.That(looks.Select(at => lit[at]), Is.EqualTo(new[] { 4, 1, 0, 2, 4, 2, 2, 3, 0, 2, 4, 6, 8, 6, 4, 2, 0 }),
            "the Wheel's clones, the ice, nothing under the carpets, two fires, the ice and the clone with them, Doubling's clones twice, Kindled Flame's three and Charmed Flight's two at a time");
    }

    // ---- where she is and what she faces

    private const float South = 0f, East = MathF.PI / 2f, North = MathF.PI, West = -MathF.PI / 2f;

    private static readonly (float At, Vector2 Stands, float Faces)[] SheStands =
    [
        (24.5f, new(0f, -20f), South), (36.8f, new(0f, -20f), South), (37.6f, new(0f, 20f), South), (39.6f, new(-20f, 0f), -2.356f), (41.8f, new(20f, 0f), East),
        (44f, new(20f, 0f), West), (86f, Vector2.Zero, North), (102.5f, Vector2.Zero, North), (104.5f, Vector2.Zero, South), (107.6f, Vector2.Zero, North),
        (110.7f, Vector2.Zero, South), (168f, Vector2.Zero, North), (200f, Vector2.Zero, North), (218f, Vector2.Zero, North), (277f, Vector2.Zero, North), (295.4f, Vector2.Zero, South),
        (298.5f, Vector2.Zero, North), (301.6f, Vector2.Zero, South), (326f, Vector2.Zero, North),
    ];

    [Test]
    public void SheStandsWhereTheFightHasHer([Values(0, 1)] int strat)
    {
        Dictionary<float, Placement> stood = [];
        Play(null, Random.Shared.Next(), Rolled, strat: strat, probe: p =>
        {
            foreach (var (at, _, _) in SheStands)
                if (p.Crossed(at)) stood[at] = State(p).Pari!.Placement();
        });

        Assert.Multiple(() =>
        {
            foreach (var (at, stands, faces) in SheStands)
            {
                Assert.That(Vector2.Distance(stood[at].Position.Flat(), stands), Is.LessThan(0.1f), $"at {at}: {stood[at].Position.Flat()}");
                Assert.That(MathF.Cos(stood[at].Rotation - faces), Is.GreaterThan(0.99f), $"at {at} she faces {stood[at].Rotation}");
            }
        });
    }

    // She stands a while, then slides across.
    [TestCase(22.11f, 1.10f, 0.4f, TestName = "She glides to the wall as she warps")]
    [TestCase(36.12f, 0.76f, 0.28f, TestName = "She glides on her carpet from wall to wall")]
    public void SheNeverSnapsFromOnePlaceToAnother(float setsOff, float standsFor, float takes)
    {
        List<(float At, Vector2 Spot)> walk = [];
        Play(null, Random.Shared.Next(), Rolled, stopAt: setsOff + 2f, probe: p =>
        {
            if (p.Time > setsOff - 0.1f && State(p).Pari is { } she) walk.Add((p.Time, she.Position.Flat()));
        });

        var moving = walk.Zip(walk.Skip(1)).Where(step => Vector2.Distance(step.First.Spot, step.Second.Spot) > 0.05f && step.First.At > setsOff + 0.1f).ToList();
        Assert.That(moving[0].First.At, Is.EqualTo(setsOff + standsFor).Within(0.07f), "when she sets off");
        Assert.That(moving[^1].Second.At - moving[0].First.At, Is.EqualTo(takes).Within(0.04f), "how long she takes");
    }

    // A tank who walks off to her side is what she turns to, but not before she is done with where she stood.
    [TestCase(AmtPariPart.Wheel, 68.75f, TestName = "She turns to the tank after the Wheel")]
    [TestCase(AmtPariPart.LongNights, 115.20f, TestName = "She turns to the tank after Four Long Nights")]
    [TestCase(AmtPariPart.SpurningFlames, 226.43f, TestName = "She turns to the tank after Scouring Scorn")]
    [TestCase(AmtPariPart.CharmedFlight, 259.79f, TestName = "She turns to the tank after she comes back")]
    [TestCase(AmtPariPart.CharmedFlight, 268.75f, TestName = "She turns to the tank after Kindled Flame")]
    [TestCase(AmtPariPart.CharmedFlight, 306.70f, TestName = "She turns to the tank after Charmed Flight")]
    public void SheTurnsToTheTankAtItsTimes(AmtPariPart part, float at)
    {
        var turned = 0f;
        Vector2 stood = default, before = default;
        Play(part, Random.Shared.Next(), player: MainTank, stopAt: Into(part, at + 0.5f), passes: false, takeovers: [new Takeover(Into(part, at - 1f), null)], probe: p =>
        {
            var she = State(p).Pari!;
            if (p.Crossed(Into(part, at - 0.9f)))
            {
                stood = she.Position.Flat();
                Stand(p, MainTank, stood + AmtPariPlaces.Way(she.Rotation).RightOf() * 6f);
            }
            if (p.Time <= Into(part, at - 0.8f) || turned > 0f) return;
            if (OffTheTank(p) < 0.05f) turned = p.Time + AmtPariParts.FightClock(part);
            else before = she.Position.Flat();
        });
        Assert.That(turned, Is.EqualTo(at).Within(0.07f));
        Assert.That(before, Is.EqualTo(stood), "and she stands still until then");
    }

    // In radians, how far off the tank she looks.
    private static float OffTheTank(ScenarioProbe p)
    {
        var she = State(p).Pari!;
        return MathF.Acos(Math.Clamp(MathF.Cos(she.Rotation - (p.Member(MainTank)!.Position.Flat() - she.Position.Flat()).Facing()), -1f, 1f));
    }

    // Through Pari's Curse she goes on facing the tank wherever that is.
    [Test]
    public void SheFacesTheTankThroughParisCurse()
    {
        const AmtPariPart part = AmtPariPart.LongNights;
        List<float> off = [];
        Play(part, Random.Shared.Next(), player: MainTank, stopAt: Into(part, 126.1f), takeovers: [new Takeover(Into(part, 117f), new(5f, 3f))], probe: p =>
        {
            foreach (var at in new[] { 120f, 121.6f, 123f, 126f })
                if (p.Crossed(Into(part, at))) off.Add(OffTheTank(p));
        });
        Assert.That(off, Has.Count.EqualTo(4).And.All.LessThan(0.05f));
    }

    [Test]
    public void SheTurnsHalfASecondAfterEachOfHerCuts()
    {
        const AmtPariPart part = AmtPariPart.LongNights;
        List<float> turns = [];
        float? faced = null;
        Play(part, Random.Shared.Next(), stopAt: Into(part, 113f), probe: p =>
        {
            if (p.Time < Into(part, 102f)) return;
            var faces = State(p).Pari!.Rotation;
            if (faced is { } last && MathF.Cos(last - faces) < 0f) turns.Add(p.Time + AmtPariParts.FightClock(part));
            faced = faces;
        });
        Assert.That(turns, Is.EqualTo(new[] { 103.07f, 106.15f, 109.22f, 112.30f }).Within(0.05f));
    }

    // ---- the carpets

    // Each flies where the fight's do and the ice comes back under the middle one.
    [Test]
    public void TheIceHidesUnderTheMiddleCarpet([Range(0, 11)] int shuffled)
    {
        var starts = AmtPariParts.FightClock(AmtPariPart.Curse);
        List<List<Vector2>> stood = [];
        Vector2? ice = null;
        AmtShuffle shuffle = null!;
        Play(AmtPariPart.Curse, Random.Shared.Next(), o => o.Shuffle = shuffled, stopAt: 156f - starts, probe: p =>
        {
            shuffle = State(p).Shuffle;
            if (new[] { 142f, 146.2f, 148.8f, 151.5f }.Any(at => p.Crossed(at - starts)))
                stood.Add(p.World.Children.OfType<SimEnemy>().Where(one => one.IsActive && one.BNpcBaseId == BNpcBaseId.FlyingCarpet).Select(one => one.Position.Flat()).ToList());
            if (p.Crossed(155.5f - starts)) ice = p.World.Children.OfType<SimEnemy>().Single(one => one.IsActive && one.BNpcBaseId == BNpcBaseId.IcyBauble).Position.Flat();
        });

        Assert.That(stood[0], Is.EqualTo(new[] { AmtShuffle.WestStarts, AmtShuffle.MiddleStarts, AmtShuffle.EastStarts }));
        for (var flight = 0; flight < 3; flight++)
        foreach (var (at, to) in stood[flight + 1].Zip(new[] { shuffle.West[flight], shuffle.Middle[flight], shuffle.East[flight] }))
            Assert.That(Vector2.Distance(at, to), Is.LessThan(0.1f), $"flight {flight + 1}");
        Assert.That(ice, Is.EqualTo(shuffle.Middle[^1]));
    }

    // ---- a later start

    private static readonly AmtPariPart[] LaterParts = [.. AmtPariParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AmtPariPart part)
    {
        var starts = AmtPariParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Spreads);

        Assert.Multiple(() =>
        {
            foreach (var (what, actions, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", actions).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.13f), what);
            Assert.That(run.Warnings, Is.Empty, "nothing left over from before it");
        });
    }

    // Some seconds in a later start stands as the whole fight does then: her, whom she is on, the party and what it carries. Where she
    // has gone after the tank by then she is within reach of it, wherever that was. A bot, or the tank it stands across from, isn't
    // sent back for being half a yalm off its spot.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AmtPariPart part, [Values(0, 1)] int strat)
    {
        var seed = Random.Shared.Next();
        var into = part == AmtPariPart.CharmedFlight ? 9.5f : 6f;
        var at = AmtPariParts.FightClock(part) + into;
        Stood? whole = null, later = null;
        Play(null, seed, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); }, strat: strat);
        Play(part, seed, stopAt: into + 0.1f, probe: p => { if (p.Crossed(into)) later = Look(p); }, strat: strat);

        Assert.Multiple(() =>
        {
            if (part is AmtPariPart.Doubling or AmtPariPart.CharmedFlight)
                foreach (var stood in new[] { whole!, later! })
                    Assert.That(Vector2.Distance(stood.Pari, stood.Party[MainTank]), Is.LessThan(part == AmtPariPart.Doubling ? 12f : 15f), $"her at {stood.Pari}, the tank at {stood.Party[MainTank]}");
            else
            {
                Assert.That(Vector2.Distance(later!.Pari, whole!.Pari), Is.LessThan(1.5f), $"her at {later.Pari} for {whole.Pari}");
                Assert.That(MathF.Cos(later.Faces - whole.Faces), Is.GreaterThan(0.95f), $"she faces {later.Faces} for {whole.Faces}");
            }
            Assert.That(later!.Target, Is.EqualTo(whole!.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(2.2f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
        });
    }

    private sealed record Stood(Vector2 Pari, float Faces, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses);

    private static Stood Look(ScenarioProbe p)
    {
        var she = State(p).Pari!;
        return new Stood(she.Position.Flat(), she.Rotation, (she.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => p.Member(role)!.Position.Flat()),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}"))
                .Concat(she.ActiveStatusSnapshot.Select(s => $"she {s.StatusId} {she.FindStatus(s.StatusId)?.StatusParam}")).Order().ToList());
    }

    internal static AmtPariState State(ScenarioProbe p) => ((AmtPariScenario)p.Game.ActiveScenario!).LastState!;

    // ---- what each mechanic punishes, one mistake at a time

    private static float Into(AmtPariPart part, float at) => at - AmtPariParts.FightClock(part);

    private static NegativeRun<AmtPariScenario> Fight(PartyRole player, AmtPariPart part, Action<AmtPariStateOverrides>? tweak = null)
        => Negative<AmtPariScenario>(player).Overrides<AmtPariStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static NegativeRun<AmtPariScenario> InsideThePart(PartyRole player, AmtPariPart part, float at, Vector2 to, Action<AmtPariStateOverrides>? tweak = null)
        => Fight(player, part, tweak).TeleportAt(Into(part, at), to);

    // Beside another as it goes off, and nowhere else before.
    private static NegativeRun<AmtPariScenario> Beside(PartyRole player, PartyRole other, AmtPariPart part, float at, float apart = 1f, Action<AmtPariStateOverrides>? tweak = null)
        => Fight(player, part, tweak).FreezeAt(Into(part, at - 0.05f)).At(Into(part, at), p =>
        {
            var there = p.Member(other)!.Position.Flat();
            Stand(p, player, there + (there.Length() > 1f ? Vector2.Normalize(-there) : new Vector2(1f, 0f)) * apart);
        });

    private static void Stand(ScenarioProbe p, PartyRole role, Vector2 at, float facing = 0f) => p.Member(role)!.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), facing));

    [Test]
    public void PastTheEdgeOfTheFloorIsDeath()
        => InsideThePart(PhysRangedDps, AmtPariPart.Pull, 17.55f, new(20.6f, 0f)).ShouldKill(TheEnvironment, PhysRangedDps);

    [Test]
    public void BeforeTheEdgeLightsNobodyDiesThere()
        => Play(AmtPariPart.Pull, 1, Rolled, PhysRangedDps, [new Takeover(5f, new(20.6f, 0f)), new Takeover(17.4f, new(10f, 0f))], 21f);

    [Test]
    public void TwoOfFireflightsCirclesKillBoth()
        => Beside(MeleeDpsA, PhysRangedDps, AmtPariPart.Pull, 45.5f).ShouldKill(ActionId.FireflightsCircle, MeleeDpsA, PhysRangedDps);

    // Whoever is left out of it stands across the floor, where nothing comes any more.
    [Test]
    public void ThreeLiveThroughFireflightsStack()
        => Play(AmtPariPart.Pull, Random.Shared.Next(), Stacked, PhysRangedDps, [new Takeover(45.3f, new(-10f, -10f))], 47.5f);

    [TestCase(MainTank)]
    [TestCase(MeleeDpsA)]
    public void TwoDoNotLiveThroughFireflightsStack(PartyRole other)
    {
        var out_ = All.Where(role => role != RegenHealer && role != other).ToArray();
        Fight(out_[0], AmtPariPart.Pull, Stacked).FreezeAt(45.3f).At(45.5f, p => { foreach (var role in out_) Stand(p, role, new(-10f, -10f)); })
            .ShouldKill(ActionId.FireflightsStack, RegenHealer, other).ShouldKillNoOneElse();
    }

    private static void Stacked(AmtPariStateOverrides o)
    {
        Rolled(o);
        o.FireflightShare = AmtShare.Stack;
    }

    [Test]
    public void TwoOfScatteredKindlingsCirclesKillBoth()
        => Beside(MeleeDpsA, PhysRangedDps, AmtPariPart.Wheel, 66.3f).ShouldKill(ActionId.KindlingsCircle, MeleeDpsA, PhysRangedDps);

    // Every other corner is cut.
    [TestCase(15f, -15f)]
    [TestCase(-15f, 15f)]
    [TestCase(15f, 15f)]
    public void AHalfOfTheWheelKillsRightAfterItsFire(float x, float z)
    {
        var clones = AmtPariPlaces.Wheel(AmtArm.Right, AmtCorner.NorthWest).Where(clone => AmtPariPlaces.Cuts(clone, new(x, z))).ToList();
        Assert.That(clones, Is.Not.Empty);
        var deaths = ScenarioRun.Execute(typeof(AmtPariScenario), 0, 3, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false, PlayerRole = PhysRangedDps, StopAt = Into(AmtPariPart.Wheel, 67.5f),
            Takeovers = [new Takeover(Into(AmtPariPart.Wheel, 66f), new(x, z))],
            Overrides = o =>
            {
                Rolled((AmtPariStateOverrides)o);
                ((AmtPariStateOverrides)o).Parts = AmtPariPart.Wheel;
            },
        }).Deaths;
        Assert.That(deaths.Select(death => death.Role), Is.EqualTo(new[] { PhysRangedDps }));
        Assert.That(HalfCuts, Does.Contain(deaths[0].ActionId));
    }

    [Test]
    public void WhoeverStandsByTheTankAtFireOfVictoryDies()
        => Beside(MeleeDpsA, MainTank, AmtPariPart.Wheel, 76f, apart: 3.5f).ShouldKill(ActionId.FireOfVictory, MeleeDpsA);

    [Test]
    public void AnUncoveredFireOfVictoryKillsTheTank()
        => Fight(MainTank, AmtPariPart.Wheel).FreezeAt(Into(AmtPariPart.Wheel, 73f)).WithMitigationChecks().ShouldKill(ActionId.FireOfVictory, MainTank);

    // North of her as she cuts it, and Fire Well right behind.
    [Test]
    public void AHalfAndFireWellKill()
        => InsideThePart(PhysRangedDps, AmtPariPart.LongNights, 102.4f, new(5.5f, -0.6f)).ShouldKill(ActionId.FireWell, PhysRangedDps);

    // A cut leaves a tank no weaker for the well.
    [Test]
    public void ATankLivesThroughAHalfAndFireWell()
    {
        const AmtPariPart part = AmtPariPart.LongNights;
        var run = Play(part, Random.Shared.Next(), o =>
        {
            Rolled(o);
            o.NightsBaits = AmtBaits.FarFarNearNear;
        }, MainTank, [new Takeover(Into(part, 102f), null)], Into(part, 104f), passes: false, probe: p =>
        {
            if (p.Crossed(Into(part, 102.4f))) Stand(p, MainTank, new(5.5f, -0.4f));
        });
        Assert.That(run.Failures, Is.EqualTo(new[] { $"Tank: {AmtPariActions.HalfCuts[(AmtArm.Right, AmtHalf.Front)].DeathExplanation}" }));
        Assert.That(run.WouldHaveDied, Is.Empty);
        Assert.That(run.Rows.Count(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.MagicVulnerabilityUp}"), Is.EqualTo(3), "and it shared the well");
    }

    // The healer has the far bait, and `inBoth` stands where the well reaches too.
    [Test]
    public void WhoeverStandsInTheWellAndTheBaitDiesOfTheBaitAndTheBaiterLives([Values(MainTank, MeleeDpsA)] PartyRole inBoth)
        => Assert.That(DiedAtTheFirstBait(role => new(role == RegenHealer ? 8f : role == inBoth ? 5.5f : 3f, 2f), wellGoesAt: role => role != inBoth), Is.EqualTo(new[] { (inBoth, ActionId.FellFirework) }));

    // Two stand in the bait alone, and the well is short of one.
    [Test]
    public void ASecondPlayerInTheBaitAloneLives([Values(MainTank, MeleeDpsA)] PartyRole other)
        => Assert.That(DiedAtTheFirstBait(role => new(role == RegenHealer ? 9f : role == other ? 8f : 2f, 2f), wellGoesAt: role => role != other),
            Is.EquivalentTo(All.Where(role => role != RegenHealer && role != other).Select(role => (role, ActionId.FireWell))));

    private static List<(PartyRole, uint)> DiedAtTheFirstBait(Func<PartyRole, Vector2> stands, Func<PartyRole, bool> wellGoesAt)
    {
        const AmtPariPart part = AmtPariPart.LongNights;
        var others = All.Where(role => role != RegenHealer).ToList();
        return ScenarioRun.Execute(typeof(AmtPariScenario), 0, SeedWhoseFirstWell(at => wellGoesAt(others[at])), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false, StopAt = Into(part, 104f), Overrides = o =>
            {
                var overrides = (AmtPariStateOverrides)o;
                Rolled(overrides);
                (overrides.Parts, overrides.NightsBaits) = (part, AmtBaits.FarFarNearNear);
            },
            Probe = p =>
            {
                if (!p.Crossed(Into(part, 102.54f))) return;
                foreach (var role in All) Stand(p, role, stands(role));
            },
        }).Deaths.Select(death => (death.Role, death.ActionId ?? 0)).ToList();
    }

    // The tank stays by her after it took the first, and the melee whose turn it is isn't there.
    [Test]
    public void NobodyTakesASecondFellFirework()
        => InsideThePart(MainTank, AmtPariPart.LongNights, 103.5f, new(0f, -0.8f))
            .At(Into(AmtPariPart.LongNights, 105.62f), p => Stand(p, MeleeDpsA, p.Member(RegenHealer)!.Position.Flat()))
            .ShouldKill(ActionId.FellFirework, MainTank);

    // By its place among the three who don't bait.
    private static int SeedWhoseFirstWell(Func<int, bool> goesAt)
    {
        var at = -1;
        return Enumerable.Range(Random.Shared.Next(1 << 20), 60).First(tried =>
        {
            Play(AmtPariPart.LongNights, tried, Rolled, stopAt: 0.1f, probe: p => at = State(p).FireWells[0]);
            return goesAt(at);
        });
    }

    [Test]
    public void FireWellTakesThree()
    {
        var seed = SeedWhoseFirstWell(goesAt => goesAt != 2);
        InsideThePart(PhysRangedDps, AmtPariPart.LongNights, 102.4f, new(-8f, 6f)).Seed(seed).ShouldKill(ActionId.FireWell, RegenHealer, MeleeDpsA);
    }

    [Test]
    public void TwoSolitudesTogetherKillBoth()
        => Beside(MeleeDpsA, RegenHealer, AmtPariPart.Curse, 158.4f, apart: 3f).ShouldKill(ActionId.FirePowder, RegenHealer, MeleeDpsA);

    [Test]
    public void NobodyTakesTheCurseOfCompanionshipAlone()
        => InsideThePart(PhysRangedDps, AmtPariPart.Curse, 158.4f, new(-19f, -9f)).ShouldKill(ActionId.HighFirePowder, MainTank);

    // Away on the dry tile as the ice goes off, and back on its own before the curses do.
    [Test]
    public void WhoeverTheIceMissesBurnsOut()
    {
        Vector2 own = default;
        Fight(RegenHealer, AmtPariPart.Curse).FreezeAt(Into(AmtPariPart.Curse, 157.5f))
            .At(Into(AmtPariPart.Curse, 157.55f), p =>
            {
                own = p.Member(RegenHealer)!.Position.Flat();
                Stand(p, RegenHealer, new(-5f, -14f));
            })
            .At(Into(AmtPariPart.Curse, 158.35f), p => Stand(p, RegenHealer, own))
            .ShouldKill(ActionId.UtterImmolation, RegenHealer).ShouldKillNoOneElse();
    }

    [Test]
    public void AStainKillsWhoeverIsNoTank()
        => InsideThePart(MeleeDpsA, AmtPariPart.SpurningFlames, 192.3f, new(5f, 12f)).ShouldKill(ActionId.Stain, MeleeDpsA);

    [Test]
    public void TwoHotFeetKillBoth()
        => Beside(MeleeDpsA, PhysRangedDps, AmtPariPart.SpurningFlames, 215.4f, apart: 9f).ShouldKill(ActionId.HotFoot, MeleeDpsA, PhysRangedDps);

    // One of them stays where it was chained, and the other can't run far enough alone.
    [Test]
    public void UnbrokenChainsKillBoth()
        => InsideThePart(PhysRangedDps, AmtPariPart.SpurningFlames, 211.45f, new(2f, 2f)).ShouldKill(ActionId.BurningChains, MeleeDpsA, PhysRangedDps);

    [Test]
    public void ATowerLeftEmptyKillsEveryone()
        => InsideThePart(PhysRangedDps, AmtPariPart.Doubling, 246.5f, Vector2.Zero).ShouldKill(ActionId.TowerLeftEmpty, All);

    [Test]
    public void AnEmptyTowerBurstsRightAfterTheOthersTakeTheirs()
    {
        var run = Play(AmtPariPart.Doubling, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(Into(AmtPariPart.Doubling, 239f), Vector2.Zero)], Into(AmtPariPart.Doubling, 249f), passes: false);
        var bursts = Times(run, "ability", ActionId.TowerLeftEmpty);
        Assert.That(bursts, Is.Not.Empty);
        Assert.That(bursts[0] - Times(run, "ability", ActionId.Tower)[0], Is.EqualTo(1.11f).Within(0.05f));
    }

    // The northern clone rides at the tank in the north-western tower, and the healer has left its own once that has taken it.
    [Test]
    public void AClonesHalfBurnsOnPastItsTarget()
        => InsideThePart(RegenHealer, AmtPariPart.Doubling, 247.3f, new(-15.5f, -16f)).ShouldKill(AmtPariActions.DoublingsHalf[AmtArm.Right].ActionId, RegenHealer);

    // What is sent of a ride ends where it burns no further.
    [Test]
    public void AClonesRideGoesRightAcrossTheFloor()
    {
        Dictionary<AmtDouble, Vector2>? ends = null;
        Play(null, Random.Shared.Next(), Rolled, probe: p => ends = State(p).CloneGoesTo);

        Assert.That(ends!.Select(one => Vector2.Distance(one.Key.Wall.Stands(), one.Value)), Is.EqualTo(Times(4, 40f)).Within(0.01f));
        Assert.That(ends!.Select(one => one.Key.Wall.LeavesTheFloor(one.Value)).Select(at => MathF.Max(MathF.Abs(at.X), MathF.Abs(at.Y))), Is.EqualTo(Times(4, 19.9f)).Within(0.01f));
    }

    [Test]
    public void PastItsTargetOnItsOtherSideNothingBurns()
        => Play(AmtPariPart.Doubling, Random.Shared.Next(), Rolled, RegenHealer, [new Takeover(Into(AmtPariPart.Doubling, 247.3f), new(-15.5f, -8.5f))], Into(AmtPariPart.Doubling, 248.6f));

    // Its clone's target steps the wrong way in its tower.
    [Test]
    public void AClonesRideKillsWhoeverItsTowerHasJustHit()
    {
        PartyRole on = default;
        AmtArm arm = default;
        Vector2 tower = default, burnt = default;
        Play(AmtPariPart.Doubling, 11, Rolled, stopAt: Into(AmtPariPart.Doubling, 246.2f), probe: p =>
        {
            if (!p.Crossed(Into(AmtPariPart.Doubling, 246.1f))) return;
            var (clone, role) = State(p).ClonesOn(0).First(one => one.On != MainTank);
            var stands = p.Member(role)!.Position.Flat();
            tower = State(p).Towers[0].MinBy(one => Vector2.Distance(one, stands));
            var way = Vector2.Normalize(State(p).CloneGoesTo[clone] - clone.Wall.Stands());
            var right = new Vector2(-way.Y, way.X);
            (on, arm, burnt) = (role, clone.Arm, stands + (clone.Arm == AmtArm.Right ? right : -right) * 0.8f);
        });
        Assert.That(Vector2.Distance(burnt, tower), Is.LessThan(4f), "still in it");
        Fight(on, AmtPariPart.Doubling).Seed(11).FreezeAt(Into(AmtPariPart.Doubling, 246.1f)).At(Into(AmtPariPart.Doubling, 246.15f), p => Stand(p, on, burnt))
            .ShouldKill(AmtPariActions.DoublingsHalf[arm].ActionId, on);
    }

    // A second hit nobody was to be in kills whoever isn't a tank for three seconds or so after the first.
    private static readonly TestCaseData[] TwoMistakes =
    [
        new TestCaseData(AmtPariPart.Pull, 35.6f, new Vector2(-5f, 5f), 35.7f, new Vector2(-5f, 5f), 38.9f, AmtPariActions.CarpetRidesHalf[AmtArm.Right]).SetArgDisplayNames("two rides in a row"),
        new TestCaseData(AmtPariPart.CharmedFlight, 293.7f, new Vector2(2f, -0.6f), 296.5f, new Vector2(-3f, 0.6f), 298.5f, AmtPariActions.HalfCuts[(AmtArm.Right, AmtHalf.Front)])
            .SetArgDisplayNames("two cuts in a row"),
    ];

    [TestCaseSource(nameof(TwoMistakes))]
    public void ATankAloneLivesThroughTwoMistakesInARow(AmtPariPart part, float at, Vector2 first, float then, Vector2 second, float until, EnemyAction action)
    {
        InsideThePart(PhysRangedDps, part, at, first).TeleportAt(Into(part, then), second).ShouldKill(action.ActionId, PhysRangedDps);

        var run = Play(part, Random.Shared.Next(), Rolled, MainTank, [new Takeover(Into(part, at), first), new Takeover(Into(part, then), second)], Into(part, until), passes: false);
        Assert.That(run.WouldHaveDied, Is.Empty);
        Assert.That(run.Failures, Is.EqualTo(Enumerable.Repeat($"Tank: {action.DeathExplanation}", 2)));
    }

    // On its own spot for the spread two seconds after the clone's strip had it.
    [Test]
    public void AStripAndThenItsOwnKindlingKill()
        => InsideThePart(PhysRangedDps, AmtPariPart.Wheel, 63.5f, new(-15f, -11.5f)).TeleportAt(Into(AmtPariPart.Wheel, 65.2f), new(-18.9f, -18.9f)).ShouldKill(ActionId.KindlingsCircle, PhysRangedDps);

    // The ranged is out of the well as the first cut has it, which costs the other two theirs, and shares the next one.
    [Test]
    public void ACutAndThenASharedFireWellAreLivedThrough()
    {
        const AmtPariPart part = AmtPariPart.LongNights;
        var run = Play(part, SeedWhoseFirstWell(goesAt => goesAt != 2), Rolled, PhysRangedDps, [new Takeover(Into(part, 102.4f), new(-10f, -0.6f)), new Takeover(Into(part, 103.6f), new(5.5f, -2f))], Into(part, 107f), passes: false);
        Assert.That(run.Failures, Is.EqualTo(new[] { $"Ranged: {AmtPariActions.HalfCuts[(AmtArm.Right, AmtHalf.Front)].DeathExplanation}" }));
        Assert.That(run.WouldHaveDied, Has.No.Member(PhysRangedDps));
        Assert.That(run.Rows.Count(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.MagicVulnerabilityUp}" && run.Seats.GetValueOrDefault(r["actor"]) == PhysRangedDps), Is.EqualTo(1), "it shared the second well");
    }

    [Test]
    public void ACrossRightAfterKindledFlameKillsATankToo()
        => InsideThePart(MainTank, AmtPariPart.CharmedFlight, 266.45f, new(5f, 10.4f)).ShouldKill(ActionId.BurningGleam, MainTank);

    [Test]
    public void NobodyTakesAKindledFlameAlone()
        => InsideThePart(PhysRangedDps, AmtPariPart.CharmedFlight, 266f, new(15f, 5f)).ShouldKill(ActionId.FlamesStackAgain, RegenHealer);

    // Who stands where the hit comes takes a Damage Down and nobody else does.
    private static readonly TestCaseData[] LivedThrough =
    [
        // She stands by the northern wall facing south, her right arm to the west.
        Lived("in the strip at Fireflight", PhysRangedDps, AmtPariPart.Pull, 33f, new(-5f, -18.3f), 35.4f, AmtPariActions.FireflightSpread[AmtArm.Right]),
        Lived("on her arm's side as she rides south", PhysRangedDps, AmtPariPart.Pull, 35.6f, new(-1f, 5f), 37.8f, AmtPariActions.CarpetRidesHalf[AmtArm.Right]),
        Lived("on it as she rides to the west", PhysRangedDps, AmtPariPart.Pull, 37f, new(-9f, 10f), 39.8f, AmtPariActions.CarpetRidesHalf[AmtArm.Right]),
        Lived("on it as she rides to the east", PhysRangedDps, AmtPariPart.Pull, 39.2f, new(0f, 1f), 41.8f, AmtPariActions.CarpetRidesHalf[AmtArm.Right]),
        Lived("outside Sun Circlet", PhysRangedDps, AmtPariPart.Pull, 43.5f, new(11.5f, 0f), 45.4f, AmtPariActions.SunCirclet),
        // The clone in the north-west faces south.
        Lived("in a strip at the Wheel", PhysRangedDps, AmtPariPart.Wheel, 63.5f, new(-15f, -11.5f), 65.5f, AmtPariActions.WheelOfFableflight[AmtArm.Right]),
        Lived("in her strip at Four Long Nights", PhysRangedDps, AmtPariPart.LongNights, 99.6f, new(8f, 1.7f), 101.8f, AmtPariActions.FourLongNights[AmtArm.Right]),
        Lived("on the clone's side at the Curse", RegenHealer, AmtPariPart.Curse, 156.8f, new(15f, 5f), 159f, AmtPariActions.CarpetRidesHalf[AmtArm.Left]),
        Lived("in a stain, a tank", MainTank, AmtPariPart.SpurningFlames, 192.3f, new(5f, 12f), 194.5f, AmtPariActions.Stain),
        Lived("in a clone's strip along its wall", PhysRangedDps, AmtPariPart.Doubling, 244.6f, new(-8f, -18.2f), 246.7f, AmtPariActions.FirstFableflight[AmtArm.Right]),
        Lived("in her strip at Charmed Flight", PhysRangedDps, AmtPariPart.CharmedFlight, 291f, new(8f, 1.7f), 293f, AmtPariActions.CharmedFlight[AmtArm.Right]),
        Lived("in a cross at Charmed Flight", PhysRangedDps, AmtPariPart.CharmedFlight, 293.2f, new(-1f, 3f), 295.5f, AmtPariActions.BurningGleam),
        Lived("on the half she cuts", PhysRangedDps, AmtPariPart.CharmedFlight, 293.7f, new(2f, -0.6f), 295.5f, AmtPariActions.HalfCuts[(AmtArm.Right, AmtHalf.Front)]),
        Lived("on the other once she has turned", PhysRangedDps, AmtPariPart.CharmedFlight, 296.75f, new(-3f, 0.6f), 298.5f, AmtPariActions.HalfCuts[(AmtArm.Right, AmtHalf.Front)]),
        Lived("behind her as she cuts the rear", PhysRangedDps, AmtPariPart.CharmedFlight, 299.9f, new(2f, 0.6f), 301.5f, AmtPariActions.HalfCuts[(AmtArm.Right, AmtHalf.Rear)]),
    ];

    private static TestCaseData Lived(string name, PartyRole player, AmtPariPart part, float at, Vector2 to, float until, EnemyAction action)
        => new TestCaseData(player, part, at, to, until, action).SetArgDisplayNames(name);

    [TestCaseSource(nameof(LivedThrough))]
    public void AMistakeLivedThroughLeavesADamageDown(PartyRole player, AmtPariPart part, float at, Vector2 to, float until, EnemyAction action)
    {
        var run = Play(part, Random.Shared.Next(), Rolled, player, [new Takeover(Into(part, at), to)], Into(part, until), passes: false);
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { player }), "who takes a Damage Down");
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AmtPariActions.DamageDownLasts).Within(0.1f));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"{SettingsGrid.RoleLabel(player, PartySeats.Light)}: {action.DeathExplanation}" }));
        Assert.That(run.WouldHaveDied, Is.Empty);
    }

    // Both baubles go off half a second ahead of the curses, whose circles reach nearly everywhere.
    [TestCase(-5f, -9.7f, false, true, TestName = "In a fire's cross at the Curse")]
    [TestCase(-5f, -10.4f, false, false, TestName = "Beside a fire's cross at the Curse")]
    [TestCase(-5f, 0.4f, true, true, TestName = "In the ice's without burning")]
    [TestCase(-5f, -0.4f, true, false, TestName = "Beside the ice's without burning, the fire's over")]
    public void ACrossAtTheCurseLeavesADamageDown(float x, float z, bool ice, bool isHit)
    {
        const AmtPariPart part = AmtPariPart.Curse;
        var run = Play(part, Random.Shared.Next(), Rolled, MainTank, [new Takeover(Into(part, ice ? 157.91f : 157.2f), new(x, z)), new Takeover(Into(part, 158.05f), new(-5f, -14.5f))],
            Into(part, 160f), passes: false);
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").Select(r => run.Seats[r["actor"]]), Is.EqualTo(isHit ? new[] { MainTank } : []));
        Assert.That(run.Failures, Is.EqualTo(isHit ? new[] { $"Tank: {(ice ? AmtPariActions.ChillingGleam : AmtPariActions.BurningGleam).DeathExplanation}" } : []));
    }

    // A step from each of those, where nothing comes.
    private static readonly TestCaseData[] JustOutside =
    [
        Beside("the strip at Fireflight", PhysRangedDps, AmtPariPart.Pull, 33f, new(-5f, -17.7f), 35.4f),
        Beside("her other arm's side as she rides south", PhysRangedDps, AmtPariPart.Pull, 35.6f, new(1f, 5f), 37.8f),
        Beside("as she rides to the west", PhysRangedDps, AmtPariPart.Pull, 37f, new(-11f, 10f), 39.8f),
        Beside("as she rides to the east", PhysRangedDps, AmtPariPart.Pull, 39.2f, new(0f, -1f), 41.8f),
        Beside("inside Sun Circlet", PhysRangedDps, AmtPariPart.Pull, 43.5f, new(12.5f, 0f), 45.4f),
        Beside("a strip at the Wheel", PhysRangedDps, AmtPariPart.Wheel, 63.5f, new(-15f, -12.4f), 65.5f),
        Beside("her strip at Four Long Nights", PhysRangedDps, AmtPariPart.LongNights, 99.6f, new(8f, 2.4f), 101.8f),
        Beside("a stain", MeleeDpsA, AmtPariPart.SpurningFlames, 192.3f, new(-5f, 6f), 194.5f),
        Beside("a clone's strip along its wall", PhysRangedDps, AmtPariPart.Doubling, 244.6f, new(-8f, -17.6f), 246.7f),
        Beside("Kindled Flame's crosses", MainTank, AmtPariPart.CharmedFlight, 266.45f, new(5f, 9.6f), 268.4f),
        Beside("her strip at Charmed Flight", PhysRangedDps, AmtPariPart.CharmedFlight, 291f, new(8f, 2.4f), 293f),
        Beside("a cross at Charmed Flight", PhysRangedDps, AmtPariPart.CharmedFlight, 293.2f, new(1f, 0.6f), 295.5f),
        Beside("the half she cuts once she has turned", PhysRangedDps, AmtPariPart.CharmedFlight, 296.75f, new(-3f, -0.6f), 298.5f),
        Beside("the rear", PhysRangedDps, AmtPariPart.CharmedFlight, 299.9f, new(2f, -0.6f), 301.5f),
    ];

    private static TestCaseData Beside(string name, PartyRole player, AmtPariPart part, float at, Vector2 to, float until)
        => new TestCaseData(player, part, at, to, until).SetArgDisplayNames(name);

    [TestCaseSource(nameof(JustOutside))]
    public void AStepAwayFromItNothingComes(PartyRole player, AmtPariPart part, float at, Vector2 to, float until)
        => Play(part, Random.Shared.Next(), Rolled, player, [new Takeover(Into(part, at), to)], Into(part, until));

    // The first pair is drawn where the ranged and the healer stand, and goes off 4 s later.
    [Test]
    public void APillarBurnsWhereItsPlayerStoodAndGoesOnBurning()
    {
        const AmtPariPart part = AmtPariPart.SpurningFlames;
        Vector2 drawn = default;
        var run = Play(part, 7, Rolled, PhysRangedDps, stopAt: Into(part, 199f), passes: false, takeovers: [new Takeover(Into(part, 195.95f), null)], probe: p =>
        {
            if (p.Crossed(Into(part, 192.65f))) drawn = p.Member(PhysRangedDps)!.Position.Flat();
            if (p.Crossed(Into(part, 196.0f))) Stand(p, PhysRangedDps, drawn);
            if (p.Crossed(Into(part, 196.5f))) Stand(p, PhysRangedDps, p.Member(MeleeDpsA)!.Position.Flat());
        });
        Assert.That(run.Failures, Is.EqualTo(new[] { $"Ranged: {AmtPariActions.BurningPillar.DeathExplanation}" }));
        Assert.That(run.Rows.Count(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}"), Is.EqualTo(1));

        var burns = Play(part, 7, Rolled, PhysRangedDps, stopAt: Into(part, 222.5f), passes: false, takeovers: [new Takeover(Into(part, 219f), null)], probe: p =>
        {
            if (p.Crossed(Into(part, 219.1f))) Stand(p, PhysRangedDps, State(p).PillarsBurn[0]);
            if (p.Crossed(Into(part, 221f))) Stand(p, PhysRangedDps, new Vector2(19f, 19f));
        });
        Assert.That(burns.Failures, Is.EqualTo(new[] { "Ranged: walked into a burning pillar's fire, 10y round it" }));
        Assert.That(burns.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.Burns}").Select(Lasts), Is.EqualTo(new[] { 30f }).Within(0.1f), "and goes on for a while outside");
    }

    [Test]
    public void TheIcePutsOutWhoeverBurns()
    {
        var starts = AmtPariParts.FightClock(AmtPariPart.Curse);
        List<PartyRole> before = [], after = [];
        Play(AmtPariPart.Curse, Random.Shared.Next(), Rolled, stopAt: 164f - starts, probe: p =>
        {
            if (p.Crossed(157.5f - starts)) before = Burning();
            if (p.Crossed(158.6f - starts)) before = before.Intersect(Burning()).ToList();
            if (p.Crossed(158.85f - starts)) after = Burning();

            List<PartyRole> Burning() => All.Where(role => p.Member(role)!.HasStatus(StatusId.CurseOfImmolation)).ToList();
        });
        Assert.That(before, Is.EquivalentTo(new[] { RegenHealer, MeleeDpsA }));
        Assert.That(after, Is.Empty);
    }

    // ---- God mode

    // A player who stops in the middle of a part and never moves again: whatever hits it, the run plays on to its end and nobody is
    // left bound, chained or on a tether.
    [Test]
    public void NobodyIsLeftHeldUnderGodMode([ValueSource(nameof(All))] PartyRole player, [Values(0, 1)] int strat)
    {
        List<string> held = [];
        var last = 0f;
        var run = Play(null, Random.Shared.Next(), player: player, takeovers: [new Takeover(20f, new Vector2(3f, 4f))], passes: false, strat: strat, probe: p =>
        {
            last = p.Time;
            if (!p.Crossed(329f)) return;
            held.AddRange(All.Where(role => p.Member(role)!.MovementLocked).Select(role => $"{role} can't move"));
            held.AddRange(p.World.Children.OfType<SimTether>().Where(tether => tether.IsActive).Select(tether => $"tether {tether.TetherId}"));
            held.AddRange(All.Where(role => p.Member(role)!.HasStatus(StatusId.BurningChains) || p.Member(role)!.HasStatus(StatusId.BurnsOnThePillar)).Select(role => $"{role} still burns"));
        });
        Assert.That(last, Is.GreaterThan(330f));
        Assert.That(held, Is.Empty);
        Assert.That(run.Failures, Is.Not.Empty);
        Assert.That(Times(run, "ability", ActionId.LastSpurningFlames), Has.Count.EqualTo(1));
    }

    // ---- helpers

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures, IReadOnlyList<string> Warnings)
    {
        // Whom God mode kept up.
        public IReadOnlyList<PartyRole> WouldHaveDied => [.. All.Where(role => Warnings.Any(line => line.Contains($"Kill: {role} died")))];
    }

    internal static Played Play(AmtPariPart? part, int seed, Action<AmtPariStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true, int strat = 0, Action<ScenarioProbe>? dies = null)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AmtPariScenario), strat, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = !passes,
            Overrides = overrides =>
            {
                var o = (AmtPariStateOverrides)overrides;
                set?.Invoke(o);
                o.StartFrom = part;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                foreach (var role in All)
                    if (p.Member(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
                dies?.Invoke(p);
            },
        });
        if (dies is not null) Assert.That(run.Failure, Is.Null, run.ToString);
        else if (passes) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Failure, Is.Null, run.ToString);
        return new Played(timeline!.Rows, seats, [.. run.MechanicFailures.Select(failure => failure.Reason)], run.Warnings);
    }

    private static List<float> Times(Played run, string kind, params uint[] actionIds)
        => run.Rows.Where(r => r["kind"] == kind && actionIds.Any(id => r["id"] == $"{id}")).Select(Time).Order().ToList();

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
