using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Amt.Pari;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Both party finder strats beside a human in the player's seat (AmtPariHuman has how it plays), on the strat's own spots or on those
// of the parties that lay a mechanic out the other way round. A run fails on a Damage Down as it does on a death.
public class AmtPariPartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly float[] Lates = [0f, 0.25f, 0.5f];
    private static readonly bool[] EitherWay = [false, true];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([Values(0, 1)] int strat, [ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Lates))] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AmtPariHumanPlay(strat, seat, pace, late, k % 3 == 2, k % 2, 60f * k + 30f), 101 * k + 17 + (int)seat);
        runs.AssertNoneLostBut();
    }

    // The strats play it alike.
    [Test]
    public void AHumanOffAnyRidesLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtArm arm, [Values] AmtSide side)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var share in Enum.GetValues<AmtShare>())
        foreach (var theOtherWay in EitherWay)
        foreach (var late in Lates)
            Add(runs, new AmtPariHumanPlay((int)share, seat, AssHumanPace.Walking, late, theOtherWay), 211 * (int)seat + (int)arm, o =>
            {
                (o.FireflightArm, o.FireflightSide, o.FireflightShare) = (arm, side, share);
            }, until: 47f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAtAnyWheelLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtShare share)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var corner in Enum.GetValues<AmtCorner>())
        foreach (var arm in Enum.GetValues<AmtArm>())
        foreach (var theOtherWay in EitherWay)
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AmtPariHumanPlay((int)arm, seat, AssHumanPace.Walking, late, theOtherWay), 307 * (int)seat + (int)corner, o =>
            {
                o.Parts = AmtPariPart.Wheel;
                (o.WheelArm, o.WheelCorner, o.WheelShare) = (arm, corner, share);
            }, until: 79f);
        runs.AssertNoneLostBut();
    }

    // Whichever half burns first, whenever it changes and whomever each bait is for.
    [Test]
    public void AHumanUnderAnyNightsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtBaits baits)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var first in Enum.GetValues<AmtHalf>())
        foreach (var change in Enum.GetValues<AmtChange>())
        foreach (var theOtherWay in EitherWay)
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AmtPariHumanPlay((int)first, seat, AssHumanPace.Walking, late, theOtherWay), 401 * (int)seat + (int)change, o =>
            {
                o.Parts = AmtPariPart.LongNights;
                (o.NightsArm, o.NightsFirst, o.NightsChange, o.NightsBaits) = ((AmtArm)((int)change % 2), first, change, baits);
            }, until: 114f);
        runs.AssertNoneLostBut();
    }

    // Wherever the carpets take the ice, whatever it is dealt and whoever burns.
    [Test]
    public void AHumanAfterAnyIceLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtCurse curse, [Values] AmtBurning burning)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var shuffle in Enumerable.Range(0, AmtShuffle.All.Count))
        foreach (var theOtherWay in EitherWay)
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AmtPariHumanPlay(shuffle % 2, seat, AssHumanPace.Walking, late, theOtherWay), 503 * (int)seat + shuffle, o =>
            {
                o.Parts = AmtPariPart.Curse;
                (o.Shuffle, o.Burning, o.Curses[seat]) = (shuffle, burning, curse);
            }, until: 163.5f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanPastAnyStainsLosesNobody([Values(0, 1)] int strat, [ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtStains stains)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var chained in Enum.GetValues<AmtChained>())
        foreach (var theOtherWay in EitherWay)
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds / 3))
            Add(runs, new AmtPariHumanPlay(strat, seat, AssHumanPace.Walking, late, theOtherWay), 601 * k + 7 * (int)chained + (int)seat, o =>
            {
                o.Parts = AmtPariPart.SpurningFlames;
                (o.Stains, o.Chained) = (stains, chained);
            }, until: 226f);
        runs.AssertNoneLostBut();
    }

    // Whichever two clones move first, by whichever hands, and wherever the towers are.
    [Test]
    public void AHumanAtAnyDoublesLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDoubles doubles)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var towers in Enumerable.Range(0, 16))
        foreach (var theOtherWay in EitherWay)
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AmtPariHumanPlay(towers % 2, seat, AssHumanPace.Walking, late, theOtherWay), 701 * (int)seat + towers, o =>
            {
                o.Parts = AmtPariPart.Doubling;
                (o.Doubles, o.TowersBySideWalls) = (doubles, towers);
            }, until: 257f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAtAnyKindledFlameLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtFlame flame)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var other in Seats.Where(role => role != seat))
        foreach (var kindled in Enumerable.Range(0, AmtKindled.All.Count))
        foreach (var theOtherWay in EitherWay)
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AmtPariHumanPlay(kindled % 2, seat, AssHumanPace.Walking, late, theOtherWay), 809 * (int)seat + kindled, o =>
            {
                o.Parts = AmtPariPart.CharmedFlight;
                (o.Kindled, o.Flames[seat], o.Flames[other]) = (kindled, flame, flame);
            }, until: 268.5f);
        foreach (var other in Seats.Where(role => role != seat))
        foreach (var kindled in Enumerable.Range(0, AmtKindled.All.Count))
        foreach (var late in Lates)
            Add(runs, new AmtPariHumanPlay(kindled % 2, seat, AssHumanPace.Walking, late, LeftAndRight: true), 823 * (int)seat + kindled, o =>
            {
                o.Parts = AmtPariPart.CharmedFlight;
                (o.Kindled, o.Flames[seat], o.Flames[other]) = (kindled, flame, flame);
            }, until: 268.5f);
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanBetweenAnyCrossesLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtHalf first, [Values] AmtChange change)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var baubles in Enumerable.Range(0, 4))
        foreach (var arm in Enum.GetValues<AmtArm>())
        foreach (var late in Lates)
            Add(runs, new AmtPariHumanPlay((int)arm, seat, AssHumanPace.Walking, late), 907 * (int)seat + baubles, o =>
            {
                o.Parts = AmtPariPart.CharmedFlight;
                (o.CharmedArm, o.CharmedFirst, o.CharmedChange, o.Baubles) = (arm, first, change, baubles);
            }, until: 305f);
        runs.AssertNoneLostBut();
    }

    // `until` is on the fight's clock.
    private static void Add(TeaP1HumanRuns runs, AmtPariHumanPlay play, int seed, Action<AmtPariStateOverrides>? pin = null, float? until = null)
    {
        var overrides = new AmtPariStateOverrides();
        pin?.Invoke(overrides);
        runs.Add($"seed {seed}, {play}", AmtPariHuman.Play(play, seed, pin, until - AmtPariParts.FightClock(overrides.Part)), []);
    }
}
