using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Amt.Swordmaster;

namespace AnoMech.Tests;

// The party finder strat beside a human in the player's seat (AmtSwordmasterHuman has how it plays), through the whole fight and at
// each puzzle with whatever that seat can be dealt. A run fails on a Damage Down as it does on a death.
public class AmtSwordmasterPartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly float[] Lates = [0f, 0.25f, 0.5f];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Lates))] float late, [Values] bool isContrary)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtSwordmasterHumanPlay(seat, pace, late, k % 2, 60f * k + 30f, isContrary, GoesRight: k % 4 > 1), 101 * k + 17 + (int)seat, null, _ => { });
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanWithAnyMarkOfHeavenLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtMark mark, [Values] bool isNear, [Values] bool isShared)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var play in Plays(seat))
            Add(runs, play.How, play.Seed, AmtSwordmasterPart.Pull, o => (o.FirstHeavenIsNear, o.FirstHeavenIsShared, o.FirstMarks[seat]) = (isNear, isShared, mark), until: 32f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAtTheFirstQuarteringLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtSide hole, [Values] AmtFirstTask task)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var play in Plays(seat))
            Add(runs, play.How, play.Seed, AmtSwordmasterPart.Pull, o => (o.FirstHole[seat], o.FirstTask[seat]) = (hole, task), until: 57f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAmongTheEchoesLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtEcho echo, [Values] AmtSide lastWounds)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var play in Plays(seat))
            Add(runs, play.How, play.Seed, AmtSwordmasterPart.Echoes, o => (o.FirstEcho, o.LastWounds) = (echo, lastWounds), until: 113f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAmongTheLavaLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtAxis holes, [Values] AmtSide line, [Values] bool goesRight)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var play in Plays(seat))
            Add(runs, play.How with { GoesRight = goesRight }, play.Seed, AmtSwordmasterPart.Lava, o => (o.SecondHoles[seat], o.SecondLine[seat]) = (holes, line), until: 162f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAtTheThirdQuarteringLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtCorner holes, [Values] bool keepsTheFirst)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var play in Plays(seat))
            Add(runs, play.How, play.Seed, AmtSwordmasterPart.ThirdQuartering, o => (o.ThirdHoles[seat], o.KeptHole[seat]) = (holes, holes.Sides()[keepsTheFirst ? 0 : 1]), until: 217f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanUnderTheRocksLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtCorner largest, [Values] bool rocksRunNorthWestToSouthEast, [Values] AmtBonds bonds)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var play in Plays(seat))
            Add(runs, play.How, play.Seed, AmtSwordmasterPart.Plummets,
                o => (o.PlummetAt, o.RocksRunNorthWestToSouthEast, o.Bonds) = (largest, rocksRunNorthWestToSouthEast, bonds), until: 257f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanBehindTheRocksLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtSide hole, [Values] bool rocksRunNorthWestToSouthEast)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var play in Plays(seat))
            Add(runs, play.How, play.Seed, AmtSwordmasterPart.LargeSwords,
                o => (o.LastHole[seat], o.RocksRunNorthWestToSouthEast) = (hole, rocksRunNorthWestToSouthEast));
        runs.AssertNoneLostBut();
    }

    private static IEnumerable<(AmtSwordmasterHumanPlay How, int Seed)> Plays(PartyRole seat) =>
        from pace in Enum.GetValues<AssHumanPace>()
        from isContrary in new[] { false, true }
        from k in Enumerable.Range(0, HumanSeeds)
        select (new AmtSwordmasterHumanPlay(seat, pace, Lates[k % 3], k % 2, 60f * k + 30f, isContrary), 211 * k + (int)seat);

    private static void Add(TeaP1HumanRuns runs, AmtSwordmasterHumanPlay play, int seed, AmtSwordmasterPart? part, Action<AmtSwordmasterStateOverrides> pin, float? until = null) =>
        runs.Add($"seed {seed}, {play}", AmtSwordmasterHuman.Play(play, seed, part, pin, until), []);
}
