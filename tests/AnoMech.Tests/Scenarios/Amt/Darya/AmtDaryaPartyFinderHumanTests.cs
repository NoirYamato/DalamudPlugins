using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Amt.Darya;

namespace AnoMech.Tests;

// The party finder strat beside a human in the player's seat through the whole fight (AmtDaryaHuman has how it plays), on its own
// spots and on those of parties that lay the fight out another way. A run fails on a Damage Down as it does on a death.
public class AmtDaryaPartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly float[] Lates = [0f, 0.25f, 0.5f];
    private static readonly AmtDaryaTile[] Tiles = [new(-1, -2), new(1, -2), new(2, -1), new(2, 1), new(1, 2), new(-1, 2), new(-2, 1), new(-2, -1)];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Lates))] float late, [Values] bool isContrary)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var play = new AmtDaryaHumanPlay(seat, pace, late, k % 2, 60f * k + 30f);
            if (isContrary) play = play with { Quarter = (AmtDaryaCorner)(k % 4), MarchesTheOtherWay = true, Tile = Tiles[(3 * k + (int)seat) % 8], EndsInTheEast = k % 2 == 0 };
            var seed = 101 * k + 17 + (int)seat;
            runs.Add($"seed {seed}, {play}", AmtDaryaHuman.Play(play, seed), []);
        }
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanInAnyQuarterLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaCorner quarter, [Values] AmtDaryaWaveKind first)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtDaryaHumanPlay(seat, (AssHumanPace)(k % 2), late, k / 2 % 2, 60f * k, Quarter: quarter), 211 * k + (int)seat, AmtDaryaPart.Pull, o => o.FirstWave = first);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanOnAnyMarchToTheCornersLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaFreeCorners free, [Values] bool theOtherWay)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var arrow in Enum.GetValues<AmtDaryaArrow>())
        foreach (var mark in Enum.GetValues<AmtDaryaMark>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtDaryaHumanPlay(seat, (AssHumanPace)(k % 2), Lates[k % 3], k / 3 % 2, 75f * k, MarchesTheOtherWay: theOtherWay), 307 * k + (int)seat, AmtDaryaPart.AlluringOrder,
                o => (o.FreeCorners, o.FirstArrow[seat], o.FirstMark[seat]) = (free, arrow, mark));
        runs.AssertNoneLostBut();
    }

    // Behind the middle, where its way takes it under or past her.
    [Test]
    public void AHumanMarchingFromBehindTheMiddleLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(AmtDaryaPart.AlluringOrder, AmtDaryaPart.SunkenTreasure)] AmtDaryaPart part,
        [Values] AmtDaryaMark mark, [Values] bool theOtherWay)
    {
        var runs = new TeaP1HumanRuns();
        var isTheFirst = part == AmtDaryaPart.AlluringOrder;
        foreach (var where in Enumerable.Range(0, isTheFirst ? 6 : 4))
        foreach (var arrow in Enum.GetValues<AmtDaryaArrow>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtDaryaHumanPlay(seat, (AssHumanPace)(k % 2), Lates[k % 3], MarchesTheOtherWay: theOtherWay, Behind: (k % 3 + 1) * (isTheFirst ? 0.8f : 1.2f)), 809 * k + where + (int)seat, part, o =>
            {
                if (isTheFirst) (o.FreeCorners, o.FirstArrow[seat], o.FirstMark[seat]) = ((AmtDaryaFreeCorners)where, arrow, mark);
                else (o.CrackedBubble, o.SecondArrow[seat], o.SecondMark[seat]) = ((AmtDaryaWall)where, arrow, mark);
            });
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanBehindAnyWallsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaCorner from, [Values] AmtDaryaAxis cones)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtDaryaHumanPlay(seat, (AssHumanPace)(k % 2), late, k / 2 % 2, 60f * k), 401 * k + (int)seat, AmtDaryaPart.CeaselessCurrent, o => (o.WallsStartAt, o.WallsCones) = (from, cones));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanOnAnyMarchToTheRingsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaWall cracked, [Values] bool theOtherWay)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var arrow in Enum.GetValues<AmtDaryaArrow>())
        foreach (var mark in Enum.GetValues<AmtDaryaMark>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtDaryaHumanPlay(seat, (AssHumanPace)(k % 2), Lates[k % 3], k / 3 % 2, 75f * k, MarchesTheOtherWay: theOtherWay), 503 * k + (int)seat, AmtDaryaPart.SunkenTreasure,
                o => (o.CrackedBubble, o.SecondArrow[seat], o.SecondMark[seat], o.TreasuresCones) = (cracked, arrow, mark, (AmtDaryaAxis)(k / 2 % 2)));
        runs.AssertNoneLostBut();
    }

    // Through both calls that go over the tiles left clear.
    [Test]
    public void AHumanOnAnyTileLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Tiles))] AmtDaryaTile tile)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var second in Enum.GetValues<AmtDaryaLanes>())
        foreach (var third in Enum.GetValues<AmtDaryaLanes>().Where(lanes => lanes != second))
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtDaryaHumanPlay(seat, (AssHumanPace)(k / 3 % 2), Lates[k % 3], k % 2, 75f * k, Tile: tile), 601 * k + (int)seat, AmtDaryaPart.AquaSpear,
                o => (o.SecondCallsLanes, o.ThirdCallsLanes) = (second, third), AmtDaryaPart.SeaShackles);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanWhoStepsOverToItsTileLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Tiles))] AmtDaryaTile tile)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var second in Enum.GetValues<AmtDaryaLanes>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtDaryaHumanPlay(seat, (AssHumanPace)(k % 2), 0f, Tile: tile, StepsOverToItsTile: true), 907 * k + (int)seat, AmtDaryaPart.AquaSpear,
                o => o.SecondCallsLanes = second, AmtDaryaPart.SeaShackles);
        runs.AssertNoneLostBut();
    }

    // By her until the bubbles show the rings, as those Far Shore ties do.
    [Test]
    public void AHumanByHerWithFarShoreLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaMark mark, [Values] AmtDaryaWall bubbles, [Values] bool inTheEast)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var byHer in Enumerable.Range(0, 8))
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtDaryaHumanPlay(seat, (AssHumanPace)(k % 2), Lates[k % 3], ByHer: 45f * byHer + 7f * k, EndsInTheEast: inTheEast), 1009 * k + byHer + (int)seat, AmtDaryaPart.SeaShackles,
                o => (o.Shackle[seat], o.LastMark[seat], o.FirstBubbles) = (AmtDaryaShackle.FarShore, mark, bubbles));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanInTheOtherRingLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaShackle shackle, [Values] AmtDaryaMark mark, [Values] bool inTheEast)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var bubbles in new[] { AmtDaryaWall.East, AmtDaryaWall.West })
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtDaryaHumanPlay(seat, (AssHumanPace)(k % 2), late, k / 2 % 2, 60f * k, EndsInTheEast: inTheEast, TakesTheOtherRing: true), 1103 * k + (int)seat, AmtDaryaPart.SeaShackles,
                o => (o.Shackle[seat], o.LastMark[seat], o.FirstBubbles) = (shackle, mark, bubbles));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanWithAnyShackleLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaShackle shackle, [Values] AmtDaryaMark mark, [Values] bool inTheEast)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var bubbles in Enum.GetValues<AmtDaryaWall>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtDaryaHumanPlay(seat, (AssHumanPace)(k % 2), late, k / 2 % 2, 60f * k, EndsInTheEast: inTheEast), 701 * k + (int)seat, AmtDaryaPart.SeaShackles,
                o => (o.Shackle[seat], o.LastMark[seat], o.FirstBubbles) = (shackle, mark, bubbles));
        runs.AssertNoneLostBut();
    }

    // From the start of a part to the start of the next.
    private static void Add(TeaP1HumanRuns runs, AmtDaryaHumanPlay play, int seed, AmtDaryaPart part, Action<AmtDaryaStateOverrides> pin, AmtDaryaPart? until = null)
    {
        var ends = until ?? (part == AmtDaryaPart.SeaShackles ? null : part + 1);
        runs.Add($"seed {seed}, {play}", AmtDaryaHuman.Play(play, seed, o =>
        {
            pin(o);
            o.Parts = part;
        }, ends is { } next ? AmtDaryaParts.FightClock(next) - AmtDaryaParts.FightClock(part) : null), []);
    }
}
