using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Tests;

// Divine Judgment's last blow and the tank's limit break 3 that carries the party through it: how long the limit break's
// status lasts, and, at each last blow, how long before it the status went up on whom it hit and whether each lived.
internal sealed class TeaP3JudgmentPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P3 Divine Judgment";

    private static readonly uint[] TankLimitBreak3Statuses = P3PlayerActionId.TankLimitBreak3.Values.Select(s => (uint)s).ToArray();

    private readonly List<double> lasts = [];
    private readonly List<string> lastsDetails = [];
    private readonly List<double> carriedFrom = [], diedWithItUp = [];
    private int notCarried, livedBare;
    private readonly List<string> blowDetails = [];

    public void Observe(TeaPull pull)
    {
        if (TeaP3Fight.Of(pull) is not { } fight) return;
        foreach (var gain in fight.Gains(TankLimitBreak3Statuses).Where(s => s.Time >= fight.Zero))
        {
            lasts.Add(gain.Duration);
            if (Math.Abs(gain.Duration - P3Duration.TankLimitBreak3Lasts) > 0.1)
                lastsDetails.Add($"{fight.Name}: {pull.StatusName(gain.Status)} at S {Spread.F(fight.S(gain.Time))} for {Spread.F(gain.Duration)} s");
        }

        foreach (var volley in fight.Volleys([P3ActionId.DivineJudgmentsLastBlow]))
        {
            var at = volley[0].Time;
            var up = pull.Players.ToDictionary(p => p, p => fight.Gains(TankLimitBreak3Statuses)
                .Where(g => g.Target == p && g.Time <= at && PullLog.Seconds(g.Time, at) < g.Duration).Select(g => (double?)PullLog.Seconds(g.Time, at)).Max());
            var outcomes = new List<string>();
            foreach (var hit in volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)))
            {
                var outcome = pull.Outcome(hit);
                if (outcome is HitOutcome.AlreadyDead or HitOutcome.Invulnerable) continue;
                var since = up.GetValueOrDefault(hit.Target);
                if (since is { } s)
                {
                    if (outcome == HitOutcome.Killed) diedWithItUp.Add(s);
                    else carriedFrom.Add(s);
                }
                else if (outcome == HitOutcome.Killed) notCarried++;
                else livedBare++;
                outcomes.Add($"{pull.Who(hit.Target)} {(since is { } s2 ? $"with it up {Spread.F(s2)} s" : "with none up")}, {pull.Describe(hit)}");
            }
            blowDetails.Add($"{fight.Name}: the last blow at S {Spread.F(fight.S(at))}: {string.Join("; ", outcomes)}");
        }
    }

    public IEnumerable<LogFinding> Findings()
    {
        var lasted = new Spread(lasts);
        yield return new LogFinding(Section, "How long a tank's limit break 3 status lasts", TeaP3Source.Constant("public const float TankLimitBreak3Lasts ="),
            $"{Spread.F(P3Duration.TankLimitBreak3Lasts)} s", lasted.Count == 0 ? "none went up in P3" : $"{lasted.Describe(" s")}, as the status lines give it",
            lasted.Count == 0 ? Verdict.NotInTheseLogs : LogFinding.Compare(lasted, P3Duration.TankLimitBreak3Lasts, 0.1))
        {
            Details = lastsDetails,
        };

        var from = new Spread(carriedFrom);
        var seen = carriedFrom.Count + diedWithItUp.Count + notCarried + livedBare;
        yield return new LogFinding(Section, "Divine Judgment's last blow: a tank's limit break 3 up a second or more carries each player through",
            TeaP3Source.Constant("public const float TankLimitBreak3TakesHold ="),
            $"its status up {Spread.F(P3Duration.TankLimitBreak3TakesHold)} s or more as the blow lands carries the player; none, or one up less, kills it",
            seen == 0 ? "no last blow went out"
                : $"{carriedFrom.Count} lived with it up ({from.Describe(" s")} before), {diedWithItUp.Count} died with it up "
                  + $"({new Spread(diedWithItUp).Describe(" s")} before), {notCarried} died with none, {livedBare} lived with none",
            seen == 0 ? Verdict.NotInTheseLogs
                : livedBare > 0 || diedWithItUp.Any(s => s >= P3Duration.TankLimitBreak3TakesHold)
                  || carriedFrom.Any(s => s < P3Duration.TankLimitBreak3TakesHold) ? Verdict.Differs
                : Verdict.Inconclusive)
        {
            Details = blowDetails,
        };
    }
}
