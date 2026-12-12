using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Tests;

// Bahamut Prime's auto-attacks: when each stretch's first swing lands, from its part's start; how far apart his swings
// come with no bar of his between them; and that none comes in Grand Octet.
internal sealed class UcobP3AutosPullLogs : IUcobPullLogMeasures
{
    private const string Section = "P3 his auto-attacks";
    private const string Main = "AnoMech/Scenarios/Ucob/P3BahamutPrime/UcobP3BahamutPrimeScenario.cs";
    private const double Tolerance = 0.25, BeatTolerance = 0.05;

    // A gap under this with no bar of his in it is his beat; a longer one he spent out of reach or on a mechanic.
    private const double OneBeat = 4.0;

    // Grand Octet's stretch, as long as its timeline runs.
    private const double OctetLasts = OctetEndsAt - GO;

    // Each stretch: its part, the clock its constant counts from, how long into the part the stretch starts, and the sim's
    // first swing.
    private static readonly (string Name, string Clock, uint? Bar, double From, float Sim)[] Stretches =
    [
        ("after the transition", "T", null, 0, SwingsResumeAt[0] - T),
        ("in Quickmarch", "Q", ActionId.QuickmarchTrio, TrioUntargetableAfter, SwingsResumeAt[1] - Q),
        ("in Blackfire", "B", ActionId.BlackfireTrio, TrioUntargetableAfter, SwingsResumeAt[2] - B),
        ("in Fellruin", "F", ActionId.FellruinTrio, TrioUntargetableAfter, SwingsResumeAt[3] - F),
        ("in Heavensfall", "H", ActionId.HeavensfallTrio, TrioUntargetableAfter, SwingsResumeAt[4] - H),
        ("in Tenstrike", "TS", ActionId.TenstrikeTrio, TrioUntargetableAfter, SwingsResumeAt[5] - TS),
    ];

    private readonly List<(string Pull, double Seconds)>[] firsts = Stretches.Select(_ => new List<(string, double)>()).ToArray();
    private readonly List<double> beats = [];
    private readonly List<(string Pull, double Swings)> inTheOctet = [];

    public void Observe(UcobPull pull)
    {
        var swings = pull.Uses(ActionId.AutoAttack);
        if (swings.Count == 0) return;
        for (var stretch = 0; stretch < Stretches.Length; stretch++)
        {
            var (_, _, bar, from, _) = Stretches[stretch];
            var start = bar is { } trio ? pull.Bars(trio).FirstOrDefault() : pull.Uses(ActionId.SeventhUmbralEra).FirstOrDefault();
            if (start == default) continue;
            var first = swings.Where(t => PullLog.Seconds(start, t) >= from).Cast<DateTimeOffset?>().FirstOrDefault();
            if (first is { } swing && PullLog.Seconds(start, swing) < 70) firsts[stretch].Add((pull.Name, PullLog.Seconds(start, swing)));
        }

        var bars = pull.Casts.Where(c => pull.BaseOf(c.Source) == BNpcBaseId.BahamutPrime).Select(c => c.Time).ToList();
        foreach (var (a, b) in swings.Zip(swings.Skip(1)))
            if (PullLog.Seconds(a, b) < OneBeat && !bars.Any(t => t > a && t < b)) beats.Add(PullLog.Seconds(a, b));

        if (pull.Bars(ActionId.GrandOctet).FirstOrDefault() is var octet && octet != default && pull.End is { } end && PullLog.Seconds(octet, end) >= OctetLasts)
            inTheOctet.Add((pull.Name, swings.Count(t => PullLog.Seconds(octet, t) is > 0.2 and < OctetLasts)));
    }

    public IEnumerable<LogFinding> Findings()
    {
        for (var stretch = 0; stretch < Stretches.Length; stretch++)
        {
            var (name, clock, _, _, sim) = Stretches[stretch];
            var spread = new Spread(firsts[stretch].Select(s => s.Seconds));
            yield return new LogFinding(Section, $"His first swing {name}", SimSource.Line(Main, "SwingsResumeAt ="), $"{clock} + {Spread.F(sim)} s",
                                        spread.Describe(" s"), LogFinding.Compare(spread, sim, Tolerance))
            {
                Details = firsts[stretch].Where(s => Math.Abs(s.Seconds - sim) > Tolerance).Take(5).Select(s => $"{s.Pull}: {clock} + {Spread.F(s.Seconds)} s").ToList(),
            };
        }

        var beat = new Spread(beats);
        yield return new LogFinding(Section, "His swings' beat, no bar of his between two", SimSource.Line(Main, "public const float AutoAttackEvery ="),
                                    $"{Spread.F(AutoAttackEvery)} s", beat.Describe(" s"), LogFinding.Compare(beat, AutoAttackEvery, BeatTolerance));

        var octet = new Spread(inTheOctet.Select(s => s.Swings));
        yield return new LogFinding(Section, "His swings in Grand Octet", SimSource.Line(Main, "SwingsResumeAt ="), "none",
                                    octet.Describe(" swings", "0.0"), LogFinding.Compare(octet, 0, 0.5))
        {
            Details = inTheOctet.Where(s => s.Swings > 0).Take(5).Select(s => $"{s.Pull}: {s.Swings} swings").ToList(),
        };
    }
}
