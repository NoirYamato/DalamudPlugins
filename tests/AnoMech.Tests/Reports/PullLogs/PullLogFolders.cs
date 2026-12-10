namespace AnoMech.Tests;

// The logs a report reads: every Network_*.log in each folder the PullLogs parameter names, the folders separated by
// ';' (ACT's own folder and the archive its older logs were moved to, say), each log once, in name order.
internal static class PullLogFolders
{
    public static List<string> Logs(string folders)
        => folders.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                  .SelectMany(folder => Directory.GetFiles(folder, "Network_*.log"))
                  .DistinctBy(Path.GetFullPath)
                  .OrderBy(Path.GetFileName, StringComparer.Ordinal)
                  .ToList();
}
