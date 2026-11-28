using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// The Final Decree Nisi from Judgment Nisi to Gavel: whom they land on, how long they run, how close a touch passes one
// on, what a second colour does, a colour that nobody carries any more, the Final Judgments with Penalty III, and Gavel.
internal sealed class TeaP2NisiPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P2 Nisi";

    // Two players count as standing still when neither moved more than this over the half second before.
    private const float Still = 0.15f;

    private int landings, fullLandings, landingsOnOneGroup, onSupports, landingsOfFourColours, partialLandings, partialOnTheLivingOnly;
    private readonly List<string> landed = [], partial = [], refreshes = [], clashes = [], lost = [], judged = [], gavels = [];
    private readonly List<double> spans = [], copiedStill = [], apartStill = [], copiedWalkingIn = [];
    private readonly List<string> copyDetails = [], nearMisses = [];
    private int secondColours, secondColoursKilled, coloursLost, coloursLostPartyLivedOn, judgments, judgmentsSplit, penalties, penaltiesWithAJudgment;
    private int gavelsSeen, gavelsAllHeld, gavelsAllHeldLived, gavelsMissed, gavelsMissedWiped;

    public void Observe(TeaPull pull)
    {
        if (TeaP2Fight.Of(pull) is not { } fight) return;
        var gains = fight.Gains(TeaP2LogIds.Nisi).OrderBy(s => s.Time).ToList();
        if (gains.Count == 0) return;
        var holdings = TeaP2LogIds.Nisi.SelectMany(status => pull.Holdings(status).Select(h => (Colour: status, h.Holder, h.From, h.To))).ToList();
        uint? Held(uint player, DateTimeOffset at)
            => holdings.Where(h => h.Holder == player && h.From < at && at < h.To).Select(h => (uint?)h.Colour).FirstOrDefault();

        // The landing: the four colours of the group, on the server's one tick, in which a pair already touching copies too.
        // Of two gains of one colour, the group's member's is the landing's.
        var tick = gains.Where(g => PullLog.Seconds(gains[0].Time, g.Time) < 0.03).ToList();
        var onDamageDealers = tick.Select(g => g.Target).Distinct().Count(fight.IsDamageDealer) * 2 > tick.Select(g => g.Target).Distinct().Count();
        var landing = tick.GroupBy(g => g.Status).Select(g => g.OrderBy(s => fight.IsDamageDealer(s.Target) == onDamageDealers ? 0 : 1).First()).ToList();
        ObserveTheLanding(fight, landing);
        var copies = gains.Except(landing).ToList();
        ObserveTheSpans(fight, gains);
        ObserveTheContact(fight, holdings.Select(h => (h.Colour, h.Holder, h.From, h.To)).ToList(), copies, landing[0].Time);
        ObserveSecondColours(fight, copies, Held);
        ObserveColoursLost(fight, holdings.Select(h => (h.Colour, h.Holder, h.From, h.To)).ToList());
        ObserveTheJudgments(fight);
        ObserveGavel(fight, Held);
    }

    private void ObserveTheLanding(TeaP2Fight fight, List<ActStatus> landing)
    {
        var pull = fight.Pull;
        landings++;
        var at = landing[0].Time;
        var supports = landing.Count(g => !fight.IsDamageDealer(g.Target));
        var oneGroup = supports == 0 || supports == landing.Count;
        var living = pull.Living(at).ToList();
        landed.Add($"{fight.Name}: on the {(supports > 0 && oneGroup ? "supports" : oneGroup ? "damage dealers" : "both groups")}: "
                   + string.Join(", ", landing.Select(g => $"{pull.Who(g.Target)} {pull.StatusName(g.Status)}"))
                   + (living.Count == pull.Players.Count() ? "" : $"; living then: {string.Join(", ", living.Select(pull.Who))}"));
        // With all eight alive the landing says which group, and that each takes a colour of its own.
        if (living.Count == pull.Players.Count())
        {
            fullLandings++;
            if (oneGroup && landing.Count == 4) landingsOnOneGroup++;
            if (oneGroup && supports > 0) onSupports++;
            if (landing.Count == 4 && landing.Select(g => g.Target).Distinct().Count() == 4) landingsOfFourColours++;
            return;
        }
        // With players dead: the sim deals the group's colours to its living members alone, a dead member's to nobody.
        partialLandings++;
        if (oneGroup && landing.Count == living.Count(p => supports > 0 ? !fight.IsDamageDealer(p) : fight.IsDamageDealer(p))) partialOnTheLivingOnly++;
        partial.Add($"{fight.Name}: {landing.Count} colours, {string.Join(", ", landing.Select(g => $"{pull.StatusName(g.Status)} on {pull.Who(g.Target)}"))}; "
                    + $"living then: {string.Join(", ", living.Select(pull.Who))}");
    }

    // Each Nisi that ran out on its own: from its gain to its loss, with no death and no Gavel's clearing at its end.
    private void ObserveTheSpans(TeaP2Fight fight, List<ActStatus> gains)
    {
        var pull = fight.Pull;
        foreach (var gain in gains)
        {
            if (pull.Statuses.Where(s => !s.Gained && s.Status == gain.Status && s.Target == gain.Target && s.Time > gain.Time).Cast<ActStatus?>().FirstOrDefault()
                is not { } loss)
                continue;
            var died = pull.Deaths.Any(d => d.Player == gain.Target && Math.Abs(PullLog.Seconds(d.Died, loss.Time)) < 1);
            var cleared = fight.Hits(P2ActionId.Gavel).Any(h => PullLog.Seconds(h.Time, loss.Time) is > 0 and < 4);
            if (died || cleared || !pull.IsAlive(gain.Target, loss.Time)) continue;
            spans.Add(PullLog.Seconds(gain.Time, loss.Time));
        }
        // A colour sent to a player that holds it would refresh it.
        foreach (var gain in gains)
            if (pull.Statuses.Any(s => s.Gained && s.Status == gain.Status && s.Target == gain.Target && s.Time < gain.Time
                                       && PullLog.Seconds(s.Time, gain.Time) < P2Duration.Nisi - 0.1
                                       && !pull.Statuses.Any(l => !l.Gained && l.Status == gain.Status && l.Target == gain.Target && l.Time > s.Time && l.Time <= gain.Time)))
                refreshes.Add($"{fight.Name} at K {Spread.F(fight.K(gain.Time))}: {pull.StatusName(gain.Status)} sent again to {pull.Who(gain.Target)}");
    }

    // A copy between two players who both stood still bounds the touch from below; two who stood still beside each other,
    // one holding a colour the other lacked, with no copy, bound it from above.
    private void ObserveTheContact(TeaP2Fight fight, List<(uint Colour, uint Holder, DateTimeOffset From, DateTimeOffset To)> holdings, List<ActStatus> copies,
                                   DateTimeOffset landing)
    {
        var pull = fight.Pull;
        bool Holds(uint player, uint colour, DateTimeOffset at) => holdings.Any(h => h.Holder == player && h.Colour == colour && h.From < at && at < h.To);
        foreach (var copy in copies)
        {
            var givers = holdings.Where(h => h.Colour == copy.Status && h.Holder != copy.Target && h.From <= copy.Time && copy.Time < h.To).Select(h => h.Holder).ToList();
            var nearest = givers.Select(g => (Giver: g, Apart: pull.Distance(g, copy.Target, copy.Time))).Where(g => g.Apart is not null)
                                .OrderBy(g => g.Apart).Cast<(uint Giver, double? Apart)?>().FirstOrDefault();
            if (nearest is not { Apart: { } apart } found) continue;
            var still = fight.StillAround(copy.Target, copy.Time, 0.5, Still) is not null && fight.StillAround(found.Giver, copy.Time, 0.5, Still) is not null;
            if (still) copiedStill.Add(apart);
            // The logging player's own spot runs ahead of the server's: walking in on a player standing still, its distance at the copy is
            // less than the server's.
            var walker = copy.Target == pull.Self ? copy.Target : found.Giver == pull.Self ? found.Giver : (uint?)null;
            var other = walker == copy.Target ? found.Giver : copy.Target;
            // Its lines can come a second apart: only a reading close to one of them counts. And only one closing in: walking on past
            // or away, a copy whose line came after the touch reads the way walked since.
            var walkedIn = !still && walker is { } self && pull.Positions.At(self, copy.Time) is { Gap.TotalSeconds: < 0.1 }
                           && fight.StillAt(self, copy.Time, 0.3, Still) is null && fight.StillAround(other, copy.Time, 0.5, Still) is not null
                           && pull.Distance(self, other, copy.Time.AddSeconds(-0.3)) is { } before && before > apart + 0.1;
            if (walkedIn) copiedWalkingIn.Add(apart);
            copyDetails.Add($"{fight.Name} at K {Spread.F(fight.K(copy.Time))}: {pull.StatusName(copy.Status)} to {pull.Who(copy.Target)} from {pull.Who(found.Giver)}, "
                            + $"{Spread.F(apart)} y apart{(still ? ", both standing still" : walkedIn ? ", the logging player walking in on one standing still" : "")}");
        }
        var end = new[] { fight.Wiped ?? DateTimeOffset.MaxValue, pull.End ?? DateTimeOffset.MaxValue, fight.At(53) }.Min();
        var closest = (double?)null;
        var detail = "";
        for (var t = landing.AddSeconds(0.5); t < end; t = t.AddSeconds(0.1))
            foreach (var holding in holdings.Where(h => h.From < t.AddSeconds(-0.5) && t < h.To))
                foreach (var other in pull.Living(t).Where(p => p != holding.Holder && !Holds(p, holding.Colour, t.AddSeconds(0.3))))
                {
                    var at = t;
                    if (copies.Any(c => c.Target == other && Math.Abs(PullLog.Seconds(c.Time, at)) < 0.6)) continue;
                    if (fight.StillAround(holding.Holder, t, 0.5, Still) is not { } a || fight.StillAround(other, t, 0.5, Still) is not { } b) continue;
                    var apart = (double)Vector2.Distance(a, b);
                    if (closest is not null && apart >= closest) continue;
                    closest = apart;
                    detail = $"{fight.Name} at K {Spread.F(fight.K(t))}: {pull.Who(holding.Holder)} with {pull.StatusName(holding.Colour)} and {pull.Who(other)} without it, "
                             + $"both still, {Spread.F(apart)} y apart, no copy";
                }
        if (closest is { } c) apartStill.Add(c);
        if (detail.Length > 0) nearMisses.Add(detail);
    }

    // A colour reaching a player that holds another: the fight's Final Sentence, logged on that player at once.
    private void ObserveSecondColours(TeaP2Fight fight, List<ActStatus> copies, Func<uint, DateTimeOffset, uint?> held)
    {
        var pull = fight.Pull;
        foreach (var copy in copies)
        {
            if (held(copy.Target, copy.Time.AddSeconds(-0.01)) is not { } other || other == copy.Status) continue;
            secondColours++;
            var sentenced = fight.Hits(P2ActionId.FinalSentenceInstant).Any(h => (h.Target == copy.Target || h.Source == copy.Target)
                                                                                    && Math.Abs(PullLog.Seconds(copy.Time, h.Time)) < 0.1);
            var died = pull.DiedWithin(copy.Target, copy.Time, 2) is not null;
            if (sentenced && died) secondColoursKilled++;
            clashes.Add($"{fight.Name} at K {Spread.F(fight.K(copy.Time))}: {pull.Who(copy.Target)} held {pull.StatusName(other)} and took {pull.StatusName(copy.Status)}: "
                        + $"{(sentenced ? "Final Sentence on it" : "no Final Sentence")}, {(died ? "dead" : "alive")} 2 s on");
        }
    }

    // A colour's last copy running out on a living player with nobody else holding it: whether Final Sentence followed, or
    // a wipe. A colour lost with its holder's death goes with whatever killed it.
    private void ObserveColoursLost(TeaP2Fight fight, List<(uint Colour, uint Holder, DateTimeOffset From, DateTimeOffset To)> holdings)
    {
        var pull = fight.Pull;
        var gavel = fight.Hits(P2ActionId.Gavel).Select(h => (DateTimeOffset?)h.Time).FirstOrDefault() ?? DateTimeOffset.MaxValue;
        foreach (var colour in TeaP2LogIds.Nisi)
        {
            var own = holdings.Where(h => h.Colour == colour).ToList();
            foreach (var ending in own.Where(h => h.To != DateTimeOffset.MaxValue && h.To < gavel && pull.IsAlive(h.Holder, h.To.AddSeconds(1)))
                                      .Select(h => h.To).Distinct().Order())
            {
                if (own.Any(h => h.From <= ending && ending < h.To) || own.Any(h => h.From > ending && PullLog.Seconds(ending, h.From) < 0.1)) continue;
                if (!pull.Living(ending).Any() || (pull.End is { } over && PullLog.Seconds(ending, over) < 3)) continue;
                coloursLost++;
                var sentenced = pull.Hits.Any(h => h.Action is P2ActionId.FinalSentenceInstant or FinalSentence && PullLog.Seconds(ending, h.Time) is >= -0.1 and < 3);
                var livedOn = !sentenced && pull.Living(ending.AddSeconds(3)).Any();
                if (livedOn) coloursLostPartyLivedOn++;
                var lasted = PullLog.Seconds(ending, fight.Wiped ?? pull.End ?? ending);
                lost.Add($"{fight.Name} at K {Spread.F(fight.K(ending))}: the last {pull.StatusName(colour)} ran out; {(sentenced ? "Final Sentence followed" : "no Final Sentence")}, "
                         + $"{pull.Living(ending.AddSeconds(3)).Count()} alive 3 s on, the party lasting {Spread.F(lasted, "0.0")} s more");
                break;
            }
        }
    }

    // The fight's own Final Sentence, the enrage's cast.
    private const uint FinalSentence = 18518;

    private void ObserveTheJudgments(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        var gains = fight.Gains(TeaP2LogIds.Judgments).ToList();
        if (gains.Count == 0) return;
        var first = PullLog.Clusters(gains, g => g.Time, 1)[0];
        judgments++;
        var byColour = first.GroupBy(g => g.Status).ToList();
        // A player dead as they land takes none, so a colour may be on one player alone.
        if (byColour.All(g => g.Count(s => fight.IsDamageDealer(s.Target)) <= 1 && g.Count(s => !fight.IsDamageDealer(s.Target)) <= 1)) judgmentsSplit++;
        judged.Add($"{fight.Name}: {first.Count} Final Judgments, "
                   + string.Join("; ", byColour.Select(g => $"{pull.StatusName(g.Key)} on {string.Join(" and ", g.Select(s => pull.Who(s.Target)))}")));
        foreach (var gain in first)
        {
            penalties++;
            if (pull.Statuses.Any(s => s.Gained && s.Status == P2StatusId.FinalJudgmentPenaltyIII && s.Target == gain.Target && Math.Abs(PullLog.Seconds(s.Time, gain.Time)) < 0.1))
                penaltiesWithAJudgment++;
        }
    }

    // As Gavel goes out, the living against their Final Judgments, and whether the party fell to Final Sentence.
    private void ObserveGavel(TeaP2Fight fight, Func<uint, DateTimeOffset, uint?> held)
    {
        var pull = fight.Pull;
        if (fight.Hits(P2ActionId.Gavel).Cast<ActHit?>().FirstOrDefault() is not { } gavel) return;
        var judgedAs = fight.Gains(TeaP2LogIds.Judgments).GroupBy(g => g.Target).ToDictionary(g => g.Key, g => g.First().Status);
        var living = pull.Living(gavel.Time).Where(judgedAs.ContainsKey).ToList();
        if (living.Count == 0) return;
        gavelsSeen++;
        var missing = living.Where(p => held(p, gavel.Time) is not { } colour || TeaP2LogIds.Nisi.ToList().IndexOf(colour) != TeaP2LogIds.Judgments.ToList().IndexOf(judgedAs[p]))
                            .ToList();
        var sentenced = fight.Hits(P2ActionId.FinalSentenceInstant).Any(h => PullLog.Seconds(gavel.Time, h.Time) is > -0.5 and < 3);
        var survivors = living.Count(p => pull.DiedWithin(p, gavel.Time, 2) is null);
        if (missing.Count == 0)
        {
            gavelsAllHeld++;
            if (!sentenced) gavelsAllHeldLived++;
        }
        else
        {
            gavelsMissed++;
            if (sentenced || survivors == 0) gavelsMissedWiped++;
        }
        gavels.Add($"{fight.Name}: Gavel at K {Spread.F(fight.K(gavel.Time))} with {living.Count} living, {missing.Count} of them without the colour they were judged; "
                   + $"{(sentenced ? "Final Sentence followed" : "no Final Sentence")}, {survivors} alive 2 s on");
    }

    public IEnumerable<LogFinding> Findings()
    {
        yield return new LogFinding(Section, "The Nisi land on one group, the supports or the damage dealers",
            SimSource.Line(TeaP2Source.State, "var onTheSupports = rolls.NextBool();"), "either group, each as likely",
            landings == 0 ? "no Judgment Nisi landed"
                : $"{landingsOnOneGroup} of {fullLandings} landings with all eight alive on one group: {onSupports} on the supports, {landingsOnOneGroup - onSupports} on "
                  + "the damage dealers. Too few to tell the odds",
            fullLandings == 0 ? landings == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive
            : landingsOnOneGroup == fullLandings ? onSupports > 0 && onSupports < fullLandings ? Verdict.Matches : Verdict.Inconclusive
            : Verdict.Differs)
        {
            Details = landed,
        };

        yield return new LogFinding(Section, "Each member of the group takes a colour of its own",
            SimSource.Line(TeaP2Source.State, "var colours = rolls.Shuffle(Enum.GetValues<TeaP2NisiColour>());"), "the four colours shuffled over the group's seats",
            fullLandings == 0 ? "no landing with all eight alive" : $"{landingsOfFourColours} of {fullLandings} landings with all eight alive put the four colours on four players",
            fullLandings == 0 ? Verdict.NotInTheseLogs : landingsOfFourColours == fullLandings ? Verdict.Matches : Verdict.Differs);

        yield return new LogFinding(Section, "A member of the group dead as they land takes none, and its colour goes to nobody",
            SimSource.Line(TeaP2Source.Nisi, "UNVERIFIED: that the living keep the colours dealt them"),
            "each living seat of the group takes the colour dealt it; a dead one's goes to nobody",
            partialLandings == 0 ? "no landing found a member of the group dead"
                : $"{partialOnTheLivingOnly} of {partialLandings} landings with a player dead went to one group's living alone; in the others a colour went to a player of the other group",
            partialLandings == 0 ? Verdict.NotInTheseLogs : partialOnTheLivingOnly == partialLandings ? Verdict.Matches : Verdict.Differs)
        {
            Details = partial,
        };

        var ran = new Spread(spans);
        yield return new LogFinding(Section, "A Final Decree Nisi runs out its seconds from its own gain, and a touch never refreshes it",
            TeaP2Source.Constant("float Nisi ="), $"{P2Duration.Nisi} s from each gain, a copy's too; never sent again to a holder",
            ran.Count == 0 ? "no Nisi ran out" : $"{ran.Describe(" s")} from the gain to the loss; {refreshes.Count} sent again to a player that held it",
            ran.Count == 0 ? Verdict.NotInTheseLogs : refreshes.Count == 0 && Math.Abs(ran.Min - P2Duration.Nisi) <= 0.1 && Math.Abs(ran.Max - P2Duration.Nisi) <= 0.1
                ? Verdict.Matches : Verdict.Differs)
        {
            Details = refreshes,
        };

        var below = copiedStill.Concat(copiedWalkingIn).ToList();
        var (lower, upper) = (below.Count == 0 ? (double?)null : below.Max(), apartStill.Count == 0 ? (double?)null : apartStill.Min());
        yield return new LogFinding(Section, "A touch passes a Nisi on: how close two players stood, centre to centre",
            TeaP2Source.Constant("float NisiContact ="), $"within {P2Geometry.NisiContact} y, the two hitboxes meeting",
            below.Count + apartStill.Count == 0 ? "no copy and no pair standing still"
                : $"copied between two players who both stood still {(copiedStill.Count == 0 ? "never" : $"up to {Spread.F(copiedStill.Max())} y apart")}, and to or from the "
                  + $"logging player walking in on one standing still {(copiedWalkingIn.Count == 0 ? "never" : $"up to {Spread.F(copiedWalkingIn.Max())} y apart, its own spot running "
                  + "ahead of the server's")}; the closest two stood still, one lacking the other's colour, with no copy: "
                  + $"{(upper is { } u ? $"{Spread.F(u)} y" : "none")}. Client positions, a still player's good to a few hundredths",
            below.Count + apartStill.Count == 0 ? Verdict.NotInTheseLogs
            : lower > P2Geometry.NisiContact + 0.1 || upper < P2Geometry.NisiContact - 0.1 ? lower > upper ? Verdict.Inconclusive : Verdict.Differs
            : lower is not null && upper is not null ? Verdict.Matches
            : Verdict.Inconclusive)
        {
            Details = [.. nearMisses, .. copyDetails],
        };

        yield return new LogFinding(Section, "A player that would hold two colours dies at once, of Final Sentence",
            SimSource.Line(TeaP2Source.Nisi, "internal const string TookASecondNisi ="), "it dies, keeping the colour it had",
            secondColours == 0 ? "nobody took a second colour" : $"{secondColoursKilled} of {secondColours} took Final Sentence and died",
            secondColours == 0 ? Verdict.NotInTheseLogs : secondColoursKilled == secondColours ? Verdict.Matches : Verdict.Differs)
        {
            Details = clashes,
        };

        yield return new LogFinding(Section, "A colour nobody carries any more kills nobody then: Gavel pays for it",
            SimSource.Line(TeaP2Source.Nisi, "A colour nobody carries any more kills nobody here."), "nothing happens as it goes",
            coloursLost == 0 ? "no colour was lost with the party alive" : $"{coloursLostPartyLivedOn} of {coloursLost} times the party lived on past it",
            coloursLost == 0 ? Verdict.NotInTheseLogs : coloursLostPartyLivedOn == coloursLost ? Verdict.Matches : Verdict.Differs)
        {
            Details = lost,
        };

        yield return new LogFinding(Section, "The Final Judgments: each colour on one support and one damage dealer",
            SimSource.Line(TeaP2Source.State, "var supportsJudged = verdict.Shuffle("), "each colour shuffled over the supports and again over the damage dealers",
            judgments == 0 ? "no Verdict landed" : $"{judgmentsSplit} of {judgments} Verdicts put no colour on two supports or two damage dealers",
            judgments == 0 ? Verdict.NotInTheseLogs : judgmentsSplit == judgments ? Verdict.Matches : Verdict.Differs)
        {
            Details = judged,
        };

        yield return new LogFinding(Section, "Penalty III lands with every Final Judgment",
            TeaP2Source.Constant("ushort FinalJudgmentPenaltyIII ="), "on every seat judged, with no timer",
            penalties == 0 ? "no Final Judgment" : $"{penaltiesWithAJudgment} of {penalties} Final Judgments came with Penalty III on the same line's moment",
            penalties == 0 ? Verdict.NotInTheseLogs : penaltiesWithAJudgment == penalties ? Verdict.Matches : Verdict.Differs);

        yield return new LogFinding(Section, "Gavel: every living player must carry the Nisi its Final Judgment names, or Final Sentence kills everyone",
            SimSource.Line(TeaP2Source.Mechanics, "UNVERIFIED: that a player without its colour wipes the party"),
            "the living alone are read; one without its colour wipes the party",
            gavelsSeen == 0 ? "no Gavel with anyone alive"
                : $"{gavelsAllHeld} Gavels found every living player with its colour ({gavelsAllHeldLived} without a Final Sentence); {gavelsMissed} found one without "
                  + $"({gavelsMissedWiped} of them wiped)",
            gavelsSeen == 0 ? Verdict.NotInTheseLogs
            : gavelsAllHeldLived < gavelsAllHeld || gavelsMissedWiped < gavelsMissed ? Verdict.Differs
            : gavelsMissed > 0 ? Verdict.Matches
            : Verdict.Inconclusive)
        {
            Details = gavels,
        };
    }
}
