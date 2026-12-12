using AnoMech.Scenarios.Ucob;

namespace AnoMech.Tests;

// Checks NoirMech's UCoB values, UNVERIFIED or settled, against the pulls of a folder of ACT network logs (CLAUDE.md's
// "Pull-log report" says how to run it). The report goes to the test run's output folder, never the repo.
public class UcobPullLogReport
{
    [Explicit]
    [Test]
    public void UcobUnverifiedValues()
    {
        if (TestContext.Parameters.Get("PullLogs") is not { Length: > 0 } folder)
        {
            Assert.Ignore("Set the PullLogs parameter to a folder of ACT network logs.");
            return;
        }
        var logs = PullLogFolders.Logs(folder);
        Assert.That(logs, Is.Not.Empty, $"No Network_*.log in {folder}.");

        var measures = Measures();
        var pulls = new List<UcobPull>();
        var quiet = new List<string>();
        foreach (var pull in logs.SelectMany(log => ActLog.Pulls(log, UcobZone.Instance.TerritoryId)))
        {
            var ucob = new UcobPull(pull);
            if (!ucob.TheFightActed)
            {
                quiet.Add(pull.ToString());
                continue;
            }
            pulls.Add(ucob);
            foreach (var measure in measures) measure.Observe(ucob);
        }

        var report = PullLogReportText.Write("UCoB pull-log report: NoirMech's values, UNVERIFIED or settled, against real pulls",
                                             logs, PullsFound(pulls, quiet), Notes, measures.SelectMany(m => m.Findings()).ToList());
        var path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "pull-logs", "ucob-unverified.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, report);
        TestContext.Out.WriteLine(report);
        TestContext.Out.WriteLine($"Written to {path}");
    }

    internal static IUcobPullLogMeasures[] Measures() =>
    [
        new UcobP1TimelinePullLogs(),
        new UcobP2TimelinePullLogs(),
        new UcobP3TimelinePullLogs(),
        new UcobP3AutosPullLogs(),
        new UcobP4TimelinePullLogs(),
        new UcobP5TimelinePullLogs(),
        new UcobSwingsPullLogs(),
    ];

    private static readonly string[] Notes =
    [
        "Times are seconds into a part of a phase, on the part's own clock as the scenario counts it; a row names its",
        "clock: P1's from the combat flag, then N1 and N2 from each neurolink's appearing; P2's N from Heavensfall's hit",
        "and D from the first divebomb marker; P3's T from Seventh Umbral Era's hit, Q, B, F, H, TS and GO from each trio's",
        "bar; P4's A from Bahamut Prime's favour landing; P5's M from the first Morn Afah's bar (the run starts 5.04 s",
        "before it), and each Akh Morn's and the enrage's follow-up hits from their own first hit. A bar is timed by its",
        "cast line, anything else by its ability line, a head marker or a tether by its own line, a turn to targetable by",
        "its line, an actor or an object appearing by its add line. Lines under 0.2 s apart are one event. Lines are read",
        "on ACT's own stamps, the ones written from the client's memory (the combat flag, an add line) left where ACT put",
        "them, a few tenths of a second ahead of the packets', as the scenarios' times were measured. A pull that ended",
        "before an event leaves that row out.",
    ];

    private static IEnumerable<string> PullsFound(List<UcobPull> pulls, List<string> quiet)
    {
        yield return $"UCoB pulls: {pulls.Count}.";
        foreach (var phase in pulls.GroupBy(p => p.Reached).OrderBy(g => g.Key))
            yield return $"  reached {phase.Key}: {phase.Count()}";
        if (quiet.Count > 0)
            yield return $"Left out, {quiet.Count} combat segments where nothing of the fight cast or used an ability: {string.Join(", ", quiet)}";
    }
}

internal interface IUcobPullLogMeasures
{
    void Observe(UcobPull pull);
    IEnumerable<LogFinding> Findings();
}
