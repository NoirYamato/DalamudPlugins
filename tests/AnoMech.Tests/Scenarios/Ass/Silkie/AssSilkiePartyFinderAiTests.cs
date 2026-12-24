using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ass.Silkie;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.AssSilkieScenarioTests;

namespace AnoMech.Tests;

// Where the party finder strat sends its bots, beyond what a clean run shows.
public class AssSilkiePartyFinderAiTests
{
    // Under a blue tail the board marks two squares: beside the yellow puffs in the corners, and on the diagonals the yellow ones on
    // the sides did not jump to.
    [TestCase(AssTetheredPuffs.CornersBlueNorthEast, -1f)]
    [TestCase(AssTetheredPuffs.CornersBlueNorthWest, 1f)]
    [TestCase(AssTetheredPuffs.SidesBlueNorthSouth, 1f)]
    [TestCase(AssTetheredPuffs.SidesBlueEastWest, -1f)]
    public void UnderABlueTailTheyFinishOnTheMarkedSquares(AssTetheredPuffs puffs, float north)
    {
        Vector2[] marked = [new(north * 6.6f, -6.6f), new(-north * 6.6f, 6.6f)];
        var starts = AssSilkieParts.FightClock(AssSilkiePart.FirstTethers);
        List<Vector2> stood = [];
        Play(AssSilkiePart.FirstTethers, Random.Shared.Next(), o => (o.TethersTail, o.TetheredPuffs) = (AssSuds.Blue, puffs), stopAt: 127f - starts,
            probe: p => { if (p.Crossed(126.8f - starts)) stood = All.Select(role => p.Member(role)!.Position.Flat()).ToList(); });

        Assert.That(stood.Select(spot => marked.Min(square => Vector2.Distance(square, spot))), Has.All.LessThan(1.6f), string.Join(" ", stood));
    }

    // The melee takes the line up to the southern wall, where the bots have less than their seven yalms left ahead of her.
    [Test]
    public void TheySpreadRoundHerOnTheFloorHoweverFarOutSheLands()
    {
        var starts = AssSilkieParts.FightClock(AssSilkiePart.FirstTethers);
        List<Vector2> stood = [];
        var run = Play(AssSilkiePart.FirstTethers, Random.Shared.Next(), o =>
        {
            Rolled(o);
            o.SecondSoapOn = MeleeDpsA;
        }, MeleeDpsA, [new Takeover(134.5f - starts, new(0f, 15f))], 143.5f - starts, passes: false,
            probe: p => { if (p.Crossed(143.0f - starts)) stood = All.Where(role => role != MeleeDpsA).Select(role => p.Member(role)!.Position.Flat()).ToList(); });

        Assert.That(stood.Select(spot => MathF.Max(MathF.Abs(spot.X), MathF.Abs(spot.Y))), Has.All.LessThan(19.6f), string.Join(" ", stood));
        Assert.That(run.Failures, Has.None.Contains("purple border"));
    }

    // Into the dry column by the northern or the southern wall, or to the other corner, as a tank may take her.
    [TestCase(AssColumn.Second, -4f, -16.7f)]
    [TestCase(AssColumn.Third, 4f, -16.7f)]
    [TestCase(AssColumn.Third, 4f, 16.7f)]
    [TestCase(AssColumn.First, -18.3f, -16.7f)]
    [TestCase(AssColumn.First, 18.3f, -16.7f)]
    public void AtTheLastCrossesTheyFollowHerWhereverAHumanTankTakesHer(AssColumn dry, float x, float z)
    {
        var starts = AssSilkieParts.FightClock(AssSilkiePart.Ewers);
        var run = Play(AssSilkiePart.Ewers, Random.Shared.Next(), o =>
        {
            Rolled(o);
            o.DryColumn = dry;
        }, MainTank, [new Takeover(213.5f - starts, null)], 234f - starts, passes: false, probe: p =>
        {
            if (p.Time > 214f - starts && p.Time < 233f - starts) Walk(p.Member(MainTank)!, new(x, z), p.Time - 213.98f + starts);
        });

        Assert.That(run.Failures.Where(failure => !failure.StartsWith("Tank")), Is.Empty);
    }

    private static void Walk(SimCharacter tank, Vector2 to, float since)
    {
        var at = tank.Position.Flat();
        var far = Vector2.Distance(at, to);
        if (since <= 0f || far < 0.01f) return;
        tank.SetPosition(new Placement((at + (to - at) / far * MathF.Min(far, 6f / 60f)).OnTheFloor(), 0f));
    }
}
