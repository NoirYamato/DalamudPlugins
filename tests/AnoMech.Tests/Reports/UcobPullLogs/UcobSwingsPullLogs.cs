using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Tests;

// Each boss's auto-attack beat outside P3 (P3's is UcobP3AutosPullLogs'): the gaps between its swings with nothing else
// of its own between them, within its phase, against the scenario's. A first swing is a row of its phase's timeline.
internal sealed class UcobSwingsPullLogs : IUcobPullLogMeasures
{
    private const string Section = "Auto-attacks";
    private const double BeatTolerance = 0.05;

    // A gap under this with nothing of the boss's between its ends is its beat; a longer one it spent out of reach.
    private const double OneBeat = 4.0;

    private sealed record Swinger(string Name, uint Action, string Path, string Constant, Func<UcobPull, (DateTimeOffset From, DateTimeOffset To)?> Phase)
    {
        public double Beat => UcobTimelineRow.LiteralOf(Constant);
    }

    private static readonly Swinger[] Swingers =
    [
        new("Twintania's beat in P1", ActionId.TwintaniaAutoAttack, "AnoMech/Scenarios/Ucob/P1Twintania/UcobP1TwintaniaScenario.cs",
            "private const float AutoAttackEvery = 3.04f;",
            p => Between(p.Start, UcobPart.Nth(p.Appearing(EObjId.Neurolink), 3) ?? UcobPart.Nth(p.Bars(ActionId.HeavensfallBar), 1) ?? p.End)),
        new("Nael's beat in P2", ActionId.NaelAutoAttack, "AnoMech/Scenarios/Ucob/P2Nael/UcobP2NaelScenario.cs",
            "private const float AutoAttackEvery = 3.03f;",
            p => UcobPart.Nth(p.Uses(ActionId.Heavensfall), 1) is { } from ? Between(from, UcobPart.Nth(p.Uses(ActionId.SeventhUmbralEra), 1) ?? p.End) : null),
        new("Twintania's beat in P4", ActionId.TwintaniaAutoAttack, "AnoMech/Scenarios/Ucob/P4TwintaniaNael/UcobP4TwintaniaNaelScenario.cs",
            "private const float AutoAttackEvery = 3.03f;", InP4),
        new("Nael's beat in P4", ActionId.NaelAutoAttack, "AnoMech/Scenarios/Ucob/P4TwintaniaNael/UcobP4TwintaniaNaelScenario.cs",
            "private const float AutoAttackEvery = 3.03f;", InP4),
        new("Golden Bahamut's beat", ActionId.AutoAttack, "AnoMech/Scenarios/Ucob/P5GoldenBahamut/UcobP5GoldenBahamutScenario.cs",
            "private const float AutoAttackEvery = 3.04f;",
            p => UcobPart.Nth(p.Bars(ActionId.MornAfah), 1) is { } from ? Between(from, p.End) : null),
    ];

    private readonly List<double>[] beats = Swingers.Select(_ => new List<double>()).ToArray();

    public void Observe(UcobPull pull)
    {
        for (var swinger = 0; swinger < Swingers.Length; swinger++)
        {
            var (_, action, _, _, phase) = Swingers[swinger];
            if (phase(pull) is not { } window) continue;
            var (from, to) = window;
            var swings = pull.Hits.Where(h => h.Action == action && h.TargetIndex == 0 && h.Time >= from && h.Time <= to).ToList();
            var acts = pull.ActsOf(swings.Select(h => h.Source).ToHashSet(), action);
            var times = swings.Select(h => h.Time).Order().ToList();
            foreach (var (a, b) in times.Zip(times.Skip(1)))
                if (PullLog.Seconds(a, b) < OneBeat && !acts.Any(t => t > a && t < b)) beats[swinger].Add(PullLog.Seconds(a, b));
        }
    }

    public IEnumerable<LogFinding> Findings()
        => Swingers.Select((swinger, i) =>
        {
            var beat = new Spread(beats[i]);
            return new LogFinding(Section, swinger.Name, SimSource.Line(swinger.Path, swinger.Constant), $"{Spread.F(swinger.Beat)} s",
                                  beat.Describe(" s"), LogFinding.Compare(beat, swinger.Beat, BeatTolerance));
        });

    private static (DateTimeOffset, DateTimeOffset)? InP4(UcobPull pull)
        => UcobPart.Nth(pull.Uses(ActionId.BahamutPrimesFavor), 1) is { } from ? Between(from, pull.End) : null;

    private static (DateTimeOffset, DateTimeOffset)? Between(DateTimeOffset from, DateTimeOffset? to) => (from, to ?? DateTimeOffset.MaxValue);
}
