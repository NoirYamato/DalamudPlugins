using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tfv;

namespace AnoMech.Tests;

// The party finder strat beside a human in the player's seat (TfvHuman has how it plays). A run fails on a Damage Down as it
// does on a death.
public class TfvPartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 4);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly float[] Lates = [0f, 0.25f, 0.5f];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Lates))] float late, [Values] TfvHumanSpots spots)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<TfvHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new TfvHumanPlay(seat, pace, late, k % 2, 60f * k + 30f, spots), 101 * k + 17 + (int)seat, TfvPart.Pull);
        runs.AssertNoneLostBut();
    }

    // Whatever is rolled for the part, on the chains' other spots too.
    [Test]
    public void AHumanFromAnyPartOnLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] TfvPart part)
    {
        var runs = new TeaP1HumanRuns();
        var next = TfvParts.All.Cast<TfvPart?>().FirstOrDefault(other => other > part);
        foreach (var spots in Enum.GetValues<TfvHumanSpots>())
        foreach (var chains in Enum.GetValues<TfvChainSpots>())
        foreach (var late in new[] { 0f, 0.5f })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new TfvHumanPlay(seat, TfvHumanPace.Walking, late, k % 2, 90f * k, spots), 211 * k + 7 * (int)part + (int)seat, part, o => o.ChainSpots = chains,
                stopAt: next is { } until ? TfvParts.FightClock(until) + 12f : null);
        runs.AssertNoneLostBut();
    }

    // The human in the seat the lines, the chains and the sin go to.
    [Test]
    public void AHumanThatIsAlwaysTheOneLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Lates))] float late, [Values] TfvHumanSpots spots)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var part in new[] { TfvPart.SearingChains, TfvPart.CrimeAndPunishment, TfvPart.SecondTowers })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new TfvHumanPlay(seat, TfvHumanPace.Walking, late, Spots: spots), 307 * k + (int)seat, part, o =>
            {
                o.FirstSpinelash = o.SecondSpinelash = o.ThirdSpinelash = o.FirstSinBearer = seat;
            }, stopAt: part == TfvPart.SearingChains ? 104f : part == TfvPart.CrimeAndPunishment ? 326f : null);
        runs.AssertNoneLostBut();
    }

    // Out of Bounds of Sin toward a spot the bots had left for themselves, so that two of them turn on their way.
    [Test]
    public void AHumanTheBotsHaveToTurnForLosesNobody([Values] TfvHumanPace pace)
    {
        var runs = new TeaP1HumanRuns();
        Add(runs, new TfvHumanPlay(PartyRole.RegenHealer, pace, 0f, 1f, 690f, TfvHumanSpots.AsOthersDo), 1130, TfvPart.Pull, stopAt: 300f);
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, TfvHumanPlay play, int seed, TfvPart part, Action<TfvStateOverrides>? pin = null, float? stopAt = null)
        => runs.Add($"seed {seed} from {part}, {play}", TfvHuman.Play(play, seed, part, pin, stopAt), []);
}
