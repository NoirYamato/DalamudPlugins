using System.Numerics;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Tests;

// The robots' cones in the Stasis and in Inception, Cruise Chaser's Alpha Swords and Brute Justice's Flarethrowers: each
// at its robot's closest living player it has not yet gone at in that part, and whom each hit killed against the sim's rule
// for that part and cone.
internal sealed class TeaP3ConesPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P3 cones";

    // A closest player nearer the next than this is not told apart from it: other players' drawn spots trail the server's.
    private const float TiedWithin = 1f;

    private static readonly (uint Action, string Name)[] Cones = [(P3ActionId.AlphaSword, "Alpha Sword"), (P3ActionId.Flarethrower, "Flarethrower")];

    private const uint Struck = P3StatusId.PhysicalVulnerabilityUp, Magic = P3StatusId.MagicVulnerabilityUp, Burnt = P3StatusId.FireResistanceDownII;

    // Whom a cone kills in each part: anyone else it catches, and whoever it catches carrying one of the statuses.
    private sealed record Rule(string Name, string File, string Anchor, string Sim, TeaP3AlexanderPrimePart Part, uint[] Actions, bool OthersDie, uint[] KillsCarriersOf)
    {
        public int KilledAsRuled, LivedAsRuled, KilledThoughSpared, LivedThoughKilled;
        public readonly List<string> Details = [];
        public int Seen => KilledAsRuled + LivedAsRuled + KilledThoughSpared + LivedThoughKilled;
    }

    private readonly Rule[] rules =
    [
        new("In the Stasis a cone kills whoever else it catches, and its bait while an earlier cone's or Severity's vulnerability holds",
            TeaP3Source.Stasis, "if (member != bait) verdicts.Kill(member, actionId, caughtInAnother);",
            "anyone but the bait dies; the bait dies carrying Physical or Magic Vulnerability Up or Fire Resistance Down II",
            TeaP3AlexanderPrimePart.Stasis, [P3ActionId.AlphaSword, P3ActionId.Flarethrower], true, [Struck, Magic, Burnt]),
        new("In Inception a Flarethrower burns whoever it covers, and kills whoever it finds still burnt or magically vulnerable",
            TeaP3Source.Inception, "if (StillBurnt(member, at) || fight.Plaints.MagicallyVulnerableUntil(member) > at)",
            "whoever it covers dies carrying Fire Resistance Down II or Magic Vulnerability Up, and lives otherwise",
            TeaP3AlexanderPrimePart.Inception, [P3ActionId.Flarethrower], false, [Burnt, Magic]),
        new("In Inception an Alpha Sword kills whoever else it catches, and its bait still burnt or struck",
            TeaP3Source.Inception, "else if (StillBurnt(member, at) || Struck(member, at)) verdicts.Kill(member, P3ActionId.AlphaSword, AlphaSwordOnAVulnerable);",
            "anyone but the bait dies; the bait dies carrying Fire Resistance Down II or Physical Vulnerability Up",
            TeaP3AlexanderPrimePart.Inception, [P3ActionId.AlphaSword], true, [Burnt, Struck]),
    ];

    private int atTheClosest, atAnother, tied;
    private readonly List<string> pickDetails = [];

    public void Observe(TeaPull pull)
    {
        if (TeaP3Fight.Of(pull) is not { } fight) return;
        var holdings = new[] { Struck, Magic, Burnt }.ToDictionary(status => status, pull.Holdings);
        bool Carries(uint player, uint status, DateTimeOffset at) => holdings[status].Any(h => h.Holder == player && h.From < at && h.To > at);

        foreach (var (action, name) in Cones)
        {
            var firedAt = new Dictionary<(TeaP3AlexanderPrimePart, uint), HashSet<uint>>();
            foreach (var volley in fight.Volleys([action]).Where(v => fight.BeforeTheWipe(v[0].Time)))
            {
                var at = volley[0].Time;
                var source = volley[0].Source;
                var part = TeaP3Fight.PartAt(fight.S(at));
                var hit = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).ToList();
                if (pull.Where(source, at) is not { } robot || hit.Count == 0) continue;
                if (!firedAt.TryGetValue((part, source), out var before)) firedAt[(part, source)] = before = [];
                float? Off(uint player) => pull.Positions.At(player, at) is { Gap.TotalSeconds: < 0.5 } pose ? Vector2.Distance(pose.Position, robot) : null;
                var candidates = pull.Living(at).Where(p => !before.Contains(p)).Select(p => (Player: p, Distance: Off(p)))
                    .Where(c => c.Distance is not null).Select(c => (c.Player, Distance: c.Distance!.Value)).OrderBy(c => c.Distance).ToList();
                var aimed = candidates.Count > 0 && hit.Any(h => h.Target == candidates[0].Player) ? candidates[0].Player
                    : hit.OrderBy(h => Off(h.Target) ?? float.MaxValue).First().Target;
                var where = $"{fight.Name}: {name} at S {Spread.F(fight.S(at))} ({part})";

                if (candidates.Count > 0)
                {
                    var closest = candidates[0];
                    var next = candidates.Count > 1 ? candidates[1].Distance : float.PositiveInfinity;
                    if (aimed == closest.Player) atTheClosest++;
                    else if (next - closest.Distance < TiedWithin) tied++;
                    else atAnother++;
                    pickDetails.Add($"{where} on {string.Join(", ", hit.Select(h => pull.Who(h.Target)))}; its closest not yet gone at {pull.Who(closest.Player)} "
                                    + $"{Spread.F(closest.Distance)} y off, the next {(float.IsPositiveInfinity(next) ? "none" : $"{Spread.F(next)} y")}");
                }
                before.Add(aimed);

                if (rules.FirstOrDefault(r => r.Part == part && r.Actions.Contains(action)) is not { } rule) continue;
                foreach (var onOne in hit)
                {
                    var outcome = pull.Outcome(onOne);
                    if (outcome is not (HitOutcome.Killed or HitOutcome.Survived)) continue;
                    var carrying = rule.KillsCarriersOf.Where(status => Carries(onOne.Target, status, at)).ToList();
                    var ruled = (rule.OthersDie && onOne.Target != aimed) || carrying.Count > 0;
                    var killed = outcome == HitOutcome.Killed;
                    if (killed && ruled) rule.KilledAsRuled++;
                    else if (!killed && !ruled) rule.LivedAsRuled++;
                    else if (killed) rule.KilledThoughSpared++;
                    else rule.LivedThoughKilled++;
                    if (killed || ruled)
                        rule.Details.Add($"{where}: {pull.Who(onOne.Target)}{(onOne.Target == aimed ? ", its bait," : ", beside its bait,")} "
                                         + $"carrying {(carrying.Count == 0 ? "none" : string.Join(", ", carrying.Select(pull.StatusName)))}, {pull.Describe(onOne)}");
                }
            }
        }
    }

    public IEnumerable<LogFinding> Findings()
    {
        var picks = atTheClosest + atAnother + tied;
        yield return new LogFinding(Section, "Each cone goes at its robot's closest living player it has not yet gone at in the part",
            SimSource.Line(TeaP3Source.Stasis, "The living member closest to the boss that its cones have not yet gone at."),
            "the closest by centre, the cone turned to it as it goes out",
            picks == 0 ? "no cone went out" : $"{atTheClosest} of {picks} at the closest, {atAnother} at another, {tied} with the next within {TiedWithin} y",
            picks == 0 ? Verdict.NotInTheseLogs : atAnother > 0 ? Verdict.Differs : atTheClosest > 0 ? Verdict.Matches : Verdict.Inconclusive)
        {
            Details = pickDetails,
        };

        foreach (var rule in rules)
            yield return new LogFinding(Section, rule.Name, SimSource.Line(rule.File, rule.Anchor), rule.Sim,
                rule.Seen == 0 ? "no such cone hit anyone"
                    : $"{rule.KilledAsRuled} killed and {rule.LivedAsRuled} lived as the rule has it; {rule.KilledThoughSpared} killed that it spares, "
                      + $"{rule.LivedThoughKilled} lived that it kills",
                rule.Seen == 0 ? Verdict.NotInTheseLogs
                    : rule.KilledThoughSpared + rule.LivedThoughKilled > 0 ? Verdict.Differs
                    : rule.KilledAsRuled > 0 ? Verdict.Matches : Verdict.Inconclusive)
            {
                Details = rule.Details,
            };
    }
}
