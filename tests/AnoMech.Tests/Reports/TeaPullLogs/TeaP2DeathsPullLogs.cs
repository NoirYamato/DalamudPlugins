using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// Every death from J Kick on and what left its player at 0 HP: a hit, a second colour of Nisi, or the rim.
internal sealed class TeaP2DeathsPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P2 deaths";

    // How long before a death a hit of the fight's still counts as what the player died to.
    private const double Before = 4;

    private readonly List<string> deaths = [], ends = [];
    private readonly Dictionary<string, int> causes = [];

    public void Observe(TeaPull pull)
    {
        if (TeaP2Fight.Of(pull) is not { } fight) return;
        var inThisPull = new Dictionary<string, int>();
        foreach (var death in pull.Deaths.Where(d => d.Died >= fight.JKick && fight.InP2(d.Died)))
        {
            var recent = pull.Hits.Where(h => h.Target == death.Player && (pull.IsOfTheFight(h.Source) || h.Source == death.Player)
                                              && PullLog.Seconds(h.Time, death.Died) is >= -0.05 and < Before)
                             .ToList();
            // Two hits of one second both read 0 HP on their effect results: the harder one is the kill.
            var fatal = recent.Where(h => pull.HpAfter(h) == 0).OrderByDescending(h => h.Damage ?? 0).Cast<ActHit?>().FirstOrDefault()
                        ?? recent.Where(h => h.Action == P2ActionId.FinalSentenceInstant).Cast<ActHit?>().LastOrDefault();
            var rim = fatal is null && new[] { 0.0, 0.2, 0.4, 0.6, 0.8, 1.0 }.Select(before => pull.Positions.At(death.Player, death.Died.AddSeconds(-before)))
                          .Any(pose => pose is { Gap.TotalSeconds: < 0.5 } at && Vector2.Distance(at.Position, TeaPull.Centre) > Rim);
            var blamed = fatal ?? (rim ? null : recent.Cast<ActHit?>().LastOrDefault());
            var cause = rim ? "going past the rim" : blamed is { } hit ? $"{pull.ActionName(hit.Action)} ({hit.Action})" : "no hit of the fight's";
            causes[cause] = causes.GetValueOrDefault(cause) + 1;
            inThisPull[cause] = inThisPull.GetValueOrDefault(cause) + 1;
            deaths.Add($"{fight.Name} at K {Spread.F(fight.K(death.Died))}: {pull.Who(death.Player)} dies to {cause}"
                       + (blamed is { } last ? $", from {pull.HpAt(death.Player, last.Time)} HP{(fatal is null ? "; no effect result of it shows 0 HP" : "")}" : ""));
        }
        var dead = (fight.Wiped ?? pull.End) is { } end ? pull.Players.Count(p => !pull.IsAlive(p, end)) : 0;
        ends.Add($"{fight.Name}: reached {pull.Reached}, {pull.Deaths.Count(d => d.Died >= fight.JKick && fight.InP2(d.Died))} deaths from J Kick on, {dead} of {pull.Players.Count()} dead "
                 + $"as it ended at K {Spread.F(fight.K(fight.Wiped ?? pull.End ?? fight.JKick))}"
                 + (inThisPull.Count == 0 ? "" : $": {string.Join("; ", inThisPull.OrderByDescending(c => c.Value).Select(c => $"{c.Key} x{c.Value}"))}"));
    }

    private const float Rim = AnoMech.Scenarios.Tea.TeaConstants.Geometry.ArenaRadius;

    public IEnumerable<LogFinding> Findings()
    {
        yield return new LogFinding(Section, "How far each pull got from J Kick, and how it ended",
            SimSource.Line(TeaP2Source.Scenario, "A mistake kills by the fight's own rule"), "a mistake kills by the fight's own rule; no health is played, so nothing else does",
            ends.Count == 0 ? "no pull reached J Kick" : $"{ends.Count} pulls, below", ends.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive)
        {
            Details = ends,
        };

        yield return new LogFinding(Section, "What killed from J Kick on: the hit whose effect result left each player at 0 HP; with none, Final Sentence or the rim; else the fight's last hit on it",
            SimSource.Line(TeaP2Source.Actions, "Death reasons describe the fight, never a strat's spots"),
            "the stacks' rules, a Punishing, Drainage, a lane, a blaster, the missiles, a mine, the sludge, the ice, an Enumeration, a second colour of Nisi, a flood, "
            + "the shield, Propeller Wind, Gavel, the punch, Super Jump's landing, the ray, going past the rim",
            causes.Count == 0 ? "no deaths" : string.Join("; ", causes.OrderByDescending(c => c.Value).Select(c => $"{c.Key} x{c.Value}")),
            causes.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive)
        {
            Details = deaths,
        };
    }
}
