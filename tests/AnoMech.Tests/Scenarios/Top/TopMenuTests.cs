using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;

namespace AnoMech.Tests;

public class TopMenuTests
{
    [Test]
    public void EachPhaseIsOneEntryUnderTheFightsOwnNameForIt()
    {
        var top = ScenarioCatalog.Create().Scenarios.Where(s => s.Phase.Zone == TopZone.Instance).Select(s => s.FullName());

        Assert.That(top, Is.EqualTo(new[]
        {
            "The Omega Protocol — P1 Omega",
            "The Omega Protocol — P2 Omega-M and Omega-F",
            "The Omega Protocol — P3 Omega Reconfigured",
            "The Omega Protocol — P4 Blue Screen",
            "The Omega Protocol — P5 Run: Dynamis",
            "The Omega Protocol — P6 Alpha Omega",
        }));
    }
}
