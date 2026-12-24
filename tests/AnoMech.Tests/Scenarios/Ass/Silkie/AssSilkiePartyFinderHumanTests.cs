using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Ass.Silkie;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The party finder strat beside a human in the player's seat through the whole fight (AssSilkieHuman has how it plays).
// A run fails on a Damage Down as it does on a death.
public class AssSilkiePartyFinderHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values(0f, 0.25f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<AssHumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new AssSilkieHumanPlay(seat, pace, late, k % 2, 60f * k + 30f), 101 * k + 17 + (int)seat);
        runs.AssertNoneLostBut();
    }

    // Green under her tail or blue, on the four sides or in the corners: either way every puff is drawn its own way.
    [Test]
    public void AHumanOnEitherColourOfPuffLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AssTetheredPuffs puffs)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var tail in new[] { AssSuds.Blue, AssSuds.Green })
        foreach (var colour in new[] { AssSuds.Blue, AssSuds.Yellow })
        foreach (var soap in new[] { AssSuds.Yellow, AssSuds.Green })
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AssSilkieHumanPlay(seat, AssHumanPace.Walking, late), 211 * (int)puffs + (int)seat, o =>
            {
                o.Parts = AssSilkiePart.FirstTethers;
                (o.TethersTail, o.TetheredPuffs, o.TetheredTo[seat], o.SecondSoap) = (tail, puffs, colour, soap);
            });
        runs.AssertNoneLostBut();
    }

    // The tank and the healer may take either end of the rows, and the bot takes the other.
    [Test]
    public void AHumanTakingEitherEndOfTheRowsLosesNobody([Values(MainTank, RegenHealer)] PartyRole seat, [Values] AssColumn dry)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var rows in Enum.GetValues<AssPuffRows>())
        foreach (var west in new[] { false, true })
            Add(runs, new AssSilkieHumanPlay(seat, AssHumanPace.Walking, 0.25f, WestEnd: west), 307 * (int)dry + (int)rows, o =>
            {
                o.Parts = AssSilkiePart.Ewers;
                (o.DryColumn, o.Rows) = (dry, rows);
            });
        runs.AssertNoneLostBut();
    }

    // Each of the last puffs, the sweep after them round either side.
    [Test]
    public void AHumanOnAnyOfTheLastPuffsLosesNobody([ValueSource(nameof(Seats))] PartyRole seat, [Values] AssLastPuff puff)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var sweep in Enum.GetValues<AssSide>())
        foreach (var aside in Enumerable.Range(0, 5))
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new AssSilkieHumanPlay(seat, AssHumanPace.Walking, late, aside == 0 ? 0f : 1f, 90f * aside), 401 + (int)puff, o =>
            {
                o.Parts = AssSilkiePart.LastTethers;
                (o.LastSweep, o.LastPuff[seat]) = (sweep, puff);
            });
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, AssSilkieHumanPlay play, int seed, Action<AssSilkieStateOverrides>? pin = null)
        => runs.Add($"seed {seed}, {play}", AssSilkieHuman.Play(play, seed, pin), []);
}
