using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Tests;

public class UmadMenuTests
{
    [Test]
    public void EachPhaseBuiltIsOneEntryAheadOfTheDrillsLeft()
    {
        var umad = ScenarioCatalog.Create().Scenarios.Where(s => s.Phase.Zone == UmadZone.Instance).Select(s => s.FullName());

        Assert.That(umad.Take(4), Is.EqualTo(new[]
        {
            "Dancing Mad — P1 Kefka", "Dancing Mad — P2 Forsaken Kefka", "Dancing Mad — P3 Exdeath and Chaos",
            "Dancing Mad — P4 Kefka Says",
        }));
        Assert.That(umad.Count(name => !name.Contains(" — P5 ")), Is.EqualTo(4));
    }
}
