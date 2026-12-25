using System.Globalization;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P3HelloWorld;
using AnoMech.Scenarios.Top.P3Monitors;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopP3Constants;

namespace AnoMech.Tests;

// Final Omega's auto-attacks through Hello World and Monitors, on the scenarios' clocks: Hello World's cast at 0.1,
// each Latent Defect's bar at 19.1, 40.1, 61.2 and 82.5, Critical Error's at 105.55; Monitors' Critical Error at 0.1,
// Oversampled Wave Cannon's bar at 19.4.
public class TopP3AutosTests
{
    // The clears' swings, put on Hello World's clock by Hello World's bar: four before the first Latent Defect, three
    // after each of the next three, and four between the last and Critical Error's bar (the one after it is Monitors' first).
    private static readonly float[] HelloWorldOpening = [8.17f, 11.20f, 14.22f, 17.26f];
    private static readonly float[] LatentDefectsAt = [19.1f, 40.1f, 61.2f, 82.5f];
    private const float CriticalErrorAt = 105.55f;

    // Monitors' three, by its Critical Error's bar.
    private static readonly float[] MonitorsSwings = [9.54f, 12.57f, 15.60f];

    [Test]
    public void HeSwingsAtTheMainTankAsTheClearsDoThroughHelloWorld()
    {
        var (swings, targets, mainTank) = Swings(typeof(TopP3HelloWorldScenario));

        Assert.That(swings.Take(HelloWorldOpening.Length), Is.EqualTo(HelloWorldOpening).Within(0.1f), string.Join(", ", swings));
        Assert.That(targets, Has.All.EqualTo(mainTank));
        Assert.Multiple(() =>
        {
            foreach (var at in LatentDefectsAt)
            {
                var resumesBy = at + P3AutoAttack.AfterLatentDefect - TimelineRun.FrameLate;
                Assert.That(swings.Where(swing => swing > at && swing < resumesBy), Is.Empty, $"a swing held by the Latent Defect at {at}");
            }
            for (var i = 1; i < swings.Length; i++)
                Assert.That(swings[i] - swings[i - 1], Is.GreaterThanOrEqualTo(P3AutoAttack.Every - TimelineRun.FrameLate),
                    $"swing {i + 1} after its last");
        });
        Assert.That(swings.Count(swing => swing > LatentDefectsAt[^1] && swing < CriticalErrorAt), Is.EqualTo(4), string.Join(", ", swings));
    }

    [Test]
    public void HeSwingsThreeTimesThroughMonitors()
    {
        var (swings, targets, mainTank) = Swings(typeof(TopP3MonitorsScenario));

        Assert.That(swings, Is.EqualTo(MonitorsSwings).Within(0.1f), string.Join(", ", swings));
        Assert.That(targets, Has.All.EqualTo(mainTank));
    }

    private static (float[] Swings, string[] Targets, string MainTank) Swings(Type scenario)
    {
        SimTimeline? timeline = null;
        var mainTank = "";
        var run = ScenarioRun.Execute(scenario, 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                if (mainTank.Length == 0 && p.World.Party.Get(MainTank) is { } tank) mainTank = $"{(ulong)tank.GameObjectId:X}";
            },
        });
        Assert.That(run.Passed, run.ToString);
        var rows = timeline!.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{P3ActionId.AutoAttack}")
            .OrderBy(r => float.Parse(r["t"], CultureInfo.InvariantCulture)).ToList();
        return (rows.Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture)).ToArray(), rows.Select(r => r["target"]).ToArray(), mainTank);
    }
}
