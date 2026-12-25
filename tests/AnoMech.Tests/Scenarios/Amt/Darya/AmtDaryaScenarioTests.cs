using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amt.Darya;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins what a player can pick and which way the cones go:
// both marches forward, back, left and right, tank to ranged, with the Tidalspouts on the tank and the healer; the north corners
// free of puddles and Darya looking south there; the walls of water from the north-west; the north bubble cracked first, twice; the
// outer lanes first at the second call and the inner ones at the third; tank and healer apart and the DPS together at Sea Shackles,
// with the tank and the melee marked. Cones go north-east and south-west first after the calls, north and south first between them.
public class AmtDaryaScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AmtDaryaStateOverrides o)
    {
        for (var seat = 0; seat < All.Length; seat++)
        {
            o.FirstArrow[All[seat]] = o.SecondArrow[All[seat]] = (AmtDaryaArrow)seat;
            o.FirstMark[All[seat]] = o.SecondMark[All[seat]] = seat < 2 ? AmtDaryaMark.Yes : AmtDaryaMark.No;
            o.Shackle[All[seat]] = seat < 2 ? AmtDaryaShackle.NearShore : AmtDaryaShackle.FarShore;
            o.LastMark[All[seat]] = seat % 2 == 0 ? AmtDaryaMark.Yes : AmtDaryaMark.No;
        }
        o.FirstWave = AmtDaryaWaveKind.Lanes;
        o.FreeCorners = AmtDaryaFreeCorners.North;
        o.LooksTo = AmtDaryaWall.South;
        o.WallsStartAt = AmtDaryaCorner.NorthWest;
        (o.WallsCones, o.TreasuresCones) = (AmtDaryaAxis.NorthSouth, AmtDaryaAxis.NorthSouth);
        (o.FirstCones, o.LastCones) = (AmtDaryaDiagonal.NorthEastSouthWest, AmtDaryaDiagonal.NorthEastSouthWest);
        (o.CrackedBubble, o.FirstBubbles) = (AmtDaryaWall.North, AmtDaryaWall.North);
        (o.SecondCallsLanes, o.ThirdCallsLanes) = (AmtDaryaLanes.Outer, AmtDaryaLanes.Inner);
    }

    // Each action, whether it is its bar or what it does, and when.
    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.PiercingPlunge, true, [7.90f, 128.94f, 316.52f]),
        (ActionId.PiercingPlunge, false, [12.89f, 133.93f, 321.50f]),
        (ActionId.ToTheMiddle, false, [20.11f]),
        (ActionId.FamiliarCall, true, [23.32f, 197.31f, 240.78f]),
        (ActionId.EchoedSerenade, true, [31.48f, 205.47f]),
        (ActionId.EchoedReprise, true, [249.94f]),
        (ActionId.HydrobulletMarks, false, [42.62f, 48.95f]),
        (ActionId.Hydrobullet, true, [.. Times(4, 43.78f), .. Times(4, 50.12f)]),
        (ActionId.Hydrobullet, false, [.. Times(4, 46.77f), .. Times(4, 53.11f)]),
        (ActionId.SurgingCurrentBar, true, [52.07f, 111.80f, 164.60f, 263.71f]),
        (ActionId.SurgingCurrent, false, [.. new[] { 58.05f, 61.08f, 117.81f, 120.85f, 170.65f, 173.68f, 269.67f, 272.70f }.SelectMany(at => Times(2, at))]),
        (ActionId.AlluringOrder, true, [67.31f, 141.16f]),
        (ActionId.SwimmingInTheAir, true, [76.68f]),
        (ActionId.Hydrofall, true, Times(7, 93.31f)),
        (ActionId.Hydrofall, false, Times(7, 94.30f)),
        (ActionId.Tidalspout, false, [.. Times(2, 94.45f), .. Times(2, 170.33f)]),
        (ActionId.CeaselessCurrentBar, true, [101.61f]),
        (ActionId.FirstWall, true, Times(2, 108.77f)),
        (ActionId.FirstWall, false, Times(2, 113.76f)),
        (ActionId.NextWall, false, [.. new[] { 115.88f, 117.93f, 119.97f, 122.04f }.SelectMany(at => Times(2, at))]),
        (ActionId.CrossCurrentBar, true, [.. Times(4, 111.80f), .. Times(4, 226.68f)]),
        (ActionId.CrossCurrent, false, [.. Times(4, 117.89f), .. Times(4, 232.75f)]),
        (ActionId.SunkenTreasure, true, [150.29f, 285.12f]),
        (ActionId.RingBursts, false, [.. Times(4, 170.46f), .. Times(4, 305.26f)]),
        (ActionId.BubbleBursts, false, [170.46f, 176.98f, .. Times(2, 305.26f), .. Times(2, 311.76f)]),
        (ActionId.AquaSpearBar, true, [182.97f]),
        (ActionId.AquaSpearOnATile, true, Times(9, 186.71f)),
        (ActionId.AquaSpearOnAPlayer, true, Times(4, 186.71f)),
        (ActionId.AquaSpear, false, Times(13, 192.82f)),
        (ActionId.AquaBallBar, true, [223.65f, 296.32f]),
        (ActionId.AquaBall, true, [.. new[] { 226.68f, 228.68f, 230.70f, 299.34f, 301.34f, 303.35f }.SelectMany(at => Times(4, at))]),
        (ActionId.AquaBall, false, [.. new[] { 229.65f, 231.66f, 233.69f, 302.32f, 304.33f, 306.33f }.SelectMany(at => Times(4, at))]),
        (ActionId.SeaShackles, true, [277.95f]),
        (ActionId.LastHydrobullet, false, Times(2, 305.13f)),
        (ActionId.Explosion, false, []),
    ];

    private static float[] Times(int count, float at) => [.. Enumerable.Repeat(at, count)];

    [Test]
    public void EveryCastComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.07f), $"{Natives.Data.ActionName(action)} {action}, {(bar ? "its bar" : "its hit")}");
        });
    }

    private static readonly float[][] Waves = [[43.57f, 46.70f, 49.78f, 52.92f], [217.57f, 220.65f, 223.77f, 226.86f], [257.55f, 260.65f, 263.73f, 266.86f]];

    private static IReadOnlyList<AmtDaryaWave> CallOf(AmtDaryaState state, int call) => call switch { 0 => state.FirstCall, 1 => state.SecondCall, _ => state.ThirdCall };

    private static uint ActionOf(AmtDaryaAnimal animal) => animal switch
    {
        AmtDaryaAnimal.Horse => ActionId.HorsesLane,
        AmtDaryaAnimal.Crab => ActionId.CrabsLane,
        AmtDaryaAnimal.Turtle => ActionId.TurtlesLane,
        AmtDaryaAnimal.Bomb => ActionId.BombsCone,
        _ => ActionId.ChickensCone,
    };

    // Each has a second's bar.
    [Test]
    public void EachAnimalGoesOffInItsWave([Values(null, AmtDaryaWaveKind.Cones)] AmtDaryaWaveKind? first)
    {
        AmtDaryaState? state = null;
        var run = Play(null, Random.Shared.Next(), o => { Rolled(o); o.FirstWave = first ?? AmtDaryaWaveKind.Lanes; }, probe: p => state ??= State(p));

        Assert.Multiple(() =>
        {
            foreach (var animal in Enum.GetValues<AmtDaryaAnimal>())
            {
                var hits = Waves.SelectMany((call, k) => call.Zip(CallOf(state!, k), (at, wave) => (at, wave)))
                    .Where(one => one.wave.Animal == animal).SelectMany(one => Times(one.wave.Stands.Count, one.at)).ToList();
                Assert.That(Times(run, "ability", ActionOf(animal)), Is.EqualTo(hits).Within(0.07f), $"{animal}");
                Assert.That(Times(run, "cast", ActionOf(animal)), Is.EqualTo(hits.Select(at => at - 1f)).Within(0.07f), $"{animal}'s bar");
            }
        });
    }

    // One icon each for the waves of the first two calls, none for the third.
    [Test]
    public void HerIconsShowTheOrder()
    {
        AmtDaryaState? state = null;
        var run = Play(null, Random.Shared.Next(), Rolled, probe: p => state ??= State(p));
        var shown = run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == OverHer).Select(r => (At: Time(r), Icon: Lockon(r))).OrderBy(icon => icon.At).ToList();

        Assert.That(shown.Select(icon => icon.At), Is.EqualTo(new[] { 31.98f, 33.98f, 35.98f, 37.98f, 205.97f, 207.97f, 209.97f, 211.97f }).Within(0.07f));
        Assert.That(shown.Select(icon => icon.Icon), Is.EqualTo(state!.FirstCall.Concat(state.SecondCall).Select(wave => AmtDaryaScenario.IconOf(wave.Animal))));
    }

    private static readonly (ushort Status, float[] At, float Lasts)[] Statuses =
    [
        (StatusId.ForwardMarch, [72.45f], 18f), (StatusId.AboutFace, [72.45f], 18f), (StatusId.LeftFace, [72.45f], 18f), (StatusId.RightFace, [72.45f], 18f),
        (StatusId.ForwardMarch, [146.18f], 20f), (StatusId.AboutFace, [146.18f], 20f), (StatusId.LeftFace, [146.18f], 20f), (StatusId.RightFace, [146.18f], 20f),
        (StatusId.TidalspoutTarget, Times(2, 72.45f), 22f), (StatusId.TidalspoutTarget, Times(2, 146.18f), 24f),
        (StatusId.ForcedMarch, [.. Times(4, 90.45f), .. Times(4, 166.18f)], 3f),
        (StatusId.NearShoreShackles, Times(2, 283.10f), 28f), (StatusId.FarShoreShackles, Times(2, 283.10f), 28f),
        (StatusId.HydrobulletTarget, Times(2, 283.10f), 22f),
    ];

    [Test]
    public void EveryStatusComesAtItsTimeAndLastsAsLong()
    {
        var gained = Play(null, Random.Shared.Next(), Rolled).Rows.Where(r => r["kind"] == "status_gain").ToList();

        Assert.Multiple(() =>
        {
            foreach (var (status, at, lasts) in Statuses)
                Assert.That(gained.Where(r => r["id"] == $"{status}" && MathF.Abs(Lasts(r) - lasts) < 0.15f).Select(Time).Order(), Is.EqualTo(at).Within(0.07f), $"{status} for {lasts} s");
            Assert.That(gained.Where(r => r["id"] == $"{StatusId.DamageDown}"), Is.Empty);
        });
    }

    // Magic Vulnerability Up goes with the hit itself, whatever its number does.
    [Test]
    public void WhatLeavesAPlayerVulnerableDoesAtOnce()
    {
        var gained = Play(null, Random.Shared.Next(), Rolled).Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.MagicVulnerabilityUp}").Select(Time).ToList();

        foreach (var at in new[] { 94.45f, 117.89f, 170.33f, 192.82f, 232.75f, 305.13f })
            Assert.That(gained.Count(t => MathF.Abs(t - at) < 0.08f), Is.EqualTo(4), $"at {at}");
    }

    [Test]
    public void TheVulnerabilityLastsTwoSeconds()
    {
        var gained = Play(null, Random.Shared.Next(), Rolled).Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.MagicVulnerabilityUp}").ToList();

        Assert.That(gained.Select(Lasts), Is.All.EqualTo(2f).Within(0.1f));
    }

    // It lies there unseen for a second yet once it has gone.
    [Test]
    public void WhateverLiesOnTheFloorTellsThatItGoes()
    {
        var rows = Play(null, Random.Shared.Next(), Rolled).Rows;
        List<float> Beats(uint eObjId, string beat) => rows.Where(r => r["actor_name"] == $"EObj{eObjId}" && r["kind"] == "ac" && r["p"] == beat).Select(Time).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(Beats(EObjId.Ring, "0x10,0x20"), Is.EqualTo((float[])[.. Times(4, 160.26f), .. Times(4, 295.06f)]).Within(0.07f));
            Assert.That(Beats(EObjId.Ring, "0x40,0x80"), Is.EqualTo((float[])[.. Times(4, 163.26f), .. Times(4, 298.06f)]).Within(0.07f));
            Assert.That(Beats(EObjId.Ring, "0x4,0x8"), Is.EqualTo((float[])[.. Times(4, 170.46f), .. Times(4, 305.26f)]).Within(0.07f));
            Assert.That(Beats(EObjId.Bubble, "0x4,0x8"), Is.EqualTo((float[])[170.46f, 176.98f, .. Times(2, 305.26f), .. Times(2, 311.76f)]).Within(0.07f));
            Assert.That(Beats(EObjId.Tile, "0x4,0x8"), Is.EqualTo(Times(13, 273f)).Within(0.07f));
        });
    }

    private const string HeadMarker = "0x22", OverHer = "0xB8";

    private static uint Lockon(Dictionary<string, string> row) => Convert.ToUInt32(row["p"].Split(',')[0], 16);

    [Test]
    public void EveryHeadMarkerComesAtItsTimeOnAllFour()
    {
        var run = Play(null, Random.Shared.Next());
        var marks = run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == HeadMarker)
            .Select(r => (At: Time(r), On: run.Seats[r["actor"]], Marker: Lockon(r))).OrderBy(mark => mark.At).ThenBy(mark => mark.On).ToList();
        var expected = new[]
        {
            (43.78f, LockonId.Hydrobullet), (50.12f, LockonId.Hydrobullet), (111.80f, LockonId.CrossCurrent), (186.71f, LockonId.AquaSpear), (226.68f, LockonId.CrossCurrent),
        }.SelectMany(one => All.Order().Select(role => (At: one.Item1, On: role, Marker: one.Item2))).ToList();

        Assert.That(marks.Select(mark => (mark.On, mark.Marker)), Is.EqualTo(expected.Select(mark => (mark.On, mark.Marker))));
        Assert.That(marks.Select(mark => mark.At), Is.EqualTo(expected.Select(mark => mark.At)).Within(0.07f));
    }

    // They change once the two stand as theirs asks.
    [Test]
    public void TheShacklesTieEachPair()
    {
        Dictionary<float, string> seen = [];
        Play(AmtDaryaPart.SeaShackles, Random.Shared.Next(), Rolled, probe: p =>
        {
            foreach (var at in new[] { 283.0f, 283.2f, 288f, 311.0f, 311.4f })
                if (p.Crossed(at - AmtDaryaParts.FightClock(AmtDaryaPart.SeaShackles)))
                    seen[at] = string.Join(" ", p.World.Children.OfType<SimTether>().Where(tether => tether.IsActive)
                        .Select(tether => $"{tether.TetherId}:{string.Join("-", new[] { tether.A, tether.B }.OfType<ISimPartyMember>().Select(one => one.Role).Order())}").Order());
        });

        Assert.That(seen.OrderBy(one => one.Key).Select(one => one.Value), Is.EqualTo(new[]
        {
            "", $"{TetherId.FarShore}:{MeleeDpsA}-{PhysRangedDps} {TetherId.NearShore}:{MainTank}-{RegenHealer}",
            $"{TetherId.InOrder}:{MainTank}-{RegenHealer} {TetherId.InOrder}:{MeleeDpsA}-{PhysRangedDps}",
            $"{TetherId.InOrder}:{MainTank}-{RegenHealer} {TetherId.InOrder}:{MeleeDpsA}-{PhysRangedDps}", "",
        }));
    }

    // What the radar plugins and the client draw the floor from.
    [Test]
    public void TheFloorsObjectsComeAtTheirTimes()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            Assert.That(Times(run, "eobj_spawn", EObjId.Ring), Is.EqualTo(new[] { 153.3f, 153.3f, 153.3f, 153.3f, 288.1f, 288.1f, 288.1f, 288.1f }).Within(0.1f));
            Assert.That(Times(run, "eobj_spawn", EObjId.Bubble), Is.EqualTo(new[] { 153.3f, 153.5f, 288.1f, 288.1f, 288.3f, 288.3f }).Within(0.1f));
            Assert.That(Times(run, "eobj_spawn", EObjId.Tile), Is.EqualTo(Times(13, 192.82f)).Within(0.1f));
            Assert.That(Times(run, "eobj_spawn", EObjId.Puddle), Has.Count.EqualTo(7).And.All.InRange(76.68f, 93.31f));
        });
    }

    // Seconds from what is decided to the number on a player.
    private static readonly (uint Action, float Later)[] ShowLater =
    [
        (ActionId.Attack, 0.94f), (ActionId.PiercingPlunge, 0.85f), (ActionId.AlluringOrder, 1.24f), (ActionId.Hydrobullet, 0.62f), (ActionId.Tidalspout, 0.50f),
        (ActionId.CrossCurrent, 0.49f), (ActionId.AquaSpear, 0.49f), (ActionId.LastHydrobullet, 0.65f),
    ];

    [Test]
    public void EachHitShowsItsOwnWhileLater()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, later) in ShowLater) ShowsLater(run, action, later);
        });
    }

    // The same for what a clean run takes none of.
    private static readonly TestCaseData[] MistakesShowLater =
    [
        Later("a lane", AmtDaryaPart.EchoedReprise, 256.9f, state => new Vector2(state.ThirdCall[0].Stands[0].Along * 8f, 0f), 259f, 0.80f, ActionId.HorsesLane, ActionId.CrabsLane, ActionId.TurtlesLane),
        Later("Surging Current", AmtDaryaPart.AlluringOrder, 117.2f, _ => new(0f, -8f), 118.9f, 0.49f, ActionId.SurgingCurrent),
        Later("Hydrofall", AmtDaryaPart.AlluringOrder, 93.6f, _ => new(-4f, -2f), 95.6f, 0.62f, ActionId.Hydrofall),
        Later("the first wall", AmtDaryaPart.CeaselessCurrent, 113.1f, _ => new(-14f, 14f), 114.8f, 0.49f, ActionId.FirstWall),
        Later("the next one", AmtDaryaPart.CeaselessCurrent, 115.4f, _ => new(-8f, 14f), 116.9f, 0.49f, ActionId.NextWall),
        Later("a bubble", AmtDaryaPart.SunkenTreasure, 176.4f, _ => new(0f, 14f), 177.8f, 0.18f, ActionId.BubbleBursts),
        Later("a ring", AmtDaryaPart.SunkenTreasure, 169.8f, _ => new(0f, 14f), 171.4f, 0.18f, ActionId.RingBursts),
    ];

    private static TestCaseData Later(string name, AmtDaryaPart part, float at, Func<AmtDaryaState, Vector2> stands, float until, float later, params uint[] actions)
        => new TestCaseData(part, at, stands, until, later, actions).SetArgDisplayNames(name);

    [TestCaseSource(nameof(MistakesShowLater))]
    public void AMistakeShowsItsOwnWhileLater(AmtDaryaPart part, float at, Func<AmtDaryaState, Vector2> stands, float until, float later, uint[] actions)
    {
        var run = Standing(PhysRangedDps, part, at, (_, state) => stands(state), until);
        var hit = actions.Where(action => run.Rows.Any(r => r["kind"] == "impact" && r["id"] == $"{action}")).ToList();

        Assert.That(hit, Is.Not.Empty);
        foreach (var action in hit) ShowsLater(run, action, later);
    }

    private static void ShowsLater(Played run, uint action, float later)
    {
        var goes = Times(run, "ability", action);
        var shows = Times(run, "impact", action);
        Assert.That(shows, Is.Not.Empty, $"{action}");
        Assert.That(shows.Select(at => at - goes.Last(hit => hit < at - 0.05f)), Has.All.EqualTo(later).Within(0.06f), $"{Natives.Data.ActionName(action)} {action}");
    }

    // ---- her moves

    // A tank far off from the pull on: she waits a second, runs to it and stops in reach.
    [Test]
    public void SheSetsOffASecondIntoTheFight()
    {
        Dictionary<float, float> south = [];
        Play(null, Random.Shared.Next(), Rolled, MainTank, [new Takeover(0.05f, new(0f, -17f))], 5f, p =>
        {
            foreach (var at in new[] { 0.9f, 1.6f, 4.8f })
                if (p.Crossed(at)) south[at] = State(p).Darya!.Position.Flat().Y;
        });

        Assert.That(south[0.9f], Is.EqualTo(0f).Within(0.01f));
        Assert.That(south[1.6f], Is.InRange(-5f, -2f));
        Assert.That(south[4.8f], Is.InRange(-15f, -9f));
    }

    // She stands a moment as she goes, glides there, and turns north only after, wherever the tank is.
    [Test]
    public void SheGlidesToTheMiddle()
    {
        Dictionary<float, (Vector2 At, float Facing)> her = [];
        Play(null, Random.Shared.Next(), Rolled, MainTank, [new Takeover(13.5f, new(-15f, 0f))], 23.2f, p =>
        {
            foreach (var at in new[] { 20.4f, 20.7f, 21.1f, 21.9f, 23.1f })
                if (p.Crossed(at)) her[at] = (State(p).Darya!.Position.Flat(), State(p).Darya!.Rotation);
        });
        var (stood, going, there) = (her[20.4f].At.X, her[20.7f].At.X, her[21.1f].At.X);

        Assert.That(stood, Is.LessThan(-4f));
        Assert.That(going, Is.InRange(stood + 0.5f, -0.5f), "on her way");
        Assert.That(there, Is.EqualTo(0f).Within(0.05f));
        Assert.That(MathF.Sin(her[21.1f].Facing), Is.GreaterThan(0.95f), "she looks the way she went");
        Assert.That(MathF.Sin(her[21.9f].Facing), Is.GreaterThan(0.95f));
        Assert.That(MathF.Cos(her[23.1f].Facing), Is.LessThan(-0.99f), "and then north");
    }

    private static readonly Vector2 OffToTheWest = new(-11f, 2f), OffToTheEast = new(11f, 2f);

    // Each time she does until a swing takes her back to the tank, the last of a later start's first look.
    [TestCase(AmtDaryaPart.Pull, 22.4f, 63.16f)]
    [TestCase(AmtDaryaPart.CeaselessCurrent, 101.1f, 121.85f)]
    [TestCase(AmtDaryaPart.SunkenTreasure, 164.1f, 175.70f)]
    [TestCase(AmtDaryaPart.AquaSpear, 182.4f, 189.64f)]
    [TestCase(AmtDaryaPart.AquaSpear, 195.8f, 217.55f)]
    [TestCase(AmtDaryaPart.EchoedReprise, 263.2f, 273.78f)]
    [TestCase(AmtDaryaPart.AlluringOrder, 62.1f, 63.16f)]
    public void SheLooksNorthWhereverTheTankIs(AmtDaryaPart part, float from, float until)
    {
        var facings = HerFacings(part, [from, (from + until) / 2f, until - 0.1f, until + 0.3f], p => Stand(p, MainTank, OffToTheWest));

        Assert.That(facings.Take(3).Select(facing => MathF.Cos(facing - Geometry.North)), Has.All.EqualTo(1f).Within(0.001f));
        Assert.That(MathF.Sin(facings[3]), Is.LessThan(-0.95f), "and then at the tank");
    }

    // She stays as she was, though the tank goes over to the other side of her.
    [TestCase(AmtDaryaPart.SunkenTreasure, 150.29f, 164.0f)]
    [TestCase(AmtDaryaPart.SeaShackles, 285.12f, 291.19f)]
    public void SheDoesNotTurnWithTheTankWhileSheHoldsHerBar(AmtDaryaPart part, float from, float until)
    {
        var starts = AmtDaryaParts.FightClock(part);
        var facings = HerFacings(part, [from - 0.2f, from + 2f, until - 0.1f],
            p => Stand(p, MainTank, p.World.Events.Elapsed + starts < from + 0.2f ? OffToTheWest : OffToTheEast));

        Assert.That(facings.Select(MathF.Sin), Has.All.LessThan(-0.95f));
    }

    private static List<float> HerFacings(AmtDaryaPart part, float[] at, Action<ScenarioProbe> standsTheTank)
    {
        var starts = AmtDaryaParts.FightClock(part);
        List<float> facings = [];
        Play(part, Random.Shared.Next(), Rolled, MainTank, [new Takeover(MathF.Max(at[0] - 1f - starts, 0.02f), null)], at[^1] + 0.1f - starts, p =>
        {
            if (p.World.Events.Elapsed + starts > at[0] - 1f) standsTheTank(p);
            foreach (var time in at)
                if (p.Crossed(time - starts)) facings.Add(State(p).Darya!.Rotation);
        }, passes: false);
        return facings;
    }

    [Test]
    public void SheTurnsToTheNextWithHerTankDown()
    {
        var starts = AmtDaryaParts.FightClock(AmtDaryaPart.SunkenTreasure);
        List<float> off = [];
        Play(AmtDaryaPart.SunkenTreasure, Random.Shared.Next(), Rolled, stopAt: 138.6f - starts, dies: p =>
        {
            if (p.Crossed(136.5f - starts)) p.Member(MainTank)!.Die(TheEnvironment, "the test");
            foreach (var at in new[] { 137.0f, 138.5f })
                if (p.Crossed(at - starts))
                    off.Add(MathF.Cos(State(p).Darya!.Rotation - MathF.Atan2(At(p, MeleeDpsA).X, At(p, MeleeDpsA).Y)));
        });

        Assert.That(off, Has.Count.EqualTo(2).And.All.EqualTo(1f).Within(0.01f));
    }

    // The way she looks from before Swimming in the Air to the marches is the strat's new north.
    [Test]
    public void SheLooksOneWayWhileTheOrderStands([Values] AmtDaryaWall way)
    {
        List<float> facings = [];
        Play(AmtDaryaPart.AlluringOrder, Random.Shared.Next(), o => { Rolled(o); o.LooksTo = way; }, stopAt: 33f, probe: p =>
        {
            foreach (var at in new[] { 76.5f, 80f, 85f, 90f, 91.8f })
                if (p.Crossed(at - 62f)) facings.Add(State(p).Darya!.Rotation);
        });

        Assert.That(facings.Select(facing => MathF.Cos(facing - way.Facing())), Has.All.EqualTo(1f).Within(0.001f));
    }

    [Test]
    public void SheSwingsOnHerBeat()
    {
        var swings = Times(Play(null, Random.Shared.Next(), Rolled), "ability", ActionId.Attack);

        Assert.That(swings, Is.EqualTo(new[]
        {
            0.74f, 3.76f, 6.79f, 14.86f, 17.89f, 63.16f, 66.19f, 73.23f, 91.96f, 97.33f, 100.35f, 121.85f, 124.88f, 127.92f, 135.97f, 139.00f, 146.04f, 149.06f, 156.36f,
            159.38f, 162.41f, 175.70f, 178.74f, 189.64f, 217.55f, 220.57f, 236.72f, 239.75f, 245.76f, 248.79f, 255.82f, 258.85f, 261.88f, 273.78f, 276.81f, 291.19f,
            294.22f, 299.25f, 302.27f, 308.38f, 311.42f, 314.46f,
        }).Within(0.07f));
    }

    // ---- later starts

    private static readonly AmtDaryaPart[] LaterParts = [.. AmtDaryaParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AmtDaryaPart part)
    {
        var starts = AmtDaryaParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f),
                    $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    // Six seconds in, a later start stands as the whole fight does then.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AmtDaryaPart part)
    {
        var seed = Random.Shared.Next();
        var at = AmtDaryaParts.FightClock(part) + 6f;
        Stood? whole = null, later = null;
        Play(null, seed, Rolled, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, Rolled, stopAt: 6.1f, probe: p => { if (p.Crossed(6f)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(later!.Darya, whole!.Darya), Is.LessThan(1.5f), $"her at {later.Darya} for {whole.Darya}");
            Assert.That(later.Target, Is.EqualTo(whole.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
            Assert.That(later.Tiles, Is.EqualTo(whole.Tiles));
        });
    }

    private sealed record Stood(Vector2 Darya, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses, List<AmtDaryaTile> Tiles);

    private static Stood Look(ScenarioProbe p)
    {
        var her = State(p).Darya!;
        return new Stood(her.Position.Flat(), (her.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => At(p, role)),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList(),
            [.. State(p).DeadlyTiles.OrderBy(tile => tile.East).ThenBy(tile => tile.South)]);
    }

    internal static AmtDaryaState State(ScenarioProbe p) => ((AmtDaryaScenario)p.Game.ActiveScenario!).LastState!;

    internal static Vector2 At(ScenarioProbe p, PartyRole role) => p.Member(role)!.Position.Flat();

    // The room's floor is 29.5 yalms down.
    [Test]
    public void TheAnimalsComeInTheOrderTheyGoOff([Range(0, 2)] int call)
    {
        AmtDaryaState? state = null;
        var run = Play(null, Random.Shared.Next(), probe: p => state ??= State(p));
        var kinds = CallOf(state!, call).Select(wave => wave.Animal).Distinct().ToList();
        var came = run.Rows.Where(r => r["kind"] == "spawn" && kinds.Any(kind => r["id"] == $"{BaseOf(kind)}") && MathF.Abs(Time(r) - (call == 0 ? 26.5f : call == 1 ? 200.5f : 244f)) < 1f).ToList();

        Assert.That(came.OrderBy(Time).Select(r => r["id"]).Distinct(), Is.EqualTo(kinds.Select(kind => $"{BaseOf(kind)}")));
        Assert.That(came, Has.Count.EqualTo(CallOf(state!, call).DistinctBy(wave => wave.Animal).Sum(wave => wave.Stands.Count)));
    }

    private static uint BaseOf(AmtDaryaAnimal animal) => animal switch
    {
        AmtDaryaAnimal.Horse => BNpcBaseId.Horse,
        AmtDaryaAnimal.Crab => BNpcBaseId.Crab,
        AmtDaryaAnimal.Turtle => BNpcBaseId.Turtle,
        AmtDaryaAnimal.Bomb => BNpcBaseId.Bomb,
        _ => BNpcBaseId.Chicken,
    };

    [Test]
    public void EverythingComesOnTheRoomsFloor()
    {
        var placed = Play(null, Random.Shared.Next()).Rows.Where(r => r["kind"] is "cast" or "ability" or "eobj_spawn" or "spawn" && r["y"].Length > 0).ToList();

        Assert.That(placed, Has.Count.GreaterThan(100));
        Assert.That(placed.Where(r => MathF.Abs(float.Parse(r["y"], CultureInfo.InvariantCulture) + 29.5f) > 0.05f).Select(r => $"{r["t"]} {r["kind"]} {r["id"]} at {r["y"]}"), Is.Empty);
    }

    // ---- who stands in the way of each hit, and who just outside

    private static readonly Vector2[] AllOver = [new(-15.4f, -3.2f), new(-4.4f, 11.5f), new(3.4f, -12.6f), new(12.6f, 4.6f), new(19.4f, 19.2f), new(-0.6f, 0.8f)];

    // Every lane and cone of the three calls, against the test's own picture of them.
    [Test]
    public void AnAnimalHitsWhatIsInItsWay([Range(0, 11)] int wave, [Values(null, AmtDaryaWaveKind.Cones)] AmtDaryaWaveKind? first)
    {
        var (part, at) = (wave < 4 ? AmtDaryaPart.Pull : wave < 8 ? AmtDaryaPart.AquaSpear : AmtDaryaPart.EchoedReprise, Waves[wave / 4][wave % 4]);
        foreach (var spot in AllOver)
        {
            var goes = false;
            var action = 0u;
            var run = Standing(RegenHealer, part, at - 0.9f, (_, state) =>
            {
                var animals = CallOf(state, wave / 4)[wave % 4];
                (action, goes) = (ActionOf(animals.Animal), animals.Stands.Any(stand => IsInFrontOf(animals.Animal, stand.Placement, spot)));
                return spot;
            }, at + 1.2f, o => o.FirstWave = first ?? AmtDaryaWaveKind.Lanes);
            Assert.That(HitsOn(run, RegenHealer, action, at) > 0, Is.EqualTo(goes), $"{spot} at {at}, {Natives.Data.ActionName(action)}");
        }
    }

    private static bool IsInFrontOf(AmtDaryaAnimal animal, Placement stands, Vector2 spot)
    {
        var way = new Vector2(MathF.Sin(stands.Rotation), MathF.Cos(stands.Rotation));
        var off = spot - stands.Position.Flat();
        var (forward, aside) = (Vector2.Dot(off, way), MathF.Abs(off.X * way.Y - off.Y * way.X));
        return animal switch
        {
            AmtDaryaAnimal.Bomb => forward > 0f && off.Length() < 20f,
            AmtDaryaAnimal.Chicken => MathF.Atan2(aside, forward) < MathF.PI / 6f,
            _ => forward > 0f && aside < 4f,
        };
    }

    // Two quarters across from each other, and three seconds later the other two.
    [Test]
    public void TheConesGoTwoQuartersAtATime([Values(58.05f, 117.81f, 170.65f, 269.67f)] float at, [Values(43f, -43f, 47f, 133f, 137f, -133f)] float degreesOffTheFirst)
    {
        var part = at < 62f ? AmtDaryaPart.Pull : at < 126f ? AmtDaryaPart.AlluringOrder : at < 180f ? AmtDaryaPart.SunkenTreasure : AmtDaryaPart.EchoedReprise;
        var isAcross = at is 58.05f or 269.67f;
        var axis = (isAcross ? 135f : 180f) + degreesOffTheFirst;
        var spot = 13f * new Vector2(MathF.Sin(axis * MathF.PI / 180f), MathF.Cos(axis * MathF.PI / 180f));
        var run = Standing(PhysRangedDps, part, at - 0.7f, (_, _) => spot, at + 4.5f);
        var isFirst = MathF.Abs(degreesOffTheFirst) is < 45f or > 135f;

        Assert.That(HitsOn(run, PhysRangedDps, ActionId.SurgingCurrent, at), Is.EqualTo(isFirst ? 1 : 0));
        Assert.That(HitsOn(run, PhysRangedDps, ActionId.SurgingCurrent, at + 3.03f), Is.EqualTo(isFirst ? 0 : 1));
    }

    private static readonly TestCaseData[] InItsWay =
    [
        Way("Hydrobullet 15y round the healer", MainTank, AmtDaryaPart.Pull, 46.1f, (p, _) => At(p, RegenHealer) + new Vector2(0f, -14.6f), ActionId.Hydrobullet, 46.77f, 2),
        Way("Hydrobullet past that", MainTank, AmtDaryaPart.Pull, 46.1f, (p, _) => At(p, RegenHealer) + new Vector2(0f, -15.4f), ActionId.Hydrobullet, 46.77f, 1),
        Way("a free corner", PhysRangedDps, AmtDaryaPart.AlluringOrder, 93.6f, (_, _) => new(-12f, -12f), ActionId.Hydrofall, 94.30f, 0),
        Way("12y from the west puddle", PhysRangedDps, AmtDaryaPart.AlluringOrder, 93.6f, (_, _) => new(-12.6f, -11.1f), ActionId.Hydrofall, 94.30f, 1),
        Way("12y from the middle one", PhysRangedDps, AmtDaryaPart.AlluringOrder, 93.6f, (_, _) => new(-4f, -4f), ActionId.Hydrofall, 94.30f, 1),
        Way("a corner with a puddle", PhysRangedDps, AmtDaryaPart.AlluringOrder, 93.6f, (_, _) => new(17f, 17f), ActionId.Hydrofall, 94.30f, 1),
        Way("Tidalspout 6y round the tank", MeleeDpsA, AmtDaryaPart.AlluringOrder, 93.7f, (p, _) => At(p, MainTank) + new Vector2(0f, 5.6f), ActionId.Tidalspout, 94.45f, 1),
        Way("Tidalspout past that", MeleeDpsA, AmtDaryaPart.AlluringOrder, 93.7f, (p, _) => At(p, MainTank) + new Vector2(0f, 6.4f), ActionId.Tidalspout, 94.45f, 0),
        Way("the first wall's column", PhysRangedDps, AmtDaryaPart.CeaselessCurrent, 113.1f, (_, _) => new(-12.4f, 5f), ActionId.FirstWall, 113.76f, 1),
        Way("the first wall's row", PhysRangedDps, AmtDaryaPart.CeaselessCurrent, 113.1f, (_, _) => new(5f, -12.4f), ActionId.FirstWall, 113.76f, 1),
        Way("the first wall's crossing", PhysRangedDps, AmtDaryaPart.CeaselessCurrent, 113.1f, (_, _) => new(-16f, -16f), ActionId.FirstWall, 113.76f, 2),
        Way("behind the first wall", PhysRangedDps, AmtDaryaPart.CeaselessCurrent, 113.1f, (_, _) => new(-11.6f, -11.6f), ActionId.FirstWall, 113.76f, 0),
        Way("the cracked bubble", RegenHealer, AmtDaryaPart.SunkenTreasure, 169.8f, (_, _) => new(0f, 5.6f), ActionId.BubbleBursts, 170.46f, 1),
        Way("18y off it", RegenHealer, AmtDaryaPart.SunkenTreasure, 169.8f, (_, _) => new(0f, 6.4f), ActionId.BubbleBursts, 170.46f, 0),
        Way("the other bubble", RegenHealer, AmtDaryaPart.SunkenTreasure, 176.3f, (_, _) => new(0f, -5.6f), ActionId.BubbleBursts, 176.98f, 1),
        Way("18y off that one", RegenHealer, AmtDaryaPart.SunkenTreasure, 176.3f, (_, _) => new(0f, -6.4f), ActionId.BubbleBursts, 176.98f, 0),
        Way("inside a ring", RegenHealer, AmtDaryaPart.SunkenTreasure, 169.8f, (_, _) => new(12f, 15.6f), ActionId.RingBursts, 170.46f, 0),
        Way("past its inside", RegenHealer, AmtDaryaPart.SunkenTreasure, 169.8f, (_, _) => new(12f, 16.4f), ActionId.RingBursts, 170.46f, 1),
        Way("inside a corner's ring", RegenHealer, AmtDaryaPart.SeaShackles, 304.6f, (_, _) => new(-16f, 12.4f), ActionId.RingBursts, 305.26f, 0),
        Way("past the inside of that", RegenHealer, AmtDaryaPart.SeaShackles, 304.6f, (_, _) => new(-16f, 11.6f), ActionId.RingBursts, 305.26f, 1),
        Way("the north's two bubbles", RegenHealer, AmtDaryaPart.SeaShackles, 304.6f, (_, _) => new(0f, 7.8f), ActionId.BubbleBursts, 305.26f, 2),
        Way("18y off them", RegenHealer, AmtDaryaPart.SeaShackles, 304.6f, (_, _) => new(0f, 8.6f), ActionId.BubbleBursts, 305.26f, 0),
        Way("the south's two", RegenHealer, AmtDaryaPart.SeaShackles, 311.1f, (_, _) => new(0f, -7.8f), ActionId.BubbleBursts, 311.76f, 2),
        Way("the last Hydrobullet round the tank", RegenHealer, AmtDaryaPart.SeaShackles, 304.9f, (p, _) => AwayFrom(At(p, MeleeDpsA), At(p, MainTank), 14.6f), ActionId.LastHydrobullet, 305.13f, 1),
        Way("the last Hydrobullet past that", RegenHealer, AmtDaryaPart.SeaShackles, 304.9f, (p, _) => AwayFrom(At(p, MeleeDpsA), At(p, MainTank), 15.4f), ActionId.LastHydrobullet, 305.13f, 0),
        Way("a tile Aqua Spear goes at", PhysRangedDps, AmtDaryaPart.AquaSpear, 192.2f, (_, _) => new(8f + 3.6f, 8f - 3.6f), ActionId.AquaSpear, 192.82f, 2),
        Way("the healer's tile", PhysRangedDps, AmtDaryaPart.AquaSpear, 192.2f, (p, _) => AmtDaryaTile.Under(At(p, RegenHealer)).Middle + new Vector2(3.6f, 3.6f), ActionId.AquaSpear, 192.82f, 2),
        Way("a tile of its own", PhysRangedDps, AmtDaryaPart.AquaSpear, 192.2f, (_, _) => new(3.6f, 11.6f), ActionId.AquaSpear, 192.82f, 1),
    ];

    private static TestCaseData Way(string name, PartyRole who, AmtDaryaPart part, float at, Func<ScenarioProbe, AmtDaryaState, Vector2> stands, uint action, float hit, int times)
        => new TestCaseData(who, part, at, stands, action, hit, times).SetArgDisplayNames(name);

    [TestCaseSource(nameof(InItsWay))]
    public void AHitGoesAsFarAsItGoes(PartyRole who, AmtDaryaPart part, float at, Delegate stands, uint action, float hit, int times)
        => Assert.That(HitsOn(Standing(who, part, at, (Func<ScenarioProbe, AmtDaryaState, Vector2>)stands, hit + 1.2f), who, action, hit), Is.EqualTo(times));

    private static Vector2 AwayFrom(Vector2 other, Vector2 from, float far) => from + Vector2.Normalize(from - other) * far;

    // Each goes on a tile from where the one before it was.
    [TestCase(115.88f, -8f)]
    [TestCase(117.93f, 0f)]
    [TestCase(119.97f, 8f)]
    [TestCase(122.04f, 16f)]
    public void TheWallsGoOverTheRoomTileByTile(float hit, float middle)
    {
        foreach (var (off, isHit) in new[] { (-3.6f, true), (3.6f, true), (-4.4f, false), (4.4f, false) })
        {
            if (middle + off > 19.8f) continue;
            var other = middle > 0f ? -14f : 14f;
            var column = Standing(PhysRangedDps, AmtDaryaPart.CeaselessCurrent, hit - 0.3f, (_, _) => new(middle + off, other), hit + 0.8f);
            var row = Standing(PhysRangedDps, AmtDaryaPart.CeaselessCurrent, hit - 0.3f, (_, _) => new(other, middle + off), hit + 0.8f);
            Assert.That((HitsOn(column, PhysRangedDps, ActionId.NextWall, hit), HitsOn(row, PhysRangedDps, ActionId.NextWall, hit)), Is.EqualTo(isHit ? (1, 1) : (0, 0)), $"{off} off {middle}");
        }
    }

    // One along the row and the column of each player's tile, its own among them.
    [TestCase(AmtDaryaPart.CeaselessCurrent, 117.89f)]
    [TestCase(AmtDaryaPart.AquaSpear, 232.75f)]
    public void CrossCurrentGoesAlongItsHoldersRowAndColumn(AmtDaryaPart part, float hit)
    {
        foreach (var spot in AllOver)
        {
            var lines = 0;
            var run = Standing(MeleeDpsA, part, hit - 0.2f, (p, _) =>
            {
                var tile = AmtDaryaTile.Under(spot);
                lines = All.Count(role => role == MeleeDpsA || AmtDaryaTile.Under(At(p, role)) is var other && (other.East == tile.East || other.South == tile.South));
                return spot;
            }, hit + 1f);
            Assert.That(HitsOn(run, MeleeDpsA, ActionId.CrossCurrent, hit), Is.EqualTo(lines), $"{spot}");
        }
    }

    // It goes off where the healer stood as its bar came, not where the healer has gone.
    [Test]
    public void AquaBallStaysWhereItWasBaited([Values(226.68f, 228.68f, 230.70f, 299.34f, 301.34f, 303.35f)] float baited, [Values(4.6f, 5.4f)] float off)
    {
        var part = baited < 240f ? AmtDaryaPart.AquaSpear : AmtDaryaPart.SeaShackles;
        var starts = AmtDaryaParts.FightClock(part);
        var stood = new Dictionary<PartyRole, Vector2>();
        var spot = Vector2.Zero;
        var run = Play(part, Random.Shared.Next(), Rolled, MainTank, [new Takeover(baited - starts - 0.2f, null)], baited + 4.2f - starts, p =>
        {
            if (p.Crossed(baited - starts + 0.03f)) stood = All.ToDictionary(role => role, role => At(p, role));
            if (!p.Crossed(baited - starts + 2.3f)) return;
            spot = Enumerable.Range(0, 72).Select(turn => stood[RegenHealer] + off * new Vector2(MathF.Sin(turn * MathF.PI / 36f), MathF.Cos(turn * MathF.PI / 36f)))
                .MaxBy(one => stood.Where(other => other.Key != RegenHealer).Min(other => Vector2.Distance(other.Value, one)));
            Stand(p, MainTank, spot);
        }, passes: false);

        Assert.That(stood.Where(other => other.Key != RegenHealer).Min(other => Vector2.Distance(other.Value, spot)), Is.GreaterThan(5f));
        Assert.That(HitsOn(run, MainTank, ActionId.AquaBall, baited + 2.98f), Is.EqualTo(off < 5f ? 1 : 0));
    }

    // ---- one mistake at a time

    private static NegativeRun<AmtDaryaScenario> Fight(PartyRole player, AmtDaryaPart part, Action<AmtDaryaStateOverrides>? tweak = null)
        => Negative<AmtDaryaScenario>(player).Overrides<AmtDaryaStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static NegativeRun<AmtDaryaScenario> InsideThePart(PartyRole player, AmtDaryaPart part, float at, Vector2 to)
        => Fight(player, part).TeleportAt(at - AmtDaryaParts.FightClock(part), to);

    // Beside whoever it is, from `at` on.
    private static NegativeRun<AmtDaryaScenario> Beside(PartyRole other, PartyRole player, AmtDaryaPart part, float at)
    {
        var starts = AmtDaryaParts.FightClock(part);
        return Fight(player, part).FreezeAt(at - 0.1f - starts).At(at - starts, p => Stand(p, player, At(p, other)));
    }

    private static void Stand(ScenarioProbe p, PartyRole role, Vector2 at) => p.Member(role)!.SetPosition(new Placement(at.OnTheFloor(), 0f));

    [Test]
    public void TwoHydrobulletsOnOnePlayerKill()
        => Beside(MeleeDpsA, MainTank, AmtDaryaPart.Pull, 46.0f).ShouldKill(ActionId.Hydrobullet, MainTank, MeleeDpsA).ShouldKillNoOneElse();

    [Test]
    public void ATidalspoutTakenAloneKills()
        => InsideThePart(MeleeDpsA, AmtDaryaPart.AlluringOrder, 93.6f, new(-19.5f, -9.6f)).ShouldKill(ActionId.Tidalspout, RegenHealer).ShouldKillNoOneElse();

    // The tank's, whose partner has gone to the healer's.
    [Test]
    public void ThreeInATidalspoutKillAndATankLivesThroughItAlone()
        => Beside(RegenHealer, PhysRangedDps, AmtDaryaPart.AlluringOrder, 94.2f).ShouldKill(ActionId.Tidalspout, RegenHealer, MeleeDpsA, PhysRangedDps).ShouldKillNoOneElse();

    [Test]
    public void ATankLivesThroughATidalspoutOfThree()
        => Beside(MainTank, MeleeDpsA, AmtDaryaPart.AlluringOrder, 94.2f).ShouldKill(ActionId.Tidalspout, RegenHealer, MeleeDpsA, PhysRangedDps).ShouldKillNoOneElse();

    [Test]
    public void TwoCrossCurrentsOnOnePlayerKill()
        => Beside(RegenHealer, PhysRangedDps, AmtDaryaPart.CeaselessCurrent, 117.6f).ShouldKill(ActionId.CrossCurrent, RegenHealer, PhysRangedDps);

    [Test]
    public void TwoRingsAtOnceKill()
        => InsideThePart(RegenHealer, AmtDaryaPart.SeaShackles, 304.6f, new(0f, 15f)).ShouldKill(ActionId.RingBursts, RegenHealer);

    // Alone in one, where a player nothing has hit lives through it.
    [Test]
    public void ARingKillsWhomATidalspoutHasHit()
        => InsideThePart(MainTank, AmtDaryaPart.SunkenTreasure, 169.8f, OutOfOneRing).ShouldKill(ActionId.RingBursts, MainTank);

    private static readonly Vector2 OutOfOneRing = new(-19.5f, 18f);

    // Cross Current has just hit everyone.
    [Test]
    public void TheSecondConesAfterACrossCurrentKill()
        => InsideThePart(PhysRangedDps, AmtDaryaPart.CeaselessCurrent, 120.5f, InTheSecondCones).ShouldKill(ActionId.SurgingCurrent, PhysRangedDps).ShouldKillNoOneElse();

    private static readonly Vector2 InTheSecondCones = new(-14f, -3f);

    [Test]
    public void TwoAquaSpearsOnOneTileKill()
        => Beside(RegenHealer, PhysRangedDps, AmtDaryaPart.AquaSpear, 192.1f).ShouldKill(ActionId.AquaSpear, RegenHealer, PhysRangedDps).ShouldKillNoOneElse();

    [Test]
    public void ATileAquaSpearHitKillsWhoeverStepsOnIt([Values(196f, 214f, 246f, 272f)] float at)
        => InsideThePart(PhysRangedDps, AmtDaryaPart.AquaSpear, at, new(8f, 8f)).ShouldKill(ActionId.AquaSpear, PhysRangedDps).Because("stepped on a tile it had hit").ShouldKillNoOneElse();

    [Test]
    public void TheEdgeKillsOnceItIsUp()
    {
        InsideThePart(PhysRangedDps, AmtDaryaPart.Pull, 17f, new(20.6f, 0f)).ShouldKill(TheEnvironment, PhysRangedDps).ShouldKillNoOneElse();
        Assert.That(Play(null, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(12f, new(20.6f, 0f)), new Takeover(16f, new(17f, 0f))], 18f).Failures, Is.Empty);
    }

    // Who stands where the hit comes takes a Damage Down and nobody else does.
    private static readonly TestCaseData[] LivedThrough =
    [
        Lived("the first cones", PhysRangedDps, AmtDaryaPart.Pull, 57.4f, new(8f, -8f), 59.6f, AmtDaryaActions.SurgingCurrent),
        Lived("the first wall", PhysRangedDps, AmtDaryaPart.CeaselessCurrent, 113.1f, new(18f, -15f), 115.2f, AmtDaryaActions.FirstWall),
        Lived("the second wall", PhysRangedDps, AmtDaryaPart.CeaselessCurrent, 115.3f, new(18f, -8f), 117.0f, AmtDaryaActions.NextWall),
        Lived("the second cones after a Cross Current", MainTank, AmtDaryaPart.CeaselessCurrent, 120.5f, InTheSecondCones, 121.8f, AmtDaryaActions.SurgingCurrentAfterACross),
        Lived("one ring", PhysRangedDps, AmtDaryaPart.SunkenTreasure, 169.8f, OutOfOneRing, 171.6f, AmtDaryaActions.RingBursts),
        Lived("the second bubble", MainTank, AmtDaryaPart.SunkenTreasure, 176.3f, new(0f, 6f), 177.8f, AmtDaryaActions.BubbleBursts),
    ];

    private static TestCaseData Lived(string name, PartyRole player, AmtDaryaPart part, float at, Vector2 to, float until, EnemyAction action)
        => new TestCaseData(player, part, at, to, until, action).SetArgDisplayNames(name);

    [TestCaseSource(nameof(LivedThrough))]
    public void AMistakeLivedThroughLeavesADamageDown(PartyRole player, AmtDaryaPart part, float at, Vector2 to, float until, EnemyAction action)
        => TakesADamageDown(Standing(player, part, at, (_, _) => to, until), player, action.DeathExplanation!);

    private static void TakesADamageDown(Played run, PartyRole player, string why)
    {
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { player }), "who takes a Damage Down: " + string.Join("; ", run.Failures));
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AmtDaryaActions.DamageDownLasts).Within(0.1f));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"{SettingsGrid.RoleLabel(player, PartySeats.Light)}: {why}" }));
    }

    // Two in the same moment are not: the middle is every cone's.
    [Test]
    public void ASecondMistakeInTheSameMomentKills()
        => InsideThePart(PhysRangedDps, AmtDaryaPart.CeaselessCurrent, 113.0f, new(-16f, -16f)).ShouldKill(ActionId.FirstWall, PhysRangedDps).ShouldKillNoOneElse();

    // ---- Sea Shackles

    // Put there as it looks: Far Shore's other one would be with the player a moment later.
    [TestCase(RegenHealer, 9.5f, true)]
    [TestCase(RegenHealer, 10.5f, false)]
    [TestCase(PhysRangedDps, 4.6f, false)]
    [TestCase(PhysRangedDps, 5.5f, true)]
    public void AShackleHurtsBothWhoStandWrong(PartyRole player, float apart, bool hurts)
    {
        var partner = player == RegenHealer ? MainTank : MeleeDpsA;
        var run = Standing(player, AmtDaryaPart.SeaShackles, 287.45f, (p, _) => At(p, partner) + apart * Vector2.Normalize(-At(p, partner)), 288.4f);

        foreach (var role in new[] { player, partner })
            Assert.That(HitsOn(run, role, ActionId.Explosion, 287.51f), Is.EqualTo(hurts ? 1 : 0), $"{role}");
    }

    // Every beat hurts again until they stand right.
    [Test]
    public void AShackleHurtsOnItsBeat()
    {
        var run = Play(AmtDaryaPart.SeaShackles, Random.Shared.Next(), Rolled, RegenHealer, [new Takeover(13.0f, new(-9f, 1f))], 18f, passes: false);

        Assert.That(new[] { 286.31f, 287.51f, 288.71f, 289.91f, 291.11f, 292.31f }.Select(at => HitsOn(run, RegenHealer, ActionId.Explosion, at)), Is.EqualTo(new[] { 0, 0, 1, 1, 1, 1 }));
    }

    // The last Hydrobullet has just hit the tank.
    [Test]
    public void AShackleHurtsTheVulnerableNoMore()
    {
        var starts = AmtDaryaParts.FightClock(AmtDaryaPart.SeaShackles);
        var isVulnerable = false;
        var run = Play(AmtDaryaPart.SeaShackles, Random.Shared.Next(), Rolled, RegenHealer, [new Takeover(305.2f - starts, null)], 306.4f - starts, dies: p =>
        {
            if (p.Crossed(305.34f - starts)) Stand(p, RegenHealer, At(p, MainTank));
            if (p.Crossed(305.5f - starts)) isVulnerable = p.Member(MainTank)!.HasStatus((ushort)StatusId.MagicVulnerabilityUp);
        });

        Assert.That(isVulnerable);
        Assert.That(new[] { RegenHealer, MainTank }.Select(role => HitsOn(run, role, ActionId.Explosion, 305.51f)), Is.EqualTo(new[] { 1, 1 }));
        Assert.That(run.Deaths, Is.Empty);
    }

    [Test]
    public void AShackledPlayersFallHurtsTheOther([Values(MainTank, PhysRangedDps)] PartyRole falls)
    {
        var starts = AmtDaryaParts.FightClock(AmtDaryaPart.SeaShackles);
        var run = Play(AmtDaryaPart.SeaShackles, Random.Shared.Next(), Rolled, stopAt: 290.8f - starts, dies: p =>
        {
            if (p.Crossed(289f - starts)) p.Member(falls)!.Die(TheEnvironment, "the test");
        });
        var hurt = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{ActionId.Explosion}").ToList();

        Assert.That(hurt, Has.Count.EqualTo(1));
        Assert.That(run.Seats[hurt[0]["target"]], Is.EqualTo(falls == MainTank ? RegenHealer : MeleeDpsA));
        Assert.That(Time(hurt[0]) + starts, Is.EqualTo(289.1f).Within(0.2f));
    }

    // ---- what a player whom God mode keeps up is left with

    private static readonly TestCaseData[] PlayedOn =
    [
        On("a march into the wall", AmtDaryaPart.AlluringOrder, 89.5f, _ => new(-19f, 0f), 105f),
        On("a tile that stays deadly", AmtDaryaPart.AquaSpear, 197f, _ => new(0f, 0f), 205f),
        On("the wrong side of a shackle", AmtDaryaPart.SeaShackles, 286f, _ => new(-10f, 0f), 316f),
        On("out past the edge", AmtDaryaPart.SunkenTreasure, 150f, _ => new(21f, 0f), 156f),
    ];

    private static TestCaseData On(string name, AmtDaryaPart part, float at, Func<AmtDaryaState, Vector2> stands, float until)
        => new TestCaseData(part, at, stands, until).SetArgDisplayNames(name);

    [TestCaseSource(nameof(PlayedOn))]
    public void GodModeLeavesNobodyLocked(AmtDaryaPart part, float at, Func<AmtDaryaState, Vector2> stands, float until)
    {
        var starts = AmtDaryaParts.FightClock(part);
        bool? isLocked = null;
        var run = Play(part, Random.Shared.Next(), Rolled, RegenHealer, [new Takeover(at - 0.1f - starts, null)], until + 0.1f - starts, p =>
        {
            if (p.Crossed(at - starts)) Stand(p, RegenHealer, stands(State(p)));
            if (p.Crossed(until - starts)) isLocked = p.Member(RegenHealer)!.MovementLocked;
        }, passes: false);

        Assert.That(isLocked, Is.False);
        Assert.That(run.Failures, Has.Count.LessThan(30), "once for each time, not every frame");
    }

    // ---- helpers

    // Who stands at a spot from `at` on, wherever the run has put it before.
    private static Played Standing(PartyRole who, AmtDaryaPart part, float at, Func<ScenarioProbe, AmtDaryaState, Vector2> where, float until, Action<AmtDaryaStateOverrides>? tweak = null)
    {
        var starts = AmtDaryaParts.FightClock(part);
        return Play(part, Random.Shared.Next(), o => { Rolled(o); tweak?.Invoke(o); }, who, [new Takeover(at - 0.1f - starts, null)], until - starts, p =>
        {
            if (p.Crossed(at - starts)) Stand(p, who, where(p, State(p)));
        }, passes: false);
    }

    // How many of an action's hits at `hit` go at a player.
    private static int HitsOn(Played run, PartyRole who, uint action, float hit)
    {
        var id = run.Seats.Single(seat => seat.Value == who).Key;
        return run.Rows.Count(r => r["kind"] == "ability" && r["id"] == $"{action}" && MathF.Abs(Time(r) + run.Starts - hit) < 0.15f && r["targets"].Split(' ').Contains(id));
    }

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures, float Starts, IReadOnlyList<Death> Deaths);

    // `dies` looks on as `probe` does, at a run that goes on past a death.
    internal static Played Play(AmtDaryaPart? part, int seed, Action<AmtDaryaStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true, Action<ScenarioProbe>? dies = null)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AmtDaryaScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = !passes,
            Overrides = overrides =>
            {
                var o = (AmtDaryaStateOverrides)overrides;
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
        if (passes && dies is null) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Failure, Is.Null, run.ToString);
        return new Played(timeline!.Rows, seats, [.. run.MechanicFailures.Select(failure => failure.Reason)], AmtDaryaParts.FightClock(part ?? AmtDaryaPart.Pull), run.Deaths);
    }

    internal static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    internal static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
