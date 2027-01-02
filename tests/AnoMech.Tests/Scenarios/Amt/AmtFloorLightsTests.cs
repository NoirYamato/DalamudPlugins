using System.Globalization;
using AnoMech.Scenarios.Amt.Darya;
using AnoMech.Scenarios.Amt.Pari;
using AnoMech.Scenarios.Amt.Swordmaster;

namespace AnoMech.Tests;

// A beat sent as an object spawns is lost on the client, so what is lit by a later start has to be spawned lit.
public class AmtFloorLightsTests
{
    [TestCase(AmtDaryaPart.Pull, 13.8f)]
    [TestCase(AmtDaryaPart.AlluringOrder, null)]
    [TestCase(AmtDaryaPart.SeaShackles, null)]
    public void TheWaterRisesPastDaryasEdge(AmtDaryaPart part, float? rises)
    {
        var rows = AmtDaryaScenarioTests.Play(part, Random.Shared.Next(), AmtDaryaScenarioTests.Rolled, stopAt: 20f).Rows;

        Lights(rows, AmtDaryaConstants.EObjId.WaterPastTheEdge, rises);
    }

    [TestCase(AmtPariPart.Pull, 14.8f)]
    [TestCase(AmtPariPart.Wheel, null)]
    [TestCase(AmtPariPart.CharmedFlight, null)]
    public void ParisEdgeGlows(AmtPariPart part, float? glows)
    {
        var rows = AmtPariScenarioTests.Play(part, Random.Shared.Next(), AmtPariScenarioTests.Rolled, stopAt: 20f).Rows;

        Lights(rows, AmtPariConstants.EObjId.GlowingEdge, glows);
    }

    [TestCase(AmtSwordmasterPart.Pull, 16.2f, 120.9f)]
    [TestCase(AmtSwordmasterPart.Echoes, null, 120.9f)]
    [TestCase(AmtSwordmasterPart.Lava, null, 120.9f)]
    [TestCase(AmtSwordmasterPart.ThirdQuartering, null, null)]
    [TestCase(AmtSwordmasterPart.Plummets, null, null)]
    public void TheSwordmastersEdgeAndHisLavaBurn(AmtSwordmasterPart part, float? edge, float? lava)
    {
        var starts = AmtSwordmasterParts.FightClock(part);
        var rows = AmtSwordmasterScenarioTests.Play(part, Random.Shared.Next(), AmtSwordmasterScenarioTests.Rolled).Rows;

        Assert.Multiple(() =>
        {
            Lights(rows, AmtSwordmasterConstants.EObjId.BurningEdge, edge - starts);
            Lights(rows, AmtSwordmasterConstants.EObjId.Lava, lava - starts, 225.2f - starts);
            Assert.That(rows.Where(r => r["kind"] == "map_effect"), Is.Empty, "the duty's slots are all in another room");
        });
    }

    // In seconds of the run; with no time to light up at, it is lit as it spawns.
    private static void Lights(IReadOnlyList<Dictionary<string, string>> rows, uint eObjId, float? from, float? until = null)
    {
        var spawn = rows.Single(r => r["kind"] == "eobj_spawn" && r["id"] == $"{eObjId}");
        var beats = rows.Where(r => r["actor_name"] == $"EObj{eObjId}" && r["kind"] == "ac").ToList();

        Assert.Multiple(() =>
        {
            Assert.That(Time(spawn), Is.Zero.Within(0.05f));
            Assert.That(spawn["detail"], Does.Contain($"timeline_state={(from is null ? 1 : 4)} "));
            Assert.That(beats.Select(r => r["p"]), Is.EqualTo(new[] { from is null ? null : "0x1,0x2", until is null ? null : "0x4,0x8" }.OfType<string>()));
            Assert.That(beats.Select(Time), Is.EqualTo(new[] { from, until }.OfType<float>()).Within(0.05f));
        });
    }

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);
}
