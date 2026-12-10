using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// Missile Command: the Earth Missiles and the minefield on the two farthest from Brute Justice, the sludge, the hidden
// mines, the ice and the Enumerations.
internal sealed class TeaP2MissileCommandPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P2 Missile Command";

    // "Closest" and "farthest" among players are told apart no finer than this, the client's positions.
    private const double TieWithin = 1;

    private readonly List<string> missiles = [], minefields = [], sludge = [], mines = [], blasts = [], steppers = [], marks = [], ice = [], counts = [];
    private int missileCasts, missilesOnTheFarthest, minefieldCasts, minefieldsOnTheFarthest;
    private readonly List<double> missileOffItsPlayer = [], sludgeIn = [], sludgeOut = [], sludgeStays = [], sludgeFades = [];
    private int sludgeGains, sludgeWithHeavy, heavies, heaviesOfForty, longStays, longStaysDied;
    private readonly List<double> setOffAt = [], cameWithout = [], blastOthers = [], smallFades = [], grownFades = [], grownOff = [], iceOff = [];
    private int mineHits, mineHitsOnTheStepperAlone, nonTankSteppers, nonTankSteppersLived, shrapnel, minesLeft;
    private int iceMarkers, iceOnATank, enumerationPulls, enumerationOnTwoDamageDealers, iceMissiles, iceOnItsTankAlone;
    private int rightCounts, rightCountsLived, wrongCounts, wrongCountsAllDied;
    private readonly List<double> thirdIn = [], fourthOut = [], hitIn = [];
    private readonly LethalHits missileHits = new(), minefieldHits = new();

    public void Observe(TeaPull pull)
    {
        if (TeaP2Fight.Of(pull) is not { } fight) return;
        ObserveTheFarthest(fight, P2ActionId.EarthMissile, missiles, ref missileCasts, ref missilesOnTheFarthest);
        ObserveTheFarthest(fight, P2ActionId.HiddenMinefield, minefields, ref minefieldCasts, ref minefieldsOnTheFarthest);
        missileHits.Observe(pull, fight.Hits(P2ActionId.EarthMissile).Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)), h => $"an Earth Missile at K {Spread.F(fight.K(h.Time))}");
        minefieldHits.Observe(pull, fight.Hits(P2ActionId.HiddenMinefield).Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)),
            h => $"Hidden Minefield at K {Spread.F(fight.K(h.Time))}");
        ObserveTheSludge(fight);
        ObserveTheMines(fight);
        ObserveTheMarkers(fight);
        ObserveTheIce(fight);
        ObserveTheEnumerations(fight);
    }

    // Each circle's spot against the living players' as the server placed its helper: whom it went under, and how far that
    // player stood from Brute Justice against the others.
    private void ObserveTheFarthest(TeaP2Fight fight, uint action, List<string> details, ref int casts, ref int onTheFarthest)
    {
        var pull = fight.Pull;
        foreach (var bar in fight.Bars(action))
        {
            var read = bar.SelectMany(c => pull.Moves.Where(m => m.Placed && m.Actor == c.Source && PullLog.Seconds(m.Time, c.Time) is >= 0 and < 0.5))
                          .Select(m => (DateTimeOffset?)m.Time).Min() ?? bar[0].Time;
            if (pull.ServerAt(fight.BruteJustice, read) is not { } bruteJustice) continue;
            var living = pull.Living(read).Select(p => (Player: p, Pose: pull.Positions.At(p, read))).Where(p => p.Pose is { Gap.TotalSeconds: < 0.5 })
                             .Select(p => (p.Player, Spot: p.Pose!.Value.Position, FromHim: (double)Vector2.Distance(p.Pose!.Value.Position, bruteJustice)))
                             .OrderByDescending(p => p.FromHim).ToList();
            if (living.Count < 3) continue;
            foreach (var cast in bar)
            {
                if (pull.CastAt(cast) is not { } at) continue;
                var under = living.MinBy(p => Vector2.Distance(p.Spot, at.Position));
                casts++;
                missileOffItsPlayer.Add(Vector2.Distance(under.Spot, at.Position));
                var rank = living.FindIndex(p => p.Player == under.Player);
                if (rank < 2 || under.FromHim >= living[1].FromHim - TieWithin) onTheFarthest++;
                details.Add($"{fight.Name}: {pull.ActionName(action)} at K {Spread.F(fight.K(cast.Time))} under {pull.Who(under.Player)}, "
                            + $"{Spread.F(Vector2.Distance(under.Spot, at.Position))} y off it, the {rank + 1}{(rank == 0 ? "st" : rank == 1 ? "nd" : rank == 2 ? "rd" : "th")} farthest from "
                            + $"Brute Justice ({Spread.F(under.FromHim)} y; the 2nd and 3rd {Spread.F(living[1].FromHim)} and {Spread.F(living[2].FromHim)} y)");
            }
        }
    }

    private void ObserveTheSludge(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        var centres = fight.Casts(P2ActionId.EarthMissile).Select(pull.CastAt).OfType<ActCastAt>().Select(c => c.Position).ToList();
        if (centres.Count == 0) return;
        double FromTheSludge(uint player, DateTimeOffset at)
            => pull.Positions.At(player, at) is { } pose ? centres.Min(c => Vector2.Distance(c, pose.Position)) : double.NaN;
        foreach (var gain in fight.Gains(P2StatusId.Sludge).Where(g => ActorIds.IsPlayer(g.Target)))
        {
            sludgeGains++;
            if (pull.Statuses.Any(s => s.Gained && s.Status == P2StatusId.Heavy && s.Target == gain.Target && Math.Abs(PullLog.Seconds(s.Time, gain.Time)) < 0.2))
                sludgeWithHeavy++;
            if (FromTheSludge(gain.Target, gain.Time) is var into && !double.IsNaN(into)) sludgeIn.Add(into);
            if (pull.Statuses.Where(s => !s.Gained && s.Status == P2StatusId.Sludge && s.Target == gain.Target && s.Time > gain.Time).Cast<ActStatus?>().FirstOrDefault()
                is not { } loss)
                continue;
            var stay = PullLog.Seconds(gain.Time, loss.Time);
            var died = pull.DiedWithin(gain.Target, gain.Time, stay + 0.5) is not null;
            if (!died && FromTheSludge(gain.Target, loss.Time) is var outOf && !double.IsNaN(outOf)) sludgeOut.Add(outOf);
            sludgeStays.Add(stay);
            if (stay >= P2Duration.SludgeKillsAfter + 0.2)
            {
                longStays++;
                if (died) longStaysDied++;
            }
            sludge.Add($"{fight.Name} at K {Spread.F(fight.K(gain.Time))}: {pull.Who(gain.Target)} in a sludge for {Spread.F(stay)} s, {(died ? "dead in it" : "alive")}");
        }
        foreach (var heavy in fight.Gains(P2StatusId.Heavy).Where(g => ActorIds.IsPlayer(g.Target)))
        {
            heavies++;
            if (heavy.Stacks == P2Rules.SludgeSlowsBy) heaviesOfForty++;
        }
        foreach (var puddle in fight.ObjectsAppearing(P2EObjId.Sludge))
            if (pull.ModelStatuses.Where(m => m.Actor == puddle.Actor && m.Time > puddle.Time.AddSeconds(1) && m.Status != 0).Cast<ActModelStatus?>().FirstOrDefault() is { } fades)
                sludgeFades.Add(PullLog.Seconds(puddle.Time, fades.Time));
    }

    // How fast a player was drawn walking over the third of a second before the time.
    private static double DrawnSpeed(TeaPull pull, uint player, DateTimeOffset at)
        => pull.Positions.At(player, at) is { } now && pull.Positions.At(player, at.AddSeconds(-0.3)) is { } before
            ? Vector2.Distance(now.Position, before.Position) / 0.3 : double.MaxValue;

    // Each mine that went off: how near its stepper stood as the server placed its blast, read on steppers the client drew
    // walking slowly, since it draws a walker late; and how near a player walking slowly came to a live mine with none going
    // off within the half second after.
    private void ObserveTheMines(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        var spots = fight.Casts(P2ActionId.HiddenMinefield).Select(pull.CastAt).OfType<ActCastAt>().Select(c => c.Position).ToList();
        if (spots.Count == 0 || fight.Hits(P2ActionId.HiddenMinefield).Cast<ActHit?>().FirstOrDefault() is not { } laid) return;
        var wentOff = new Dictionary<int, DateTimeOffset>();
        foreach (var volley in fight.Volleys(P2ActionId.HiddenMine, 0.2))
        {
            var source = volley[0].Source;
            var placed = pull.Moves.Where(m => m.Placed && m.Actor == source && PullLog.Seconds(m.Time, volley[0].Time) is >= 0 and < 1).Cast<ActMove?>().LastOrDefault();
            if ((placed?.Position ?? pull.Where(source, volley[0].Time)) is not { } at) continue;
            var left = spots.Select((s, i) => (Index: i, Apart: Vector2.Distance(s, at))).Where(s => !wentOff.ContainsKey(s.Index)).ToList();
            if (left.Count == 0) continue;
            var mine = left.MinBy(s => s.Apart);
            if (mine.Apart > 3) continue;
            var when = placed?.Time ?? volley[0].Time;
            wentOff[mine.Index] = when;
            var nearest = pull.Living(when).Select(p => (Player: p, Pose: pull.Positions.At(p, when.AddSeconds(0.1))))
                              .Where(p => p.Pose is { Gap.TotalSeconds: < 0.5 })
                              .Select(p => (p.Player, Apart: (double)Vector2.Distance(p.Pose!.Value.Position, spots[mine.Index]))).OrderBy(p => p.Apart).ToList();
            if (nearest.Count == 0) continue;
            var speed = DrawnSpeed(pull, nearest[0].Player, when);
            if (speed < SlowWalk) setOffAt.Add(nearest[0].Apart);
            var hits = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).ToList();
            mineHits++;
            if (hits.Count == 1 && hits[0].Target == nearest[0].Player) mineHitsOnTheStepperAlone++;
            if (nearest.Count > 1) blastOthers.Add(nearest.Skip(1).Where(p => hits.All(h => h.Target != p.Player)).Select(p => p.Apart).DefaultIfEmpty(double.NaN).Min());
            var stepper = hits.FirstOrDefault(h => h.Target == nearest[0].Player);
            if (!pull.IsTank(nearest[0].Player))
            {
                nonTankSteppers++;
                if (stepper.HitSomeone && pull.Outcome(stepper) == HitOutcome.Survived) nonTankSteppersLived++;
            }
            mines.Add($"{fight.Name} at K {Spread.F(fight.K(when))}: a mine set off by {pull.Who(nearest[0].Player)}, drawn {Spread.F(nearest[0].Apart)} y from it "
                      + $"walking {(speed < double.MaxValue ? $"{Spread.F(speed, "0.0")} y/s" : "at an unknown pace")}, hitting {hits.Count}");
            if (stepper.HitSomeone)
                steppers.Add($"{fight.Name}: {pull.Who(nearest[0].Player)} ({fight.Role(nearest[0].Player)}) {TeaP1HandPullLogs.Damage(pull, stepper)}, {pull.Describe(stepper)}");
        }
        minesLeft += spots.Count - wentOff.Count;
        shrapnel += fight.Volleys(P2ActionId.Shrapnel).Count;
        // From a moment after they lie, while each is live: the nearest living player walking slowly, unless the mine went
        // off within half a second; a player the minefield itself hit is left out.
        var end = new[] { fight.Wiped, pull.End, fight.At(76.4) }.OfType<DateTimeOffset>().Min();
        for (var i = 0; i < spots.Count; i++)
        {
            var until = wentOff.TryGetValue(i, out var off) ? off.AddSeconds(-0.5) : end;
            var closest = double.NaN;
            for (var t = laid.Time.AddSeconds(0.3); t < until; t = t.AddSeconds(0.1))
                foreach (var player in pull.Living(t).Where(p => !pull.IsDying(p, t)))
                    if (pull.Positions.At(player, t) is { Gap.TotalSeconds: < 0.5 } pose && DrawnSpeed(pull, player, t) < SlowWalk
                        && Vector2.Distance(pose.Position, spots[i]) is var apart && (double.IsNaN(closest) || apart < closest))
                        closest = apart;
            if (!double.IsNaN(closest)) cameWithout.Add(closest);
        }
    }

    private const double SlowWalk = 3;

    private void ObserveTheMarkers(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        var markers = pull.HeadMarkers.Where(m => m.Time >= fight.JKick && fight.InP2(m.Time)).ToList();
        foreach (var mark in markers.Where(m => m.Id == P2LockonId.IceMissile))
        {
            iceMarkers++;
            if (pull.IsTank(mark.Target)) iceOnATank++;
        }
        var enumeration = PullLog.Clusters(markers.Where(m => m.Id == P2LockonId.Enumeration), m => m.Time, 1);
        foreach (var set in enumeration)
        {
            enumerationPulls++;
            if (set.Count == P2Rules.EnumerationMarkers && set.All(m => fight.IsDamageDealer(m.Target)) && set.Select(m => m.Target).Distinct().Count() == set.Count)
                enumerationOnTwoDamageDealers++;
            marks.Add($"{fight.Name}: the ice on {string.Join(", ", markers.Where(m => m.Id == P2LockonId.IceMissile).Select(m => pull.Who(m.Target)))}; "
                      + $"Enumeration on {string.Join(" and ", set.Select(m => pull.Who(m.Target)))}");
        }
    }

    private void ObserveTheIce(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        var marked = pull.HeadMarkers.Where(m => m.Time >= fight.JKick && fight.InP2(m.Time) && m.Id == P2LockonId.IceMissile).Select(m => m.Target).ToList();
        foreach (var volley in fight.Volleys(P2ActionId.EarthMissileIce))
        {
            iceMissiles++;
            var hit = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).Select(h => h.Target).Distinct().ToList();
            if (hit.Count == 1 && marked.Contains(hit[0])) iceOnItsTankAlone++;
            var small = fight.ObjectsAppearing(P2EObjId.SmallIce).Where(o => o.Time > volley[0].Time).Cast<ActObject?>().FirstOrDefault();
            var grown = fight.ObjectsAppearing(P2EObjId.LargeIce).Where(o => o.Time > volley[0].Time).Cast<ActObject?>().FirstOrDefault();
            var smallAt = small is { } s ? pull.Where(s.Actor, s.Time) : null;
            // A tank standing still, which the client draws where it stands.
            if (smallAt is { } puddle && hit.Count > 0 && fight.StillAround(hit[0], volley[0].Time, 0.3, 0.2f) is { } tank) iceOff.Add(Vector2.Distance(puddle, tank));
            if (smallAt is { } a && grown is { } g && pull.Where(g.Actor, g.Time) is { } b) grownOff.Add(Vector2.Distance(a, b));
            if (small is { } smallOne && Fades(pull, smallOne) is { } smallGone) smallFades.Add(PullLog.Seconds(smallOne.Time, smallGone));
            if (grown is { } grownOne && Fades(pull, grownOne) is { } grownGone) grownFades.Add(PullLog.Seconds(grownOne.Time, grownGone));
            ice.Add($"{fight.Name} at K {Spread.F(fight.K(volley[0].Time))}: the Ice Missile on {string.Join(", ", hit.Select(pull.Who))}");
        }
    }

    private static DateTimeOffset? Fades(TeaPull pull, ActObject puddle)
        => pull.ModelStatuses.Where(m => m.Actor == puddle.Actor && m.Time > puddle.Time.AddSeconds(1) && m.Status != 0).Select(m => (DateTimeOffset?)m.Time).FirstOrDefault();

    // Round each marked player as Enumeration goes off: who stood within its circle by the client's positions, and what
    // became of them.
    private void ObserveTheEnumerations(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        if (fight.Hits(P2ActionId.EarthMissileIce).Concat(fight.Hits(P2ActionId.Enumeration)).Select(h => (DateTimeOffset?)h.Time).Min() is not { } at) return;
        var marked = PullLog.Clusters(pull.HeadMarkers.Where(m => m.Time >= fight.JKick && fight.InP2(m.Time) && m.Id == P2LockonId.Enumeration), m => m.Time, 1)
                            .Select(c => c.Select(m => m.Target).Distinct().ToList()).FirstOrDefault() ?? [];
        var living = marked.Where(p => pull.IsAlive(p, at)).ToList();
        // Each Enumeration's hits go to the circle whose marked player its helper stands on.
        var hits = fight.Hits(P2ActionId.Enumeration).Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target) && PullLog.Seconds(at, h.Time) < 0.5).ToList();
        foreach (var player in living)
        {
            if (pull.Positions.At(player, at) is not { } centre) continue;
            // The logging player's own lines can come a second apart; its own spot is still good to a few tenths.
            var round = pull.Living(at).Select(p => (Player: p, Apart: p == player ? 0
                                                         : pull.Positions.At(p, at) is { } pose && pose.Gap.TotalSeconds < (p == pull.Self ? 1 : 0.5)
                                                             ? (double)Vector2.Distance(pose.Position, centre.Position) : double.MaxValue))
                            .OrderBy(p => p.Apart).ToList();
            var own = hits.Where(h => living.MinBy(m => pull.Where(h.Source, h.Time) is { } helper && pull.Positions.At(m, at) is { } spot
                                                        ? Vector2.Distance(helper, spot.Position) : float.MaxValue) == player).ToList();
            var inIt = round.Where(p => p.Apart <= P2Geometry.EnumerationRadius).ToList();
            var died = inIt.Count(p => pull.DiedWithin(p.Player, at, 2) is not null);
            if (inIt.Count == P2Rules.EnumerationHolds)
            {
                rightCounts++;
                if (died == 0) rightCountsLived++;
                if (died == 0 && own.Count == 0 && round.Count > 3) fourthOut.Add(round[3].Apart);
                if (died == 0 && own.Count == 0) thirdIn.Add(round[2].Apart);
            }
            else
            {
                wrongCounts++;
                if (died == inIt.Count) wrongCountsAllDied++;
            }
            hitIn.AddRange(own.Select(h => round.FirstOrDefault(p => p.Player == h.Target).Apart).Where(d => d is > 0 and < double.MaxValue));
            counts.Add($"{fight.Name}: the Enumeration round {pull.Who(player)} held {inIt.Count} by the client's positions "
                       + $"({string.Join(", ", round.Take(5).Select(p => $"{pull.Who(p.Player)} {(p.Apart < double.MaxValue ? $"{Spread.F(p.Apart)} y" : "where the log does not say")}"))}); "
                       + $"it hit {(own.Count == 0 ? "nobody" : string.Join(", ", own.Select(h => $"{pull.Who(h.Target)} {pull.Describe(h)}")))}; {died} in it died within 2 s");
        }
    }

    public IEnumerable<LogFinding> Findings()
    {
        yield return Farthest("Earth Missile goes under each of the two living players farthest from Brute Justice", missileCasts, missilesOnTheFarthest, missiles);
        yield return Farthest("Hidden Minefield goes under each of the two living players farthest from Brute Justice", minefieldCasts, minefieldsOnTheFarthest, minefields);

        yield return missileHits.Finding(Section, "An Earth Missile kills whoever it hits", SimSource.Line(TeaP2Source.Actions, "public static readonly EnemyAction EarthMissile ="),
            "it kills, a tank's invulnerability aside");
        yield return minefieldHits.Finding(Section, "Hidden Minefield kills whoever it hits", SimSource.Line(TeaP2Source.Actions, "public static readonly EnemyAction HiddenMinefield ="),
            "it kills, a tank's invulnerability aside");

        var (into, outOf) = (new Spread(sludgeIn), new Spread(sludgeOut));
        yield return new LogFinding(Section, "The sludge gives Sludge and Heavy to whoever stands in it: how far from its centre a player took them and lost them",
            TeaP2Source.Constant("float SludgeRadius ="), $"within {P2Geometry.SludgeRadius} y of its missile's centre, both statuses together",
            sludgeGains == 0 ? "nobody stood in a sludge"
                : $"{sludgeWithHeavy} of {sludgeGains} gains of Sludge came with Heavy; taken {into.Describe(" y")} from the centre, lost {outOf.Describe(" y")} from it. "
                  + "Client positions of a player on the move",
            sludgeGains == 0 ? Verdict.NotInTheseLogs
            : sludgeWithHeavy < sludgeGains ? Verdict.Differs
            : into.Count + outOf.Count < 3 ? Verdict.Inconclusive
            : into.Max > P2Geometry.SludgeRadius + 1 || outOf.Count > 0 && outOf.Min < P2Geometry.SludgeRadius - 1 ? Verdict.Differs
            : into.Count + outOf.Count >= 3 ? Verdict.Matches
            : Verdict.Inconclusive)
        {
            Details = sludge,
        };

        yield return new LogFinding(Section, "Heavy's slow, the count its line carries", TeaP2Source.Constant("int SludgeSlowsBy ="), $"{P2Rules.SludgeSlowsBy}: 40 % slower",
            heavies == 0 ? "nobody took Heavy" : $"{heaviesOfForty} of {heavies} gains carried {P2Rules.SludgeSlowsBy}",
            heavies == 0 ? Verdict.NotInTheseLogs : heaviesOfForty == heavies ? Verdict.Matches : Verdict.Differs);

        var stays = new Spread(sludgeStays);
        yield return new LogFinding(Section, "Whoever stays in the sludge dies of it",
            TeaP2Source.Constant("float SludgeKillsAfter ="), $"after {P2Duration.SludgeKillsAfter} s in it",
            stays.Count == 0 ? "nobody stood in a sludge" : $"stays of {stays.Describe(" s")}; {longStays} lasted {P2Duration.SludgeKillsAfter + 0.2} s or more, {longStaysDied} of them dying in it",
            stays.Count == 0 ? Verdict.NotInTheseLogs : longStays == 0 ? Verdict.Inconclusive : longStaysDied == longStays ? Verdict.Matches : Verdict.Differs);

        var fades = new Spread(sludgeFades);
        yield return new LogFinding(Section, "The sludge fades", TeaP2Source.Constant("float SludgeLasts ="), $"{P2Duration.SludgeLasts} s after it appears",
            $"its model status changes {fades.Describe(" s")} after it appears", LogFinding.Compare(fades, P2Duration.SludgeLasts, 0.3));

        var (stepped, came) = (new Spread(setOffAt), new Spread(cameWithout));
        yield return new LogFinding(Section, "A hidden mine goes off once a player's centre comes within its reach",
            TeaP2Source.Constant("float MineStep ="), $"{P2Geometry.MineStep} y from its centre",
            stepped.Count + came.Count == 0 ? "no mine lay"
                : $"a stepper walking under {SlowWalk} y/s drawn {stepped.Describe(" y")} from it a tenth after the server placed its blast; the nearest a player "
                  + $"walking so came to a mine still live half a second on: {came.Describe(" y")}. Client positions; a player is drawn late",
            stepped.Count == 0 ? came.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive
            : stepped.Median > P2Geometry.MineStep + 0.5 || came.Count > 0 && came.Min < P2Geometry.MineStep - 0.3 ? Verdict.Differs
            : came.Count > 0 ? Verdict.Matches : Verdict.Inconclusive)
        {
            Details = mines,
        };

        var others = new Spread(blastOthers.Where(d => !double.IsNaN(d)));
        yield return new LogFinding(Section, "A mine's blast hits everyone within 8 y of it",
            SimSource.Line(TeaP2Source.Mines, "UNVERIFIED: that the blast kills those near it outright"), "everyone within the sheet's 8 y of the mine dies, its stepper by the tank rule",
            mineHits == 0 ? "no mine went off"
                : $"{mineHitsOnTheStepperAlone} of {mineHits} hit their stepper alone; the nearest other living player stood {others.Describe(" y")} from the mine",
            mineHits == 0 ? Verdict.NotInTheseLogs : others.Count > 0 && others.Min < 8 - 0.5 ? Verdict.Differs : Verdict.Inconclusive)
        {
            Details = steppers,
        };

        yield return new LogFinding(Section, "Whoever sets a mine off: a non-tank dies, a tank needs a cooldown",
            TeaP2Source.Constant("float HiddenMineMitigation ="), $"a non-tank dies; a human tank needs {P2Rules.HiddenMineMitigation} mitigation, an invulnerability not counted",
            mineHits == 0 ? "no mine went off" : $"{nonTankSteppers} set off by a non-tank, {nonTankSteppersLived} of whom lived; the damage each stepper took is below",
            mineHits == 0 ? Verdict.NotInTheseLogs : nonTankSteppersLived > 0 ? Verdict.Differs : nonTankSteppers > 0 ? Verdict.Matches : Verdict.Inconclusive)
        {
            Details = steppers,
        };

        yield return new LogFinding(Section, "A mine nobody set off goes off as Shrapnel",
            SimSource.Line(TeaP2Source.Scenario, "fight.TheMinesThatAreLeftGoOff(start + "), "it kills everyone, 20.2 s into the part",
            $"{minesLeft} mines never seen to go off; {shrapnel} Shrapnels", shrapnel == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive);

        yield return new LogFinding(Section, "The ice marker goes on a tank", SimSource.Line(TeaP2Source.State, "var iceOnTheMainTank = missileCommand.NextBool();"),
            "either tank, each as likely", iceMarkers == 0 ? "no ice marker" : $"{iceOnATank} of {iceMarkers} on a tank",
            iceMarkers == 0 ? Verdict.NotInTheseLogs : iceOnATank == iceMarkers ? Verdict.Matches : Verdict.Differs)
        {
            Details = marks,
        };

        yield return new LogFinding(Section, "The Enumeration markers go on two damage dealers", SimSource.Line(TeaP2Source.State, "var enumeration = missileCommand.Shuffle(DamageDealers);"),
            $"{P2Rules.EnumerationMarkers} damage dealers, rolled", enumerationPulls == 0 ? "no Enumeration markers" : $"{enumerationOnTwoDamageDealers} of {enumerationPulls}",
            enumerationPulls == 0 ? Verdict.NotInTheseLogs : enumerationOnTwoDamageDealers == enumerationPulls ? Verdict.Matches : Verdict.Differs);

        var (offTheTank, grownOn) = (new Spread(iceOff), new Spread(grownOff));
        yield return new LogFinding(Section, "The Ice Missile hits its tank alone, and the ice lies where it stood",
            SimSource.Line(TeaP2Source.Mechanics, "Ice.Lands(tank.Position);"), "round the marked tank, the small puddle on its spot and the grown one on the same centre",
            iceMissiles == 0 ? "no Ice Missile"
                : $"{iceOnItsTankAlone} of {iceMissiles} hit their tank alone; the small puddle {offTheTank.Describe(" y")} off where a tank standing still stood, the grown one {grownOn.Describe(" y")} off "
                  + "the small one's",
            iceMissiles == 0 ? Verdict.NotInTheseLogs
            : iceOnItsTankAlone == iceMissiles && (offTheTank.Count == 0 || offTheTank.Max <= 0.5) && (grownOn.Count == 0 || grownOn.Max <= 0.1) ? Verdict.Matches
            : Verdict.Differs)
        {
            Details = ice,
        };

        var (small, grown) = (new Spread(smallFades), new Spread(grownFades));
        yield return new LogFinding(Section, "The ice's small puddle fades", TeaP2Source.Constant("float SmallIceLasts ="), $"{P2Duration.SmallIceLasts} s after it appears",
            $"its model status changes {small.Describe(" s")} after it appears", LogFinding.Compare(small, P2Duration.SmallIceLasts, 0.3));
        yield return new LogFinding(Section, "The grown puddle fades", TeaP2Source.Constant("float GrownIceLasts ="), $"{P2Duration.GrownIceLasts} s after it appears",
            $"its model status changes {grown.Describe(" s")} after it appears", LogFinding.Compare(grown, P2Duration.GrownIceLasts, 0.3));

        yield return new LogFinding(Section, "An Enumeration must hold exactly three: any other count kills everyone in it",
            TeaP2Source.Constant("int EnumerationHolds ="), $"{P2Rules.EnumerationHolds} in it live; any other count, all in it die",
            rightCounts + wrongCounts == 0 ? "no Enumeration with its marked player alive"
                : $"{rightCountsLived} of {rightCounts} circles of three killed nobody; {wrongCountsAllDied} of {wrongCounts} of another count killed all in them. Counted "
                  + $"by the client's positions within {P2Geometry.EnumerationRadius} y",
            rightCounts + wrongCounts == 0 ? Verdict.NotInTheseLogs
            : rightCountsLived == rightCounts && wrongCountsAllDied == wrongCounts ? wrongCounts > 0 ? Verdict.Matches : Verdict.Inconclusive
            : Verdict.Differs)
        {
            Details = counts,
        };

        var (third, fourth) = (new Spread(thirdIn), new Spread(fourthOut));
        var hitAt = new Spread(hitIn);
        yield return new LogFinding(Section, "An Enumeration's radius: the third nearest stood in a circle that killed nobody, the fourth outside it",
            TeaP2Source.Constant("float EnumerationRadius ="), $"{P2Geometry.EnumerationRadius} y round its marked player",
            third.Count + hitAt.Count == 0 ? "no Enumeration with three"
                : $"in it, up to {(third.Count == 0 ? "none" : Spread.F(third.Max))} y (and hit, up to {(hitAt.Count == 0 ? "none" : Spread.F(hitAt.Max))} y); out of it, "
                  + $"from {(fourth.Count == 0 ? "none" : Spread.F(fourth.Min))} y. Client positions",
            third.Count + hitAt.Count == 0 ? Verdict.NotInTheseLogs
            : Math.Max(third.Count == 0 ? 0 : third.Max, hitAt.Count == 0 ? 0 : hitAt.Max) > P2Geometry.EnumerationRadius + 0.5
              || fourth.Count > 0 && fourth.Min < P2Geometry.EnumerationRadius - 0.5 ? Verdict.Differs
            : third.Count > 0 && fourth.Count > 0 ? Verdict.Matches
            : Verdict.Inconclusive);
    }

    private static LogFinding Farthest(string name, int casts, int onTheFarthest, List<string> details)
        => new(Section, name, SimSource.Line(TeaP2Source.Mechanics, "world.Party.Find.FarestN(BruteJustice.Position(), 2)"),
            "the two farthest from his centre, read as the server places the circles' helpers",
            casts == 0 ? "none cast" : $"{onTheFarthest} of {casts} circles under one of the two farthest, within a yalm",
            casts == 0 ? Verdict.NotInTheseLogs : onTheFarthest == casts ? Verdict.Matches : Verdict.Differs)
        {
            Details = details,
        };
}
