using AnoMech.Scenarios.Tea;

namespace AnoMech.Tests;

// Checks NoirMech's TEA values, UNVERIFIED or settled, against the pulls of a folder of ACT network logs, and measures
// what the fight does that no scenario plays yet (CLAUDE.md's "Pull-log report" says how to run it). The report goes to
// the test run's output folder, never the repo.
public class TeaPullLogReport
{
    [Explicit]
    [Test]
    public void TeaUnverifiedValues()
    {
        if (TestContext.Parameters.Get("PullLogs") is not { Length: > 0 } folder)
        {
            Assert.Ignore("Set the PullLogs parameter to a folder of ACT network logs.");
            return;
        }
        var logs = Directory.GetFiles(folder, "Network_*.log").Order().ToList();
        Assert.That(logs, Is.Not.Empty, $"No Network_*.log in {folder}.");

        var measures = Measures();
        var pulls = new List<TeaPull>();
        var quiet = new List<string>();
        foreach (var pull in logs.SelectMany(log => ActLog.Pulls(log, TeaZone.Instance.TerritoryId)))
        {
            var tea = new TeaPull(pull);
            if (!tea.TheFightActed)
            {
                quiet.Add(pull.ToString());
                continue;
            }
            pulls.Add(tea);
            foreach (var measure in measures) measure.Observe(tea);
        }

        var report = PullLogReportText.Write("TEA pull-log report: NoirMech's values, UNVERIFIED or settled, against real pulls",
                                             logs, PullsFound(pulls, quiet), Notes, measures.SelectMany(m => m.Findings()).ToList());
        var path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "pull-logs", "tea-unverified.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, report);
        TestContext.Out.WriteLine(report);
        TestContext.Out.WriteLine($"Written to {path}");
    }

    internal static ITeaPullLogMeasures[] Measures() =>
    [
        new TeaP1TimelinePullLogs(),
        new TeaP1ActorsPullLogs(),
        new TeaP1ProteanPullLogs(),
        new TeaP1HandPullLogs(),
        new TeaP1DollsPullLogs(),
        new TeaP1DrainagePullLogs(),
        new TeaP1LimitCutPullLogs(),
        new TeaP1DeathsPullLogs(),
        new TeaP2TimelinePullLogs(),
        new TeaP2BossesPullLogs(),
        new TeaP2NisiPullLogs(),
        new TeaP2CompressedPullLogs(),
        new TeaP2ChakramsPullLogs(),
        new TeaP2TornadoesPullLogs(),
        new TeaP2MissileCommandPullLogs(),
        new TeaP2VerdictPullLogs(),
        new TeaP2SuperJumpPullLogs(),
        new TeaP2DeathsPullLogs(),
        new TeaP3TimelinePullLogs(),
        new TeaP3ConesPullLogs(),
        new TeaP3JudgmentPullLogs(),
        new TeaP3DeathsPullLogs(),
        new TeaP4OpeningPullLogs(),
        new TeaP4TimelinePullLogs(),
        new TeaP4FinalWordPullLogs(),
        new TeaP4OpticalSightPullLogs(),
        new TeaP4AlphaPullLogs(),
        new TeaP4BetaPullLogs(),
        new TeaP4BustersPullLogs(),
        new TeaP4DeathsPullLogs(),
    ];

    private static readonly string[] Notes =
    [
        "Times are seconds from the game's combat flag coming up (the 260 line), or from the cast a row names. A pull the",
        "log joined late is left out of the times from the flag. The lines written from the client's memory (the flag, a",
        "combatant joining or leaving, every 261 line) are stamped earlier than the packet lines written around them: each",
        "pull's own lag is measured and those lines moved by it, so every time here is on the packets' clock, and \"appears\"",
        "is good to about a tenth of a second. The flag comes up as the first action lands on the Living Liquid. A boss's",
        "own position and facing on a cast (263 line), an ability or a move is the server's, exact to about 0.03 y; so is a",
        "server placement (271 line). Positions of the players are the logging client's: a distance between players, or a",
        "player's bearing from a boss a few yalms away, is good to about a yalm, and worse for a player on the run. Hit",
        "points are read from the last line that carries them, up to a second old.",
        "P2's times are on the fight's own clock, K: seconds from J Kick's ability line, as the scenario lays its parts out",
        "from it (a part's line \"start + t\" is the part's place on that clock plus t). P1's measures read what came before",
        "J Kick. An actor or an object \"appears\" on the client's add line, which a spawn reaches 0.1 to 0.45 s after the",
        "server made it. A player the logging client draws is drawn late: a walker passes a spot about a tenth of a second",
        "after the server has it there.",
        "P3's times are on its own clock, S: seconds from Temporal Stasis's cast line, as the scenario lays its parts out",
        "from it; each kind of event is numbered within the part it falls in, by where the parts start on S.",
        "P4's times are on its own clock, P: seconds from Perfect Alexander's first targetable line, as the scenario lays",
        "its parts out from it. His clones share his base; a projection or a clone may reach the log by memory lines alone.",
    ];

    private static IEnumerable<string> PullsFound(List<TeaPull> pulls, List<string> quiet)
    {
        yield return $"TEA pulls: {pulls.Count}.";
        foreach (var pull in pulls)
            yield return $"  {pull.Name}: {pull.Lasted}{(pull.LoggedFromItsStart ? "" : ", joined after its start")}, reached {pull.Reached}"
                         + $"; memory lines {Spread.F(pull.MemoryLag.TotalSeconds)} s behind";
        if (quiet.Count > 0)
            yield return $"Left out, {quiet.Count} combat segments where nothing of the fight cast or used an ability: {string.Join(", ", quiet)}";
    }
}

internal interface ITeaPullLogMeasures
{
    void Observe(TeaPull pull);
    IEnumerable<LogFinding> Findings();
}
