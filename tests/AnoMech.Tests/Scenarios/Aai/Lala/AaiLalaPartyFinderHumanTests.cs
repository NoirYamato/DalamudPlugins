using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Aai.Lala;

namespace AnoMech.Tests;

// Both party finder strats beside a human in the player's seat through the whole fight (AaiLalaHuman has how it plays).
// A run fails on a Damage Down as it does on a death.
public class AaiLalaPartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly float[] Lates = [0f, 0.25f, 0.5f];
    private static readonly float[] TurnsOff = [0f, 35f, -35f];
    private static readonly float[] OffItsTilesMiddle = [1.6f, 0f, -1.6f];

    // The two strats differ at Symmetric Surge alone, so they take turns.
    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Lates))] float late, [Values] bool isContrary)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var play = new AaiLalaHumanPlay(seat, k % 2, pace, late, k / 2 % 2, 60f * k + 30f, TurnsOff[k % 3], isContrary,
                isContrary ? (AaiLalaTaken)(1 + k % 3) : AaiLalaTaken.Own, isContrary, OffItsTilesMiddle[k % 3], isContrary);
            var seed = 101 * k + 17 + (int)seat;
            runs.Add($"seed {seed}, {play}", AaiLalaHuman.Play(play, seed), []);
        }
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanWithAnySideUnseenLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiLalaSide side, [Values] AaiLalaTurn turn)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var part in new[] { AaiLalaPart.Analysis, AaiLalaPart.SecondAnalysis })
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiLalaHumanPlay(seat, 0, (AssHumanPace)(k % 2), late, k / 2 % 2, 60f * k, TurnsOff[k % 3]), 211 * k + (int)seat, part, o =>
            {
                o.FirstUnseen[seat] = o.LastUnseen[seat] = side;
                o.FirstTurn[seat] = o.LastTurn[seat] = turn;
            });
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanWithAnyMinesLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiLalaMines mines, [Values] AaiLalaMarker marker)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var gap in Enum.GetValues<AaiLalaCorner>())
        foreach (var turn in Enum.GetValues<AaiLalaTurn>())
        foreach (var takesTheOther in mines == AaiLalaMines.Two ? new[] { false, true } : [false])
        foreach (var mirrored in new[] { false, true })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiLalaHumanPlay(seat, 0, (AssHumanPace)(k % 2), Lates[k % 3], k / 3 % 2, 75f * k, TakesTheOtherTwo: takesTheOther, Mirrored: mirrored), 307 * k + (int)seat,
                AaiLalaPart.PlanarTactics, o => (o.MineGap, o.Mines[seat], o.MineMarkers[seat], o.MarchTurn[seat]) = (gap, mines, marker, turn));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanThatTakesAnyHitsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiLalaHits hits)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var wall in Enum.GetValues<AaiLalaWall>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiLalaHumanPlay(seat, 0, (AssHumanPace)(k / 2 % 2), late, k % 2, 60f * k), 401 * k + (int)seat, AaiLalaPart.SpatialTactics,
                o => (o.OrbAt, o.Hits[seat]) = (wall, hits));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanOnAnyTileLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(0, 1)] int strat, [Values] AaiLalaTaken tile)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var corner in Enum.GetValues<AaiLalaCorner>())
        foreach (var rows in Enum.GetValues<AaiLalaGolemRows>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiLalaHumanPlay(seat, strat, (AssHumanPace)(k / 2 % 2), late, k % 2, 60f * k, Tile: tile, OffItsTilesMiddle: OffItsTilesMiddle[k % 3],
                    SpreadsOnTheOtherSide: k / 3 % 2 == 1), 503 * k + (int)seat, AaiLalaPart.SymmetricSurge,
                o => (o.BrightCorner, o.GolemRows) = (corner, rows));
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, AaiLalaHumanPlay play, int seed, AaiLalaPart part, Action<AaiLalaStateOverrides> pin)
    {
        float? nextPartStarts = part == AaiLalaPart.SecondAnalysis ? null : AaiLalaParts.FightClock(part + 1) - AaiLalaParts.FightClock(part);
        runs.Add($"seed {seed}, {play}", AaiLalaHuman.Play(play, seed, o =>
        {
            o.Parts = part;
            pin(o);
        }, stopAt: nextPartStarts), []);
    }
}
