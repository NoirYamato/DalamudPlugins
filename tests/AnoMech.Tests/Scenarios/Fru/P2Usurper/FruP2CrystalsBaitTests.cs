using System.Numerics;
using static AnoMech.Tests.FruP2CrystalsRun;

namespace AnoMech.Tests;

// How the ranged bots bait Sinbound Blizzard III in the crystals' intermission: from behind their crystal of darkness,
// so that the fan goes straight out to the wall between two crystals of light; a step aside while it is up; and back.
public class FruP2CrystalsBaitTests
{
    private const int Waves = 6;
    private const float StraightOut = 5f;
    private const float TheSameSpot = 0.3f;
    private const float RoomForTheMelee = 4f;
    private const float RoomAsideTheFan = 0.6f;

    private static IReadOnlyList<SinboundFan> Fans(int seed)
    {
        var (run, fans) = Play(seed);
        Assert.That(run.Passed, run.ToString);
        Assert.That(fans, Has.Count.EqualTo(Waves * 4), "fans landed");
        return fans;
    }

    [Test]
    public void EveryFanGoesStraightOutPastTheOneWhoseCrystalItIs([Range(1, 8)] int seed)
        => Assert.Multiple(() =>
        {
            foreach (var fan in Fans(seed))
            {
                Assert.That(fan.Baiter, Is.EqualTo(OfDarkness(fan.Crystal)), $"wave {fan.Wave + 1}, crystal {fan.Crystal}: who baits it");
                Assert.That(fan.OffStraightOut, Is.Zero.Within(StraightOut), $"wave {fan.Wave + 1}, {fan.Baiter}: degrees off straight out");
            }
        });

    [Test]
    public void EachBaitsEveryFanFromTheSameSpot([Range(1, 8)] int seed)
        => Assert.Multiple(() =>
        {
            foreach (var mine in Fans(seed).GroupBy(fan => fan.Baiter))
            {
                var first = mine.MinBy(fan => fan.Wave)!.BaitedAt;
                Assert.That(mine.Select(fan => Vector3.Distance(fan.BaitedAt, first)).Max(), Is.LessThan(TheSameSpot), $"{mine.Key}: yalms from its first spot");
            }
        });

    [Test]
    public void NoFanComesNearAMeleeAndItsBaiterIsOutInTime([Range(1, 8)] int seed)
        => Assert.Multiple(() =>
        {
            foreach (var fan in Fans(seed))
            {
                foreach (var (seat, near) in fan.Nearest.Where(at => AtACrystalOfLight(at.Key)))
                    Assert.That(near, Is.GreaterThan(RoomForTheMelee), $"wave {fan.Wave + 1}, crystal {fan.Crystal}: {seat} while it is up");
                Assert.That(fan.AsItLands[fan.Baiter], Is.GreaterThan(RoomAsideTheFan), $"wave {fan.Wave + 1}: {fan.Baiter} as it lands");
            }
        });
}
