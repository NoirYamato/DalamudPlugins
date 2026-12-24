using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Map;

namespace AnoMech.Tests;

public class WayRoundTests
{
    private const float Margin = 0.6f, Frame = 0.05f;

    // A middle with a cubby in the west half of its north side and one in the north half of its east side.
    private static readonly JoinedRectanglesArena Floor = new(
        new FloorPiece(West: -10f, East: 10f, North: -10f, South: 10f),
        new FloorPiece(West: -10f, East: 0f, North: -20f, South: -10f),
        new FloorPiece(West: 10f, East: 20f, North: -10f, South: 0f));

    private static WayRound Over(IArenaShape floor, params Hole[] holes) =>
        new(floor, floor is JoinedRectanglesArena joined ? joined.Bends(Margin + 0.1f) : [], holes, Margin);

    // How a bot that asks again and again gets there, and how far it walked.
    private static float Walked(WayRound ways, IArenaShape floor, Vector2 from, Vector2 to, params Hole[] holes)
    {
        var (at, far) = (from, 0f);
        for (var step = 0; step < 2000 && Vector2.Distance(at, to) > 0.01f; step++)
        {
            var next = ways.Next(at, to);
            var gone = MathF.Min(Vector2.Distance(at, next), AiManager.RunSpeed * Frame);
            if (gone > 0f) at += Vector2.Normalize(next - at) * gone;
            far += gone;
            Assert.That(floor.IsOutside(at.OnTheFloor()), Is.False, $"off the floor at {at}");
            foreach (var hole in holes) Assert.That(Vector2.Distance(at, hole.Middle), Is.GreaterThan(hole.Radius), $"in the hole at {at}");
        }
        Assert.That(Vector2.Distance(at, to), Is.LessThan(0.02f), $"still at {at}");
        return far;
    }

    [Test]
    public void WithNothingInTheWayItGoesStraight()
        => Assert.That(Over(Floor).Next(new(-8f, 8f), new(8f, -8f)), Is.EqualTo(new Vector2(8f, -8f)));

    [Test]
    public void ItGoesRoundTheCornersFromOneCubbyToTheOther()
    {
        var far = Walked(Over(Floor), Floor, new(-5f, -18f), new(18f, -5f));
        Assert.That(far, Is.LessThan(30f), "no further than it has to: past one bend and in past the other");
    }

    [Test]
    public void ItGoesRoundAHole()
    {
        var hole = new Hole(new(0f, 1f), 4f);
        var floor = new SquareArena(20f);
        var far = Walked(Over(floor, hole), floor, new(-12f, 0f), new(12f, 0f), hole);
        Assert.That(far, Is.InRange(24.5f, 27.5f));
    }

    // Between two holes with less room than it likes, but room.
    [Test]
    public void ItTakesATightWayWhereThereIsNoOther()
    {
        var floor = new JoinedRectanglesArena(new FloorPiece(-10f, 10f, -2f, 2f));
        Hole[] holes = [new(new(0f, -2.4f), 2f), new(new(0f, 2.4f), 2f)];
        Walked(Over(floor, holes), floor, new(-8f, 0f), new(8f, 0f), holes);
    }

    // A bot whose spot is by the edge gets all the way to it.
    [Test]
    public void ItGoesToASpotByTheEdge()
        => Walked(Over(Floor), Floor, new(8f, 8f), new(-9.8f, -19.8f));

    [Test]
    public void WithNoWayAtAllItGoesStraight()
    {
        var apart = new JoinedRectanglesArena(new FloorPiece(-10f, -5f, -5f, 5f), new FloorPiece(5f, 10f, -5f, 5f));
        Assert.That(Over(apart).Next(new(-8f, 0f), new(8f, 0f)), Is.EqualTo(new Vector2(8f, 0f)));
    }
}
