using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai.Ketuduke;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Aai.Ketuduke.AaiKetudukeConstants;

namespace AnoMech.Tests;

public class AaiKetudukeStateTests
{
    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    // Seats as a host's or a headless run's picks go, unless a test plays solo.
    [SetUp]
    public void SeatTheParty()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = true;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    private static T InARun<T>(PartyRole player, Func<SimParty, T> read)
    {
        T result = default!;
        var run = ScenarioRun.Execute(typeof(AaiKetudukeScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => result = read(p.World.Party),
        });
        Assert.That(run.Passed, run.ToString);
        return result;
    }

    private static List<AaiKetudukeState> Roll(int count, AaiKetudukeStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
        => InARun(player, party =>
        {
            PerRole.ForceSeats = !solo;
            var rolled = Enumerable.Range(0, count).Select(seed => new AaiKetudukeState(new Rng(seed), party, overrides ?? new AaiKetudukeStateOverrides())).ToList();
            PerRole.ForceSeats = true;
            return rolled;
        });

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(600);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.LastGale.Bubbled, Is.Not.EqualTo(state.FirstGale.Bubbled));
                Assert.That(state.LastGale.Hydro, Is.Not.EqualTo(state.FirstGale.Hydro));
                Assert.That(state.LastTides, Is.Not.EqualTo(state.FirstTides));
                Assert.That((state.Snakes.Bubbled.Count, state.Snakes.Bubbled.Distinct().Count()), Is.EqualTo((2, 2)));
                Assert.That(state.SnakeNets.Values.Order(), Is.EqualTo(new[] { AaiNet.Bubble, AaiNet.Bubble, AaiNet.Bind, AaiNet.Bind }));
            }
            Assert.That(rolled.Select(s => string.Join(" ", s.FirstGale.Blocks)).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => string.Join(" ", s.LastGale.Blocks)).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => string.Join(" ", s.Snakes.Bubbled)).Distinct().Count(), Is.EqualTo(6));
            Assert.That(rolled.Select(s => s.Snakes.Crystals).Distinct().Count(), Is.EqualTo(3));
            Assert.That(rolled.Select(s => s.FirstRows).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => s.LastRows).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => s.Orbs).Distinct().Count(), Is.EqualTo(4));
        });
    }

    // Once the winds have moved them, the crystals leave each half two tiles, one in either wind's quarters.
    [Test]
    public void EveryGaleLeavesATileOfEachWindInEitherHalf([Values] AaiWinds winds, [Values(0, 1, 2, 3)] int layout)
    {
        var gale = new AaiGale(winds, layout, AaiPair.Supports, AaiHydro.Stacks);
        var clear = Middles().Where(spot => gale.Blocks.All(block =>
        {
            var at = block.Spot;
            if (at.X * at.Y < 0f == (winds == AaiWinds.FirstNorthEastAndSouthWest)) at.X -= 20f * MathF.Sign(at.X);
            at.Y -= 20f * MathF.Sign(at.Y);
            return MathF.Abs(block.LiesNorthToSouth ? spot.X - at.X : spot.Y - at.Y) >= 5f;
        })).ToList();

        Assert.That(clear.Select(spot => (spot.Y > 0f, spot.X * spot.Y < 0f)).Order(), Is.EqualTo(new[] { (false, false), (false, true), (true, false), (true, true) }));
        Assert.That(gale.SafeTiles, Is.EquivalentTo(clear));
    }

    // Those that lie from north to south face south and the others west, but for one alone.
    [Test]
    public void OneCrystalLyingAcrossFacesEast()
    {
        var blocks = new[] { AaiWinds.FirstNorthEastAndSouthWest, AaiWinds.FirstNorthWestAndSouthEast }
            .SelectMany(winds => Enumerable.Range(0, 4).SelectMany(layout => new AaiGale(winds, layout, AaiPair.Supports, AaiHydro.Stacks).Blocks))
            .Concat(new[] { AaiSnakeCrystals.LeaveEastAndWest, AaiSnakeCrystals.LeaveTheCorners }.SelectMany(crystals => new AaiSnakes(crystals, []).Blocks)).ToList();
        bool Faces(AaiBlock block, float way) => MathF.Cos(block.Placement.Rotation - way) > 0.999f;

        Assert.Multiple(() =>
        {
            Assert.That(blocks.Where(block => block.LiesNorthToSouth), Has.All.Matches<AaiBlock>(block => Faces(block, Geometry.South)));
            Assert.That(blocks.Where(block => !block.LiesNorthToSouth && !Faces(block, Geometry.West)).Select(block => (block.Spot, Faces(block, Geometry.East))), Is.EqualTo(new[] { (new Vector2(-5f, 15f), true) }));
        });
    }

    private static IEnumerable<Vector2> Middles() => new[] { -15f, -5f, 5f, 15f }.SelectMany(x => new[] { -15f, -5f, 5f, 15f }.Select(z => new Vector2(x, z)));

    // Four crystals a line each leave four tiles among the snakes, two by two across from each other.
    [Test]
    public void TheCrystalsAmongTheSnakesLeaveWhatTheyAreNamedFor([Values] AaiSnakeCrystals crystals)
    {
        var blocks = new AaiSnakes(crystals, []).Blocks;
        var clear = Middles().Where(spot => blocks.All(block => MathF.Abs(block.LiesNorthToSouth ? spot.X - block.Spot.X : spot.Y - block.Spot.Y) >= 5f)).ToList();
        Assert.That(clear, Is.EquivalentTo(Middles().Where(spot => crystals switch
        {
            AaiSnakeCrystals.LeaveEastAndWest => MathF.Abs(spot.X) > 10f && MathF.Abs(spot.Y) < 10f,
            AaiSnakeCrystals.LeaveTheCorners => MathF.Abs(spot.X) > 10f && MathF.Abs(spot.Y) > 10f,
            _ => MathF.Abs(spot.X) < 10f && MathF.Abs(spot.Y) > 10f,
        })));
    }

    // The eight rows of bubbles cover the room once, four of them two quarters across from each other's halves.
    [Test]
    public void TheTwoFoursOfRowsCoverTheRoomOnce([Values] AaiRowWalls walls, [Values] bool theOthersFirst)
    {
        var rows = new AaiStrewnBubbles(walls, theOthersFirst);
        foreach (var spot in Middles())
        {
            var first = rows.First.Count(row => AaiStrewnBubbles.GoesOffOver(row, spot));
            var second = rows.Second.Count(row => AaiStrewnBubbles.GoesOffOver(row, spot));
            Assert.That((first, second), Is.AnyOf((0, 1), (1, 0)), $"{spot}");
        }
    }

    // The two patterns of bubbles mirror each other, and in each the four sides are the same.
    [Test]
    public void TheBubblesComeAlikeFromEveryWall([Values] AaiBlowers blowers)
    {
        var rows = AaiBlownBubbles.Rows(blowers).Select(row => row.From).ToHashSet();
        Assert.That(rows, Has.Count.EqualTo(16));
        Assert.That(rows.Select(from => new Vector2(-from.Y, from.X)), Is.EquivalentTo(rows), "a quarter of a turn on");
        Assert.That(AaiBlownBubbles.Rows(blowers == AaiBlowers.Clockwise ? AaiBlowers.CounterClockwise : AaiBlowers.Clockwise).Select(row => row.From with { X = -row.From.X }), Is.EquivalentTo(rows));
    }

    [Test]
    public void EveryDealIsAsLikelyAnyones()
    {
        var rolled = Roll(6000);
        Even(rolled.Select(s => string.Join(" ", s.SnakeNets.OrderBy(one => one.Key).Select(one => one.Value))), 6);
        Even(rolled.Select(s => string.Join(" ", s.Snakes.Bubbled)), 6);
        Even(rolled.Select(s => $"{s.FirstGale.Winds} {s.FirstGale.Blocks[0]} {s.FirstGale.Blocks[1]}"), 8);
        Even(rolled.Select(s => $"{s.FirstGale.Bubbled} {s.FirstGale.Hydro}"), 4);
        Even(rolled.Select(s => $"{s.BlowingBubblesFirst} {s.Blowers}"), 4);
        Even(rolled.Select(s => $"{s.FirstTides} {s.AngrySeasFirst}"), 4);
        Even(rolled.Select(s => $"{s.Orbs}"), 4);

        void Even(IEnumerable<string> deals, int ways)
        {
            var counted = deals.CountBy(deal => deal).ToList();
            Assert.That(counted, Has.Count.EqualTo(ways));
            Assert.That(counted.Select(deal => deal.Value), Has.All.EqualTo(rolled.Count / ways).Within(30).Percent);
        }
    }

    // One pick leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        var overrides = new AaiKetudukeStateOverrides
        {
            FirstHydro = AaiHydro.Spreads, Blowers = AaiBlowers.CounterClockwise, FirstTides = AaiTides.InThenOut,
            SnakeCrystals = AaiSnakeCrystals.LeaveNorthAndSouth, Orbs = AaiSide.West,
        };
        overrides.SnakeNets[RegenHealer] = AaiNet.Bubble;

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That((picked.FirstGale.Hydro, picked.LastGale.Hydro, picked.Blowers, picked.FirstTides),
                Is.EqualTo((AaiHydro.Spreads, AaiHydro.Stacks, AaiBlowers.CounterClockwise, AaiTides.InThenOut)));
            Assert.That((picked.Snakes.Crystals, picked.Orbs.Side, picked.SnakeNets[RegenHealer]), Is.EqualTo((AaiSnakeCrystals.LeaveNorthAndSouth, AaiSide.West, AaiNet.Bubble)));

            Assert.That((picked.FirstGale.Bubbled, picked.FirstGale.Winds), Is.EqualTo((free.FirstGale.Bubbled, free.FirstGale.Winds)));
            Assert.That(picked.FirstGale.Blocks, Is.EqualTo(free.FirstGale.Blocks));
            Assert.That(picked.LastGale.Blocks, Is.EqualTo(free.LastGale.Blocks));
            Assert.That((picked.BlowingBubblesFirst, picked.FirstRows, picked.AngrySeasFirst), Is.EqualTo((free.BlowingBubblesFirst, free.FirstRows, free.AngrySeasFirst)));
            Assert.That(picked.Snakes.Bubbled, Is.EqualTo(free.Snakes.Bubbled));
            Assert.That((picked.Orbs.Mirrored, picked.LastRows), Is.EqualTo((free.Orbs.Mirrored, free.LastRows)));
        }
    }

    // The last tides go the other way round from the first, picked or rolled, unless they are picked themselves.
    [Test]
    public void TheLastTidesAreTheOtherOfTheFirstUnlessPicked([Values] AaiTides first, [Values] AaiTides last)
    {
        Assert.That(Roll(20, new AaiKetudukeStateOverrides { FirstTides = first }).Select(state => (state.FirstTides, state.LastTides)),
            Has.All.EqualTo((first, first == AaiTides.OutThenIn ? AaiTides.InThenOut : AaiTides.OutThenIn)));
        Assert.That(Roll(20, new AaiKetudukeStateOverrides { FirstTides = first, LastTides = last }).Select(state => (state.FirstTides, state.LastTides)), Has.All.EqualTo((first, last)));
        Assert.That(Roll(60, new AaiKetudukeStateOverrides { LastTides = last }).Select(state => (state.FirstTides, state.LastTides)).Distinct().Count(), Is.EqualTo(2));
    }

    [Test]
    public void ASoloPlayersPickReachesItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiNet net)
    {
        var overrides = new AaiKetudukeStateOverrides();
        overrides.SnakeNets.Mine = net;
        Assert.That(Roll(10, overrides, seat, solo: true).Select(state => state.SnakeNets[seat]), Has.All.EqualTo(net));
    }

    // The run still rolls what the fight can do.
    [Test]
    public void ThreeOfOneNetAreReported([Values] AaiNet net)
    {
        var overrides = new AaiKetudukeStateOverrides();
        overrides.SnakeNets[MainTank] = overrides.SnakeNets[RegenHealer] = overrides.SnakeNets[MeleeDpsA] = net;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
        overrides.SnakeNets[MainTank] = null;
        Assert.That(overrides.Validate().Problems, Is.Empty);
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AaiKetudukeStateOverrides
        {
            StartFrom = AaiKetudukePart.Snakes, FirstBubbled = AaiPair.Dps, FirstHydro = AaiHydro.Spreads, BlowingBubblesFirst = AaiHydro.Spreads, Blowers = AaiBlowers.CounterClockwise,
            FirstTides = AaiTides.InThenOut, SnakeCrystals = AaiSnakeCrystals.LeaveTheCorners, AngrySeasFirst = AaiHydro.Spreads, Orbs = AaiSide.East, LastTides = AaiTides.InThenOut,
        };
        overrides.SnakeNets[RegenHealer] = AaiNet.Bind;
        overrides.SnakeNets.Mine = AaiNet.Bind;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AaiKetudukeStateOverrides>(json)!), Is.EqualTo(json));
    }
}
