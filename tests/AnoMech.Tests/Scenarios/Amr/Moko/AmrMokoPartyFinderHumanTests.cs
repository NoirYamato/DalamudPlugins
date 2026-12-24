using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Amr.Moko;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Both party finder strats beside a human in the player's seat (AmrMokoHuman has how it plays). A run fails on a Damage Down as
// it does on a death.
public class AmrMokoPartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly float[] Lates = [0f, 0.25f, 0.5f];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([Values(0, 1)] int strat, [ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Lates))] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmrMokoHumanPlay(strat, seat, pace, late, k % 2, 60f * k + 30f), 101 * k + 17 + (int)seat);
        runs.AssertNoneLostBut();
    }

    // Whoever he goes at, whichever blade and corner, and either debuff first. The strats play it alike.
    [Test]
    public void AHumanInAnyCornerLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrCorner corner, [Values] AmrDebuff first)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var at in Seats)
        foreach (var blade in AmrMokoState.FleetingsBlades)
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AmrMokoHumanPlay((int)blade % 2, seat, AssHumanPace.Walking, late), 211 * (int)at + (int)seat, o =>
            {
                o.Parts = AmrMokoPart.Scarlet;
                (o.FleetingAt, o.FleetingBlade, o.FirstCorner, o.FirstDebuff) = (at, blade, corner, first);
            }, until: 122f);
        runs.AssertNoneLostBut();
    }

    // Whichever two are tethered first and by which shadow, any walls and either edge.
    [Test]
    public void AHumanAtAnyShadowsLosesNobody([Values(0, 1)] int strat, [ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrClaws claws, [Values] AmrEdge edge)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var west in Seats)
        foreach (var east in Seats.Where(role => role != west))
        foreach (var blade in AmrMokoState.TwinsSecondBlades)
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AmrMokoHumanPlay(strat, seat, AssHumanPace.Walking, late), 307 * (int)west + 11 * (int)east + (int)seat, o =>
            {
                o.Parts = AmrMokoPart.FirstTwins;
                (o.Twins[west], o.Twins[east], o.TwinBlades[seat]) = (AmrTwinPlace.FirstWest, AmrTwinPlace.FirstEast, blade);
                (o.FirstClaws, o.FirstEdge) = (claws, edge);
            }, until: 185f);
        runs.AssertNoneLostBut();
    }

    // The lines well up in any order.
    [Test]
    public void AHumanBetweenAnyWavesLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrLine first)
    {
        var runs = new TeaP1HumanRuns();
        var rest = Enum.GetValues<AmrLine>().Where(line => line != first).ToList();
        foreach (var second in rest)
        foreach (var third in rest.Where(line => line != second))
        foreach (var late in Lates)
            Add(runs, new AmrMokoHumanPlay((int)third % 2, seat, AssHumanPace.Walking, late), 401 * (int)second + (int)third + (int)seat, o =>
            {
                o.Parts = AmrMokoPart.Azure;
                o.Upwells = [first, second, third, rest.Single(line => line != second && line != third)];
            }, until: 249f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAtAnySoldiersLosesNobody([Values(0, 1)] int strat, [ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrCorner blue)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var mirrored in new[] { false, true })
        foreach (var blade in AmrMokoState.SoldiersBlades)
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds / 2))
            Add(runs, new AmrMokoHumanPlay(strat, seat, AssHumanPace.Walking, late), 503 * k + (int)seat, o =>
            {
                o.Parts = AmrMokoPart.Soldiers;
                (o.BlueCorner, o.ArchersMirrored, o.SoldierBlades[seat]) = (blue, mirrored, blade);
            }, until: 315.5f);
        runs.AssertNoneLostBut();
    }

    // `until` is on the fight's clock.
    private static void Add(TeaP1HumanRuns runs, AmrMokoHumanPlay play, int seed, Action<AmrMokoStateOverrides>? pin = null, float? until = null)
    {
        var overrides = new AmrMokoStateOverrides();
        pin?.Invoke(overrides);
        runs.Add($"seed {seed}, {play}", AmrMokoHuman.Play(play, seed, pin, until - AmrMokoParts.FightClock(overrides.Part)), []);
    }
}
