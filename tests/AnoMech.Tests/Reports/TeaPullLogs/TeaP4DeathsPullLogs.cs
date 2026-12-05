using System.Numerics;

namespace AnoMech.Tests;

// Every death from Perfect Alexander's arrival on and what left its player at 0 HP: a hit of an enemy's, or the rim.
internal sealed class TeaP4DeathsPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P4 deaths";

    // How long before a death a hit still counts as what the player died to.
    private const double Before = 4;

    private const float Rim = AnoMech.Scenarios.Tea.TeaConstants.Geometry.ArenaRadius;

    private readonly List<string> deaths = [], ends = [];
    private readonly Dictionary<string, int> causes = [];

    public void Observe(TeaPull pull)
    {
        if (TeaP4Fight.Of(pull) is not { } fight) return;
        var inThisPull = new Dictionary<string, int>();
        foreach (var death in pull.Deaths.Where(d => d.Died >= fight.Zero))
        {
            var recent = pull.Hits.Where(h => h.Target == death.Player && (ActorIds.IsEnemy(h.Source) || h.Source == death.Player)
                                              && PullLog.Seconds(h.Time, death.Died) is >= -0.05 and < Before)
                             .ToList();
            var fatal = recent.Where(h => pull.HpAfter(h) == 0).OrderByDescending(h => h.Damage ?? 0).Cast<ActHit?>().FirstOrDefault();
            var rim = fatal is null && new[] { 0.0, 0.2, 0.4, 0.6, 0.8, 1.0 }.Select(before => pull.Positions.At(death.Player, death.Died.AddSeconds(-before)))
                          .Any(pose => pose is { Gap.TotalSeconds: < 0.5 } at && Vector2.Distance(at.Position, TeaPull.Centre) > Rim);
            var blamed = fatal ?? (rim ? null : recent.Cast<ActHit?>().LastOrDefault());
            var cause = rim ? "going past the rim" : blamed is { } hit ? $"{pull.ActionName(hit.Action)} ({hit.Action})" : "no enemy's hit";
            causes[cause] = causes.GetValueOrDefault(cause) + 1;
            inThisPull[cause] = inThisPull.GetValueOrDefault(cause) + 1;
            deaths.Add($"{fight.Name} at P {Spread.F(fight.P(death.Died))}: {pull.Who(death.Player)} dies to {cause}"
                       + (blamed is { } last ? $", from {pull.HpAt(death.Player, last.Time)} HP{(fatal is null ? "; no effect result of it shows 0 HP" : "")}" : ""));
        }
        var end = fight.Wiped ?? pull.End;
        var dead = end is { } at2 ? pull.Players.Count(p => !pull.IsAlive(p, at2)) : 0;
        ends.Add($"{fight.Name}: {pull.Deaths.Count(d => d.Died >= fight.Zero)} deaths from P 0 on, {dead} of {pull.Players.Count()} dead "
                 + $"as it ended at P {Spread.F(fight.P(end ?? fight.Zero))}"
                 + (inThisPull.Count == 0 ? "" : $": {string.Join("; ", inThisPull.OrderByDescending(c => c.Value).Select(c => $"{c.Key} x{c.Value}"))}"));
    }

    public IEnumerable<LogFinding> Findings()
    {
        yield return new LogFinding(Section, "How far each pull got from P 0, and how it ended",
            SimSource.Line(TeaP4Source.Scenario, "A mistake kills by the fight's own rule"), "a mistake kills by the fight's own rule; no health is played, so nothing else does",
            ends.Count == 0 ? "no pull reached P 0" : $"{ends.Count} pulls, below", ends.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive)
        {
            Details = ends,
        };

        yield return new LogFinding(Section, "What killed from P 0 on: the hit whose effect result left each player at 0 HP; with none, the rim; else an enemy's last hit on it",
            SimSource.Line(TeaP4Source.Actions, "a death reason states the fight's rule, never a strat's spot"),
            "a broken order, the march, Optical Sight's stacks and spreads, the Plaints, the crosses, the busters, going past the rim",
            causes.Count == 0 ? "no deaths" : string.Join("; ", causes.OrderByDescending(c => c.Value).Select(c => $"{c.Key} x{c.Value}")),
            causes.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive)
        {
            Details = deaths,
        };
    }
}
