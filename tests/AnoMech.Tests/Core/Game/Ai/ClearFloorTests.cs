using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ass.Silkie;

namespace AnoMech.Tests;

public class ClearFloorTests
{
    private const float Step = 0.5f, Margin = 1f;

    private static readonly SquareArena Square = new(20f);

    [SetUp]
    public void InstallGame() => FakeGame.Install();

    // Ten yalms wide, from wall to wall both ways.
    private static AoeQuery Cross(Vector2 at) => new(AssSilkieConstants.ActionId.SpreeCross, new Placement(at.OnTheFloor(), 0f));

    private static AoeQuery DonutRound(Vector2 at) => new(AssSilkieConstants.ActionId.SpreeDonut, new Placement(at.OnTheFloor(), 0f), size: 5f);

    [Test]
    public void AClearWishIsItsOwnSpot()
    {
        var wish = new Vector2(7.1f, 7.3f);
        Assert.That(new ClearFloor([Cross(Vector2.Zero)], Square, Vector2.Zero, 15f, Step, Margin).Nearest(wish), Is.EqualTo(wish));
        Assert.That(new ClearFloor([], Square, Vector2.Zero, 15f, Step, Margin).Nearest(wish), Is.EqualTo(wish));
    }

    // A cross's corner is five yalms out on both axes, and a yalm more to spare.
    [Test]
    public void AWishInAnAreaMovesToTheNearestSpotWithTheMargin()
        => Assert.That(new ClearFloor([Cross(Vector2.Zero)], Square, Vector2.Zero, 15f, Step, Margin).Nearest(new Vector2(4f, 5f)), Is.EqualTo(new Vector2(6f, 6f)));

    // In the donut's hole beside the cross's arms no spot has five to spare, and the best has 3.8.
    [Test]
    public void WithNoSpotWideEnoughTheBestAreTaken()
    {
        AoeQuery[] areas = [DonutRound(Vector2.Zero), Cross(new Vector2(8f, 8f))];
        var spot = new ClearFloor(areas, Square, Vector2.Zero, 5f, Step, margin: 5f).Nearest(new Vector2(2f, 2f));

        Assert.That(areas.Select(area => area.SignedDistance(spot.OnTheFloor())), Has.All.GreaterThan(3.2f));
    }

    [Test]
    public void ItKeepsOffTheEdge()
    {
        var spot = new ClearFloor([Cross(new Vector2(14.5f, 14.5f))], Square, new Vector2(18f, 18f), 6f, Step, Margin).Nearest(new Vector2(21f, 21f));

        Assert.That(new[] { spot.X, spot.Y }, Has.All.LessThanOrEqualTo(19.3f));
    }
}
