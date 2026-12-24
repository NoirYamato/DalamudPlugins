using System.Numerics;
using AnoMech.Scenarios.Ass.Gladiator;

namespace AnoMech.Tests;

public class AssVisagesTests
{
    private static readonly Vector2 NorthWest = new(-1f, -1f), NorthEast = new(1f, -1f), SouthWest = new(-1f, 1f), SouthEast = new(1f, 1f);
    private static readonly Vector2[] Quarters = [NorthWest, NorthEast, SouthWest, SouthEast];

    // Each quarter's safe cell, then the one two flames cross.
    private static readonly (Vector2 Safe, Vector2 Double, string Flames)[][] Seen =
    [
        [(new(-15, -15), new(-5, -5), "Gold Gold"), (new(15, -5), new(5, -15), "Gold Silver"), (new(-5, 5), new(-15, 15), "Silver Silver"), (new(5, 15), new(15, 5), "Gold Silver")],
        [(new(-5, -5), new(-15, -15), "Gold Gold"), (new(5, -15), new(15, -5), "Gold Silver"), (new(-15, 15), new(-5, 5), "Gold Silver"), (new(15, 5), new(5, 15), "Silver Silver")],
        [(new(-5, -5), new(-15, -15), "Gold Silver"), (new(5, -15), new(15, -5), "Silver Silver"), (new(-15, 5), new(-5, 15), "Gold Gold"), (new(15, 15), new(5, 5), "Gold Silver")],
        [(new(-5, -15), new(-15, -5), "Gold Silver"), (new(15, -5), new(5, -15), "Gold Gold"), (new(-15, 15), new(-5, 5), "Silver Silver"), (new(5, 5), new(15, 15), "Gold Silver")],
    ];

    [Test]
    public void EveryQuarterHasItsSafeCellAndItsDoubleOne([Range(0, 3)] int heads)
    {
        var visages = AssVisages.All[heads];

        Assert.Multiple(() =>
        {
            foreach (var (quarter, seen) in Quarters.Zip(Seen[heads]))
            {
                Assert.That(visages.SafeCell(quarter), Is.EqualTo(seen.Safe));
                Assert.That(visages.DoubleCell(quarter), Is.EqualTo(seen.Double));
                Assert.That(string.Join(" ", visages.FlamesOver(seen.Double).Order()), Is.EqualTo(seen.Flames));
            }
        });
    }

    // One gold twice, one silver twice and two of one each: what the four Fates ask for.
    [Test]
    public void TheDoubleCellsLiftEveryFate([Range(0, 3)] int heads)
    {
        var flames = Quarters.Select(quarter => string.Join(" ", AssVisages.All[heads].FlamesOver(AssVisages.All[heads].DoubleCell(quarter)).Order()));
        Assert.That(flames, Is.EquivalentTo(new[] { "Gold Gold", "Silver Silver", "Gold Silver", "Gold Silver" }));
    }

    [Test]
    public void AGoldHeadFacesItsFlameAndASilverOneAwayFromIt()
    {
        foreach (var head in AssVisages.All.SelectMany(visages => visages.Heads))
        {
            var faces = new Vector2(MathF.Sin(head.Rotation), MathF.Cos(head.Rotation));
            Assert.That(Vector2.Dot(faces, head.Fires), Is.EqualTo(head.Flame == AssFlame.Gold ? 1f : -1f).Within(0.001f));
        }
    }
}
