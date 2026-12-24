using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Aai.Ketuduke;

namespace AnoMech.Tests;

// Both party finder strats beside a human in the player's seat through the whole fight (AaiKetudukeHuman has how it plays).
// A run fails on a Damage Down as it does on a death.
public class AaiKetudukePartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly float[] Lates = [0f, 0.25f, 0.5f];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(0, 1)] int strat, [ValueSource(nameof(Lates))] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var play = new AaiKetudukeHumanPlay(seat, strat, pace, late, k % 2, 60f * k + 30f);
            var seed = 101 * k + 17 + (int)seat;
            runs.Add($"seed {seed}, {play}", AaiKetudukeHuman.Play(play, seed), []);
        }
        runs.AssertNoneLostBut();
    }

    // The last gale is always the one the first was not.
    [Test]
    public void AHumanInAnyGaleLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiPair bubbled, [Values] AaiHydro hydro)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var winds in Enum.GetValues<AaiWinds>())
        foreach (var layout in Enumerable.Range(0, AaiGale.Layouts))
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiKetudukeHumanPlay(seat, 0, (AssHumanPace)(k / 3 % 2), Lates[k % 3], k % 2, 60f * k), 211 * k + (int)seat, AaiKetudukePart.LastCrystals,
                o => (o.FirstBubbled, o.FirstHydro, o.LastWinds, o.LastLayout) = (AaiKetudukeState.TheOther(bubbled), AaiKetudukeState.TheOther(hydro), winds, layout));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAmongAnyBubblesLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(0, 1)] int strat, [Values] AaiHydro first, [Values] AaiBlowers blowers)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiKetudukeHumanPlay(seat, strat, pace, late, k == 0 ? 0f : 1f, 72f * k), 307 * k + (int)seat, AaiKetudukePart.BlowingBubbles,
                o => (o.BlowingBubblesFirst, o.Blowers) = (first, blowers));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanBetweenAnyTidesLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiTides tides, [Values] AaiRowWalls walls)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var theOthers in new[] { false, true })
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiKetudukeHumanPlay(seat, 0, pace, late, k % 2, 60f * k), 401 * k + (int)seat, AaiKetudukePart.FirstTwintides,
                o => (o.FirstTides, o.FirstRowWalls, o.FirstRowsAreTheOthers) = (tides, walls, theOthers));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAtAnySnakeLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(0, 1)] int strat, [Values] AaiNet net, [Values] AaiSnakeCrystals crystals,
        [Values] bool counterClockwise)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, 2 * HumanSeeds))
            Add(runs, new AaiKetudukeHumanPlay(seat, strat, (AssHumanPace)(k / 6 % 2), late, k % 2, 60f * k, counterClockwise), 503 * k + (int)seat, AaiKetudukePart.Snakes,
                o => (o.SnakeCrystals, o.SnakeNets[seat], o.BubbledSnakes) = (crystals, net, AnyTwo[k % 6]));
        runs.AssertNoneLostBut();
    }

    private static readonly AaiCardinal[][] AnyTwo =
        [.. AaiSnakes.Clockwise.SelectMany(one => AaiSnakes.Clockwise.Where(other => other > one).Select(other => new[] { one, other }))];

    [Test]
    public void AHumanAtTheSeasLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiHydro first, [Values] AssHumanPace pace)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, 2 * HumanSeeds))
            Add(runs, new AaiKetudukeHumanPlay(seat, 0, pace, late, k % 2, 45f * k), 607 * k + (int)seat, AaiKetudukePart.AngrySeas, o => o.AngrySeasFirst = first, until: 218.5f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanRoundAnyOrbsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiSide side, [Values] bool mirrored)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiKetudukeHumanPlay(seat, 0, pace, late, k % 2, 60f * k), 709 * k + (int)seat, AaiKetudukePart.FlukeTyphoon,
                o => (o.Orbs, o.OrbsMirrored) = (side, mirrored));
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, AaiKetudukeHumanPlay play, int seed, AaiKetudukePart part, Action<AaiKetudukeStateOverrides> pin, float? until = null)
        => runs.Add($"seed {seed}, {play}", AaiKetudukeHuman.Play(play, seed, o =>
        {
            o.Parts = part;
            pin(o);
        }, stopAt: (until ?? AaiKetudukeParts.FightClock(part + 1)) - AaiKetudukeParts.FightClock(part)), []);
}
