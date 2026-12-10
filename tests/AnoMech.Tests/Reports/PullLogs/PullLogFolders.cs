using System.Text.RegularExpressions;

namespace AnoMech.Tests;

// The logs a report reads: every ACT network log in each folder the PullLogs parameter names, the folders separated by
// ';' (ACT's own folder and the archive its older logs were moved to, say). ACT names its logs Network_<version>_<day>.log;
// the archive keeps that name behind a prefix of its own (Archive-<stamp>-Network_...). A log found under the same
// Network_ name twice is read once, the longer copy. They are read oldest day first.
internal static partial class PullLogFolders
{
    public static List<string> Logs(string folders)
        => folders.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                  .SelectMany(folder => Directory.GetFiles(folder, "*Network_*.log"))
                  .Where(path => NetworkName(path) is not null)
                  .GroupBy(path => NetworkName(path)!, StringComparer.OrdinalIgnoreCase)
                  .Select(same => same.OrderByDescending(path => new FileInfo(path).Length).First())
                  .OrderBy(path => Day(path), StringComparer.Ordinal)
                  .ThenBy(path => NetworkName(path), StringComparer.Ordinal)
                  .ToList();

    // The log's own name, Network_<version>_<day>.log, wherever it sits in the file's name.
    internal static string? NetworkName(string path)
        => Network().Match(Path.GetFileName(path)) is { Success: true } match ? match.Value : null;

    private static string Day(string path) => Network().Match(Path.GetFileName(path)) is { Success: true } match ? match.Groups["day"].Value : "";

    [GeneratedRegex(@"Network_\d+_(?<day>\d{8})\.log$", RegexOptions.IgnoreCase)]
    private static partial Regex Network();
}
