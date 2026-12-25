using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai.Ketuduke;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Aai.Ketuduke.AaiKetudukeConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins every roll: the supports in the first bubbles, with
// stacks; the first wind over the north-east and the south-west, then over the other two; spreads first at Blowing Bubbles and the
// stacks first at Angry Seas; the circle and then the donut, and the other way round at the last; the corners clear among the snakes,
// the tank and the ranged in bubbles and the north and the south snake; the orbs in the east.
public class AaiKetudukeScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AaiKetudukeStateOverrides o)
    {
        (o.FirstBubbled, o.FirstHydro, o.FirstWinds, o.FirstLayout) = (AaiPair.Supports, AaiHydro.Stacks, AaiWinds.FirstNorthEastAndSouthWest, 0);
        (o.BlowingBubblesFirst, o.Blowers) = (AaiHydro.Spreads, AaiBlowers.Clockwise);
        (o.FirstTides, o.FirstRowWalls, o.FirstRowsAreTheOthers) = (AaiTides.OutThenIn, AaiRowWalls.NorthAndSouth, false);
        (o.SnakeCrystals, o.BubbledSnakes) = (AaiSnakeCrystals.LeaveTheCorners, [AaiCardinal.North, AaiCardinal.South]);
        o.SnakeNets[MainTank] = o.SnakeNets[PhysRangedDps] = AaiNet.Bubble;
        o.AngrySeasFirst = AaiHydro.Stacks;
        (o.Orbs, o.OrbsMirrored) = (AaiSide.East, false);
        (o.LastWinds, o.LastLayout, o.LastTides) = (AaiWinds.FirstNorthWestAndSouthEast, 1, AaiTides.InThenOut);
    }

    // ---- the timeline

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.TidalRoar, true, [9.90f, 320.82f]),
        (ActionId.TidalRoarHit, false, [15.85f, 326.70f]),
        (ActionId.ToTheMiddle, false, [21.61f, 191.17f]),
        (ActionId.SpringCrystals, true, [24.33f, 152.60f, 213.24f, 245.23f]),
        (ActionId.BlockLands, false, [.. Times(4, 27.50f), .. Times(4, 155.75f), .. Times(4, 248.40f)]),
        (ActionId.BubbleNet, true, [29.48f, 218.36f, 250.38f]),
        (ActionId.BubbleNetHit, true, [29.48f, 218.36f, 250.38f]),
        (ActionId.Hydrofall, true, [36.65f, 109.75f, 195.85f, 290.81f]),
        (ActionId.HydrofallWithoutABar, false, [77.15f]),
        (ActionId.HydrofallTarget, false, [.. Times(2, 41.45f), .. Times(2, 77.95f), .. Times(2, 114.50f), .. Times(2, 200.60f), .. Times(2, 295.56f)]),
        (ActionId.HydrofallStack, false, [.. Times(2, 65.05f), .. Times(2, 102.60f), .. Times(2, 134.19f), .. Times(2, 212.27f), .. Times(2, 315.25f)]),
        (ActionId.Hydrobullet, true, [70.00f, 139.81f, 257.55f]),
        (ActionId.HydrobulletWithoutABar, false, [202.95f]),
        (ActionId.HydrobulletTarget, false, [.. Times(4, 74.80f), .. Times(4, 144.59f), .. Times(4, 203.75f), .. Times(4, 262.35f)]),
        (ActionId.HydrobulletSpread, false, [.. Times(4, 96.47f), .. Times(4, 177.24f), .. Times(4, 217.38f), .. Times(4, 286.08f)]),
        (ActionId.FlukeGale, true, [46.80f, 267.70f]),
        (ActionId.FirstGale, true, [.. Times(2, 51.89f), .. Times(2, 272.79f)]),
        (ActionId.SecondGale, true, [.. Times(2, 51.89f), .. Times(2, 272.79f)]),
        (ActionId.BlockBursts, true, [.. Times(4, 63.95f), .. Times(4, 176.93f), .. Times(4, 284.85f)]),
        (ActionId.BlowingBubbles, true, [80.23f]),
        (ActionId.Hydrobomb, true, [89.38f, 97.55f]),
        (ActionId.HydrobombPuddle, true, [.. new[] { 92.68f, 94.69f, 96.70f, 100.85f, 102.85f, 104.85f }.SelectMany(at => Times(4, at))]),
        (ActionId.StrewnBubbles, true, [116.86f, 297.92f]),
        (ActionId.RecedingTwintides, true, [125.55f]),
        (ActionId.FarTide, true, [132.60f]),
        (ActionId.EncroachingTwintides, true, [306.61f]),
        (ActionId.NearTide, true, [313.66f]),
        (ActionId.SphereShatter, false, [.. Times(4, 131.06f), .. Times(4, 134.10f), .. Times(4, 312.12f), .. Times(4, 315.16f)]),
        (ActionId.Roar, true, [146.95f]),
        (ActionId.BubbleNetOverTheSnakes, true, [160.76f]),
        (ActionId.BubbleNetOverTheSnakesHit, true, [160.76f]),
        (ActionId.Updraft, true, [178.97f]),
        (ActionId.UpdraftLifts, true, [178.97f]),
        (ActionId.SnakesOwnBar, true, Times(2, 182.53f)),
        (ActionId.LashingsInTheAir, true, Times(2, 182.53f)),
        (ActionId.LashingsOnTheFloor, true, Times(2, 182.53f)),
        (ActionId.AngrySeas, true, [206.10f]),
        (ActionId.AngrySeasHit, true, [206.10f]),
        (ActionId.OrbLands, false, Times(4, 216.40f)),
        (ActionId.FlukeTyphoon, true, [225.48f]),
        (ActionId.FlukeTyphoonBlows, true, [229.59f]),
        (ActionId.FreeBubbleTakesHold, false, [227.89f]),
        (ActionId.FreeBubbleLifts, false, [228.96f]),
        (ActionId.OrbBursts, true, Times(4, 236.19f)),
        (ActionId.Burst, false, Times(4, 239.53f)),
        (ActionId.BigBurst, false, []),
        (ActionId.BlownBubbleTakesHold, false, []),
    ];

    private static float[] Times(int count, float at) => [.. Enumerable.Repeat(at, count)];

    [Test]
    public void EveryCastComesAtItsTime([Values(0, 1)] int strat)
    {
        var run = Play(null, Random.Shared.Next(), Rolled, strat: strat);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.07f), $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    // What a bar releases comes when it is over.
    [Test]
    public void EveryHitWithABarOfItsOwnComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, at) in new (uint, float[])[]
                     {
                         (ActionId.FirstGale, [.. Times(2, 59.88f), .. Times(2, 280.77f)]), (ActionId.SecondGale, [.. Times(2, 61.85f), .. Times(2, 282.78f)]),
                         (ActionId.BlockBursts, [.. Times(4, 64.93f), .. Times(4, 177.91f), .. Times(4, 285.86f)]), (ActionId.OrbBursts, Times(4, 237.16f)),
                         (ActionId.HydrobombPuddle, [.. new[] { 95.67f, 97.68f, 99.69f, 103.83f, 105.83f, 107.84f }.SelectMany(hit => Times(4, hit))]),
                         (ActionId.RecedingTwintides, [130.50f]), (ActionId.FarTide, [133.60f]), (ActionId.EncroachingTwintides, [311.55f]), (ActionId.NearTide, [314.65f]),
                         (ActionId.LashingsOnTheFloor, Times(2, 185.69f)), (ActionId.LashingsInTheAir, Times(2, 185.73f)),
                         (ActionId.AngrySeasHit, [211.08f]), (ActionId.FlukeTyphoonBlows, [234.58f]),
                     })
                Assert.That(Times(run, "ability", action), Is.EqualTo(at).Within(0.35f), $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.Dropsy, 16.54f, 12f, 4),
        (StatusId.BubbleWeave, 34.95f, 23.97f, 2),
        (StatusId.FoamyFetters, 34.95f, 23.97f, 2),
        (StatusId.HydrofallTarget, 42.00f, 22.97f, 2),
        (StatusId.MagicVulnerabilityUp, 65.05f, 1.96f, 4),
        (StatusId.HydrobulletTarget, 75.40f, 20.99f, 4),
        (StatusId.HydrofallTarget, 78.55f, 23.97f, 2),
        (StatusId.MagicVulnerabilityUp, 96.47f, 1.96f, 4),
        (StatusId.MagicVulnerabilityUp, 102.60f, 1.96f, 4),
        (StatusId.HydrofallTarget, 115.13f, 18.98f, 2),
        (StatusId.MagicVulnerabilityUp, 134.19f, 1.96f, 4),
        (StatusId.HydrobulletTarget, 145.17f, 31.99f, 4),
        (StatusId.BubbleWeave, 166.23f, 13.99f, 2),
        (StatusId.FoamyFetters, 166.23f, 13.99f, 2),
        (StatusId.MagicVulnerabilityUp, 177.24f, 1.96f, 4),
        (StatusId.HydrofallTarget, 201.20f, 10.99f, 2),
        (StatusId.HydrobulletTarget, 204.30f, 13.00f, 4),
        (StatusId.MagicVulnerabilityUp, 212.27f, 1.96f, 4),
        (StatusId.MagicVulnerabilityUp, 217.38f, 1.96f, 4),
        (StatusId.HeldInTheBubble, 227.89f, 2.96f, 1),
        (StatusId.BubbleWeave, 255.85f, 23.97f, 2),
        (StatusId.FoamyFetters, 255.85f, 23.97f, 2),
        (StatusId.HydrobulletTarget, 262.90f, 23.10f, 4),
        (StatusId.MagicVulnerabilityUp, 286.08f, 1.96f, 4),
        (StatusId.HydrofallTarget, 296.19f, 18.98f, 2),
        (StatusId.MagicVulnerabilityUp, 315.25f, 1.96f, 4),
        (StatusId.Dropsy, 327.39f, 12f, 4),
    ];

    [Test]
    public void EveryStatusComesAtItsTimeForAsLong()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var gains = run.Rows.Where(r => r["kind"] == "status_gain" && run.Seats.ContainsKey(r["actor"])).ToList();

        Assert.Multiple(() =>
        {
            foreach (var (status, at, lasts, holders) in Statuses)
            {
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.08f && MathF.Abs(Lasts(r) - lasts) < 0.1f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at} for {lasts}: " + string.Join(", ", gains.Where(r => r["id"] == $"{status}").Select(r => $"{Time(r)} for {Lasts(r)}")));
            }
        });
    }

    // Whoever it hits takes its damage a while after it goes off.
    [Test]
    public void EveryHitOnThePartyIsFeltAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, casts, hits, at) in new (uint, int, int, float[])[]
                     {
                         (ActionId.TidalRoarHit, 1, 4, [16.54f, 327.39f]), (ActionId.BubbleNetHit, 1, 4, [35.08f, 223.96f, 255.98f]),
                         (ActionId.BubbleNetOverTheSnakesHit, 1, 4, [166.36f]), (ActionId.HydrofallStack, 2, 2, [65.55f, 103.10f, 134.69f, 212.77f, 315.75f]),
                         (ActionId.HydrobulletSpread, 4, 1, [97.10f, 177.87f, 218.01f, 286.71f]), (ActionId.AngrySeasHit, 1, 4, [211.78f]), (ActionId.Burst, 4, 1, [240.13f]),
                     })
            {
                Assert.That(run.Rows.Where(r => r["kind"] == "impact" && r["id"] == $"{action}").Select(Time).Order().ToList(),
                    Is.EqualTo(at.SelectMany(felt => Times(casts, felt))).Within(0.1f), $"{Natives.Data.ActionName(action)} {action}");
                Assert.That(run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{action}").Select(r => r["effects"].Split(' ').Count(hit => hit.StartsWith("party:") && hit.Contains("03"))),
                    Has.All.EqualTo(hits), $"whom {Natives.Data.ActionName(action)} {action} hurts");
            }
        });
    }

    // Two in a bubble and two bound, from when the nets take hold until they let go, and the one the free bubble takes.
    [Test]
    public void TheNetsTakeHoldAndLetGo()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            Assert.That(Rows(run, "status_gain", StatusId.BubbleNet, players: true), Is.EqualTo([.. Times(2, 58.92f), .. Times(2, 180.22f), 228.96f, .. Times(2, 279.82f)]).Within(0.07f));
            Assert.That(Rows(run, "status_lose", StatusId.BubbleNet, players: true), Is.EqualTo([.. Times(2, 65.14f), .. Times(2, 186.98f), 237.30f, .. Times(2, 286.04f)]).Within(0.07f));
            Assert.That(Rows(run, "status_lose", StatusId.HeldInTheBubble, players: true), Is.EqualTo(new[] { 229.58f }).Within(0.07f));
            Assert.That(Rows(run, "status_gain", StatusId.Bind, players: true), Is.EqualTo([.. Times(2, 58.92f), .. Times(2, 180.22f), .. Times(2, 279.82f)]).Within(0.07f));
            Assert.That(Rows(run, "status_lose", StatusId.Bind, players: true), Is.EqualTo([.. Times(2, 65.14f), .. Times(2, 186.98f), .. Times(2, 286.04f)]).Within(0.07f));
            Assert.That(Rows(run, "status_gain", StatusId.InABubble, players: false), Is.EqualTo([.. Times(4, 34.95f), .. Times(2, 166.23f), .. Times(2, 223.84f), .. Times(4, 255.85f)]).Within(0.07f));
            Assert.That(Rows(run, "status_lose", StatusId.InABubble, players: false), Is.EqualTo([.. Times(4, 63.86f), .. Times(2, 185.91f), .. Times(2, 236.10f), .. Times(4, 284.76f)]).Within(0.07f));
        });
    }

    private static List<float> Rows(Played run, string kind, ushort status, bool players) =>
        run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{status}" && run.Seats.ContainsKey(r["actor"]) == players).Select(Time).Order().ToList();

    // Whoever a net holds stays where it stands but for the winds, the player through the client's own condition.
    [Test]
    public void ANetHoldsWhoeverIsInIt()
    {
        Dictionary<PartyRole, bool> before = [], held = [], after = [];
        var run = Play(AaiKetudukePart.Pull, Random.Shared.Next(), Rolled, stopAt: 65.4f, probe: p =>
        {
            Look(58.8f, before);
            Look(59f, held);
            Look(65f, held);
            Look(65.2f, after);
            void Look(float at, Dictionary<PartyRole, bool> into)
            {
                if (p.Crossed(at)) foreach (var role in All) into[role] = p.Member(role)!.MovementLocked;
            }
        });
        Assert.Multiple(() =>
        {
            Assert.That((before.Values.Distinct().Single(), held.Values.Distinct().Single(), after.Values.Distinct().Single()), Is.EqualTo((false, true, false)));
            var told = run.Rows.Where(r => r["kind"] == "afflictions").ToList();
            Assert.That(told.Select(r => r["detail"]), Is.EqualTo(new[] { "status=1 control=0", "status=0 control=0" }), "what the client is told of the player");
            Assert.That(told.Select(Time), Is.EqualTo(new[] { 58.92f, 65.14f }).Within(0.07f));
        });
    }

    // The orbs leave a tower between them and three on the other side. Each comes up at its own place and goes with its burst. The west's
    // are 0 to 2 and the east's 3 to 5, either from the north.
    [TestCase(AaiSide.East, "0", "1", "2", "4")]
    [TestCase(AaiSide.West, "1", "3", "4", "5")]
    public void TheArenaShowsTheFourTowers(AaiSide side, params string[] slots)
    {
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.FlukeTyphoon);
        var run = Play(AaiKetudukePart.FlukeTyphoon, Random.Shared.Next(), o => o.Orbs = side, stopAt: 241f - starts);
        var shown = run.Rows.Where(r => r["kind"] == "map_effect" && Time(r) > 1f)
            .Select(r => (Slot: r["id"], At: Time(r) + starts, Flags: Convert.ToUInt32(r["detail"].Split("flags=0x")[1], 16))).ToList();

        Assert.Multiple(() =>
        {
            foreach (var (flags, at) in new[] { (MapEffect.TowerAppears, 223.84f), (MapEffect.TowerGoes, 239.53f) })
            {
                var these = shown.Where(row => row.Flags == flags).ToList();
                Assert.That(these.Select(row => row.Slot).Order(), Is.EqualTo(slots));
                Assert.That(these.Select(row => row.At), Has.All.EqualTo(at).Within(0.07f));
            }
        });
    }

    // Over each quarter a wind blows from, whether it is the first or the second. The client drops a marker sent before it has the actor.
    [Test]
    public void EachWindShowsItsNumber()
    {
        AaiKetudukeState? state = null;
        Dictionary<string, Vector2> stands = [];
        var run = Play(null, Random.Shared.Next(), stopAt: 53f, spawnFrames: (2, 6), probe: p =>
        {
            state ??= State(p);
            foreach (var sign in p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == BNpcBaseId.WindsNumber)) stands[$"{(ulong)sign.GameObjectId:X8}"] = sign.Position.Flat();
        });
        var shown = run.Rows.Where(r => r["kind"] == "ac" && r["id"] == "0x22" && stands.ContainsKey(r["actor"])).ToList();
        List<Vector2> Under(uint number) => shown.Where(r => Convert.ToUInt32(r["p"].Split(',')[0], 16) == number).Select(r => stands[r["actor"]]).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(shown.Select(Time), Has.All.EqualTo(51.80f).Within(0.07f));
            Assert.That(Under(LockonId.FirstWind), Is.EquivalentTo(state!.FirstGale.MiddlesOf(state.FirstGale.FirstWind)));
            Assert.That(Under(LockonId.SecondWind), Is.EquivalentTo(state.FirstGale.MiddlesOf(state.FirstGale.SecondWind)));
        });
    }

    // The four snakes come after his roar. Each bar is on the snake itself, turned to whoever is nearest it, and so is what comes out of a
    // bubble, from a helper where the snake stands.
    [Test]
    public void TheSnakesLashTheWayOfWhoeverIsNearest()
    {
        List<string> wrong = [];
        var run = Play(AaiKetudukePart.Snakes, Random.Shared.Next(), stopAt: 186.2f - AaiKetudukeParts.FightClock(AaiKetudukePart.Snakes), probe: p =>
        {
            if (!p.Crossed(182.55f - AaiKetudukeParts.FightClock(AaiKetudukePart.Snakes))) return;
            foreach (var snake in p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == BNpcBaseId.Snake))
            {
                var nearest = All.Select(role => At(p, role)).MinBy(at => Vector2.Distance(at, snake.Position.Flat())) - snake.Position.Flat();
                if (Vector2.Dot(Vector2.Normalize(nearest), new(MathF.Sin(snake.Rotation), MathF.Cos(snake.Rotation))) < 0.99f) wrong.Add($"{snake.Position.Flat()} faces {snake.Rotation}");
            }
        });
        var lashes = run.Rows.Where(r => r["kind"] == "cast" && r["id"] is var id && new[] { ActionId.SnakesOwnBar, ActionId.LashingsInTheAir, ActionId.LashingsOnTheFloor }.Any(lash => id == $"{lash}")).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(wrong, Is.Empty);
            Assert.That(Times(run, "spawn", BNpcBaseId.Snake).Select(at => at + AaiKetudukeParts.FightClock(AaiKetudukePart.Snakes)), Is.EqualTo(Times(4, 151.15f)).Within(0.07f));
            Assert.That(lashes, Has.Count.EqualTo(6));
            Assert.That(lashes.Select(r => r["target"]), Is.EqualTo(lashes.Select(r => r["actor"])));
        });
    }

    // Sixteen blowers, and eight rows of bubbles: all eight lie there before the first four go off.
    [Test]
    public void TheBubblesOnTheFloorShow()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var shown = run.Rows.Where(r => r["kind"] == "eobj_spawn").Select(r => (r["id"], Time(r))).ToList();

        Assert.That(shown.Where(row => row.Item1 == $"{EObjId.BubbleBlower}").Select(row => row.Item2), Is.EqualTo(Times(16, 84.9f)).Within(0.07f));
        Assert.That(shown.Where(row => row.Item1 == $"{EObjId.StrewnBubbles}").Select(row => row.Item2),
            Is.EqualTo([.. Times(4, 120.36f), .. Times(4, 123.40f), .. Times(4, 301.42f), .. Times(4, 304.46f)]).Within(0.07f));
    }

    // Only while the tank is in his reach.
    [Test]
    public void HeSwingsOnHisBeat()
    {
        var swings = Times(Play(null, Random.Shared.Next(), Rolled), "ability", ActionId.Attack).Where(at => at < 300f);

        Assert.That(swings, Is.EqualTo(new[]
        {
            3.77f, 6.79f, 9.81f, 17.83f, 20.85f, 23.78f, 29.04f, 36.19f, 43.24f, 46.26f, 52.31f, 55.33f, 66.53f, 69.57f, 80.14f, 87.37f,
            102.98f, 105.99f, 109.03f, 116.05f, 121.34f, 124.38f, 135.67f, 138.70f, 145.75f, 151.80f, 157.06f, 160.09f, 167.24f, 170.28f, 189.04f, 192.07f, 195.10f,
            202.15f, 205.17f, 212.40f, 224.77f, 230.82f, 233.84f, 236.86f, 242.92f, 248.19f, 255.37f, 262.41f, 265.43f, 271.45f, 289.47f, 296.50f,
        }).Within(0.07f), string.Join(", ", swings));
    }

    // With the tank out in the east he waits for the pull to reach him, runs after it, and glides from there to the middle, facing the way
    // he goes, and only then turns back. Nothing puts him anywhere at once.
    [Test]
    public void HeRunsAndGlidesAndNeverSnaps()
    {
        List<(float At, Vector2 Spot, float Rotation)> stood = [];
        Play(null, Random.Shared.Next(), Rolled, MainTank, [new Takeover(4f, new(14f, 6f))], 24f, p =>
        {
            if (State(p).Ketuduke is { } him && p.Time > 0.1f) stood.Add((p.Time, him.Position.Flat(), him.Rotation));
        });

        Assert.Multiple(() =>
        {
            Assert.That(stood.Where(one => one.At < 1.08f).Select(one => Vector2.Distance(one.Spot, new(0f, -10f))), Has.All.LessThan(0.01f));
            Assert.That(Vector2.Distance(Stood(1.4f), new(0f, -10f)), Is.EqualTo(2.4f).Within(0.3f));
            Assert.That(stood.Zip(stood.Skip(1), (one, next) => Vector2.Distance(one.Spot, next.Spot)).Max(), Is.LessThan(0.15f), "the furthest he goes in a frame");

            var from = Stood(21.6f);
            Assert.That(from.Length(), Is.GreaterThan(3f));
            Assert.That(Vector2.Distance(Stood(22f), from), Is.LessThan(0.01f));
            Assert.That(Vector2.Distance(Stood(22.5f), from / 2f), Is.LessThan(0.5f));
            Assert.That(Stood(23f).Length(), Is.LessThan(0.01f));
            Assert.That(Faces(22.5f, -from), Is.LessThan(0.02f), "the way he goes");
            Assert.That(Faces(23.1f, new Vector2(14f, 6f)), Is.LessThan(0.02f), "back at the tank");
        });

        (float At, Vector2 Spot, float Rotation) Then(float at) => stood.First(one => one.At >= at);
        Vector2 Stood(float at) => Then(at).Spot;
        float Faces(float at, Vector2 way) => Vector2.Distance(new(MathF.Sin(Then(at).Rotation), MathF.Cos(Then(at).Rotation)), Vector2.Normalize(way));
    }

    private static readonly AaiKetudukePart[] LaterParts = [.. AaiKetudukeParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AaiKetudukePart part)
    {
        var starts = AaiKetudukeParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f),
                    $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    // A second in and six in, a later start stands as the whole fight does then.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AaiKetudukePart part, [Values(1f, 6f)] float after)
    {
        var seed = Random.Shared.Next();
        var at = AaiKetudukeParts.FightClock(part) + after;
        Stood? whole = null, later = null;
        Play(null, seed, Rolled, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, Rolled, stopAt: after + 0.1f, probe: p => { if (p.Crossed(after)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(later!.Ketuduke, whole!.Ketuduke), Is.LessThan(0.5f), $"him at {later.Ketuduke} for {whole.Ketuduke}");
            Assert.That(later.Target, Is.EqualTo(whole.Target));
            if (after > 2f)
                foreach (var role in All)
                    Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
            Assert.That(later.Up, Is.EqualTo(whole.Up));
        });
    }

    private const ushort Surecast = 160, ArmsLength = 1209;

    private sealed record Stood(Vector2 Ketuduke, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses, List<string> Up);

    // The knockback immunity is the party's own.
    private static Stood Look(ScenarioProbe p)
    {
        var him = State(p).Ketuduke!;
        return new Stood(him.Position.Flat(), (him.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => At(p, role)),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Where(s => s.StatusId is not (Surecast or ArmsLength)).Select(s => $"{role} {s.StatusId}")).Order().ToList(),
            p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId != BNpcBaseId.Helper && enemy != him).Select(enemy => $"{enemy.BNpcBaseId} at {enemy.Position:F1}").Order().ToList());
    }

    internal static AaiKetudukeState State(ScenarioProbe p) => ((AaiKetudukeScenario)p.Game.ActiveScenario!).LastState!;

    internal static Vector2 At(ScenarioProbe p, PartyRole role) => p.Member(role)!.Position.Flat();

    // ---- what each mechanic does with a clean run, whatever is rolled

    // Whoever is in a bubble goes twenty yalms with each wind that blows where it stands, and so do the crystals; nobody else moves.
    [Test]
    public void TheWindsCarryWhateverIsInABubble([Values] AaiWinds winds, [Values(0, 1, 2, 3)] int layout)
    {
        Dictionary<PartyRole, Vector2> stood = [], landed = [];
        List<Vector2> crystals = [], blown = [];
        AaiKetudukeState? state = null;
        Play(AaiKetudukePart.Pull, Random.Shared.Next(), o => (o.FirstWinds, o.FirstLayout) = (winds, layout), stopAt: 64.6f, probe: p =>
        {
            state = State(p);
            if (p.Crossed(59.2f)) (stood, crystals) = (All.ToDictionary(role => role, role => At(p, role)), Crystals(p));
            if (p.Crossed(64.4f)) (landed, blown) = (All.ToDictionary(role => role, role => At(p, role)), Crystals(p));
        });

        Assert.Multiple(() =>
        {
            foreach (var role in All)
            {
                var isBubbled = role is MainTank or RegenHealer == (state!.FirstGale.Bubbled == AaiPair.Supports);
                Assert.That(Vector2.Distance(landed[role], isBubbled ? Blown(stood[role]) : stood[role]), Is.LessThan(0.2f), $"{role} from {stood[role]} to {landed[role]}");
            }
            Assert.That(crystals, Has.Count.EqualTo(4));
            Assert.That(crystals.Select(Blown).Zip(blown, Vector2.Distance), Has.All.LessThan(0.2f), $"{string.Join(", ", crystals)} to {string.Join(", ", blown)}");
        });

        Vector2 Blown(Vector2 spot)
        {
            var inTheNorthEastOrTheSouthWest = spot.X > 0f != spot.Y > 0f;
            if (inTheNorthEastOrTheSouthWest == (winds == AaiWinds.FirstNorthEastAndSouthWest)) spot.X += spot.X > 0f ? -20f : 20f;
            return spot with { Y = spot.Y + (spot.Y > 0f ? -20f : 20f) };
        }

        static List<Vector2> Crystals(ScenarioProbe p) =>
            p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == BNpcBaseId.Block).Select(enemy => enemy.Position.Flat()).ToList();
    }

    // The orbs in bubbles and whoever the free one took go over the room, and each tower has one player in it.
    [Test]
    public void TheTyphoonCarriesTwoOrbsAndARider([Values] AaiSide side, [Values] bool mirrored)
    {
        List<Vector2> orbs = [], blown = [];
        Dictionary<PartyRole, Vector2> stood = [], landed = [], soaks = [];
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.FlukeTyphoon);
        Play(AaiKetudukePart.FlukeTyphoon, Random.Shared.Next(), o => (o.Orbs, o.OrbsMirrored) = (side, mirrored), stopAt: 240f - starts, probe: p =>
        {
            if (p.Crossed(234f - starts)) (stood, orbs) = (All.ToDictionary(role => role, role => At(p, role)), Orbs(p));
            if (p.Crossed(236.9f - starts)) (landed, blown) = (All.ToDictionary(role => role, role => At(p, role)), Orbs(p));
            if (p.Crossed(239.5f - starts)) soaks = All.ToDictionary(role => role, role => At(p, role));
        });

        var way = side == AaiSide.East ? -20f : 20f;
        var rider = side == AaiSide.East ? PhysRangedDps : RegenHealer;
        Assert.Multiple(() =>
        {
            Assert.That(orbs.Select(orb => orb + new Vector2(MathF.Abs(orb.X) < 12f ? way : 0f, 0f)).Zip(blown, Vector2.Distance), Has.All.LessThan(0.2f), $"{string.Join(", ", orbs)} to {string.Join(", ", blown)}");
            Assert.That(orbs, Has.Count.EqualTo(4));
            Assert.That(Vector2.Distance(landed[rider], stood[rider] + new Vector2(way, 0f)), Is.LessThan(0.2f));
            Assert.That(All.Where(role => role != rider).Select(role => Vector2.Distance(landed[role], stood[role])), Has.All.LessThan(0.5f));
            foreach (var tower in new Vector2[] { new(14f, 0f), new(-14f, 0f), new(way / 2f, 15f), new(way / 2f, -15f) })
                Assert.That(soaks.Values.Count(at => Vector2.Distance(at, tower) < 4f), Is.EqualTo(1), $"in the tower at {tower}");
        });

        static List<Vector2> Orbs(ScenarioProbe p) =>
            p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == BNpcBaseId.Orb).Select(enemy => enemy.Position.Flat()).ToList();
    }

    // ---- what each mechanic punishes, one mistake at a time

    private static NegativeRun<AaiKetudukeScenario> Fight(PartyRole player, AaiKetudukePart part, Action<AaiKetudukeStateOverrides>? tweak = null)
        => Negative<AaiKetudukeScenario>(player).Overrides<AaiKetudukeStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static NegativeRun<AaiKetudukeScenario> InsideThePart(PartyRole player, AaiKetudukePart part, float at, Vector2 to, Action<AaiKetudukeStateOverrides>? tweak = null)
        => Fight(player, part, tweak).TeleportAt(at - AaiKetudukeParts.FightClock(part), to);

    // Beside whoever it is, from `at` on.
    private static NegativeRun<AaiKetudukeScenario> Beside(PartyRole other, PartyRole player, AaiKetudukePart part, float at)
    {
        var starts = AaiKetudukeParts.FightClock(part);
        return Fight(player, part).FreezeAt(at - 0.1f - starts).At(at - starts, p => Stand(p, player, At(p, other)));
    }

    private static void Stand(ScenarioProbe p, PartyRole role, Vector2 at) => p.Member(role)!.SetPosition(new Placement(at.OnTheFloor(), 0f));

    [Test]
    public void AStackTakenAloneKills()
        => InsideThePart(RegenHealer, AaiKetudukePart.FirstTwintides, 134.15f, new(-19f, 19f)).ShouldKill(ActionId.HydrofallStack, MeleeDpsA);

    [Test]
    public void BothStacksOnOnePlayerKill()
        => Beside(MeleeDpsA, PhysRangedDps, AaiKetudukePart.AngrySeas, 212.2f).ShouldKill(ActionId.HydrofallStack, RegenHealer, MeleeDpsA, PhysRangedDps);

    [Test]
    public void TwoSpreadsOnOnePlayerKill()
        => Beside(MainTank, RegenHealer, AaiKetudukePart.AngrySeas, 217.3f).ShouldKill(ActionId.HydrobulletSpread, MainTank, RegenHealer);

    [Test]
    public void AngrySeasKillDownTheMiddle()
        => InsideThePart(PhysRangedDps, AaiKetudukePart.AngrySeas, 210.5f, new(4f, 6f)).ShouldKill(ActionId.AngrySeasHit, PhysRangedDps);

    // Its line runs forward from where it is cast, so it starts beyond the wall.
    [Test]
    public void AngrySeasRunFromTheNorthWall()
    {
        var run = Play(AaiKetudukePart.AngrySeas, Random.Shared.Next());
        var cast = run.Rows.Single(r => r["kind"] == "cast" && r["id"] == $"{ActionId.AngrySeasHit}");
        float Number(string column) => float.Parse(cast[column], CultureInfo.InvariantCulture);
        Assert.That((Number("x"), Number("z"), Number("rot")), Is.EqualTo((0f, -23f, 0f)));
    }

    [Test]
    public void AngrySeasThrowTwelveYalms([Values(-6f, 6f)] float x, [Values(-12f, 12f)] float z)
    {
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.AngrySeas);
        var landed = Vector2.Zero;
        Play(AaiKetudukePart.AngrySeas, Random.Shared.Next(), Rolled, MeleeDpsA, [new Takeover(207f - starts, new(x, z))], 212.2f - starts,
            probe: p => { if (p.Crossed(212.15f - starts)) landed = At(p, MeleeDpsA); });

        Assert.That(Vector2.Distance(landed, new(x * 3f, z)), Is.LessThan(0.2f), $"{landed}");
    }

    // On the floor under a snake on the floor, and the other way about. The ranged is in a bubble, at the east snake; the melee bound.
    [Test]
    public void ASnakeOnTheFloorKillsWhoeverIsNotInABubble()
        => Taking(MeleeDpsA, AaiCardinal.East).ShouldKill(ActionId.LashingsOnTheFloor, MeleeDpsA);

    [Test]
    public void ASnakeInABubbleKillsWhoeverIsInOneToo()
        => Taking(PhysRangedDps, AaiCardinal.North).ShouldKill(ActionId.LashingsInTheAir, PhysRangedDps);

    private static NegativeRun<AaiKetudukeScenario> Taking(PartyRole player, AaiCardinal snake)
        => InsideThePart(player, AaiKetudukePart.Snakes, 180f, AaiSnakes.Way(snake) * 10.5f);

    [Test]
    public void ATowerLeftEmptyWipesTheParty()
        => InsideThePart(MainTank, AaiKetudukePart.FlukeTyphoon, 238.5f, new(5f, 5f)).ShouldKill(ActionId.BigBurst, All);

    // It goes off three seconds before the tower does.
    [Test]
    public void AnOrbLeavesWhatATowerKillsOn()
        => InsideThePart(MainTank, AaiKetudukePart.FlukeTyphoon, 236.3f, new(14f, 0f)).ShouldKill(ActionId.Burst, MainTank);

    // Off its walk and into the way of one, it goes with the bubble and past the wall.
    [Test]
    public void ABlownBubbleCarriesWhoeverItTouchesIntoTheWall()
    {
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.BlowingBubbles);
        var ended = Vector2.Zero;
        var run = Play(AaiKetudukePart.BlowingBubbles, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(93f - starts, new(0f, 7.5f))], 104f - starts,
            probe: p => { if (p.Crossed(103.9f - starts)) ended = At(p, PhysRangedDps); }, passes: false);
        Assert.That(run.Failures, Does.Contain("Ranged: Blowing Bubbles; a bubble carried them off"));
        Assert.That(MathF.Max(MathF.Abs(ended.X), MathF.Abs(ended.Y)), Is.GreaterThan(19f), $"{ended}");
    }

    // God mode keeps up whoever it carried, who can walk again once it is over.
    [Test]
    public void WhoeverABlownBubbleCarriedIsLetGoAtTheWall()
    {
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.BlowingBubbles);
        List<float> held = [];
        bool? heldAtTheEnd = null;
        var run = Play(AaiKetudukePart.BlowingBubbles, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(93f - starts, new(0f, 7.5f))], 112.1f - starts,
            probe: p =>
            {
                if (p.Member(PhysRangedDps)!.MovementLocked) held.Add(p.Time);
                if (p.Crossed(112f - starts)) heldAtTheEnd = p.Member(PhysRangedDps)!.MovementLocked;
            }, passes: false);

        Assert.Multiple(() =>
        {
            Assert.That(held, Is.Not.Empty);
            Assert.That(heldAtTheEnd, Is.False);
            Assert.That(Rows(run, "status_lose", StatusId.BubbleNet, players: true), Is.EqualTo(new[] { held[^1] }).Within(0.05f));
        });
    }

    // The free bubble goes with the nets when nobody steps into it.
    [Test]
    public void AFreeBubbleNobodyTookGoes()
    {
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.FlukeTyphoon);
        var stands = new Dictionary<float, bool>();
        Play(AaiKetudukePart.FlukeTyphoon, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(224f - starts, new(5f, 1f))], 239.1f - starts, probe: p =>
        {
            foreach (var at in new[] { 230f, 237f, 239f })
                if (p.Crossed(at - starts)) stands[at] = p.World.Children.OfType<SimEnemy>().Any(enemy => enemy.BNpcBaseId == BNpcBaseId.FreeBubble);
        }, passes: false);
        Assert.That(stands, Is.EqualTo(new Dictionary<float, bool> { [230f] = true, [237f] = true, [239f] = false }));
    }

    // The spread has just left its vulnerability on everyone.
    [Test]
    public void ACrystalAmongTheSnakesKills()
        => InsideThePart(PhysRangedDps, AaiKetudukePart.Snakes, 177.35f, new(17f, 5f)).ShouldKill(ActionId.BlockBursts, PhysRangedDps);

    // Who stands where the hit comes takes a Damage Down and nobody else does.
    private static readonly TestCaseData[] LivedThrough =
    [
        Lived("an orb", MainTank, AaiKetudukePart.FlukeTyphoon, 236.5f, new(16f, 6f), 238f, AaiKetudukeActions.OrbBursts),
        Lived("a row of bubbles", MainTank, AaiKetudukePart.FirstTwintides, 130.9f, new(5f, 15.5f), 131.9f, AaiKetudukeActions.SphereShatter),
        Lived("the near tide", MainTank, AaiKetudukePart.FirstTwintides, 129.9f, new(2.2f, -13f), 131.8f, AaiKetudukeActions.RecedingTwintides),
        Lived("the far tide after it", MainTank, AaiKetudukePart.FirstTwintides, 132.9f, new(-2.2f, -9.5f), 134.5f, AaiKetudukeActions.FarTide),
        Lived("the far tide", MainTank, AaiKetudukePart.FirstTwintides, 129.9f, new(2.2f, -9.5f), 131.4f, AaiKetudukeActions.EncroachingTwintides, AaiTides.InThenOut),
        Lived("the near tide after it", MainTank, AaiKetudukePart.FirstTwintides, 132.9f, new(-2.2f, -13f), 134.9f, AaiKetudukeActions.NearTide, AaiTides.InThenOut),
    ];

    private static TestCaseData Lived(string name, PartyRole player, AaiKetudukePart part, float at, Vector2 to, float until, EnemyAction action, AaiTides tides = AaiTides.OutThenIn)
        => new TestCaseData(player, part, at, to, until, action, tides).SetArgDisplayNames(name);

    [TestCaseSource(nameof(LivedThrough))]
    public void AMistakeLivedThroughLeavesADamageDown(PartyRole player, AaiKetudukePart part, float at, Vector2 to, float until, EnemyAction action, AaiTides tides)
        => TakesADamageDown(Broken(player, part, at, to, until, o => o.FirstTides = tides), player, action);

    // A bound player in the row a crystal ends up in.
    [Test]
    public void ACrystalTheWindsMovedLeavesADamageDown()
        => TakesADamageDown(Broken(MeleeDpsA, AaiKetudukePart.Pull, 58f, new(5f, 15f), 65.8f), MeleeDpsA, AaiKetudukeActions.BlockBursts);

    [Test]
    public void StandingStillLeavesADamageDownFromHydrobomb()
    {
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.BlowingBubbles);
        var run = Play(AaiKetudukePart.BlowingBubbles, Random.Shared.Next(), Rolled, MainTank, [new Takeover(92.5f - starts, null)], 96.4f - starts, passes: false);
        TakesADamageDown(run, MainTank, AaiKetudukeActions.HydrobombPuddle);
    }

    private static void TakesADamageDown(Played run, PartyRole player, EnemyAction action)
    {
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { player }), "who takes a Damage Down");
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AaiKetudukeActions.DamageDownLasts).Within(0.1f));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"{SettingsGrid.RoleLabel(player, PartySeats.Light)}: {action.DeathExplanation}" }));
    }

    // ---- helpers

    private static Played Broken(PartyRole player, AaiKetudukePart part, float at, Vector2 to, float until, Action<AaiKetudukeStateOverrides>? tweak = null)
    {
        var starts = AaiKetudukeParts.FightClock(part);
        return Play(part, Random.Shared.Next(), Rolled + tweak, player, [new Takeover(at - starts, to)], until - starts, passes: false);
    }

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures);

    internal static Played Play(AaiKetudukePart? part, int seed, Action<AaiKetudukeStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true, int strat = 0,
        (int Min, int Max) spawnFrames = default)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AaiKetudukeScenario), strat, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            SpawnFrames = spawnFrames,
            GodMode = !passes,
            Overrides = overrides =>
            {
                var o = (AaiKetudukeStateOverrides)overrides;
                set?.Invoke(o);
                o.StartFrom = part;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                foreach (var role in All)
                    if (p.Member(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
            },
        });
        if (passes) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Failure, Is.Null, run.ToString);
        return new Played(timeline!.Rows, seats, [.. run.MechanicFailures.Select(failure => failure.Reason)]);
    }

    internal static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    internal static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
