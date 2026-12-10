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

    // The cone's player is the nearest living one within this of the hit's own rotation, the boss turned to it as it goes
    // out: one it missed (it stood on the boss's centre, say) is still the one it went at.
    private const double AlongTheConeWithin = 20 * Math.PI / 180;

    private static readonly (uint Action, string Name)[] Cones = [(P3ActionId.AlphaSword, "Alpha Sword"), (P3ActionId.Flarethrower, "Flarethrower")];

    private const uint Struck = P3StatusId.PhysicalVulnerabilityUp, Magic = P3StatusId.MagicVulnerabilityUp, Burnt = P3StatusId.FireResistanceDownII;

    // Whom a cone kills in each part: whoever it covers carrying one of the statuses, its bait or not.
    private sealed record Rule(string Name, string File, string Anchor, string Sim, TeaP3AlexanderPrimePart Part, uint[] Actions, uint[] KillsCarriersOf)
    {
        public int KilledAsRuled, LivedAsRuled, KilledThoughSpared, LivedThoughKilled;
        public readonly List<string> Details = [];
        public int Seen => KilledAsRuled + LivedAsRuled + KilledThoughSpared + LivedThoughKilled;
    }

    private readonly Rule[] rules =
    [
        new("In the Stasis a cone hits whoever it covers, and kills whoever an earlier cone's or Severity's vulnerability holds",
            TeaP3Source.Stasis, "else if (!TeaParty.Invulnerable(member)) verdicts.Kill(member, actionId, ConeOnAVulnerable);",
            "whoever it covers dies carrying Physical or Magic Vulnerability Up or Fire Resistance Down II, and lives otherwise",
            TeaP3AlexanderPrimePart.Stasis, [P3ActionId.AlphaSword, P3ActionId.Flarethrower], [Struck, Magic, Burnt]),
        new("In Inception a Flarethrower burns whoever it covers, and kills whoever it finds still burnt or magically vulnerable",
            TeaP3Source.Inception, "if (StillBurnt(member, at) || fight.Plaints.MagicallyVulnerableUntil(member) > at)",
            "whoever it covers dies carrying Fire Resistance Down II or Magic Vulnerability Up, and lives otherwise",
            TeaP3AlexanderPrimePart.Inception, [P3ActionId.Flarethrower], [Burnt, Magic]),
        new("In Inception an Alpha Sword strikes whoever it covers, and kills whoever it finds still burnt or struck",
            TeaP3Source.Inception, "verdicts.Kill(member, P3ActionId.AlphaSword, AlphaSwordOnAVulnerable);",
            "whoever it covers dies carrying Fire Resistance Down II or Physical Vulnerability Up, and lives otherwise",
            TeaP3AlexanderPrimePart.Inception, [P3ActionId.AlphaSword], [Burnt, Struck]),
    ];

    private int atTheClosest, atAnother, tied;

    // Picks where a player the robot had gone at stood nearest of all: whether it went back at that one or on to the next.
    private int goneAtNearest, wentBack, wentOn;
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
                uint? AlongTheCone()
                    => volley[0].Rotation is { } turned
                        ? pull.Living(at).Select(p => (Player: p, Pose: pull.Positions.At(p, at)))
                            .Where(c => c.Pose is { Gap.TotalSeconds: < 0.5 } pose && Vector2.Distance(pose.Position, robot) > 0.01f
                                        && Math.Abs(Math.IEEERemainder(PullLog.HeadingTo(robot, pose.Position) - turned, 2 * Math.PI)) <= AlongTheConeWithin)
                            .OrderBy(c => Vector2.Distance(c.Pose!.Value.Position, robot)).Select(c => (uint?)c.Player).FirstOrDefault()
                        : null;
                var nearestOfAll = pull.Living(at).Select(p => (Player: p, Distance: Off(p))).Where(c => c.Distance is not null)
                    .OrderBy(c => c.Distance).Select(c => (c.Player, Distance: c.Distance!.Value)).FirstOrDefault();
                var aimed = AlongTheCone()
                            ?? (candidates.Count > 0 && hit.Any(h => h.Target == candidates[0].Player) ? candidates[0].Player
                                : hit.OrderBy(h => Off(h.Target) ?? float.MaxValue).First().Target);
                var where = $"{fight.Name}: {name} at S {Spread.F(fight.S(at))} ({part})";

                if (candidates.Count > 0)
                {
                    var closest = candidates[0];
                    var next = candidates.Count > 1 ? candidates[1].Distance : float.PositiveInfinity;
                    var aimedOff = candidates.Where(c => c.Player == aimed).Select(c => (float?)c.Distance).FirstOrDefault();
                    if (before.Contains(nearestOfAll.Player) && closest.Distance - nearestOfAll.Distance >= TiedWithin)
                    {
                        goneAtNearest++;
                        if (aimed == nearestOfAll.Player) wentBack++;
                        else if (aimed == closest.Player) wentOn++;
                    }
                    if (aimed == closest.Player) atTheClosest++;
                    else if (aimedOff - closest.Distance < TiedWithin) tied++;
                    else atAnother++;
                    pickDetails.Add($"{where} at {pull.Who(aimed)}{(hit.Any(h => h.Target == aimed) ? "" : ", whom it missed,")} hitting "
                                    + $"{string.Join(", ", hit.Select(h => pull.Who(h.Target)))}; its closest not yet gone at {pull.Who(closest.Player)} "
                                    + $"{Spread.F(closest.Distance)} y off, the next {(float.IsPositiveInfinity(next) ? "none" : $"{Spread.F(next)} y")}");
                }
                before.Add(aimed);

                if (rules.FirstOrDefault(r => r.Part == part && r.Actions.Contains(action)) is not { } rule) continue;
                foreach (var onOne in hit)
                {
                    var outcome = pull.Outcome(onOne);
                    if (outcome is not (HitOutcome.Killed or HitOutcome.Survived)) continue;
                    var carrying = rule.KillsCarriersOf.Where(status => Carries(onOne.Target, status, at)).ToList();
                    var ruled = carrying.Count > 0;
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
            picks == 0 ? "no cone went out" : $"{atTheClosest} of {picks} at the closest, {atAnother} at another, {tied} with the next within {TiedWithin} y; "
                                              + $"{goneAtNearest} found one it had gone at nearest of all, and went back at it {wentBack} times and on to the next {wentOn}",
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
