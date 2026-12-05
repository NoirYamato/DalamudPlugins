using AnoMech.Scenarios.Tea;
using Parts = AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// His busters after alpha: Ordained Capital Punishment's three hits, Ordained Punishment and its debuff, and a Provoke on him.
internal sealed class TeaP4BustersPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P4 busters";

    private readonly List<double>[] hitsAfter = [[], [], []];
    private readonly List<double> punishmentAfter = [], vulnerability = [], vulnerabilityLands = [], provokes = [];
    private readonly List<string> hits = [], alone = [], plain = [], punishments = [], vulnerabilities = [], provoked = [];
    private readonly LethalHits nonTanks = new(), near = new(), onTheVulnerable = new();
    private int aloneDied, aloneLived, plainKilled, plainLived, atHisTarget, punishmentsSeen;

    public void Observe(TeaPull pull)
    {
        if (TeaP4Fight.Of(pull) is not { } fight) return;
        foreach (var bar in fight.Bars(P4ActionId.CapitalPunishment).Where(b => b[0].Source == fight.Alexander)) CapitalPunishment(fight, bar[0]);
        foreach (var bar in fight.Bars(P4ActionId.Punishment).Where(b => b[0].Source == fight.Alexander)) Punishment(fight, bar[0]);
        foreach (var provoke in pull.Hits.Where(h => h.Action == TeaLogIds.Provoke && ActorIds.IsPlayer(h.Source) && h.Target == fight.Alexander && h.Time >= fight.Zero))
        {
            var line = $"{fight.Name} at P {Spread.F(fight.P(provoke.Time))}: {pull.Who(provoke.Source)}";
            if (pull.TargetOf(fight.Alexander, provoke.Time.AddSeconds(-0.05)) == provoke.Source)
            {
                provoked.Add($"{line}, already his target: left out");
                continue;
            }
            var changes = pull.TargetChanges.Where(t => t.Actor == fight.Alexander && t.Time > provoke.Time && PullLog.Seconds(provoke.Time, t.Time) < 2).ToList();
            var others = changes.TakeWhile(t => t.Target != provoke.Source).Select(t => $"to {(t.Target == ActorIds.None ? "none" : pull.Who(t.Target))} {Spread.F(PullLog.Seconds(provoke.Time, t.Time))} s on").ToList();
            if (others.Count > 0) line += $" (first {string.Join(", ", others)})";
            if (changes.Where(t => t.Target == provoke.Source).Cast<ActTargetChange?>().FirstOrDefault() is not { } change)
            {
                provoked.Add($"{line}, no target line to it within 2 s: left out");
                continue;
            }
            provokes.Add(PullLog.Seconds(provoke.Time, change.Time));
            provoked.Add($"{line}, his target line {Spread.F(PullLog.Seconds(provoke.Time, change.Time))} s on");
        }
    }

    private void CapitalPunishment(TeaP4Fight fight, ActCast bar)
    {
        var pull = fight.Pull;
        var abilityAt = bar.Time.AddSeconds(TeaP4LogIds.SheetCast[P4ActionId.CapitalPunishment]);
        var volleys = fight.Volleys(P4ActionId.CapitalPunishmentHit).Where(v => PullLog.Seconds(abilityAt, v[0].Time) is > 0 and < 8).Take(3).ToList();
        for (var i = 0; i < volleys.Count; i++)
        {
            var volley = volleys[i];
            var at = volley[0].Time;
            hitsAfter[i].Add(PullLog.Seconds(abilityAt, at));
            var struck = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).ToList();
            hits.Add($"{fight.Name}: hit {i + 1} {Spread.F(PullLog.Seconds(abilityAt, at))} s after its ability, on {string.Join(", ", struck.Select(h => pull.Who(h.Target)))}");
            nonTanks.Observe(pull, struck.Where(h => !pull.IsTank(h.Target)), h => $"hit {i + 1} at P {Spread.F(fight.P(h.Time))}");
            if (struck.Select(h => h.Target).Distinct().Count() != 1) continue;
            var target = struck[0].Target;
            var died = pull.DiedWithin(target, at, 3) is not null;
            if (pull.Invulnerability(target, at) is { } invulnerable)
            {
                alone.Add($"{fight.Name}: hit {i + 1} on {pull.Who(target)} alone under {invulnerable}, left out");
                continue;
            }
            if (died) aloneDied++;
            else aloneLived++;
            alone.Add($"{fight.Name}: hit {i + 1} on {pull.Who(target)} alone, {struck[0].Damage ?? 0} damage: {pull.Describe(struck[0])}");
        }
    }

    private void Punishment(TeaP4Fight fight, ActCast bar)
    {
        var pull = fight.Pull;
        punishmentsSeen++;
        var target = pull.TargetOf(fight.Alexander, bar.Time.AddSeconds(-0.05));
        if (target == bar.Target) atHisTarget++;
        var capital = fight.Bars(P4ActionId.CapitalPunishment).Where(b => b[0].Time < bar.Time).Select(b => (DateTimeOffset?)b[0].Time).LastOrDefault();
        if (capital is { } cp)
            punishmentAfter.Add(PullLog.Seconds(cp.AddSeconds(TeaP4LogIds.SheetCast[P4ActionId.CapitalPunishment]), bar.Time));
        punishments.Add($"{fight.Name} at P {Spread.F(fight.P(bar.Time))}: cast at {pull.Who(bar.Target)}, his target {(target is { } t ? pull.Who(t) : "unknown")}"
                        + (capital is { } c ? $", {Spread.F(PullLog.Seconds(c.AddSeconds(TeaP4LogIds.SheetCast[P4ActionId.CapitalPunishment]), bar.Time))} s after Capital Punishment's bar" : ""));
        var landed = fight.Hits(P4ActionId.Punishment).Where(h => PullLog.Seconds(bar.Time, h.Time) is > 0 and < 7 && h.HitSomeone && ActorIds.IsPlayer(h.Target)).ToList();
        var vulnerable = landed.Where(h => h.Target == bar.Target && pull.Holdings(TeaPlaintIds.PhysicalVulnerabilityUp).Any(x => x.Holder == h.Target && x.From < h.Time && h.Time < x.To)).ToList();
        onTheVulnerable.Observe(pull, vulnerable, h => $"Ordained Punishment at P {Spread.F(fight.P(h.Time))} on its target with Physical Vulnerability Up");
        near.Observe(pull, landed.Where(h => h.Target != bar.Target), h => $"Ordained Punishment at P {Spread.F(fight.P(h.Time))} beside its target");
        foreach (var hit in landed.Where(h => h.Target == bar.Target && !vulnerable.Contains(h) && pull.Invulnerability(h.Target, h.Time) is null))
        {
            var killed = pull.Outcome(hit) == HitOutcome.Killed;
            if (killed) plainKilled++;
            else plainLived++;
            plain.Add($"{fight.Name} at P {Spread.F(fight.P(hit.Time))} on {pull.Who(hit.Target)}, {hit.Damage ?? 0} damage: {pull.Describe(hit)}");
        }
        foreach (var hit in landed.Where(h => h.Target == bar.Target))
        {
            if (vulnerable.Contains(hit))
            {
                vulnerabilities.Add($"{fight.Name}: on {pull.Who(hit.Target)}, who carried it already: left out");
                continue;
            }
            foreach (var gain in pull.Statuses.Where(s => s.Gained && s.Target == hit.Target && s.Source == hit.Source && s.Status == TeaPlaintIds.PhysicalVulnerabilityUp
                                                           && PullLog.Seconds(hit.Time, s.Time) is >= -0.1 and <= 2.5))
            {
                vulnerability.Add(gain.Duration);
                vulnerabilityLands.Add(PullLog.Seconds(hit.Time, gain.Time));
                vulnerabilities.Add($"{fight.Name}: on {pull.Who(gain.Target)} {Spread.F(PullLog.Seconds(hit.Time, gain.Time))} s after the hit, for {Spread.F(gain.Duration)} s");
            }
        }
    }

    public IEnumerable<LogFinding> Findings()
    {
        for (var i = 0; i < 3; i++)
        {
            var after = new Spread(hitsAfter[i]);
            var sim = P4Duration.CapitalPunishmentHits[i];
            yield return new LogFinding(Section, $"Ordained Capital Punishment's hit {i + 1} after its ability", TeaP4Source.Constant("float[] CapitalPunishmentHits ="),
                $"{Spread.F(sim)} s", after.Describe(" s"), LogFinding.Compare(after, sim, 0.1))
            {
                Details = i == 0 ? hits : new List<string>(),
            };
        }

        yield return new LogFinding(Section, "Ordained Capital Punishment taken alone kills nobody", SimSource.Line(TeaP4Source.Busters, "TooFew: null"),
            "the tank lives; no health is played",
            aloneDied + aloneLived == 0 ? "no hit taken alone" : $"{aloneDied} of {aloneDied + aloneLived} hits taken alone killed",
            aloneDied + aloneLived == 0 ? Verdict.NotInTheseLogs : aloneDied == 0 ? Verdict.Matches : Verdict.Differs)
        {
            Details = alone,
        };

        yield return nonTanks.Finding(Section, "Ordained Capital Punishment on a non-tank kills", SimSource.Line(TeaP4Source.Busters, "internal const string NonTankInCapitalPunishment ="), "death");

        var (_, capitalP) = TeaP4Source.Part(Parts.Alpha, "Busters.CapitalPunishment");
        var (where, punishmentP) = TeaP4Source.Part(Parts.Alpha, "Busters.Punishment");
        var simAfter = punishmentP - capitalP - TeaP4LogIds.SheetCast[P4ActionId.CapitalPunishment];
        var cast = new Spread(punishmentAfter);
        yield return new LogFinding(Section, "Ordained Punishment's bar after Capital Punishment's ends", where,
            simAfter is { } s ? $"{Spread.F(s)} s, with its second hit" : "not found in the scenario", cast.Describe(" s"),
            simAfter is { } sim2 ? LogFinding.Compare(cast, sim2, 0.1) : Verdict.NotInTheseLogs)
        {
            Details = punishments,
        };

        yield return new LogFinding(Section, "Ordained Punishment is cast at his target", SimSource.Line(TeaP4Source.Busters, "alexander.Cast(Actions.Punishment, target);"),
            "his target as its line fires", punishmentsSeen == 0 ? "not cast" : $"{atHisTarget} of {punishmentsSeen} at the target his line showed",
            punishmentsSeen == 0 ? Verdict.NotInTheseLogs : atHisTarget == punishmentsSeen ? Verdict.Matches : Verdict.Differs);

        var vulnerable = new Spread(vulnerability);
        yield return new LogFinding(Section, "Ordained Punishment's Physical Vulnerability Up", TeaP4Source.Constant("public const float PunishmentVulnerability ="),
            $"{P4Duration.PunishmentVulnerability} s", vulnerable.Describe(" s"), LogFinding.Compare(vulnerable, P4Duration.PunishmentVulnerability, 0.1))
        {
            Details = vulnerabilities,
        };

        var lands = new Spread(vulnerabilityLands);
        yield return new LogFinding(Section, "Ordained Punishment's debuff lands after its hit",
            TeaP4Source.Constant("public const float PunishmentVulnerabilityLands ="), $"{P4Duration.PunishmentVulnerabilityLands} s", lands.Describe(" s"),
            LogFinding.Compare(lands, P4Duration.PunishmentVulnerabilityLands, 0.1));

        yield return onTheVulnerable.Finding(Section, "Ordained Punishment on a target with Physical Vulnerability Up kills",
            SimSource.Line(TeaP4Source.Busters, "internal const string PunishmentOnAVulnerableTarget ="), "death");

        yield return new LogFinding(Section, "Ordained Punishment on its own target without Physical Vulnerability Up", SimSource.Line(TeaP4Source.Busters, "the target takes the debuff. An invulnerable member is spared both kills"),
            "it lives and takes the debuff; no health is played",
            plainKilled + plainLived == 0 ? "no such hit" : $"{plainKilled} of {plainKilled + plainLived} killed their target by damage",
            plainKilled + plainLived == 0 ? Verdict.NotInTheseLogs : plainKilled == 0 ? Verdict.Matches : Verdict.Inconclusive)
        {
            Details = plain,
        };

        yield return near.Finding(Section, "Ordained Punishment kills everyone near its target", SimSource.Line(TeaP4Source.Busters, "internal const string InOrdainedPunishment ="),
            "death within the sheet's 5 y");

        var hold = new Spread(provokes);
        yield return new LogFinding(Section, "A Provoke on him takes hold", TeaP4Source.Constant("public const float ProvokeTakesHold ="),
            $"{P4Duration.ProvokeTakesHold} s after the press",
            hold.Count == 0 ? "no Provoke turned him" : $"his own target line {hold.Describe(" s")} after the Provoke's line, each an upper bound",
            hold.Count == 0 ? Verdict.NotInTheseLogs : hold.Min < P4Duration.ProvokeTakesHold ? Verdict.Differs : Verdict.Inconclusive)
        {
            Details = provoked,
        };
    }
}
