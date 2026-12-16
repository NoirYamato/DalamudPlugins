using System.Globalization;
using System.Text.RegularExpressions;

namespace AnoMech.Tests;

// A part of a phase, on its own clock: from an event of the pull, as the scenario's constants count from it, for as
// long as its rows look.
internal sealed record UcobPart(string Name, string Clock, Func<UcobPull, DateTimeOffset?> Start, double Lasts)
{
    // The n-th time of a list, counted from 1.
    public static DateTimeOffset? Nth(List<DateTimeOffset> times, int n) => times.Count >= n ? times[n - 1] : null;
}

// An event the sim plays a time into its part: the constant that holds the time, and the pull's events of its kind, the
// occurrence-th within the part held against it.
internal sealed partial record UcobTimelineRow(string Name, UcobPart Part, double Sim, string Path, string Constant,
                                               Func<UcobPull, List<DateTimeOffset>> Events, int Occurrence = 1)
{
    // A row the party's damage can bring early (a boss that moves on as her health crosses a threshold), where the sim
    // plays a party that pushes nothing early: held only against the pulls that played this earlier row of its part
    // first, which a push skips. The pulls left out are listed apart.
    public UcobTimelineRow? PlayedFirst { get; init; }

    // A row timed by the last literal of the line it points at, plus what the sim adds to it: "Neurolink1 + 8.57f" is
    // 8.57 into the part that counts from the first neurolink. The line and the time can't part: an edit to the literal
    // leaves the line unfound.
    public static UcobTimelineRow Literal(string name, UcobPart part, string path, string text, Func<UcobPull, List<DateTimeOffset>> events,
                                         int occurrence = 1, double plus = 0)
        => new(name, part, LiteralOf(text) + plus, path, text, events, occurrence);

    // The last literal of a line's text.
    public static double LiteralOf(string text) => double.Parse(Literals().Matches(text)[^1].Groups[1].Value, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"(\d+(?:\.\d+)?)f")]
    private static partial Regex Literals();
}

// A phase's timeline: each row's time into its part in every pull that shows it, against the sim's.
internal abstract class UcobTimelinePullLogs : IUcobPullLogMeasures
{
    protected const double Tolerance = 0.25;

    // An event this far before its part's start still counts as the part's: the start's own line can trail it. A row the
    // sim times before its part's start looks from 2 s before its time.
    private const double Before = 0.2;
    private const int Outliers = 5;

    // A row whose samples spread wider than this also prints where they lie: a mean alone can't tell one wide cluster
    // from a tight one with a tail.
    private const double Wide = 0.25;

    protected abstract string Section { get; }
    internal abstract IReadOnlyList<UcobTimelineRow> Rows { get; }

    private readonly Dictionary<UcobTimelineRow, List<(string Pull, double Seconds)>> samples = [];
    private readonly Dictionary<UcobTimelineRow, List<double>> pushed = [];

    public void Observe(UcobPull pull)
    {
        var starts = new Dictionary<UcobPart, DateTimeOffset?>();
        var timed = new Dictionary<UcobTimelineRow, double>();
        foreach (var row in Rows)
        {
            if (!starts.TryGetValue(row.Part, out var start)) starts[row.Part] = start = row.Part.Start(pull);
            if (start is not { } from) continue;
            var earliest = Math.Min(-Before, row.Sim - 2);
            var within = row.Events(pull).Select(t => PullLog.Seconds(from, t)).Where(s => s >= earliest && s <= row.Part.Lasts).ToList();
            if (within.Count < row.Occurrence) continue;
            var seconds = timed[row] = within[row.Occurrence - 1];
            if (row.PlayedFirst is { } first && !(timed.TryGetValue(first, out var before) && before < seconds))
            {
                if (!pushed.TryGetValue(row, out var early)) pushed[row] = early = [];
                early.Add(seconds);
                continue;
            }
            if (!samples.TryGetValue(row, out var seen)) samples[row] = seen = [];
            seen.Add((pull.Name, seconds));
        }
    }

    public IEnumerable<LogFinding> Findings()
        => Rows.Select(row =>
        {
            var seen = samples.GetValueOrDefault(row) ?? [];
            var spread = new Spread(seen.Select(s => s.Seconds));
            var details = new List<string>();
            if (row.PlayedFirst is { } first)
                details.Add($"held only where {first.Name} came first; {Pushed(row)}");
            if (spread.Count >= Outliers && spread.StdDev > Wide)
                details.Add($"median {Spread.F(spread.Median)} s, the middle half {Spread.F(spread.Quantile(0.25))} to {Spread.F(spread.Quantile(0.75))} s, "
                            + $"the middle 80 % {Spread.F(spread.Quantile(0.1))} to {Spread.F(spread.Quantile(0.9))} s");
            details.AddRange(seen.Where(s => Math.Abs(s.Seconds - row.Sim) > Tolerance).Take(Outliers)
                .Select(s => $"{s.Pull}: {row.Part.Clock} + {Spread.F(s.Seconds)} s"));
            return new LogFinding(Section, row.Name, SimSource.Line(row.Path, row.Constant), $"{row.Part.Clock} + {Spread.F(row.Sim)} s",
                                  spread.Describe(" s"), LogFinding.Compare(spread, row.Sim, Tolerance)) { Details = details };
        });

    private string Pushed(UcobTimelineRow row)
        => pushed.GetValueOrDefault(row) is { Count: > 0 } early
            ? $"left out, pushed past it: {new Spread(early).Describe(" s")}"
            : "no pull left out";
}
