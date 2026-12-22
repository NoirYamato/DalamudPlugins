using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Tests;

public class UmadMenuTests
{
    [Test]
    public void EachPhaseBuiltIsOneEntryAheadOfTheDrillsLeft()
    {
        var umad = ScenarioCatalog.Create().Scenarios.Where(s => s.Phase.Zone == UmadZone.Instance).Select(s => s.FullName());

        Assert.That(umad.First(), Is.EqualTo("Dancing Mad — P1 Kefka"));
        Assert.That(umad.Count(name => name.Contains(" — P1 ")), Is.EqualTo(1));
    }
}
