using System.Numerics;
using AnoMech.Core.Map;

namespace AnoMech.Tests;

public class JoinedRectanglesArenaTests
{
    // A middle with a cubby in the west half of its north side.
    private static readonly JoinedRectanglesArena Floor = new(
        new FloorPiece(West: -10f, East: 10f, North: -10f, South: 10f),
        new FloorPiece(West: -10f, East: 0f, North: -20f, South: -10f));

    [TestCase(0f, 0f, false)]
    [TestCase(9.9f, 9.9f, false)]
    [TestCase(10.1f, 0f, true)]
    [TestCase(-5f, -19.9f, false)]
    [TestCase(-5f, -20.1f, true)]
    [TestCase(-5f, -10f, false, TestName = "Where two pieces meet is floor")]
    [TestCase(5f, -10.1f, true)]
    [TestCase(0.1f, -15f, true)]
    [TestCase(-10.1f, -15f, true)]
    public void OnlyThePiecesAreFloor(float x, float z, bool outside)
        => Assert.That(Floor.IsOutside(new Vector3(x, 0f, z)), Is.EqualTo(outside));

    // Not at the outer corners, nor along the wall the two pieces share.
    [Test]
    public void ItBendsWhereACornerSticksIntoIt()
        => Assert.That(Floor.Bends(0.5f), Is.EqualTo(new[] { new Vector2(-0.5f, -9.5f) }));

    [Test]
    public void ASingleRectangleHasNoBend()
        => Assert.That(new JoinedRectanglesArena(new FloorPiece(-5f, 5f, -5f, 5f)).Bends(0.5f), Is.Empty);
}
