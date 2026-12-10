using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// The Chakrams part's attacks: the Steam Chakrams and their lanes, Optical Sight's Hawk Blasters, Photon and Spin Crusher.
internal sealed class TeaP2ChakramsPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P2 chakrams, Hawk Blasters, Photon and Spin Crusher";

    // How far the server spawns a chakram before the client adds it, at most: its lane's player is looked for over that.
    private const double SpawnReachesTheClient = 0.5;

    // How long after the server a player the logging client draws walks past a spot, as measured against the server's
    // own reads of a player's spot.
    private const double DrawnLate = 0.12;

    private readonly List<double> ringRadii = [], facingOff = [], laneOff = [], hiddenAfter = [], removedAfter = [];
    private readonly List<string> axes = [], lanes = [], rows = [], blasterFits = [], photons = [], spins = [];
    private int pairs, pairsOpposite, chakramsTurned, bothOnOne, laneSets;
    private readonly LethalHits laneHits = new(), blasterHits = new(), spinHits = new();
    private int blasterBars, blastersOnEveryone, photonVolleys, photonOnEveryone, photonsToOneHp, photonHits;
    private readonly List<double> blasterReadAt = [], photonFromCruiseChaser = [], spinOffItsFacing = [], spinOffItsTarget = [];

    public void Observe(TeaPull pull)
    {
        if (TeaP2Fight.Of(pull) is not { } fight) return;
        ObserveTheChakrams(fight);
        ObserveTheBlasters(fight);
        ObservePhoton(fight);
        ObserveSpinCrusher(fight);
    }

    private void ObserveTheChakrams(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        var chakrams = fight.Appearing(P2BNpcBaseId.SteamChakram).Where(c => c.Position is not null).ToList();
        if (chakrams.Count == 0) return;
        foreach (var chakram in chakrams) ringRadii.Add(Vector2.Distance(chakram.Position!.Value, TeaPull.Centre));
        if (chakrams.Count == 2)
        {
            pairs++;
            var (a, b) = (TeaPull.Bearing(chakrams[0].Position!.Value), TeaPull.Bearing(chakrams[1].Position!.Value));
            if (Math.Abs(Math.Abs(a - b) - 180) <= 2 && Math.Abs(a / 45 - Math.Round(a / 45)) * 45 <= 2) pairsOpposite++;
            axes.Add($"{TeaPull.Compass((int)Math.Round(Math.Min(a, b) / 45) * 45)} and {TeaPull.Compass((int)Math.Round(Math.Max(a, b) / 45) * 45)}");
        }
        var aimedAt = new List<uint>();
        foreach (var chakram in chakrams)
        {
            var heading = chakram.Heading ?? 0f;
            if (fight.Casts(P2ActionId.EyeOfTheChakram).Where(c => c.Source == chakram.Actor).Select(pull.CastAt).OfType<ActCastAt>().Cast<ActCastAt?>().FirstOrDefault()
                is { } cast)
                facingOff.Add(TeaPull.Degrees(PullLog.AngleBetween(cast.Heading, heading)));
            if (pull.Moves.Any(m => m.Actor == chakram.Actor && TeaPull.Degrees(PullLog.AngleBetween(m.Heading, heading)) > 1)) chakramsTurned++;
            // The living player nearest the lane's line ahead of it, over the moments the server can have spawned it at.
            var from = chakram.Position!.Value;
            var ahead = new Vector2(MathF.Sin(heading), MathF.Cos(heading));
            (uint Player, double Off)? best = null;
            for (var t = chakram.Time.AddSeconds(-SpawnReachesTheClient); t <= chakram.Time; t = t.AddSeconds(0.05))
                foreach (var player in pull.Living(t))
                    if (pull.Positions.At(player, t) is { Gap.TotalSeconds: < 0.5 } pose && Vector2.Dot(pose.Position - from, ahead) > 0)
                    {
                        var off = Math.Abs(Cross(ahead, pose.Position - from));
                        if (best is null || off < best.Value.Off) best = (player, off);
                    }
            if (best is not { } nearest) continue;
            laneOff.Add(nearest.Off);
            aimedAt.Add(nearest.Player);
            lanes.Add($"{fight.Name}: a chakram at {TeaPull.Compass((int)Math.Round(TeaPull.Bearing(from) / 45) * 45)}, its lane {Spread.F(nearest.Off)} y from "
                      + $"{pull.Who(nearest.Player)} as it spawned");
            var hidden = pull.ModelStatuses.Where(m => m.Actor == chakram.Actor && (m.Status & ActModelStatus.Hidden) != 0 && m.Time > chakram.Time.AddSeconds(2))
                             .Select(m => (DateTimeOffset?)m.Time).FirstOrDefault();
            var hit = fight.Hits(P2ActionId.EyeOfTheChakram).Where(h => h.Source == chakram.Actor).Select(h => (DateTimeOffset?)h.Time).FirstOrDefault();
            if (hit is { } went && hidden is { } hid) hiddenAfter.Add(PullLog.Seconds(went, hid));
            if (hit is { } gone && fight.LeftAt(chakram.Actor, gone) is { } left) removedAfter.Add(PullLog.Seconds(gone, left));
        }
        if (aimedAt.Count == 2)
        {
            laneSets++;
            if (aimedAt[0] == aimedAt[1]) bothOnOne++;
        }
        var laneHit = fight.Hits(P2ActionId.EyeOfTheChakram).Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).ToList();
        laneHits.Observe(pull, laneHit, h => $"a lane at K {Spread.F(fight.K(h.Time))}");
        foreach (var h in laneHit.Where(h => pull.Outcome(h) is HitOutcome.Survived or HitOutcome.Killed))
            rows.Add(h.KnockbackRow is { } row ? $"row {row}" : pull.Outcome(h) == HitOutcome.Killed ? "no throw, the hit itself killed" : "no throw");
    }

    private static double Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    // Each Hawk Blaster's spot against the living players' as Optical Sight went out and as the blasters were cast: a
    // player who moved between the two tells which moment the spot was read at.
    private void ObserveTheBlasters(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        if (fight.Hits(P2ActionId.OpticalSight).Cast<ActHit?>().FirstOrDefault() is not { } sight) return;
        foreach (var bar in fight.Bars(P2ActionId.HawkBlaster).Where(b => PullLog.Seconds(sight.Time, b[0].Time) is > 0 and < 1))
        {
            blasterBars++;
            var living = pull.Living(sight.Time).ToList();
            if (bar.Count == living.Count) blastersOnEveryone++;
            foreach (var cast in bar)
            {
                if (pull.CastAt(cast) is not { } at) continue;
                var candidates = living.Select(p => (Player: p, Apart: pull.Positions.At(p, cast.Time) is { } pose ? Vector2.Distance(pose.Position, at.Position) : float.MaxValue))
                                       .ToList();
                if (candidates.Count == 0) continue;
                var owner = candidates.MinBy(p => p.Apart);
                if (owner.Apart > 3) continue;
                var (then, now) = (pull.Positions.At(owner.Player, sight.Time), pull.Positions.At(owner.Player, cast.Time));
                if (then is not { } before || now is not { } after || Vector2.Distance(before.Position, after.Position) < 0.5) continue;
                // The moment the drawn track came nearest the spot, less the drawing's own lateness.
                var nearest = Enumerable.Range(-20, 41).Select(k => sight.Time.AddSeconds(k * 0.025))
                                        .Select(t => (Time: t, Apart: pull.Positions.At(owner.Player, t) is { } p ? Vector2.Distance(p.Position, at.Position) : float.MaxValue))
                                        .MinBy(s => s.Apart);
                if (nearest.Apart > 0.6) continue;
                var read = PullLog.Seconds(sight.Time, nearest.Time) - DrawnLate;
                blasterReadAt.Add(read);
                blasterFits.Add($"{fight.Name}: {pull.Who(owner.Player)}, walking, drawn nearest its blaster's spot ({Spread.F(nearest.Apart)} y) "
                                + $"{Spread.F(PullLog.Seconds(sight.Time, nearest.Time))} s after Optical Sight went out; the blasters were cast "
                                + $"{Spread.F(PullLog.Seconds(sight.Time, cast.Time))} s after it");
            }
        }
        blasterHits.Observe(pull, fight.Hits(P2ActionId.HawkBlaster).Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)),
            h => $"a Hawk Blaster at K {Spread.F(fight.K(h.Time))}");
    }

    private void ObservePhoton(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        // The Chakrams part's Photon alone: Photon 2 hits the tanks only, measured with the Super Jump part.
        foreach (var volley in fight.Volleys(P2ActionId.PhotonHit).Where(v => fight.K(v[0].Time) < TeaP2SuperJumpPullLogs.Photon2After))
        {
            photonVolleys++;
            var hits = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).ToList();
            var living = pull.Living(volley[0].Time.AddSeconds(-0.05)).Count();
            if (hits.Select(h => h.Target).Distinct().Count() == living) photonOnEveryone++;
            foreach (var hit in hits)
            {
                if (pull.Outcome(hit) != HitOutcome.Survived) continue;
                photonHits++;
                if (pull.HpAfter(hit) == 1) photonsToOneHp++;
            }
            if (fight.CruiseChaser is { } chaser && pull.Where(chaser, volley[0].Time) is { } cc)
                foreach (var source in volley.Select(h => h.Source).Distinct())
                    if (pull.Where(source, volley[0].Time) is { } helper)
                        photonFromCruiseChaser.Add(Vector2.Distance(helper, cc));
            photons.Add($"{fight.Name} at K {Spread.F(fight.K(volley[0].Time))}: {hits.Count} hits on {living} living, "
                        + string.Join(", ", hits.Select(h => $"{pull.Who(h.Target)} {pull.Describe(h)}")));
        }
    }

    // Spin Crusher's cast: its own facing against the bearing to Cruise Chaser's target as it starts, and the cone's
    // direction as it goes off.
    private void ObserveSpinCrusher(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        foreach (var cast in fight.Casts(P2ActionId.SpinCrusher))
        {
            if (pull.CastAt(cast) is not { } at) continue;
            if (pull.TargetOf(cast.Source, cast.Time) is { } target && pull.Positions.At(target, cast.Time) is { Gap.TotalSeconds: < 0.5 } pose)
                spinOffItsTarget.Add(TeaP2Fight.OffTheFacing(at.Position, at.Heading, pose.Position));
            if (fight.Hits(P2ActionId.SpinCrusher).Where(h => h.Source == cast.Source && h.Rotation is not null).Cast<ActHit?>().FirstOrDefault() is { } cone)
                spinOffItsFacing.Add(TeaPull.Degrees(PullLog.AngleBetween(cone.Rotation!.Value, at.Heading)));
            var struck = fight.Hits(P2ActionId.SpinCrusher).Where(h => h.Source == cast.Source && h.HitSomeone && ActorIds.IsPlayer(h.Target)).ToList();
            spins.Add($"{fight.Name} at K {Spread.F(fight.K(cast.Time))}: " + (struck.Count == 0 ? "it hit nobody"
                : string.Join(", ", struck.Select(h => $"{pull.Who(h.Target)} ({fight.Role(h.Target)}) {pull.Describe(h)}"
                                                       + (h.KnockbackRow is { } row ? $", thrown by row {row}" : "")))));
            spinHits.Observe(pull, struck.Where(h => !pull.IsTank(h.Target)), h => $"Spin Crusher at K {Spread.F(fight.K(h.Time))}");
        }
    }

    public IEnumerable<LogFinding> Findings()
    {
        var ring = new Spread(ringRadii);
        yield return new LogFinding(Section, "The Steam Chakrams' ring: each chakram's distance from the centre as it appears",
            TeaP2Source.Constant("float ChakramRing ="), $"{P2Geometry.ChakramRing} y", ring.Describe(" y"), LogFinding.Compare(ring, P2Geometry.ChakramRing, 0.1));

        yield return new LogFinding(Section, "The two chakrams stand on both ends of one axis, a cardinal's or an intercardinal's",
            SimSource.Line(TeaP2Source.State, "var axis = (TeaP2ChakramAxis)rolls.NextInt(4);"), "one of the four axes, each as likely",
            pairs == 0 ? "no pair of chakrams" : $"{pairsOpposite} of {pairs} pairs: {TeaP1ActorsPullLogs.Tally(axes)}. Too few to tell the odds",
            pairs == 0 ? Verdict.NotInTheseLogs : pairsOpposite == pairs ? Verdict.Matches : Verdict.Differs);

        var faced = new Spread(facingOff);
        yield return new LogFinding(Section, "Each chakram faces down its lane from its spawn on, and never turns",
            SimSource.Line(TeaP2Source.Mechanics, "Placement: new Placement(from, 0f).Face(through),"), "turned to its aim as it spawns, and not again",
            faced.Count == 0 ? "no chakram cast" : $"its spawn facing {faced.Describe(" degrees", "0.0")} off its cast's own; {chakramsTurned} turned by a move line",
            faced.Count == 0 ? Verdict.NotInTheseLogs : faced.Max <= 1 && chakramsTurned == 0 ? Verdict.Matches : Verdict.Differs);

        var off = new Spread(laneOff);
        yield return new LogFinding(Section, "Each lane is laid through one living player's spot as its chakram spawns",
            SimSource.Line(TeaP2Source.Mechanics, "var aimedAt = FirstLiving(aims[k])?.Position ?? Vector3.Zero;"),
            "through the first living seat of its roll's order, where it stands as the chakram spawns",
            off.Count == 0 ? "no chakram with anyone alive"
                : $"the nearest living player stood {off.Describe(" y")} from its line in the half second before the client added the chakram",
            off.Count == 0 ? Verdict.NotInTheseLogs : off.Quantile(0.9) <= 0.3 ? Verdict.Matches : Verdict.Differs)
        {
            Details = lanes,
        };

        yield return new LogFinding(Section, "Both lanes may go through one player",
            SimSource.Line(TeaP2Source.State, "var secondAim = rolls.Shuffle(PerRole.All);"), "each lane's order rolled apart, so both can take one seat",
            laneSets == 0 ? "no pair of lanes" : $"{bothOnOne} of {laneSets} pairs of lanes went through one player",
            laneSets == 0 ? Verdict.NotInTheseLogs : bothOnOne > 0 ? Verdict.Matches : Verdict.Inconclusive);

        yield return laneHits.Finding(Section, "A lane kills whoever it hits", SimSource.Line(TeaP2Source.Actions, "A hit kills, short of a tank's"),
            "it kills, a tank's invulnerability aside");

        yield return new LogFinding(Section, "A lane's throw: the Knockback row its hit names",
            TeaP2Source.Constant("float ChakramKnockback ="),
            $"{P2Rules.ChakramKnockback} y at {P2Rules.ChakramKnockbackSpeed} y/s, the row the hit names (76: 30 y at 30 y/s)",
            rows.Count == 0 ? "no lane hit a living player" : TeaP1ActorsPullLogs.Tally(rows),
            rows.Count == 0 ? Verdict.NotInTheseLogs : rows.Any(r => r.StartsWith("row ", StringComparison.Ordinal) && r != "row 76") ? Verdict.Differs
            : rows.Contains("row 76") ? Verdict.Matches : Verdict.Inconclusive);

        var (hid, removed) = (new Spread(hiddenAfter), new Spread(removedAfter));
        yield return new LogFinding(Section, "The chakrams fade after their hit",
            TeaP2Source.Constant("float ChakramsLeaveAfterTheirHit ="), $"{P2Duration.ChakramsLeaveAfterTheirHit} s after it",
            hid.Count + removed.Count == 0 ? "no chakram seen to go"
                : $"hidden {hid.Describe(" s")} after it; the client drops them {removed.Describe(" s")} after it",
            hid.Count == 0 ? removed.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive
            : LogFinding.Compare(hid, P2Duration.ChakramsLeaveAfterTheirHit, 0.25));

        yield return new LogFinding(Section, "A Hawk Blaster under every living player, cast together after Optical Sight",
            SimSource.Line(TeaP2Source.Mechanics, "A blaster on every spot read"), "one on each living player's spot as Optical Sight went out",
            blasterBars == 0 ? "no Hawk Blasters" : $"{blastersOnEveryone} of {blasterBars} sets, one blaster for each player living as Optical Sight went out",
            blasterBars == 0 ? Verdict.NotInTheseLogs : blastersOnEveryone == blasterBars ? Verdict.Matches : Verdict.Differs);

        var read = new Spread(blasterReadAt);
        yield return new LogFinding(Section, "When a Hawk Blaster reads its player's spot: as Optical Sight goes out, or as the blasters are cast 0.22 s on",
            SimSource.Line(TeaP2Source.Mechanics, "UNVERIFIED: that the spots are read as it"), "as Optical Sight goes out",
            read.Count == 0 ? "no player walked past its blaster's spot"
                : $"the walkers' drawn tracks pass their spots {read.Describe(" s")} after Optical Sight goes out, less the drawing's {DrawnLate} s lateness. "
                  + $"That lateness spreads from -0.01 to 0.19 s",
            read.Count < 3 ? read.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive
            : blasterReadAt.All(r => Math.Abs(r) <= 0.1) ? Verdict.Matches
            : blasterReadAt.All(r => Math.Abs(r - 0.22) <= 0.1) ? Verdict.Differs
            : Verdict.Inconclusive)
        {
            Details = blasterFits,
        };

        yield return blasterHits.Finding(Section, "A Hawk Blaster kills whoever it hits", SimSource.Line(TeaP2Source.Actions, "public static readonly EnemyAction HawkBlaster ="),
            "it kills, a tank's invulnerability aside");

        var from = new Spread(photonFromCruiseChaser);
        yield return new LogFinding(Section, "Photon: a hit on each living player, from a helper on Cruise Chaser",
            SimSource.Line(TeaP2Source.Mechanics, "CastFromHelper(TeaP2Boss.CruiseChaser, Actions.PhotonHit, member, from.Placement());"),
            "one hit on every living seat, each from a helper standing on him",
            photonVolleys == 0 ? "no Photon went off"
                : $"{photonOnEveryone} of {photonVolleys} Photons hit every living player; their helpers stood {from.Describe(" y")} from him",
            photonVolleys == 0 ? Verdict.NotInTheseLogs : photonOnEveryone == photonVolleys && (from.Count == 0 || from.Max <= 0.5) ? Verdict.Matches : Verdict.Differs)
        {
            Details = photons,
        };

        yield return new LogFinding(Section, "Photon leaves each player it hits at 1 HP",
            SimSource.Line(TeaP2Source.Actions, "In the fight it leaves its target at exactly 1 HP, which is health and not played."), "no health is played",
            photonHits == 0 ? "no Photon hit on a living player" : $"{photonsToOneHp} of {photonHits} hits left their target at exactly 1 HP",
            LogFinding.Unplayed(photonHits));

        var (facing, target) = (new Spread(spinOffItsFacing), new Spread(spinOffItsTarget));
        yield return new LogFinding(Section, "Spin Crusher goes along Cruise Chaser's facing as its bar begins, which faces his target",
            SimSource.Line(TeaP2Source.Mechanics, "SpinCrusherFiresFrom = cruiseChaser.Placement();"), "along the facing he has as the bar begins",
            facing.Count + target.Count == 0 ? "no Spin Crusher"
                : $"the cone {facing.Describe(" degrees", "0.0")} off the cast's own facing; the cast's facing {target.Describe(" degrees", "0.0")} off the bearing to his "
                  + "target as it began",
            facing.Count == 0 ? target.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive
            : facing.Max <= 1 && (target.Count == 0 || target.Median <= 5) ? Verdict.Matches : Verdict.Differs)
        {
            Details = spins,
        };

        yield return spinHits.Finding(Section, "Spin Crusher kills a non-tank it hits", TeaP2Source.Constant("float SpinCrusherHalfAngle ="),
            "a non-tank in its cone dies; a tank lives, thrown 3.5 y");
    }
}
