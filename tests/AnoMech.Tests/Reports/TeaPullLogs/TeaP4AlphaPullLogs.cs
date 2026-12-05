using System.Numerics;
using AnoMech.Scenarios.Tea;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// Fate Calibration alpha's actors: his clones, the players' projections and their tethers, who casts each shown row, the
// Plaints, the crosses, and what the arena and he show through it.
internal sealed class TeaP4AlphaPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P4 alpha";

    private const double AlphaLasts = 75;

    private sealed record Caster(string Name, uint[] Actions, string Kind, int? Count, string Sim, string Anchor);

    private static readonly Caster[] Casters =
    [
        new("The clones' first tell", [P4ActionId.CloneFirstTell], "a clone", 1, "the end clone beside the safe one",
            SimSource.Line(TeaP4Source.Projections, "if (fight.Played) On(P4Geometry.FirstOrdersClone(safeClone))?.Cast(Actions.CloneFirstTell);")),
        new("The first order shown", TeaP4LogIds.ShownFirstOrders, "a helper", null, "a helper at every living player's projection",
            SimSource.Line(TeaP4Source.Projections, "=> ShowAt(at, Enumerable.Range(0, Dealt), order == TeaP4Order.Motion")),
        new("The defamation shown", [P4ActionId.ShownDefamation], "a helper", 1, "a helper on the defamation's projection",
            SimSource.Line(TeaP4Source.Projections, "fight.CastFromHelper(P4ActionId.ShownDefamation")),
        new("The shared sentence shown", [P4ActionId.ShownSharedSentence], "a helper", 1, "a helper on the shared sentence's projection",
            SimSource.Line(TeaP4Source.Projections, "=> ShowAt(at, [SharedSentence], P4ActionId.ShownSharedSentence")),
        new("The assaults shown", [P4ActionId.ShownAssault], "a helper", 3, "three helpers, each on an assault's projection",
            SimSource.Line(TeaP4Source.Projections, "=> ShowAt(at, Enumerable.Range(AssaultsFrom, Assaults), P4ActionId.ShownAssault")),
        new("The safe clone's tell", [P4ActionId.SafeCloneTell], "a clone", 1, "the safe clone",
            SimSource.Line(TeaP4Source.Projections, "if (fight.Played) On(safeClone)?.Cast(Actions.SafeCloneTell);")),
        new("The second order shown", TeaP4LogIds.ShownSecondOrders, "a helper", null, "a helper at each living nothing's projection and the defamation's",
            SimSource.Line(TeaP4Source.Projections, "=> ShowAt(at, TheRest, order == TeaP4Order.Motion ? P4ActionId.ShownSecondMotion")),
        new("The crosses shown", [P4ActionId.ShownCross], "a clone", 1, "each firing clone in turn",
            SimSource.Line(TeaP4Source.Projections, "clone.Cast(Actions.ShownCross);")),
        new("The crosses fired", [P4ActionId.Sacrament], "a clone", 1, "each firing clone in turn",
            SimSource.Line(TeaP4Source.Projections, "if (fight.Played) On(bearing)?.Cast(Actions.Sacrament);")),
        new("Alpha's orders", TeaP4LogIds.AlphaOrders, "a clone", 1, "the end clone beside the safe one, then the safe one",
            SimSource.Line(TeaP4Source.Mechanics, "if (Played) Clones.On(fromClone)?.Cast(order == TeaP4Order.Motion ? TeaP4Actions.AlphaMotion")),
    ];

    private readonly Dictionary<string, (List<string> Details, int Right, int Seen)> casts = Casters.ToDictionary(c => c.Name, _ => (new List<string>(), 0, 0));
    private readonly List<string> firstTellers = [];
    private readonly HashSet<int> firstTellLayouts = [];
    private int firstTellsSeen, firstTellsRight;
    private readonly List<string> clones = [], facings = [], warps = [], leavings = [], tethers = [], beside = [], colours = [], walks = [], plaints = [],
                                  severity = [], crosses = [], slots = [], states = [];
    private readonly List<double> radii = [], bearingsOff = [], facingsOff = [], besideOff = [], magic = [], physical = [];
    private int tetherPulls, tethersRight, leftSeen, leftStaying, shownClones, warpedAgain, colourCount, walkCount, plaintsSeen, plaintsInOrder, crossesSeen,
                crossesRight, slotPulls, slotsRight, statePulls, statesRight;

    public void Observe(TeaPull pull)
    {
        if (TeaP4Fight.Of(pull) is not { } fight) return;
        if (fight.Bars(P4ActionId.FateProjectionAlpha).FirstOrDefault() is not { } projection) return;
        var from = projection[0].Time;
        // Alpha runs until beta's Fate Projection, which comes some 75 s after its own.
        var until = fight.Bars(TeaP4LogIds.FateProjectionBeta).Where(b => b[0].Time > from).Select(b => (DateTimeOffset?)b[0].Time).FirstOrDefault()
                    ?? from.AddSeconds(AlphaLasts);
        Clones(fight, from, until);
        Projections(fight, from, until);
        foreach (var caster in Casters) Casts(fight, caster, from, until);
        FirstTeller(fight, from, until);
        Plaints(fight, from, until);
        Crosses(fight, from, until);
        Slots(fight, from, until);
        var seen = pull.ModelStates.Where(m => m.Actor == fight.Alexander && m.Time >= from && m.Time <= until).ToList();
        if (seen.Count > 0)
        {
            statePulls++;
            if (seen.Select(m => (byte)m.State).SequenceEqual([P4ModelState.Calibrating, P4ModelState.Standing])) statesRight++;
            states.Add($"{fight.Name}: his model state " + string.Join(", then ", seen.Select(m => $"{m.State} at P {Spread.F(fight.P(m.Time))}")));
        }
    }

    // The slots the Calibration sets, and what each is set to next.
    private void Slots(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var set = pull.MapEffects.Where(m => m.Time >= from && m.Time <= until && m.Flags == TeaP4LogIds.CalibrationSlots).ToList();
        if (set.Count == 0) return;
        slotPulls++;
        var back = set.Select(m => pull.MapEffects.Where(n => n.Slot == m.Slot && n.Time > set[^1].Time && n.Time <= until).Cast<ActMapEffect?>().FirstOrDefault())
            .OfType<ActMapEffect>().ToList();
        var sim = P4MapEffect.Calibrating.Select(e => (e.State, e.Slot)).ToHashSet();
        var simBack = P4MapEffect.AfterACalibration.Select(e => (e.State, e.Slot)).ToHashSet();
        if (set.Select(m => (m.Flags, (byte)m.Slot)).ToHashSet().SetEquals(sim) && back.Select(m => (m.Flags, (byte)m.Slot)).ToHashSet().SetEquals(simBack)) slotsRight++;
        slots.Add($"{fight.Name}: slots {string.Join(", ", set.Select(m => $"{m.Slot} {m.Flags:X8}"))} at P {Spread.F(fight.P(set[0].Time))}; "
                  + (back.Count == 0 ? "none set again" : $"then {string.Join(", ", back.Select(m => $"{m.Slot} {m.Flags:X8} at P {Spread.F(fight.P(m.Time))}"))}"));
    }

    private void Clones(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        foreach (var clone in fight.Clones)
        {
            var shows = fight.Timelines(TeaP4LogIds.WarpEnd, a => a == clone).Where(t => t.Time >= from && t.Time <= until).Select(t => t.Time).ToList();
            if (shows.Count == 0) continue;
            var placed = pull.Moves.Where(m => m.Actor == clone && m.Time >= from && m.Time <= shows[0].AddSeconds(0.5)).Cast<ActMove?>().LastOrDefault();
            if ((placed?.Position ?? pull.Where(clone, shows[0])) is not { } at) continue;
            var radius = TeaPull.Local(at).Length();
            var bearing = TeaPull.Bearing(at);
            var nearest = P4Geometry.AlphaCloneBearings.MinBy(b => TeaP4Fight.Apart(b, bearing));
            radii.Add(radius);
            bearingsOff.Add(TeaP4Fight.Apart(nearest, bearing));
            clones.Add($"{fight.Name}: one shown at P {Spread.F(fight.P(shows[0]))}, {Spread.F(radius)} y out on {Spread.F(bearing, "0.0")}");
            if (placed is { } move)
            {
                var facing = TeaP4Fight.Facing(move.Heading);
                var off = TeaP4Fight.Apart(facing, (bearing + 180) % 360);
                facingsOff.Add(off);
                facings.Add($"{fight.Name}: the clone on {Spread.F(bearing, "0.0")} faces {Spread.F(facing, "0.0")}, {Spread.F(off, "0.0")} degrees off the middle");
            }
            var outs = fight.Timelines(TeaP4LogIds.WarpStart, a => a == clone).Where(t => t.Time > shows[0] && t.Time <= until).Select(t => t.Time).ToList();
            var ins = shows.Skip(1).ToList();
            shownClones++;
            if (ins.Count > 0 && outs.Count > 0 && outs[0] < ins[0]) warpedAgain++;
            if (ins.Count > 0)
                warps.Add($"{fight.Name}: the clone on {Spread.F(bearing, "0.0")} warps out at P {string.Join(", ", outs.Select(t => Spread.F(fight.P(t))))} "
                          + $"and in again at P {string.Join(", ", ins.Select(t => Spread.F(fight.P(t))))}");
            if (outs.Count > 0 && outs[^1] > ins.DefaultIfEmpty(shows[0]).Max())
            {
                leftSeen++;
                var left = fight.LeftAt(clone, outs[^1]);
                if (left is null || PullLog.Seconds(outs[^1], left.Value) > 10) leftStaying++;
                leavings.Add($"{fight.Name}: the clone on {Spread.F(bearing, "0.0")} warps out at P {Spread.F(fight.P(outs[^1]))}, "
                             + (left is { } gone ? $"dropped by the client at P {Spread.F(fight.P(gone))}" : "never dropped by the client in the pull"));
            }
        }
    }

    private void Projections(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var drawn = pull.Tethers.Where(t => t.Id == P4TetherId.Projection && t.Time >= from && t.Time <= until).ToList();
        if (drawn.Count == 0) return;
        tetherPulls++;
        var living = pull.Living(drawn[0].Time).ToList();
        var fromPlayers = drawn.Where(t => ActorIds.IsPlayer(t.Source) && fight.IsProjection(t.Target)).ToList();
        if (fromPlayers.Count == drawn.Count && fromPlayers.Select(t => t.Source).ToHashSet().SetEquals(living)) tethersRight++;
        tethers.Add($"{fight.Name} at P {Spread.F(fight.P(drawn[0].Time))}: {drawn.Count} tethers for {living.Count} living, "
                    + $"{fromPlayers.Count} from a player to a projection");
        foreach (var tether in drawn)
        {
            var (player, projection) = ActorIds.IsPlayer(tether.Source) ? (tether.Source, tether.Target) : (tether.Target, tether.Source);
            var added = fight.Projections.Where(p => p.Actor == projection).Select(p => (DateTimeOffset?)p.Added).FirstOrDefault() ?? tether.Time;
            var at = added > tether.Time ? added : tether.Time;
            if (pull.Positions.At(projection, at) is not { } spot || fight.Fresh(player, at) is not { } owner) continue;
            var offset = spot.Position - owner;
            besideOff.Add(offset.Length());
            beside.Add($"{fight.Name}: {pull.Who(player)}'s projection {Spread.F(offset.Length())} y from it, ({Spread.F(offset.X)}, {Spread.F(offset.Y)})");
        }
        var projections = fight.Projections.Select(p => p.Actor).ToHashSet();
        foreach (var colour in pull.Statuses.Where(s => s.Gained && s.Status == P4StatusId.ProjectionColour && projections.Contains(s.Target)))
        {
            colourCount++;
            colours.Add($"{fight.Name}: on a projection at P {Spread.F(fight.P(colour.Time))}");
        }
        var moved = pull.Moves.Where(m => !m.Placed && projections.Contains(m.Actor) && m.Time >= from && m.Time <= until).ToList();
        if (moved.Count > 0)
        {
            walkCount += moved.Count;
            walks.Add($"{fight.Name}: {moved.Count} move lines of {moved.Select(m => m.Actor).Distinct().Count()} projections, "
                      + $"from P {Spread.F(fight.P(moved[0].Time))} to {Spread.F(fight.P(moved[^1].Time))}");
        }
    }

    // A row the sim casts with a bar shows a cast line; an instant one shows only its ability. Each time a row goes out
    // counts its distinct casters.
    private void Casts(TeaP4Fight fight, Caster caster, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var cast = fight.Casts(caster.Actions).Where(c => c.Time >= from && c.Time <= until).Select(c => (c.Time, c.Source, c.Action)).ToList();
        var events = cast.Count > 0 ? cast : fight.Hits(caster.Actions).Where(h => h.Time >= from && h.Time <= until).Select(h => (h.Time, h.Source, h.Action)).ToList();
        var (details, right, seen) = casts[caster.Name];
        foreach (var volley in PullLog.Clusters(events, e => e.Time, 0.3))
        {
            var sources = volley.Select(e => e.Source).Distinct().ToList();
            var kinds = sources.Select(fight.Kind).Distinct().ToList();
            seen++;
            if (kinds.SequenceEqual([caster.Kind]) && (caster.Count is not { } n || sources.Count == n)) right++;
            var on = sources.Where(fight.IsClone).Select(s => pull.Where(s, volley[0].Time)).OfType<Vector2>().Select(p => Spread.F(TeaPull.Bearing(p), "0.0")).ToList();
            details.Add($"{fight.Name} at P {Spread.F(fight.P(volley[0].Time))}: {sources.Count} from {string.Join(" and ", kinds)}"
                        + (on.Count > 0 ? $", the clones on {string.Join(", ", on)}" : "") + (cast.Count > 0 ? "" : ", no cast line"));
        }
        casts[caster.Name] = (details, right, seen);
    }

    // The clone that tells the first order and the one that casts it, by where each stood, with the safe clone's tell for the
    // layout: the sim has the end clone beside the safe one do both.
    private void FirstTeller(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        double? From(uint[] actions)
        {
            var cast = fight.Casts(actions).Where(c => c.Time >= from && c.Time <= until).Select(c => (c.Time, c.Source)).ToList();
            var events = cast.Count > 0 ? cast : fight.Hits(actions).Where(h => h.Time >= from && h.Time <= until).Select(h => (h.Time, h.Source)).ToList();
            return events.Count > 0 && events.MinBy(e => e.Time) is var first && fight.IsClone(first.Source) && pull.Where(first.Source, first.Time) is { } at
                ? TeaPull.Bearing(at)
                : null;
        }
        var tell = From([P4ActionId.CloneFirstTell]);
        var order = From(TeaP4LogIds.AlphaOrders);
        if (tell is null && order is null) return;
        var safe = From([P4ActionId.SafeCloneTell]);
        string On(double? bearing) => bearing is { } b ? $"the clone on {Spread.F(b, "0.0")}" : "none seen";
        if (safe is not { } safeBearing)
        {
            firstTellers.Add($"{fight.Name}: told by {On(tell)}, cast by {On(order)}, the safe clone not seen: its layout unknown, left out");
            return;
        }
        firstTellsSeen++;
        var teller = P4Geometry.FirstOrdersClone(P4Geometry.AlphaCloneBearings.MinBy(bearing => TeaP4Fight.Apart(bearing, safeBearing)));
        if (new[] { tell, order }.OfType<double>().All(b => TeaP4Fight.Apart(b, teller) <= 22.5)) firstTellsRight++;
        firstTellLayouts.Add((int)Math.Round(safeBearing));
        firstTellers.Add($"{fight.Name}: told by {On(tell)}, cast by {On(order)}, the safe clone on {Spread.F(safeBearing, "0.0")}");
    }

    private void Plaints(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var hits = fight.Hits(TeaPlaintIds.Obloquy, TeaPlaintIds.Solidarity, TeaPlaintIds.Severity).Where(h => h.Time >= from && h.Time <= until).ToList();
        if (hits.Count == 0) return;
        plaintsSeen++;
        var first = hits.GroupBy(h => h.Action).Select(g => (Action: g.Key, Time: g.Min(h => h.Time))).OrderBy(g => g.Time).ToList();
        uint[] order = [TeaPlaintIds.Obloquy, TeaPlaintIds.Solidarity, TeaPlaintIds.Severity];
        var spaced = first.Zip(first.Skip(1)).All(pair => PullLog.Seconds(pair.First.Time, pair.Second.Time) > 0.2);
        if (spaced && first.Select(f => f.Action).SequenceEqual(order.Where(action => first.Any(f => f.Action == action)))) plaintsInOrder++;
        plaints.Add($"{fight.Name}: " + string.Join(", ", first.Select(f => $"{pull.ActionName(f.Action)} at P {Spread.F(fight.P(f.Time))}")));
        foreach (var hit in hits.Where(h => h.Action == TeaPlaintIds.Severity && h.HitSomeone))
            foreach (var gain in pull.Statuses.Where(s => s.Gained && s.Target == hit.Target && PullLog.Seconds(hit.Time, s.Time) is >= -0.1 and <= 1.5
                                                           && s.Status is TeaPlaintIds.MagicVulnerabilityUp or TeaPlaintIds.PhysicalVulnerabilityUp))
            {
                (gain.Status == TeaPlaintIds.MagicVulnerabilityUp ? magic : physical).Add(gain.Duration);
                severity.Add($"{fight.Name}: {gain.Status} on {pull.Who(gain.Target)} for {Spread.F(gain.Duration)} s");
            }
    }

    // The safe clone is the one that told the second order; the others fire in turn.
    private void Crosses(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var fired = fight.Hits(P4ActionId.Sacrament).Where(h => h.Time >= from && h.Time <= until && fight.IsClone(h.Source))
                         .GroupBy(h => h.Source).Select(g => (Clone: g.Key, Time: g.Min(h => h.Time))).OrderBy(f => f.Time).ToList();
        if (fired.Count < 2) return;
        var bearings = fired.Select(f => pull.Where(f.Clone, f.Time) is { } at ? TeaPull.Bearing(at) : double.NaN).ToList();
        if (bearings.Any(double.IsNaN)) return;
        crossesSeen++;
        var westToEast = bearings.OrderBy(b => Math.Sin(b * Math.PI / 180)).ToList();
        if (bearings.SequenceEqual(westToEast)) crossesRight++;
        crosses.Add($"{fight.Name}: fired from the clones on {string.Join(", then ", bearings.Select(b => Spread.F(b, "0.0")))} at P "
                    + string.Join(", ", fired.Select(f => Spread.F(fight.P(f.Time)))));
    }

    public IEnumerable<LogFinding> Findings()
    {
        var radius = new Spread(radii);
        var bearingOff = new Spread(bearingsOff);
        yield return new LogFinding(Section, "The clones' spots", TeaP4Source.Constant("public const float CloneRadius ="),
            $"{P4Geometry.CloneRadius} y out on {string.Join(", ", P4Geometry.AlphaCloneBearings)}",
            radius.Count == 0 ? "no clone shown" : $"{radius.Describe(" y")} out, {Spread.F(bearingOff.Max, "0.0")} degrees off the nearest bearing at most",
            radius.Count == 0 ? Verdict.NotInTheseLogs : bearingOff.Max > 2 ? Verdict.Differs : LogFinding.Compare(radius, P4Geometry.CloneRadius, 0.2))
        {
            Details = clones,
        };

        var facing = new Spread(facingsOff);
        yield return new LogFinding(Section, "The clones face the middle", SimSource.Line(TeaP4Source.Projections, "Placement: new Placement(TeaConstants.Geometry.OnCompass(bearing, P4Geometry.CloneRadius), 0f).Face(Vector3.Zero)"),
            "each turned to the middle", facing.Count == 0 ? "no clone placed" : $"{facing.Describe(" degrees", "0.0")} off it",
            facing.Count == 0 ? Verdict.NotInTheseLogs : facing.Max <= 5 ? Verdict.Matches : Verdict.Differs)
        {
            Details = facings,
        };

        yield return new LogFinding(Section, "The clones warp out and in again inside the Calibration", SimSource.Line(TeaP4Source.Projections, "public void WarpIn(float at"),
            "every clone warps out and in again; the timeline rows hold when",
            shownClones == 0 ? "no clone shown" : $"{warpedAgain} of {shownClones} clones warped out and in again",
            shownClones == 0 ? Verdict.NotInTheseLogs : warpedAgain == shownClones ? Verdict.Matches : Verdict.Differs)
        {
            Details = warps,
        };

        yield return new LogFinding(Section, "How the clones leave after the crosses", SimSource.Line(TeaP4Source.Projections, "public void WarpOut(float at"),
            "warped out, staying hidden for the next Calibration",
            leftSeen == 0 ? "no clone warped out after the crosses" : $"{leftSeen} warped out (the warp's own animation); {leftStaying} still in the client's table 10 s on",
            leftSeen == 0 ? Verdict.NotInTheseLogs : leftStaying == leftSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = leavings,
        };

        yield return new LogFinding(Section, "The projections' tethers: one from each living player to its projection", TeaP4Source.Constant("public const ushort Projection = 98;"),
            $"tether {P4TetherId.Projection} from each living seat to its projection",
            tetherPulls == 0 ? "no projection tether" : $"{tethersRight} of {tetherPulls} pulls so",
            tetherPulls == 0 ? Verdict.NotInTheseLogs : tethersRight == tetherPulls ? Verdict.Matches : Verdict.Differs)
        {
            Details = tethers,
        };

        var besideAt = new Spread(besideOff);
        yield return new LogFinding(Section, "Where a projection stands as it joins", SimSource.Line(TeaP4Source.Projections, "projection.SetPosition(member.Placement());"),
            "on its player",
            besideAt.Count == 0 ? "no projection placed beside a player the log places" : $"{besideAt.Describe(" y")} from its player, as the client draws both",
            LogFinding.Compare(besideAt, 0, 0.3))
        {
            Details = beside,
        };

        yield return new LogFinding(Section, "The projections' colour status", TeaP4Source.Constant("public const ushort ProjectionColour ="),
            "not played", colourCount == 0 ? "none logged" : $"{colourCount} on projections", LogFinding.Unplayed(colourCount))
        {
            Details = colours,
        };

        yield return new LogFinding(Section, "The projections walk", SimSource.Line(TeaP4Source.Projections, "projection.SetPosition(member.Placement());"),
            "stood on their players as the tethers come and as they show, then still", walkCount == 0 ? "no projection's move line" : $"{walkCount} move lines", LogFinding.Unplayed(walkCount))
        {
            Details = walks,
        };

        yield return new LogFinding(Section, "The clone that tells alpha's first order and casts it", TeaP4Source.Constant("public static float FirstOrdersClone(float safeClone)"),
            $"the end clone beside the safe one: {P4Geometry.FirstOrdersClone(337.5f)} with the safe clone on 337.5, {P4Geometry.FirstOrdersClone(22.5f)} with it on 22.5",
            firstTellsSeen == 0 ? "no first order seen" : $"{firstTellsRight} of {firstTellsSeen} from it, with the safe clone on {firstTellLayouts.Count} bearing(s)",
            firstTellsSeen == 0 ? Verdict.NotInTheseLogs : firstTellsRight < firstTellsSeen ? Verdict.Differs : firstTellLayouts.Count < 2 ? Verdict.Inconclusive : Verdict.Matches)
        {
            Details = firstTellers,
        };

        foreach (var caster in Casters)
        {
            var (details, right, seen) = casts[caster.Name];
            yield return new LogFinding(Section, $"{caster.Name}: who casts it", caster.Anchor, caster.Sim,
                seen == 0 ? "not cast" : $"{right} of {seen} as the sim casts it",
                seen == 0 ? Verdict.NotInTheseLogs : right == seen ? Verdict.Matches : Verdict.Differs)
            {
                Details = details,
            };
        }

        yield return new LogFinding(Section, "The Plaints go off each at its own time", SimSource.Line(TeaP4Source.Mechanics, "public void DealTheAlphaPlaints(float at"),
            "Obloquy, then Solidarity, then Severity, each over 0.2 s after the one before; the timeline rows hold when",
            plaintsSeen == 0 ? "no Plaint seen" : $"so in {plaintsInOrder} of {plaintsSeen} pulls",
            plaintsSeen == 0 ? Verdict.NotInTheseLogs : plaintsInOrder == plaintsSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = plaints,
        };

        var magicUp = new Spread(magic);
        yield return new LogFinding(Section, "Severity's Magic Vulnerability Up", SimSource.Line(TeaP4Source.Plaints, "public const float SeverityMagicVulnerability ="),
            $"{TeaPlaintRules.SeverityMagicVulnerability} s", magicUp.Describe(" s"), LogFinding.Compare(magicUp, TeaPlaintRules.SeverityMagicVulnerability, 0.05))
        {
            Details = severity,
        };

        var physicalUp = new Spread(physical);
        yield return new LogFinding(Section, "Severity's Physical Vulnerability Up", SimSource.Line(TeaP4Source.Plaints, "public const float SeverityPhysicalVulnerability ="),
            $"{TeaPlaintRules.SeverityPhysicalVulnerability} s", physicalUp.Describe(" s"), LogFinding.Compare(physicalUp, TeaPlaintRules.SeverityPhysicalVulnerability, 0.05));

        yield return new LogFinding(Section, "The crosses fire west to east", SimSource.Line(TeaP4Source.Projections, ".OrderBy(bearing => MathF.Sin(float.DegreesToRadians(bearing))).ToList();"),
            "the three firing clones, west to east",
            crossesSeen == 0 ? "no crosses seen" : $"{crossesRight} of {crossesSeen} pulls west to east",
            crossesSeen == 0 ? Verdict.NotInTheseLogs : crossesRight == crossesSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = crosses,
        };

        yield return new LogFinding(Section, "The arena's slots through the Calibration", TeaP4Source.Constant("[] Calibrating ="),
            $"{string.Join(", ", P4MapEffect.Calibrating.Select(e => $"{e.Slot} {e.State:X8}"))}, then {string.Join(", ", P4MapEffect.AfterACalibration.Select(e => $"{e.Slot} {e.State:X8}"))}",
            slotPulls == 0 ? $"no slot set to {TeaP4LogIds.CalibrationSlots:X8}" : $"so in {slotsRight} of {slotPulls} pulls",
            slotPulls == 0 ? Verdict.NotInTheseLogs : slotsRight == slotPulls ? Verdict.Matches : Verdict.Differs)
        {
            Details = slots,
        };

        yield return new LogFinding(Section, "His model state through the Calibration", SimSource.Line(TeaP4Source.Constants, "public const byte Calibrating ="),
            $"{P4ModelState.Calibrating}, then {P4ModelState.Standing}",
            statePulls == 0 ? "no model state line" : $"so in {statesRight} of {statePulls} pulls",
            statePulls == 0 ? Verdict.NotInTheseLogs : statesRight == statePulls ? Verdict.Matches : Verdict.Differs)
        {
            Details = states,
        };
    }
}
