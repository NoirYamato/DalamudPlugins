using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Amr.Gorai;

namespace AnoMech.Tests;

// Both party finder strats beside a human in the player's seat through the whole fight (AmrGoraiHuman has how it plays).
// A run fails on a Damage Down as it does on a death.
public class AmrGoraiPartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly float[] Lates = [0f, 0.25f, 0.5f];

    // The two strats differ at the numbers alone, so they take turns.
    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Lates))] float late, [Values] bool isContrary)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var play = new AmrGoraiHumanPlay(seat, k % 2, pace, late, k / 2 % 2, 60f * k + 30f, isContrary);
            var seed = 101 * k + 17 + (int)seat;
            runs.Add($"seed {seed}, {play}", AmrGoraiHuman.Play(play, seed), []);
        }
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAtAnySealLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrBallad ballad, [Values] AmrSpark spark)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var rocks in Enum.GetValues<AmrRocks>())
        foreach (var isContrary in new[] { false, true })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmrGoraiHumanPlay(seat, 0, AssHumanPace.Walking, Lates[k % 3], k % 2, 60f * k, isContrary), 211 * k + (int)seat, AmrGoraiPart.LastSeal,
                o => (o.FirstRocks, o.LastRocks, o.LastBallad, o.LastSparks[seat]) = (rocks == AmrRocks.First ? AmrRocks.Second : AmrRocks.First, rocks, ballad, spark));
        runs.AssertNoneLostBut();
    }

    // Its stacks go off as deep in its corner and as near the wall between the lanes as it can stand: its partner comes to it.
    [Test]
    public void AHumanWhoWaitsByTheWallLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrBallad ballad, [Values] AmrFirstSparks first)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var rocks in Enum.GetValues<AmrRocks>())
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var isContrary in new[] { false, true })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var play = new AmrGoraiHumanPlay(seat, 0, pace, Lates[k % 3], k % 2, 60f * k, isContrary, ByTheWall: true);
            Add(runs, play, 809 * k + (int)seat, AmrGoraiPart.LastSeal, o => (o.LastRocks, o.LastBallad) = (rocks, ballad));
            Add(runs, play, 811 * k + (int)seat, AmrGoraiPart.CloudToGround,
                o => (o.Lanes, o.LanesMirrored, o.FirstToGoOff) = ((AmrLanes)((int)rocks / 2), (int)rocks % 2 == 0, first));
        }
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanByAnyLoneBallLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrCorner ball)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmrGoraiHumanPlay(seat, 0, pace, late, k % 2, 60f * k, k % 3 == 0), 307 * k + (int)seat, AmrGoraiPart.Thundercall, o => o.LoneBall = ball);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanWithAnyOfTheFirstHandsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrFirstHand hand)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmrGoraiHumanPlay(seat, 0, pace, late, k % 2, 60f * k), 401 * k + (int)seat, AmrGoraiPart.FirstReincarnation, o => o.FirstHands[seat] = hand);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAmongAnyLanesLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrFirstSparks first, [Values] AmrSpark spark)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var lanes in Enum.GetValues<AmrLanes>())
        foreach (var mirrored in new[] { false, true })
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmrGoraiHumanPlay(seat, 0, pace, Lates[k % 3], k / 3 % 2, 90f * k), 503 * k + (int)seat, AmrGoraiPart.CloudToGround,
                o => (o.Lanes, o.LanesMirrored, o.FirstToGoOff, o.LaterSparks[seat]) = (lanes, mirrored, first, spark));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanWithAnyNumberLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(0, 1)] int strat, [Values] AmrNumber number)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmrGoraiHumanPlay(seat, strat, pace, late, k % 2, 60f * k), 607 * k + (int)seat, AmrGoraiPart.FightingSpirits, o => o.Numbers[seat] = number);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanWithAnyOfTheLastHandsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrLastHand hand, [Values] bool isContrary)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var half in Enum.GetValues<AmrSide>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmrGoraiHumanPlay(seat, 0, (AssHumanPace)(k / 2 % 2), late, k % 2, 60f * k, isContrary), 709 * k + (int)seat, AmrGoraiPart.LastReincarnation,
                o => (o.OrangeHalf, o.LastHands[seat]) = (half, hand));
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, AmrGoraiHumanPlay play, int seed, AmrGoraiPart part, Action<AmrGoraiStateOverrides> pin)
    {
        float? nextPartStarts = part == AmrGoraiPart.LastSeal ? null : AmrGoraiParts.FightClock(part + 1) - AmrGoraiParts.FightClock(part);
        runs.Add($"seed {seed}, {play}", AmrGoraiHuman.Play(play, seed, o =>
        {
            o.Parts = part;
            pin(o);
        }, stopAt: nextPartStarts), []);
    }
}
