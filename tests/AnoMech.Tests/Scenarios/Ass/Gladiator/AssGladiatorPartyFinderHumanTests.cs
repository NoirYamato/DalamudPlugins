using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Ass.Gladiator;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The party finder strat beside a human in the player's seat through the whole fight (AssGladiatorHuman has how it plays).
// A run fails on a Damage Down as it does on a death.
public class AssGladiatorPartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(0f, 0.25f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AssGladiatorHumanPlay(seat, pace, late, k % 2, 60f * k + 30f), 101 * k + 17 + (int)seat);
        runs.AssertNoneLostBut();
    }

    // The two with a Fate of each may take either mixed cell, and the bot takes the other.
    [Test]
    public void AHumanTakingEitherMixedCellLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AssVisagesPick heads)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var partner in Seats.Where(role => role != seat))
        foreach (var second in new[] { false, true })
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AssGladiatorHumanPlay(seat, AssHumanPace.Walking, late, MixedCell: second), 211 * (int)partner + (int)seat, o =>
            {
                o.Parts = AssGladiatorPart.AccursedVisage;
                o.Accursed = heads;
                o.Fate[seat] = o.Fate[partner] = AssFate.OneOfEach;
            });
        runs.AssertNoneLostBut();
    }

    // Neither side of a pair's axis is a seat's own once the two agree, so it may take either.
    [Test]
    public void AHumanTakingEitherSideOfItsLineLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AssLine line, [Values] AssAxis towers)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var partner in Seats.Where(role => role != seat))
        foreach (var far in new[] { false, true })
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AssGladiatorHumanPlay(seat, AssHumanPace.Walking, late, FarSide: far), 307 * (int)partner + (int)seat, o =>
            {
                o.Parts = AssGladiatorPart.CurseOfTheMonument;
                o.FirstTowers = towers;
                o.Line[seat] = o.Line[partner] = line;
            });
        runs.AssertNoneLostBut();
    }

    // The bots line up between the boss and wherever the healer goes with Sculptor's Passion.
    [Test]
    public void AHealerTakingThePassionAnyWayLosesNobody([Values(0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f)] float bearing)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AssGladiatorHumanPlay(RegenHealer, AssHumanPace.Walking, late, PassionBearing: bearing), 401 + (int)bearing);
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, AssGladiatorHumanPlay play, int seed, Action<AssGladiatorStateOverrides>? pin = null)
        => runs.Add($"seed {seed}, {play}", AssGladiatorHuman.Play(play, seed, pin), []);
}
