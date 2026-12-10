using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// The Super Jump part: Photon 2, Double Rocket Punch, Super Jump and Apocalyptic Ray.
internal sealed class TeaP2SuperJumpPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P2 Super Jump and the ray";

    // Photon 2 goes off after this on the fight's clock, Photon 1 long before it.
    internal const double Photon2After = 100;

    private int photons, photonsOnTheTanks, punches, punchesKeptTheRules, jumps, jumpsOnTheFarthest, rays, raysOfFive;
    private readonly List<string> photonDetails = [], punchDetails = [], jumpDetails = [], rayDetails = [];
    private readonly List<double> rayEvery = [], rayFirst = [], rayOffTarget = [], rayOffFarthest = [], rayHit = [], rayMissed = [];
    private readonly LethalHits landingHits = new(), rayHits = new();

    public void Observe(TeaPull pull)
    {
        if (TeaP2Fight.Of(pull) is not { } fight) return;
        ObservePhoton(fight);
        ObserveThePunch(fight);
        ObserveTheJump(fight);
        ObserveTheRay(fight);
    }

    private void ObservePhoton(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        foreach (var volley in fight.Volleys(P2ActionId.PhotonHit).Where(v => fight.K(v[0].Time) > Photon2After))
        {
            photons++;
            var hit = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).Select(h => h.Target).Distinct().ToList();
            var tanks = pull.Living(volley[0].Time).Where(pull.IsTank).ToList();
            if (hit.All(pull.IsTank) && tanks.All(hit.Contains)) photonsOnTheTanks++;
            photonDetails.Add($"{fight.Name} at K {Spread.F(fight.K(volley[0].Time))}: on {string.Join(", ", hit.Select(p => $"{pull.Who(p)} ({fight.Role(p)})"))}");
        }
    }

    private void ObserveThePunch(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        foreach (var cast in fight.Casts(P2ActionId.DoubleRocketPunch))
        {
            var volley = fight.Hits(P2ActionId.DoubleRocketPunch).Where(h => h.Source == cast.Source && PullLog.Seconds(cast.Time, h.Time) is > 0 and < 6).ToList();
            var hit = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target) && pull.Outcome(h) is HitOutcome.Killed or HitOutcome.Survived).ToList();
            if (hit.Count == 0) continue;
            punches++;
            // The sim's rules: a non-tank in it dies, and with fewer than two in it its taker dies.
            var kept = hit.All(h => (pull.Outcome(h) == HitOutcome.Killed) == (!pull.IsTank(h.Target) || hit.Count < P2Rules.DoubleRocketPunchNeeds));
            if (kept) punchesKeptTheRules++;
            punchDetails.Add($"{fight.Name} at K {Spread.F(fight.K(cast.Time))}: on {pull.Who(cast.Target)}, shared by "
                             + string.Join(", ", hit.Select(h => $"{pull.Who(h.Target)} ({fight.Role(h.Target)}) {TeaP1HandPullLogs.Damage(pull, h)}, {pull.Describe(h)}")));
        }
    }

    // Whom Brute Justice landed on, against the player farthest from him as Super Jump's bar ended. The one landed on is the
    // player its own hits put nearest the landing's spot (a hit carries where the server had its target), or with no hit the
    // player drawn nearest it. The farthest is read off every living player's drawn spot, a still one's last sample
    // included, since a player standing still logs no move of its own; a spot drawn more than half a second from its
    // nearest sample says so.
    private void ObserveTheJump(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        foreach (var cast in fight.Casts(P2ActionId.SuperJump))
        {
            var landing = fight.Hits(P2ActionId.SuperJumpLanding).Where(h => PullLog.Seconds(cast.Time, h.Time) is > 0 and < 6).ToList();
            if (landing.Count == 0) continue;
            var spot = pull.AbilitiesAt.Where(a => a.Action == P2ActionId.SuperJumpLanding && Math.Abs(PullLog.Seconds(a.Time, landing[0].Time)) < 0.2)
                           .Select(a => (Vector2?)a.Position).FirstOrDefault() ?? landing[0].TargetPosition;
            var barEnds = cast.Time.AddSeconds(cast.Seconds);
            if (spot is not { } at || pull.ServerAt(cast.Source, barEnds) is not { } him) continue;
            var far = pull.Living(barEnds).Select(p => (Player: p, Pose: pull.Positions.At(p, barEnds))).Where(p => p.Pose is not null)
                          .Select(p => (p.Player, FromHim: (double)Vector2.Distance(p.Pose!.Value.Position, him), Gap: p.Pose!.Value.Gap.TotalSeconds))
                          .OrderByDescending(p => p.FromHim).ToList();
            if (far.Count == 0) continue;
            jumps++;
            var struck = landing.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).ToList();
            var onIt = struck.Where(h => h.TargetPosition is not null).OrderBy(h => Vector2.Distance(h.TargetPosition!.Value, at))
                             .Select(h => (uint?)h.Target).FirstOrDefault()
                       ?? pull.Living(landing[0].Time).Select(p => (Player: p, Pose: pull.Positions.At(p, landing[0].Time))).Where(p => p.Pose is not null)
                              .OrderBy(p => Vector2.Distance(p.Pose!.Value.Position, at)).Select(p => p.Player).First();
            var onItFromHim = far.Where(p => p.Player == onIt).Select(p => (double?)p.FromHim).FirstOrDefault();
            if (onIt == far[0].Player || onItFromHim >= far[0].FromHim - 1) jumpsOnTheFarthest++;
            landingHits.Observe(pull, struck.Where(h => h.Target != onIt), h => $"Super Jump's landing at K {Spread.F(fight.K(h.Time))}");
            static string Gap(double gap) => gap > 0.5 ? $" (drawn {Spread.F(gap)} s from a sample)" : "";
            var onItGap = far.Where(p => p.Player == onIt).Select(p => p.Gap).FirstOrDefault();
            jumpDetails.Add($"{fight.Name} at K {Spread.F(fight.K(landing[0].Time))}: landed on {pull.Who(onIt)}, "
                            + (onItFromHim is { } d ? $"{Spread.F(d)} y from him as the bar ended{Gap(onItGap)}" : "not drawn as the bar ended")
                            + $"; the farthest then {pull.Who(far[0].Player)} at {Spread.F(far[0].FromHim)} y{Gap(far[0].Gap)}; hit "
                            + (struck.Count == 0 ? "nobody" : string.Join(", ", struck.Select(h => $"{pull.Who(h.Target)}"
                                + (h.TargetPosition is { } p ? $" {Spread.F(Vector2.Distance(p, at))} y from the spot" : "")))));
        }
    }

    private void ObserveTheRay(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        foreach (var start in fight.Volleys(P2ActionId.ApocalypticRay).Select(v => v[0]))
        {
            rays++;
            var hits = fight.Volleys(P2ActionId.ApocalypticRayHit, 0.3).Where(v => PullLog.Seconds(start.Time, v[0].Time) is > 0 and < 8).ToList();
            if (hits.Count == P2Rules.ApocalypticRayHits) raysOfFive++;
            if (hits.Count > 0) rayFirst.Add(PullLog.Seconds(start.Time, hits[0][0].Time));
            rayEvery.AddRange(hits.Zip(hits.Skip(1), (a, b) => PullLog.Seconds(a[0].Time, b[0].Time)));
            if (pull.ServerAt(start.Source, start.Time) is not { } from || (hits.Count > 0 ? hits[0][0].Rotation : start.Rotation) is not { } heading) continue;
            if (pull.TargetOf(start.Source, start.Time) is { } target && pull.Positions.At(target, start.Time) is { } aimed)
                rayOffTarget.Add(TeaP2Fight.OffTheFacing(from, heading, aimed.Position));
            var farthest = pull.Living(start.Time).Select(p => pull.Positions.At(p, start.Time)).OfType<ActPose>().Select(p => p.Position)
                               .OrderByDescending(p => Vector2.Distance(p, from)).Cast<Vector2?>().FirstOrDefault();
            if (farthest is { } far) rayOffFarthest.Add(TeaP2Fight.OffTheFacing(from, heading, far));
            foreach (var volley in hits)
            {
                var struck = volley.Where(h => h.HitSomeone).Select(h => h.Target).ToHashSet();
                foreach (var player in pull.Living(volley[0].Time))
                    if (pull.Positions.At(player, volley[0].Time) is { Gap.TotalSeconds: < 0.5 } pose && Vector2.Distance(pose.Position, from) < 25)
                        (struck.Contains(player) ? rayHit : rayMissed).Add(TeaP2Fight.OffTheFacing(from, heading, pose.Position));
                rayHits.Observe(pull, volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)), h => $"a ray's hit at K {Spread.F(fight.K(h.Time))}");
            }
            rayDetails.Add($"{fight.Name} at K {Spread.F(fight.K(start.Time))}: {hits.Count} hits");
        }
    }

    public IEnumerable<LogFinding> Findings()
    {
        yield return new LogFinding(Section, "Photon 2's hits go to the two tanks",
            SimSource.Line(TeaP2Source.State, "UNVERIFIED: Photon's two tanks as seats"), "one hit on each tank seat",
            photons == 0 ? "no Photon 2" : $"{photonsOnTheTanks} of {photons} on the living tanks alone",
            photons == 0 ? Verdict.NotInTheseLogs : photonsOnTheTanks == photons ? Verdict.Matches : Verdict.Differs)
        {
            Details = photonDetails,
        };

        yield return new LogFinding(Section, "Double Rocket Punch: shared by both tanks within 3 y of Brute Justice's target",
            TeaP2Source.Constant("int DoubleRocketPunchNeeds ="), $"a non-tank in it dies; with fewer than {P2Rules.DoubleRocketPunchNeeds} in it, its taker dies",
            punches == 0 ? "no Double Rocket Punch hit a living player" : $"{punchesKeptTheRules} of {punches} killed as those rules would",
            punches == 0 ? Verdict.NotInTheseLogs : punchesKeptTheRules == punches ? Verdict.Matches : Verdict.Differs)
        {
            Details = punchDetails,
        };

        yield return new LogFinding(Section, "Super Jump lands on the player farthest from Brute Justice as its bar ends",
            SimSource.Line(TeaP2Source.Mechanics, "UNVERIFIED: when the pick is"), "the farthest living player as the bar ends, where it stands as he lands",
            jumps == 0 ? "no Super Jump landed" : $"{jumpsOnTheFarthest} of {jumps} landed on the farthest, within a yalm",
            jumps == 0 ? Verdict.NotInTheseLogs : jumpsOnTheFarthest == jumps ? Verdict.Matches : Verdict.Differs)
        {
            Details = jumpDetails,
        };

        yield return landingHits.Finding(Section, "Super Jump's landing kills everyone in it but its target",
            SimSource.Line(TeaP2Source.Mechanics, "internal const string StoodWhereHeLanded ="), "everyone else within the sheet's 10 y dies, whatever covers them");

        var (first, every) = (new Spread(rayFirst), new Spread(rayEvery));
        yield return new LogFinding(Section, "Apocalyptic Ray: how many hits, the first after it starts and the rest apart",
            TeaP2Source.Constant("float ApocalypticRayHitEvery ="),
            $"{P2Rules.ApocalypticRayHits} hits, the first {P2Duration.ApocalypticRayFirstHitAfterItStarts} s after it starts, then every {P2Duration.ApocalypticRayHitEvery} s",
            rays == 0 ? "no ray" : $"{raysOfFive} of {rays} of {P2Rules.ApocalypticRayHits} hits; the first {first.Describe(" s")} after it starts, then {every.Describe(" s")} apart",
            rays == 0 ? Verdict.NotInTheseLogs
            : raysOfFive == rays && LogFinding.Compare(every, P2Duration.ApocalypticRayHitEvery, 0.1) == Verdict.Matches
              && LogFinding.Compare(first, P2Duration.ApocalypticRayFirstHitAfterItStarts, 0.2) == Verdict.Matches ? Verdict.Matches
            : Verdict.Differs)
        {
            Details = rayDetails,
        };

        var (target, farthest) = (new Spread(rayOffTarget), new Spread(rayOffFarthest));
        yield return new LogFinding(Section, "The ray's direction, set as it starts: at Brute Justice's target",
            SimSource.Line(TeaP2Source.Mechanics, "UNVERIFIED: whom it is"), "toward his target as it starts",
            target.Count + farthest.Count == 0 ? "no ray"
                : $"{target.Describe(" degrees", "0.0")} off the bearing to his target; {farthest.Describe(" degrees", "0.0")} off the farthest player's",
            target.Count == 0 ? farthest.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive : target.Max <= 10 ? Verdict.Matches : Verdict.Differs);

        var (hit, missed) = (new Spread(rayHit), new Spread(rayMissed));
        var half = TeaPull.Degrees(P2Geometry.ApocalypticRayHalfAngle);
        yield return new LogFinding(Section, "The ray's half-angle: how far off its direction those it hit and missed stood",
            TeaP2Source.Constant("float ApocalypticRayHalfAngle ="), $"{Spread.F(half, "0.0")} degrees either side",
            hit.Count + missed.Count == 0 ? "no ray"
                : $"hit up to {(hit.Count == 0 ? "none" : Spread.F(hit.Max, "0.0"))} degrees; missed from {(missed.Count == 0 ? "none" : Spread.F(missed.Min, "0.0"))} degrees",
            hit.Count == 0 || missed.Count == 0 ? hit.Count + missed.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive
            : hit.Max > half + 5 || missed.Min < half - 5 ? Verdict.Differs : Verdict.Matches);

        yield return rayHits.Finding(Section, "Each of the ray's hits kills whoever it catches", SimSource.Line(TeaP2Source.Actions, "Each kills whoever it catches then"),
            "it kills, a tank's invulnerability aside");
    }
}
