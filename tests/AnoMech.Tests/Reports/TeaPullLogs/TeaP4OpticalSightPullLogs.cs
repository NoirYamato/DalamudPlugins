using System.Numerics;
using AnoMech.Scenarios.Tea;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// Optical Sight: its markers, the order of its two bars, the stacks' reach and counts, a player in both and the spreads.
internal sealed class TeaP4OpticalSightPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P4 Optical Sight";

    // A position the log gives is good to about a yalm, so a hit or a miss this near the line says nothing.
    private const float Uncertain = 1.0f;

    private readonly List<string> spreadMarks = [], stackMarks = [], orders = [], marked = [], reaches = [], counts = [], inBoth = [], spreads = [], vulnerabilities = [];
    private readonly List<double> vulnerabilityLengths = [];
    private readonly List<double> hitAt = [], missedAt = [];
    private int spreadBars, spreadBarsRight, stackBars, stackBarsRight, inBothDied, inBothLived, spreadsDied, spreadsLived, shortDied, shortLived, vulnerable;

    public void Observe(TeaPull pull)
    {
        if (TeaP4Fight.Of(pull) is not { } fight) return;
        var bars = fight.Bars(TeaP4LogIds.OpticalSights).Where(b => b[0].Source == fight.Alexander).ToList();
        if (bars.Count > 0)
            orders.Add($"{fight.Name}: " + string.Join(", then ", bars.Select(b => $"{(b[0].Action == P4ActionId.OpticalSightSpread ? "spread" : "stack")} at P {Spread.F(fight.P(b[0].Time))}")));
        foreach (var bar in bars) Markers(fight, bar[0]);
        foreach (var volley in fight.Volleys(P4ActionId.CollectiveReprobation)) Stacks(fight, volley);
        foreach (var volley in fight.Volleys(P4ActionId.IndividualReprobation)) Spreads(fight, volley);
        foreach (var volley in fight.Volleys(TeaP4LogIds.Reprobations))
        {
            var gains = pull.Statuses.Where(s => s.Gained && s.Status == TeaConstants.StatusId.MagicVulnerabilityUp
                                                 && PullLog.Seconds(volley[0].Time, s.Time) is >= 0 and <= 1.5).ToList();
            if (gains.Count == 0) continue;
            vulnerable += gains.Count;
            vulnerabilityLengths.AddRange(gains.Select(g => (double)g.Duration));
            vulnerabilities.Add($"{fight.Name} at P {Spread.F(fight.P(volley[0].Time))}: {gains.Count} logged for "
                                + string.Join(", ", gains.Select(g => Spread.F(g.Duration)).Distinct()) + " s");
        }
    }

    private void Markers(TeaP4Fight fight, ActCast bar)
    {
        var pull = fight.Pull;
        var spread = bar.Action == P4ActionId.OpticalSightSpread;
        var id = spread ? P4LockonId.Spread : P4LockonId.Stack;
        var markers = pull.HeadMarkers.Where(m => m.Id == id && Math.Abs(PullLog.Seconds(bar.Time, m.Time)) <= 0.5).ToList();
        var living = pull.Living(bar.Time).ToList();
        var after = markers.Count == 0 ? "" : $", {Spread.F(PullLog.Seconds(bar.Time, markers[0].Time))} s after the bar";
        if (spread)
        {
            spreadBars++;
            var each = markers.GroupBy(m => m.Target).ToList();
            var right = markers.Count == living.Count && each.All(g => g.Count() == 1) && each.All(g => living.Contains(g.Key));
            if (right) spreadBarsRight++;
            spreadMarks.Add($"{fight.Name} at P {Spread.F(fight.P(bar.Time))}: {markers.Count} markers on {living.Count} living{after}"
                            + string.Concat(each.Where(g => g.Count() > 1).Select(g => $"; {g.Count()} on {pull.Who(g.Key)}")));
        }
        else
        {
            stackBars++;
            var targets = markers.Select(m => m.Target).Distinct().ToList();
            if (targets.Count == P4Rules.StackMarkers && markers.Count == P4Rules.StackMarkers) stackBarsRight++;
            stackMarks.Add($"{fight.Name} at P {Spread.F(fight.P(bar.Time))}: {markers.Count} markers{after}");
            if (targets.Count > 0) marked.Add($"{fight.Name}: {string.Join(" and ", targets.Select(t => $"{pull.Who(t)} ({fight.Role(t)})"))}");
        }
    }

    // Each stack's hits by their source; its centre is the marked player among them, where the hit found it.
    private void Stacks(TeaP4Fight fight, List<ActHit> volley)
    {
        var pull = fight.Pull;
        var at = volley[0].Time;
        var markedNow = pull.HeadMarkers.Where(m => m.Id == P4LockonId.Stack && PullLog.Seconds(m.Time, at) is > 0 and < 8).Select(m => m.Target).ToHashSet();
        var living = pull.Living(at.AddSeconds(-0.1)).ToList();
        var stacks = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).GroupBy(h => h.Source).ToList();
        var inStacks = new Dictionary<uint, int>();
        foreach (var stack in stacks)
        {
            var targets = stack.Select(h => h.Target).ToHashSet();
            foreach (var target in targets) inStacks[target] = inStacks.GetValueOrDefault(target) + 1;
            var died = targets.Count(t => pull.DiedWithin(t, at, 3) is not null);
            counts.Add($"{fight.Name} at P {Spread.F(fight.P(at))}: {targets.Count} in it, {died} died within 3 s");
            if (targets.Count < P4Rules.AStackNeedsAtLeast)
                foreach (var target in targets)
                    if (pull.DiedWithin(target, at, 3) is not null) shortDied++;
                    else shortLived++;
            if (stack.FirstOrDefault(h => markedNow.Contains(h.Target)) is not { TargetPosition: { } centre }) continue;
            var hit = stack.Where(h => h.TargetPosition is not null).Select(h => (double)Vector2.Distance(h.TargetPosition!.Value, centre)).ToList();
            var missed = living.Where(p => !targets.Contains(p) && fight.Fresh(p, at) is not null)
                               .Select(p => (double)Vector2.Distance(fight.Fresh(p, at)!.Value, centre)).ToList();
            hitAt.AddRange(hit);
            missedAt.AddRange(missed);
            reaches.Add($"{fight.Name} at P {Spread.F(fight.P(at))}: hit from the centre {string.Join(", ", hit.Order().Select(d => Spread.F(d)))} y; "
                        + $"missed {string.Join(", ", missed.Order().Select(d => Spread.F(d)))} y");
        }
        foreach (var (player, n) in inStacks.Where(p => p.Value > 1))
        {
            if (pull.DiedWithin(player, at, 3) is not null) inBothDied++;
            else inBothLived++;
            inBoth.Add($"{fight.Name} at P {Spread.F(fight.P(at))}: {pull.Who(player)} in {n} stacks, {(pull.DiedWithin(player, at, 3) is null ? "lived" : "died")}");
        }
    }

    // A player hit by more than one spread stood in another's, or carried two markers.
    private void Spreads(TeaP4Fight fight, List<ActHit> volley)
    {
        var pull = fight.Pull;
        var at = volley[0].Time;
        foreach (var target in volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).GroupBy(h => h.Target).Where(g => g.Count() > 1))
        {
            var died = pull.DiedWithin(target.Key, at, 3) is not null;
            if (died) spreadsDied++;
            else spreadsLived++;
            spreads.Add($"{fight.Name} at P {Spread.F(fight.P(at))}: {pull.Who(target.Key)} hit by {target.Count()} spreads, {(died ? "died" : "lived")}");
        }
    }

    public IEnumerable<LogFinding> Findings()
    {
        yield return new LogFinding(Section, "The spread's markers: one on every living player", SimSource.Line(TeaP4Source.OpticalSight, "foreach (var member in fight.World.Party.ActiveMembers()) member.AttachLockonVfx(P4LockonId.Spread);"),
            $"marker {P4LockonId.Spread} on every living seat, once, with the bar",
            spreadBars == 0 ? "no spread bar seen" : $"{spreadBarsRight} of {spreadBars} bars one on each living player",
            spreadBars == 0 ? Verdict.NotInTheseLogs : spreadBarsRight == spreadBars ? Verdict.Matches : Verdict.Differs)
        {
            Details = spreadMarks,
        };

        yield return new LogFinding(Section, "The stack's markers: two players", TeaP4Source.Constant("public const int StackMarkers ="),
            $"marker {P4LockonId.Stack} on {P4Rules.StackMarkers} living seats, with the bar",
            stackBars == 0 ? "no stack bar seen" : $"{stackBarsRight} of {stackBars} bars on two players",
            stackBars == 0 ? Verdict.NotInTheseLogs : stackBarsRight == stackBars ? Verdict.Matches : Verdict.Differs)
        {
            Details = stackMarks,
        };

        yield return new LogFinding(Section, "Which bar comes first", SimSource.Line(TeaP4Source.State, "var spreadFirst = finalWord.NextBool();"),
            "a coin: spread or stack first, the other second", orders.Count == 0 ? "no bar seen" : $"{orders.Count} pulls, listed",
            orders.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive)
        {
            Details = orders,
        };

        yield return new LogFinding(Section, "Whom the stack marks", SimSource.Line(TeaP4Source.State, "StackOrder = overrides.StackMarked"),
            "the first two living of a rolled order", marked.Count == 0 ? "no stack marked" : $"{marked.Count} stacks, listed",
            marked.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive)
        {
            Details = marked,
        };

        var hit = new Spread(hitAt);
        var missed = new Spread(missedAt);
        var reach = P4Geometry.ReprobationRadius;
        yield return new LogFinding(Section, "A stack's reach, from its marked player's centre", TeaP4Source.Constant("public const float ReprobationRadius ="),
            $"{reach} y",
            hit.Count == 0 ? "no stack seen with its marked player in it" : $"hit up to {Spread.F(hit.Max)} y, missed from {(missed.Count == 0 ? "-" : Spread.F(missed.Min))} y",
            hit.Count == 0 ? Verdict.NotInTheseLogs
                : hit.Max > reach + Uncertain || missed.Count > 0 && missed.Min < reach - Uncertain ? Verdict.Differs
                : missed.Count > 0 && hit.Max <= reach && missed.Min > reach ? Verdict.Matches
                : Verdict.Inconclusive)
        {
            Details = reaches,
        };

        yield return new LogFinding(Section, "A stack of fewer than three kills those in it", TeaP4Source.Constant("public const int AStackNeedsAtLeast ="),
            $"fewer than {P4Rules.AStackNeedsAtLeast} kills; one alone sets off Faithlessness on everyone",
            counts.Count == 0 ? "no stack seen" : shortDied + shortLived == 0 ? "no stack of fewer than three" : $"{shortDied} of {shortDied + shortLived} in a stack of fewer died",
            shortDied + shortLived == 0 ? counts.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive : shortLived == 0 ? Verdict.Matches : Verdict.Differs)
        {
            Details = counts,
        };

        yield return new LogFinding(Section, "A player in both stacks dies", SimSource.Line(TeaP4Source.OpticalSight, "internal const string InBothStacks ="),
            "death", inBoth.Count == 0 ? "nobody in both" : $"{inBothDied} of {inBothDied + inBothLived} died",
            inBoth.Count == 0 ? Verdict.NotInTheseLogs : inBothLived == 0 ? Verdict.Matches : Verdict.Differs)
        {
            Details = inBoth,
        };

        yield return new LogFinding(Section, "A player in another's spread dies", SimSource.Line(TeaP4Source.OpticalSight, "internal const string InAnotherSpread ="),
            "death", spreads.Count == 0 ? "nobody hit by two spreads" : $"{spreadsDied} of {spreadsDied + spreadsLived} hit by two or more died",
            spreads.Count == 0 ? Verdict.NotInTheseLogs : spreadsLived == 0 ? Verdict.Matches : Verdict.Differs)
        {
            Details = spreads,
        };

        var lengths = new Spread(vulnerabilityLengths);
        yield return new LogFinding(Section, "The Magic Vulnerability Up each Reprobation leaves", TeaP4Source.Constant("public const float ReprobationVulnerability ="),
            $"{P4Duration.ReprobationVulnerability} s on whoever it hits", vulnerable == 0 ? "none logged" : $"{vulnerable} logged within 1.5 s of a Reprobation, for {lengths.Describe(" s")}",
            LogFinding.Compare(lengths, P4Duration.ReprobationVulnerability, 0.05))
        {
            Details = vulnerabilities,
        };
    }
}
