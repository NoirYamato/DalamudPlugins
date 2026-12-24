using System.Numerics;
using AnoMech.Scenarios.Aai.Statice;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Tests;

public class AaiDartboardTests
{
    private static Vector2 Inner(int slice) => Geometry.At(30f * slice + 15f, 8f);

    private static Vector2 Outer(int slice) => Geometry.At(30f * slice + 15f, 15f);

    // The outer ring reads yellow, blue, red from the north on, the inner one blue, red, yellow.
    [Test]
    public void TheColoursRunRoundBothRings()
    {
        for (var slice = 0; slice < 12; slice++)
            Assert.That((AaiDartboard.ColourAt(Outer(slice)), AaiDartboard.ColourAt(Inner(slice))), Is.EqualTo(((AaiColour)(slice % 3), (AaiColour)((slice + 1) % 3))), $"slice {slice}");
    }

    // So three cells of three colours meet round every end of the line between the rings.
    [Test]
    public void EveryLineHasAllThreeColoursBesideIt()
    {
        for (var line = 0; line < 12; line++)
            Assert.That(new[] { Outer(line), Outer(line + 11), Inner(line), Inner(line + 11) }.Select(AaiDartboard.ColourAt).Distinct().Count(), Is.EqualTo(3), $"line {line}");
    }

    [Test]
    public void DartsMissOnASharedColourAndOnTheForbiddenOne()
    {
        Assert.Multiple(() =>
        {
            Assert.That(AaiDartboard.Faults([Outer(0), Outer(1), Outer(2)], null), Is.Empty);
            Assert.That(AaiDartboard.Faults([Outer(0), Inner(2), Outer(2)], null), Is.EqualTo(new[] { AaiColour.Yellow }));
            Assert.That(AaiDartboard.Faults([Outer(1), Outer(2)], AaiColour.Yellow), Is.Empty);
            Assert.That(AaiDartboard.Faults([Outer(0), Outer(2)], AaiColour.Yellow), Is.EqualTo(new[] { AaiColour.Yellow }));
        });
    }

    // One of the three arms starts between the two colours that are allowed, on whichever line the first of them lies.
    [Test]
    public void AnArmAlwaysStartsBetweenTheAllowedColours([Values] AaiColour forbidden, [Values(0, 1, 2, 3)] int line, [Values] AaiTurn turn)
    {
        var arms = new AaiArms(line, turn);
        var between = arms.BetweenTheAllowed(forbidden);
        Assert.That(Enumerable.Range(0, AaiArms.Count).Select(arm => arms.Bearing(arm, 0)), Has.Member(between));
        Assert.That(new[] { -15f, 15f }.Select(off => AaiDartboard.ColourAt(Geometry.At(between + off, 15f))), Has.No.Member(forbidden));
    }

    [Test]
    public void TheArmsTurnTenDegreesAStep()
    {
        Assert.That(new AaiArms(1, AaiTurn.Clockwise).Bearing(0, 3), Is.EqualTo(60f));
        Assert.That(new AaiArms(1, AaiTurn.Counterclockwise).Bearing(1, 3), Is.EqualTo(120f));
        Assert.That(new AaiArms(0, AaiTurn.Counterclockwise).Bearing(0, 1), Is.EqualTo(350f));
    }
}
