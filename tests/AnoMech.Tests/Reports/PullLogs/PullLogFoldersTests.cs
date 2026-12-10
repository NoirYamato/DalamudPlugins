namespace AnoMech.Tests;

public class PullLogFoldersTests
{
    [Test]
    public void ReadsActsLogsAndTheArchivesOnceEachOldestDayFirst()
    {
        var root = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"pull-log-folders-{Guid.NewGuid():N}");
        var act = Directory.CreateDirectory(Path.Combine(root, "FFXIVLogs")).FullName;
        var archive = Directory.CreateDirectory(Path.Combine(act, "fflogsarchive")).FullName;
        try
        {
            File.WriteAllText(Path.Combine(act, "Network_30307_20261209.log"), "x");
            File.WriteAllText(Path.Combine(act, "Network_30307_20261207.log"), "x");
            File.WriteAllText(Path.Combine(act, "notes.log"), "x");
            File.WriteAllText(Path.Combine(archive, "Archive-20261205T214603Z-Network_30307_20261205.log"), "x");
            File.WriteAllText(Path.Combine(archive, "Archive-20250513T101010Z-Network_7000_20250513.log"), "x");
            // The same day archived while ACT's copy went on growing: the longer is read.
            File.WriteAllText(Path.Combine(archive, "Archive-20261207T120000Z-Network_30307_20261207.log"), "xxxx");

            var logs = PullLogFolders.Logs($"{act}; {archive}").Select(Path.GetFileName).ToList();

            Assert.That(logs, Is.EqualTo(new[]
            {
                "Archive-20250513T101010Z-Network_7000_20250513.log",
                "Archive-20261205T214603Z-Network_30307_20261205.log",
                "Archive-20261207T120000Z-Network_30307_20261207.log",
                "Network_30307_20261209.log",
            }));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
