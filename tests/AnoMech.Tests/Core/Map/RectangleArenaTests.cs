using System.Numerics;
using AnoMech.Core.Map;

namespace AnoMech.Tests;

public class RectangleArenaTests
{
    [TestCase(0f, 0f, false)]
    [TestCase(14.9f, 19.9f, false)]
    [TestCase(-14.9f, -19.9f, false)]
    [TestCase(15.1f, 0f, true)]
    [TestCase(-15.1f, 0f, true)]
    [TestCase(0f, 20.1f, true)]
    [TestCase(0f, -20.1f, true)]
    public void EachSideIsItsOwnDistanceFromTheMiddle(float x, float z, bool outside)
        => Assert.That(new RectangleArena(15f, 20f).IsOutside(new Vector3(x, 0f, z)), Is.EqualTo(outside));
}
