using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// The Final Word's statuses, the two orders it plays with and the march it ordains, every march of the phase included.
internal sealed class TeaP4FinalWordPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P4 Final Word";

    // A walk's speed between two samples counts as the march's from this, well above a player's run.
    private const double Marching = 4;

    // How far a player must have come or turned in the second before an order resolves to have moved or turned.
    private const float MovedOver = 0.3f;
    private const double TurnedOver = 20;

    // How much of a march's way is covered in the first half of its time: steady as the sim plays it, or eased out. Its ends
    // are put on lines at its median speed, which cuts an eased walk's slow tail short: one reads about 0.66, so a reading
    // matches the sim up to SteadyReadsUpTo and differs from EasedReadsFrom.
    private const double EasedFirstHalf = 0.75, SteadyFirstHalf = 0.5, EasedReadsFrom = 0.6, SteadyReadsUpTo = 0.55;

    private readonly List<string> dealings = [], finalWordLengths = [], ordainedLengths = [], sources = [], judged = [], stillness = [], motion = [],
                                  walks = [], reaches = [], darkKills = [], rows = [], fallen = [], touches = [];
    private readonly List<double> finalWordLogged = [], ordainedLogged = [], standstills = [], pushes = [], lengths = [], offTheirWay = [], speeds = [], firstHalves = [],
                                  darkKillAfter = [], fallenAfter = [], driftsPastTheStatuses = [];
    private readonly LethalHits broken = new();
    private int dealtRight, dealtSeen, finalWordFromNone, finalWordFromSomeone, ordainedAsTheSim, ordainedSeen, judgedAll, judgedSeen,
                stillnessAgrees, stillnessAgainst, motionAgrees, motionAgainst, motionUnseen, rowsRight, rowsWrong;
    private readonly List<(double Set, double Ordain, bool Died)> darkReach = [];
    private readonly List<(double Closest, bool Died)> lightCloses = [];

    public void Observe(TeaPull pull)
    {
        if (TeaP4Fight.Of(pull) is not { } fight) return;
        Statuses(fight);
        Orders(fight);
        foreach (var ordain in PullLog.Clusters(fight.Gains(TeaP4LogIds.Ordained), s => s.Time, 0.5)) March(fight, ordain);
        Retributions(fight);
        Fallen(fight);
    }

    private void Statuses(TeaP4Fight fight)
    {
        var pull = fight.Pull;
        foreach (var dealing in PullLog.Clusters(fight.Gains(TeaP4LogIds.FinalWord), s => s.Time, 0.5))
        {
            dealtSeen++;
            var counts = TeaP4LogIds.FinalWord.Select(id => dealing.Count(s => s.Status == id)).ToList();
            if (counts.SequenceEqual([3, 1, 3, 1])) dealtRight++;
            dealings.Add($"{fight.Name} at P {Spread.F(fight.P(dealing[0].Time))}: light followers {Jobs(pull, dealing, P4StatusId.ContactProhibition)}, "
                         + $"light beacon {Jobs(pull, dealing, P4StatusId.ContactRegulation)}, dark followers {Jobs(pull, dealing, P4StatusId.EscapeProhibition)}, "
                         + $"dark beacon {Jobs(pull, dealing, P4StatusId.EscapeDetection)}");
            foreach (var gain in dealing)
            {
                finalWordLogged.Add(gain.Duration);
                if (gain.Source == ActorIds.None) finalWordFromNone++;
                else finalWordFromSomeone++;
                if (fight.Gains(TeaP4LogIds.Ordained).Where(s => s.Target == gain.Target && s.Time > gain.Time).Cast<ActStatus?>().FirstOrDefault() is { } ordained)
                    finalWordLengths.Add($"{fight.Name}: {pull.Who(gain.Target)} logged {Spread.F(gain.Duration)} s, replaced {Spread.F(PullLog.Seconds(gain.Time, ordained.Time))} s on");
            }
        }
        foreach (var ordain in PullLog.Clusters(fight.Gains(TeaP4LogIds.Ordained), s => s.Time, 0.5))
        foreach (var gain in ordain)
        {
            ordainedSeen++;
            ordainedLogged.Add(gain.Duration);
            if (gain.Source == BeaconOf(ordain, gain.Status)) ordainedAsTheSim++;
            var lost = fight.Losses(gain.Status).Where(s => s.Target == gain.Target && s.Time > gain.Time).Select(s => (DateTimeOffset?)s.Time).FirstOrDefault();
            ordainedLengths.Add($"{fight.Name}: {pull.Who(gain.Target)} {gain.Status} logged {Spread.F(gain.Duration)} s"
                                + (lost is { } off ? $", off {Spread.F(PullLog.Seconds(gain.Time, off))} s on" : ""));
            sources.Add($"{fight.Name}: {gain.Status} on {pull.Who(gain.Target)} from {(gain.Source == ActorIds.None ? "none" : pull.Who(gain.Source))}");
        }
    }

    // Who the sim shows a status as from: a follower's its beacon, a beacon's none.
    private static uint BeaconOf(List<ActStatus> ordain, uint status) => status switch
    {
        P4StatusId.ContactProhibitionOrdained => ordain.Where(s => s.Status == P4StatusId.ContactRegulationOrdained).Select(s => s.Target).DefaultIfEmpty(ActorIds.None).First(),
        P4StatusId.EscapeProhibitionOrdained => ordain.Where(s => s.Status == P4StatusId.EscapeDetectionOrdained).Select(s => s.Target).DefaultIfEmpty(ActorIds.None).First(),
        _ => ActorIds.None,
    };

    private static string Jobs(TeaPull pull, List<ActStatus> dealing, uint status)
        => string.Join(", ", dealing.Where(s => s.Status == status).Select(s => pull.Who(s.Target)));

    private void Orders(TeaP4Fight fight)
    {
        var pull = fight.Pull;
        foreach (var volley in fight.Volleys(TeaP4LogIds.Verdicts))
        {
            var at = volley[0].Time;
            var living = pull.Living(at.AddSeconds(-0.2)).ToHashSet();
            var hit = volley.Where(h => h.HitSomeone).Select(h => h.Target).ToHashSet();
            judgedSeen++;
            if (hit.SetEquals(living)) judgedAll++;
            judged.Add($"{fight.Name} at P {Spread.F(fight.P(at))}: {hit.Count} of {living.Count} living with a verdict line");
            broken.Observe(pull, volley.Where(h => h.Action is P4ActionId.OrdainedMotionFailed or P4ActionId.OrdainedStillnessFailed), h => $"{pull.ActionName(h.Action)} at P {Spread.F(fight.P(h.Time))}");
            foreach (var verdict in volley.Where(h => h.HitSomeone))
            {
                var player = verdict.Target;
                var moved = Moved(pull, player, at);
                var acted = pull.Hits.Any(h => h.Source == player && PullLog.Seconds(h.Time, at) is >= 0 and <= 1.0);
                var casting = pull.Casts.Any(c => c.Source == player && c.Time <= at && c.Time.AddSeconds(c.Seconds + 0.3) >= at);
                var turned = Turned(pull, player, at);
                var kept = verdict.Action is P4ActionId.OrdainedMotionKept or P4ActionId.OrdainedStillnessKept;
                var lastAct = pull.Hits.Where(h => h.Source == player && PullLog.Seconds(h.Time, at) is >= 0 and <= 1.0).Select(h => (ActHit?)h).LastOrDefault();
                var what = moved ? "moved" : acted && lastAct is { } act ? $"acted ({pull.ActionName(act.Action)} {Spread.F(PullLog.Seconds(act.Time, at))} s before)" : casting ? "cast"
                    : turned ? $"turned only ({Spread.F(Turn(pull, player, at), "0")} degrees)" : "stood still";
                if (verdict.Action is P4ActionId.OrdainedStillnessKept or P4ActionId.OrdainedStillnessFailed)
                {
                    // The sim: anything but a turn fails Stillness.
                    var simKeeps = !(moved || acted || casting);
                    if (simKeeps == kept) stillnessAgrees++;
                    else stillnessAgainst++;
                    stillness.Add($"{fight.Name} at P {Spread.F(fight.P(at))}: {pull.Who(player)} {what}, {(kept ? "kept" : "failed")} Stillness");
                }
                else
                {
                    var simKeeps = moved || casting;
                    if (simKeeps == kept) motionAgrees++;
                    else if (kept) motionUnseen++;
                    else motionAgainst++;
                    motion.Add($"{fight.Name} at P {Spread.F(fight.P(at))}: {pull.Who(player)} {what}, {(kept ? "kept" : "failed")} Motion");
                }
            }
        }
    }

    // Its drawn spot moved over the second before the time.
    private static bool Moved(TeaPull pull, uint player, DateTimeOffset at)
    {
        var spots = Enumerable.Range(0, 11).Select(i => pull.Positions.At(player, at.AddSeconds(-0.1 * i))?.Position).OfType<Vector2>().ToList();
        return spots.Count > 1 && spots.Any(s => Vector2.Distance(s, spots[0]) > MovedOver);
    }

    private static bool Turned(TeaPull pull, uint player, DateTimeOffset at) => Turn(pull, player, at) > TurnedOver;

    // The most its drawn facing turned from where it faced at the time, over the second before.
    private static double Turn(TeaPull pull, uint player, DateTimeOffset at)
    {
        var headings = Enumerable.Range(0, 11).Select(i => pull.Positions.At(player, at.AddSeconds(-0.1 * i))?.Heading).OfType<float>().ToList();
        return headings.Count > 1 ? headings.Max(h => TeaPull.Degrees(PullLog.AngleBetween(h, headings[0]))) : 0;
    }

    private void March(TeaP4Fight fight, List<ActStatus> ordain)
    {
        var pull = fight.Pull;
        var at = ordain[0].Time;
        var setOff = at.AddSeconds(P4Duration.MarchStandstill);
        // What was last drawn by the set-off, never a line drawn on through the march to a later sample.
        Vector2? DrawnBy(uint actor, DateTimeOffset time) => pull.Positions.Samples(actor, at, time) is { Count: > 0 } drawn ? drawn[^1].Position : null;
        foreach (var gain in ordain.Where(s => s.Status is P4StatusId.ContactProhibitionOrdained or P4StatusId.EscapeProhibitionOrdained))
        {
            var follower = gain.Target;
            var light = gain.Status == P4StatusId.ContactProhibitionOrdained;
            var beaconStatus = light ? P4StatusId.ContactRegulationOrdained : P4StatusId.EscapeDetectionOrdained;
            if (ordain.Where(s => s.Status == beaconStatus).Select(s => (uint?)s.Target).FirstOrDefault() is not { } beacon) continue;
            var retribution = pull.Hits.Where(h => h.Target == follower && TeaP4LogIds.Retributions.Contains(h.Action) && PullLog.Seconds(at, h.Time) is > 0 and < 7)
                                  .Cast<ActHit?>().FirstOrDefault();
            var died = retribution is not null || pull.DiedWithin(follower, at, 7) is not null;
            var who = $"{fight.Name} at P {Spread.F(fight.P(at))}: {pull.Who(follower)}, {(light ? "light" : "dark")}";

            if (!light && pull.Positions.At(follower, at) is { } f0 && pull.Positions.At(beacon, at) is { } b0)
            {
                var (f, b) = (DrawnBy(follower, setOff), DrawnBy(beacon, setOff));
                var set = f is { } fs && b is { } bs ? Vector2.Distance(fs, bs) : double.NaN;
                var ordained = Vector2.Distance(f0.Position, b0.Position);
                darkReach.Add((set, ordained, retribution is not null));
                reaches.Add($"{who}: {Spread.F(ordained)} y from its beacon at the Ordain, "
                            + (f is { } fd && b is { } bd
                                ? $"{Spread.F(set)} y as last drawn by the set-off, the beacon moving {Spread.F(Vector2.Distance(b0.Position, bd))} y and the follower {Spread.F(Vector2.Distance(f0.Position, fd))} y between the two: "
                                : "no sample of both by the set-off: ")
                            + (retribution is { } r ? $"Divine Retribution at the Ordain + {Spread.F(PullLog.Seconds(at, r.Time))}" : "lived"));
            }
            if (!light && retribution is { } kill)
            {
                darkKillAfter.Add(PullLog.Seconds(at, kill.Time));
                var lost = fight.Losses(P4StatusId.EscapeProhibitionOrdained).Where(s => s.Target == follower && s.Time > at).Select(s => (DateTimeOffset?)s.Time).FirstOrDefault();
                darkKills.Add($"{who}: Divine Retribution at the Ordain + {Spread.F(PullLog.Seconds(at, kill.Time))}"
                              + (lost is { } off ? $", its status off at + {Spread.F(PullLog.Seconds(at, off))}" : ""));
            }
            if (light)
            {
                var closest = Enumerable.Range(0, 61).Select(i => at.AddSeconds(0.1 * i))
                                        .Select(t => pull.Positions.At(follower, t) is { } p && pull.Positions.At(beacon, t) is { } q ? Vector2.Distance(p.Position, q.Position) : double.NaN)
                                        .Where(d => !double.IsNaN(d)).DefaultIfEmpty(double.NaN).Min();
                if (!double.IsNaN(closest))
                {
                    lightCloses.Add((closest, retribution is not null));
                    touches.Add($"{who}: closest to its beacon {Spread.F(closest)} y, {(retribution is null ? "lived" : "Divine Retribution")}");
                }
            }
            if (!died && Walked(pull, follower, beacon, at, light) is { } walk)
            {
                standstills.Add(walk.SetOff);
                driftsPastTheStatuses.Add(walk.Stop - (P4Duration.MarchStandstill + P4Duration.MarchPush));
                pushes.Add(walk.Stop - walk.SetOff);
                lengths.Add(walk.Length);
                offTheirWay.Add(walk.OffItsWay);
                speeds.AddRange(walk.Speeds);
                if (!double.IsNaN(walk.FirstHalf)) firstHalves.Add(walk.FirstHalf);
                walks.Add($"{who}: set off at the Ordain + {Spread.F(walk.SetOff)}, stopped + {Spread.F(walk.Stop)}, {Spread.F(walk.Length)} y, "
                          + $"{Spread.F(walk.OffItsWay, "0.0")} degrees off its way; {(double.IsNaN(walk.FirstHalf) ? "-" : Spread.F(walk.FirstHalf))} of the way in its first half; "
                          + $"speeds inside the walk {string.Join(", ", walk.Speeds.Select(s => Spread.F(s)))} y/s");
            }
        }
    }

    private sealed record Walk(double SetOff, double Stop, double Length, double OffItsWay, IReadOnlyList<double> Speeds, double FirstHalf);

    // A follower's march from its drawn samples, at a constant speed: it sets off from the last sample before the first that
    // left its spot at the Ordain, and the set-off and the stop are put on the lines through the samples either side of each,
    // at the median speed between samples over Marching. Times are from the Ordain.
    private static Walk? Walked(TeaPull pull, uint follower, uint beacon, DateTimeOffset ordain, bool light)
    {
        var samples = pull.Positions.Samples(follower, ordain.AddSeconds(-1), ordain.AddSeconds(6)).ToList();
        var atTheOrdain = samples.Where(s => s.Time <= ordain).ToList();
        if (atTheOrdain.Count == 0 || pull.Positions.At(beacon, ordain.AddSeconds(P4Duration.MarchStandstill)) is not { } beaconAt) return null;
        var spot = atTheOrdain[^1].Position;
        var leaves = samples.FindIndex(s => s.Time > ordain && Vector2.Distance(s.Position, spot) > 0.5f);
        if (leaves < 1) return null;
        var start = samples[leaves - 1];
        var after = samples.Where(s => s.Time > start.Time).ToList();
        if (after.Count < 2) return null;
        var segments = new List<(DateTimeOffset From, DateTimeOffset To, double Speed)>();
        var last = start;
        foreach (var sample in after)
        {
            var seconds = PullLog.Seconds(last.Time, sample.Time);
            if (seconds > 0.05) segments.Add((last.Time, sample.Time, Vector2.Distance(last.Position, sample.Position) / seconds));
            if (seconds > 0.05) last = sample;
        }
        var fast = new Spread(segments.Select(s => s.Speed).Where(s => s > Marching));
        if (fast.Count == 0) return null;
        var speed = fast.Median;
        var end = after[^1];
        if (after.FirstOrDefault(s => Vector2.Distance(s.Position, start.Position) > 0.5) is not { Time.Ticks: > 0 } first) return null;
        if (after.LastOrDefault(s => s.Time < end.Time && Vector2.Distance(s.Position, end.Position) > 0.5) is not { Time.Ticks: > 0 } lastMove) return null;
        var setOff = PullLog.Seconds(ordain, first.Time) - Vector2.Distance(first.Position, start.Position) / speed;
        var stop = PullLog.Seconds(ordain, lastMove.Time) + Vector2.Distance(lastMove.Position, end.Position) / speed;
        var way = end.Position - start.Position;
        var meant = light ? beaconAt.Position - start.Position : start.Position - beaconAt.Position;
        var off = way.Length() < 0.01f || meant.Length() < 0.01f ? 0
            : TeaPull.Degrees(PullLog.AngleBetween(Math.Atan2(way.X, way.Y), Math.Atan2(meant.X, meant.Y)));
        var inside = segments.Where(s => PullLog.Seconds(ordain, s.From) >= setOff + 0.05 && PullLog.Seconds(ordain, s.To) <= stop - 0.05).Select(s => s.Speed).ToList();
        var length = Vector2.Distance(start.Position, end.Position);
        var half = pull.Positions.At(follower, ordain.AddSeconds((setOff + stop) / 2))?.Position;
        var firstHalf = half is { } h && length > 0.01f ? Vector2.Distance(start.Position, h) / length : double.NaN;
        return new Walk(setOff, stop, length, off, inside, firstHalf);
    }

    private void Retributions(TeaP4Fight fight)
    {
        var pull = fight.Pull;
        foreach (var hit in fight.Hits(TeaP4LogIds.Retributions).Where(h => ActorIds.IsPlayer(h.Target)))
        {
            var colour = pull.Statuses.Where(s => s.Gained && s.Target == hit.Target && s.Time <= hit.Time
                                                  && s.Status is P4StatusId.ContactProhibition or P4StatusId.ContactProhibitionOrdained or P4StatusId.EscapeProhibition
                                                      or P4StatusId.EscapeProhibitionOrdained or P4StatusId.ContactRegulation or P4StatusId.EscapeDetection
                                                      or P4StatusId.ContactRegulationOrdained or P4StatusId.EscapeDetectionOrdained)
                                  .Select(s => (bool?)(s.Status is P4StatusId.ContactProhibition or P4StatusId.ContactProhibitionOrdained or P4StatusId.ContactRegulation
                                                           or P4StatusId.ContactRegulationOrdained))
                                  .LastOrDefault();
            if (colour is not { } light) continue;
            if (light == (hit.Action == P4ActionId.DivineRetributionLight)) rowsRight++;
            else rowsWrong++;
            rows.Add($"{fight.Name} at P {Spread.F(fight.P(hit.Time))}: {hit.Action} on {pull.Who(hit.Target)}, {(light ? "light" : "dark")}");
        }
    }

    // A beacon that fell before its march: when its followers' Divine Retribution came.
    private void Fallen(TeaP4Fight fight)
    {
        var pull = fight.Pull;
        foreach (var dealing in PullLog.Clusters(fight.Gains(TeaP4LogIds.FinalWord), s => s.Time, 0.5))
        {
            var ordain = fight.Gains(TeaP4LogIds.Ordained).Where(s => s.Time > dealing[0].Time).Select(s => (DateTimeOffset?)s.Time).FirstOrDefault();
            foreach (var (beaconStatus, followerStatus) in new[] { (P4StatusId.ContactRegulation, P4StatusId.ContactProhibition), (P4StatusId.EscapeDetection, P4StatusId.EscapeProhibition) })
            {
                if (dealing.Where(s => s.Status == beaconStatus).Select(s => (uint?)s.Target).FirstOrDefault() is not { } beacon) continue;
                if (pull.Deaths.Where(d => d.Player == beacon && d.Died > dealing[0].Time && (ordain is null || d.Died < ordain)).Select(d => (DateTimeOffset?)d.Died).FirstOrDefault()
                    is not { } fell)
                    continue;
                var followers = dealing.Where(s => s.Status == followerStatus).Select(s => s.Target).ToList();
                var struck = pull.Hits.Where(h => followers.Contains(h.Target) && TeaP4LogIds.Retributions.Contains(h.Action) && h.Time >= fell.AddSeconds(-0.5)).ToList();
                foreach (var hit in struck) fallenAfter.Add(PullLog.Seconds(fell, hit.Time));
                fallen.Add($"{fight.Name}: the {(beaconStatus == P4StatusId.ContactRegulation ? "light" : "dark")} beacon {pull.Who(beacon)} fell at P {Spread.F(fight.P(fell))}; "
                           + (struck.Count == 0 ? "no Divine Retribution on its followers" : $"{struck.Count} of its followers struck at P {string.Join(", ", struck.Select(h => Spread.F(fight.P(h.Time))))}"));
            }
        }
    }

    public IEnumerable<LogFinding> Findings()
    {
        yield return new LogFinding(Section, "The Final Word's statuses: one beacon and three followers of each colour", SimSource.Line(TeaP4Source.FinalWord, "public void DealTheFinalWord("),
            "the State's dealing: three followers and a beacon of each colour",
            dealtSeen == 0 ? "no dealing seen" : $"{dealtRight} of {dealtSeen} dealings three, one, three, one", dealtSeen == 0 ? Verdict.NotInTheseLogs : dealtRight == dealtSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = dealings,
        };

        var finalWord = new Spread(finalWordLogged);
        yield return new LogFinding(Section, "The Final Word's statuses' length", TeaP4Source.Constant("float FinalWordStatusesLast ="),
            $"{P4Duration.FinalWordStatusesLast} s, from their landing to the Ordained statuses", $"logged {finalWord.Describe(" s")}",
            LogFinding.Compare(finalWord, P4Duration.FinalWordStatusesLast, 0.1))
        {
            Details = finalWordLengths,
        };

        yield return new LogFinding(Section, "The Final Word's statuses' source", SimSource.Line(TeaP4Source.FinalWord, "public void DealTheFinalWord("),
            "none", finalWordFromNone + finalWordFromSomeone == 0 ? "no status seen" : $"{finalWordFromNone} from none, {finalWordFromSomeone} from someone",
            finalWordFromNone + finalWordFromSomeone == 0 ? Verdict.NotInTheseLogs : finalWordFromSomeone == 0 ? Verdict.Matches : Verdict.Differs);

        var ordained = new Spread(ordainedLogged);
        var simOrdained = P4Duration.MarchStandstill + P4Duration.MarchPush;
        yield return new LogFinding(Section, "The Ordained statuses' length", TeaP4Source.Constant("float MarchStandstill ="),
            $"{Spread.F(simOrdained)} s, the march's standstill and push", $"logged {ordained.Describe(" s")}", LogFinding.Compare(ordained, simOrdained, 0.1))
        {
            Details = ordainedLengths,
        };

        yield return new LogFinding(Section, "The Ordained statuses' source", SimSource.Line(TeaP4Source.FinalWord, "ordained?.ShownAsFrom(beacon);"),
            "a follower's from its beacon, a beacon's from none", ordainedSeen == 0 ? "no status seen" : $"{ordainedAsTheSim} of {ordainedSeen} as the sim shows them",
            ordainedSeen == 0 ? Verdict.NotInTheseLogs : ordainedAsTheSim == ordainedSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = sources,
        };

        yield return new LogFinding(Section, "Who an order judges", SimSource.Line(TeaP4Source.Ordained, "the player's own seat is judged, never a bot"),
            "the player's own seat alone; a bot is taken to keep every order", judgedSeen == 0 ? "no verdict seen" : $"every living player has a verdict line in {judgedAll} of {judgedSeen} orders",
            judgedSeen == 0 ? Verdict.NotInTheseLogs : Verdict.NotInTheSim)
        {
            Details = judged,
        };

        yield return broken.Finding(Section, "A broken order kills", SimSource.Line(TeaP4Source.Ordained, "internal const string StoodStillUnderMotion ="), "death, no invulnerability sparing it");

        yield return new LogFinding(Section, "Ordained Stillness: kept by doing nothing, a turn alone keeping it",
            SimSource.Line(TeaP4Source.Ordained, "var kept = order == TeaP4Order.Motion"),
            "failed by a step, a cast or any action in the frame it reads; a turn alone keeps it",
            stillnessAgrees + stillnessAgainst == 0 ? "no Stillness verdict seen" : $"{stillnessAgrees} of {stillnessAgrees + stillnessAgainst} verdicts as the sim would give them, over the second before each",
            stillnessAgrees + stillnessAgainst == 0 ? Verdict.NotInTheseLogs : stillnessAgainst == 0 ? Verdict.Matches : Verdict.Differs)
        {
            Details = stillness,
        };

        yield return new LogFinding(Section, "Ordained Motion: kept by moving or casting", SimSource.Line(TeaP4Source.Ordained, "var kept = order == TeaP4Order.Motion"),
            "kept by a step or a cast in the frame it reads",
            motionAgrees + motionAgainst + motionUnseen == 0 ? "no Motion verdict seen"
                : $"{motionAgrees} as the sim would give them; {motionUnseen} kept with no step or cast the log shows (a jump in place shows none); {motionAgainst} failed while moving",
            motionAgrees + motionAgainst + motionUnseen == 0 ? Verdict.NotInTheseLogs : motionAgainst > 0 ? Verdict.Differs : motionUnseen > 0 ? Verdict.Inconclusive : Verdict.Matches)
        {
            Details = motion,
        };

        // Another player is drawn a few tenths behind the server, so a drawn set-off later than the sim's by no more than the
        // drawn stop is later than the statuses' end is that lag, and reads inconclusive.
        var standstill = new Spread(standstills);
        var drift = new Spread(driftsPastTheStatuses);
        var standstillVerdict = LogFinding.Compare(standstill, P4Duration.MarchStandstill, 0.15);
        if (standstillVerdict == Verdict.Differs && standstill.Mean > P4Duration.MarchStandstill && standstill.Mean - P4Duration.MarchStandstill <= drift.Mean + 0.15)
            standstillVerdict = Verdict.Inconclusive;
        yield return new LogFinding(Section, "The march's standstill: from the Ordain to the set-off", TeaP4Source.Constant("public const float MarchStandstill ="),
            $"{P4Duration.MarchStandstill} s", $"{standstill.Describe(" s")}, each follower's drawn walk, whose stop is drawn {drift.Describe(" s")} past the statuses' end",
            standstillVerdict)
        {
            Details = walks,
        };

        var push = new Spread(pushes);
        yield return new LogFinding(Section, "The march's push: from the set-off to the stop", TeaP4Source.Constant("public const float MarchPush ="),
            $"{P4Duration.MarchPush} s", push.Describe(" s"), LogFinding.Compare(push, P4Duration.MarchPush, 0.2));

        var speed = new Spread(speeds);
        var half = new Spread(firstHalves);
        yield return new LogFinding(Section, "The march's speed", SimSource.Line(TeaP4Source.FinalWord, "march.SetOff(Heading(follower.Colour, away, member.Rotation), P4Geometry.MarchLength, P4Duration.MarchPush,"),
            $"one speed, {Spread.F(P4Geometry.MarchLength / P4Duration.MarchPush)} y/s: {Spread.F(SteadyFirstHalf)} of the way in the walk's first half "
            + $"(an eased-out push covers {Spread.F(EasedFirstHalf)})",
            half.Count == 0 ? "no walk seen" : $"{half.Describe("")} of the way in the first half; between samples inside each walk {speed.Describe(" y/s")}",
            half.Count == 0 ? Verdict.NotInTheseLogs
                : half.Mean <= SteadyReadsUpTo ? Verdict.Matches
                : half.Mean >= EasedReadsFrom ? Verdict.Differs
                : Verdict.Inconclusive);

        var length = new Spread(lengths);
        yield return new LogFinding(Section, "The march's length", TeaP4Source.Constant("public const float MarchLength ="),
            $"{P4Geometry.MarchLength} y", length.Describe(" y"), LogFinding.Compare(length, P4Geometry.MarchLength, 0.7));

        var off = new Spread(offTheirWay);
        yield return new LogFinding(Section, "The march's way: toward the light beacon, away from the dark", SimSource.Line(TeaP4Source.FinalWord, "var way = colour == TeaP4Colour.Dark ? awayFromItsBeacon"),
            "straight toward its light beacon or away from its dark one, from where both stand as the push starts", $"{off.Describe(" degrees", "0.0")} off that way",
            off.Count == 0 ? Verdict.NotInTheseLogs : off.Mean <= 5 ? Verdict.Matches : Verdict.Differs);

        yield return ReachFinding();

        var kill = new Spread(darkKillAfter);
        var simKill = P4Duration.DarkFollowerStruckAfterTheOrdain;
        yield return new LogFinding(Section, "When a dark follower too far is killed, after the Ordain", TeaP4Source.Constant("public const float DarkFollowerStruckAfterTheOrdain ="),
            $"{Spread.F(simKill)} s, its Ordained status off {Spread.F(P4Duration.DarkFollowersStatusGoesBefore)} s before", $"Divine Retribution {kill.Describe(" s")} after the Ordain", LogFinding.Compare(kill, simKill, 0.15))
        {
            Details = darkKills,
        };

        yield return new LogFinding(Section, "Which Divine Retribution row is which colour's", TeaP4Source.Constant("public const uint DivineRetributionLight ="),
            $"{P4ActionId.DivineRetributionLight} light, {P4ActionId.DivineRetributionDark} dark",
            rowsRight + rowsWrong == 0 ? "no Divine Retribution on a player" : $"{rowsRight} of {rowsRight + rowsWrong} as the sim has them",
            rowsRight + rowsWrong == 0 ? Verdict.NotInTheseLogs : rowsWrong == 0 ? Verdict.Matches : Verdict.Differs)
        {
            Details = rows,
        };

        var fell = new Spread(fallenAfter);
        yield return new LogFinding(Section, "A beacon fallen before its march: its followers die", SimSource.Line(TeaP4Source.FinalWord, "internal const string ItsBeaconFell ="),
            "at once, its own colour's followers, as the beacon falls",
            fallen.Count == 0 ? "no beacon fell before its march" : $"Divine Retribution {fell.Describe(" s")} after the beacon's fall",
            fallen.Count == 0 ? Verdict.NotInTheseLogs : fell.Count == 0 ? Verdict.Differs : LogFinding.Compare(fell, 0, 0.1))
        {
            Details = fallen,
        };

        var nearest = lightCloses.Select(c => c.Closest).DefaultIfEmpty(double.NaN).Min();
        var near = lightCloses.Where(c => c.Closest <= P4Geometry.LightFollowerTouchesWithin + 2).ToList();
        yield return new LogFinding(Section, "A light follower that touches its beacon dies", TeaP4Source.Constant("public const float LightFollowerTouchesWithin ="),
            $"within {P4Geometry.LightFollowerTouchesWithin} y of its beacon",
            lightCloses.Count == 0 ? "no light follower's march seen" : $"the closest a light follower came: {Spread.F(nearest)} y; {lightCloses.Count(c => c.Died)} died",
            near.Count == 0 ? Verdict.NotInTheseLogs
                : !near.All(c => c.Died == c.Closest <= P4Geometry.LightFollowerTouchesWithin) ? Verdict.Differs
                : near.Any(c => c.Died) ? Verdict.Matches
                : Verdict.Inconclusive)
        {
            Details = touches,
        };
    }

    // A verdict reads matches only where the samples lie on both sides of the line, read at the Ordain as the sim reads it.
    private LogFinding ReachFinding()
    {
        var reach = P4Geometry.DarkFollowerReach;
        string Room(Func<(double Set, double Ordain, bool Died), double> read)
        {
            var lived = darkReach.Where(r => !r.Died).Select(read).Where(d => !double.IsNaN(d)).DefaultIfEmpty(double.NaN).Max();
            var died = darkReach.Where(r => r.Died).Select(read).Where(d => !double.IsNaN(d)).DefaultIfEmpty(double.NaN).Min();
            return $"lived up to {(double.IsNaN(lived) ? "-" : Spread.F(lived))} y, died from {(double.IsNaN(died) ? "-" : Spread.F(died))} y"
                   + (lived < died ? ", a line between them" : !double.IsNaN(lived + died) ? ", no line parts them" : "");
        }
        var against = darkReach.Count(r => r.Died != r.Ordain > reach);
        var bothSides = darkReach.Any(r => r.Died) && darkReach.Any(r => !r.Died);
        return new LogFinding(Section, "A dark follower's reach: how far from its beacon it may start", TeaP4Source.Constant("public const float DarkFollowerReach ="),
            $"{reach} y, read as the march is ordained",
            darkReach.Count == 0 ? "no dark follower's march seen" : $"at the Ordain: {Room(r => r.Ordain)}; as last drawn by the set-off (the Ordain + {Spread.F(P4Duration.MarchStandstill)}): {Room(r => r.Set)}",
            darkReach.Count == 0 ? Verdict.NotInTheseLogs : against > 0 ? Verdict.Differs : bothSides ? Verdict.Matches : Verdict.Inconclusive)
        {
            Details = reaches,
        };
    }
}
