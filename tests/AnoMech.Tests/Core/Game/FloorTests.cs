using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Tests;

public class FloorTests
{
    [Test]
    public void TheWayToTheWallEndsAtTheNearerOfTheTwo()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new Vector2(3f, 0f).ToTheWall(Vector2.UnitX, 15f, 20f), Is.EqualTo(12f).Within(0.001f));
            Assert.That(new Vector2(3f, 5f).ToTheWall(-Vector2.UnitY, 15f, 20f), Is.EqualTo(25f).Within(0.001f));
            Assert.That(new Vector2(10f, 0f).ToTheWall(Vector2.Normalize(Vector2.One), 15f, 20f), Is.EqualTo(5f * MathF.Sqrt(2f)).Within(0.001f));
        });
    }

    [Test]
    public void PastTheWallThereIsNoWayLeft()
        => Assert.That(new Vector2(16f, 0f).ToTheWall(Vector2.UnitX, 15f, 20f), Is.Zero);
}
