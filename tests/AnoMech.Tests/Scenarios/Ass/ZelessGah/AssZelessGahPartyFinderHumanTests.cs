using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Ass.ZelessGah;

namespace AnoMech.Tests;

// The party finder strat beside a human in the player's seat through the whole fight (AssZelessGahHuman has how it plays).
// A run fails on a Damage Down as it does on a death.
public class AssZelessGahPartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly float[] Lates = [0f, 0.25f, 0.5f];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Lates))] float late, [Values] AssLastWires last)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AssZelessGahHumanPlay(seat, pace, late, k % 2, 60f * k + 30f), 101 * k + 17 + (int)seat, o => o.LastWires = last);
        runs.AssertNoneLostBut();
    }

    // Every way the four portals can turn, and every place at the two strikes and the beacons after them.
    [Test]
    public void AHumanAmongAnyBallsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AssStrike strike)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var south in Enum.GetValues<AssArrows>())
        foreach (var north in Enum.GetValues<AssArrows>())
        foreach (var side in Enum.GetValues<AssSideBalls>())
        foreach (var late in new[] { 0f, 0.5f })
        foreach (var k in Enumerable.Range(0, 2))
            Add(runs, new AssZelessGahHumanPlay(seat, AssHumanPace.Walking, late), 211 * k + 7 * (int)side + (int)seat, o =>
            {
                o.Parts = AssZelessGahPart.FirstBrand;
                (o.SouthArrows, o.NorthArrows, o.SideBalls, o.FirstStrikes[seat]) = (south, north, side, strike);
            });
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanCuttingAnyOfTheFirstWiresLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AssNumber number)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var fonts in Enum.GetValues<AssFontSide>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AssZelessGahHumanPlay(seat, AssHumanPace.Walking, late), 307 * k + (int)seat, o =>
            {
                o.Parts = AssZelessGahPart.SecondBrand;
                (o.FirstFonts, o.FirstNumbers[seat]) = (fonts, number);
            });
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanWithAnyPortalOfItsOwnLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AssOwnPortal portal)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var rods in Enum.GetValues<AssRodPair>())
        foreach (var late in Lates)
        foreach (var aside in Enumerable.Range(0, 5))
            Add(runs, new AssZelessGahHumanPlay(seat, AssHumanPace.Walking, late, aside == 0 ? 0f : 1f, 90f * aside), 401 + aside + (int)seat, o =>
            {
                o.Parts = AssZelessGahPart.ThirdBrand;
                (o.FirstRods, o.OwnPortals[seat]) = (rods, portal);
            });
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanBetweenTheMovedFontsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AssStrike strike)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var middle in Enum.GetValues<AssMiddleFont>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AssZelessGahHumanPlay(seat, AssHumanPace.Walking, late), 503 * k + (int)seat, o =>
            {
                o.Parts = AssZelessGahPart.FourthBrand;
                (o.MiddleFont, o.LastStrikes[seat]) = (middle, strike);
            });
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanCuttingAnyOfTheLastWiresLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AssNumber number)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, 2 * HumanSeeds))
            Add(runs, new AssZelessGahHumanPlay(seat, AssHumanPace.Walking, late), 607 * k + (int)seat, o =>
            {
                o.Parts = AssZelessGahPart.FifthBrand;
                (o.LastWires, o.LastNumbers[seat]) = (AssLastWires.Played, number);
            });
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, AssZelessGahHumanPlay play, int seed, Action<AssZelessGahStateOverrides> pin)
        => runs.Add($"seed {seed}, {play}", AssZelessGahHuman.Play(play, seed, pin), []);
}
