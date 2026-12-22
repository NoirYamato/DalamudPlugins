using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Tests;

public class UmadMenuTests
{
    [Test]
    public void EachPhaseBuiltIsOneEntryAheadOfTheDrillsLeft()
    {
        var umad = ScenarioCatalog.Create().Scenarios.Where(s => s.Phase.Zone == UmadZone.Instance).Select(s => s.FullName());

        Assert.That(umad.Take(2), Is.EqualTo(new[] { "Dancing Mad — P1 Kefka", "Dancing Mad — P2 Forsaken Kefka" }));
        Assert.That(umad.Count(name => name.Contains(" — P1 ") || name.Contains(" — P2 ")), Is.EqualTo(2));
    }
}
