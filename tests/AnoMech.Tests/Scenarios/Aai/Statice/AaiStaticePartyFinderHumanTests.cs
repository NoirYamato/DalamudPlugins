using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Aai.Statice;

namespace AnoMech.Tests;

// Both party finder strats beside a human in the player's seat through the whole fight (AaiStaticeHuman has how it plays).
// A run fails on a Damage Down as it does on a death.
public class AaiStaticePartyFinderHumanTests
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
        {
            var play = new AaiStaticeHumanPlay(seat, k % 2, pace, late, k / 2 % 2, 60f * k + 30f, isContrary);
            var seed = 101 * k + 17 + (int)seat;
            runs.Add($"seed {seed}, {play}", AaiStaticeHuman.Play(play, seed), []);
        }
        runs.AssertNoneLostBut();
    }

    // Both Trapshootings, the slices and the bombs of the first gun.
    [Test]
    public void AHumanBeforeAnyGunLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiTrap first, [Values] AaiSlice blank)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiStaticeHumanPlay(seat, 0, (AssHumanPace)(k / 2 % 2), late, k % 2, 60f * k), 211 * k + (int)seat, AaiStaticePart.Pull, o => (o.FirstGunFirst, o.FirstGunBlank) = (first, blank));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanOnTheFirstDartboardLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiTrap first, [Values] AaiDart dart, [Values] bool isContrary)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, 2 * HumanSeeds))
            Add(runs, new AaiStaticeHumanPlay(seat, 0, pace, late, k % 2, 60f * k, isContrary), 307 * k + (int)seat, AaiStaticePart.FirstDartboard, o => (o.SecondGunFirst, o.FirstDarts[seat]) = (first, dart));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanOnAnyMarchLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(0, 1)] int strat, [Values] AaiMarch march)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var gun in Enum.GetValues<AaiTrap>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiStaticeHumanPlay(seat, strat, (AssHumanPace)(k / 2 % 2), late, k % 2, 60f * k), 401 * k + (int)seat, AaiStaticePart.Balloons, o => (o.SecondGunFirst, o.FirstMarch[seat]) = (gun, march));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanChasedByEitherLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiChaser with, [Values] AaiPattern pattern, [Values] bool isContrary)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiStaticeHumanPlay(seat, 0, pace, late, k % 2, 60f * k, isContrary), 503 * k + (int)seat, AaiStaticePart.FirstPresents, o => (o.Presents, o.Chasers[seat]) = (pattern, with));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanOnTheLastDartboardLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(0, 1)] int strat, [Values] AaiFirework firework, [Values] AaiDart dart,
        [Values] bool isContrary)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var turn in Enum.GetValues<AaiTurn>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AaiStaticeHumanPlay(seat, strat, (AssHumanPace)(k / 2 % 2), late, k % 2, 60f * k, isContrary), 607 * k + (int)seat, AaiStaticePart.LastDartboard,
                o => (o.ArmsTurn, o.LastFireworks[seat], o.LastDarts[seat]) = (turn, firework, dart));
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanAtTheLastPresentsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AaiTimer timer, [Values] AaiTrap first, [Values] bool isContrary)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var blank in Enum.GetValues<AaiSlice>())
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, (HumanSeeds + 1) / 2))
            Add(runs, new AaiStaticeHumanPlay(seat, 0, (AssHumanPace)((k + (int)blank) % 2), late, k % 2, 60f * (2 * k + (int)blank), isContrary), 709 * k + 31 * (int)blank + (int)seat, AaiStaticePart.LastPresents,
                o => (o.LastGunFirst, o.LastGunBlank, o.LastTimers[seat]) = (first, blank, timer));
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, AaiStaticeHumanPlay play, int seed, AaiStaticePart part, Action<AaiStaticeStateOverrides> pin)
    {
        float? nextPartStarts = part == AaiStaticePart.LastPresents ? null : AaiStaticeParts.FightClock(part + 1) - AaiStaticeParts.FightClock(part);
        runs.Add($"seed {seed}, {play}", AaiStaticeHuman.Play(play, seed, o =>
        {
            o.Parts = part;
            pin(o);
        }, stopAt: nextPartStarts), []);
    }
}
