using System.Numerics;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// Brute Justice and Cruise Chaser: where J Kick finds them, whom each takes, how they walk, that a bar holds them still,
// and how long each holds its spot and facing after a bar goes out.
internal sealed class TeaP2BossesPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P2 bosses";

    // A boss's own move lines come about every 0.31 s while it moves or turns, so a hold's end is known to that.
    private const double MoveLineEvery = 0.31;

    // Past this off its facing, or this far past the two hitboxes, a boss free to act turns or walks.
    private const double NeedsATurn = 20, NeedsAWalk = 3;

    // The holds the sim plays after each bar: the boss, the bars, the hold, and the file and text of the line that keeps it.
    private static readonly (string Name, bool Chaser, uint[] Bars, float Hold, string File, string Text)[] Holds =
    [
        ("Cruise Chaser after Whirlwind, Photon, Spin Crusher and Propeller Wind", true,
            [P2ActionId.Whirlwind, P2ActionId.Photon, P2ActionId.SpinCrusher, P2ActionId.PropellerWind], P2Duration.CruiseChaserHolds,
            TeaP2Source.Constants, "float CruiseChaserHolds ="),
        ("Brute Justice after Judgment Nisi, Link-up and Verdict", false, [P2ActionId.JudgmentNisi, P2ActionId.LinkUp, P2ActionId.Verdict],
            P2Duration.BruteJusticeHolds, TeaP2Source.Constants, "float BruteJusticeHolds ="),
        ("Brute Justice after Missile Command", false, [P2ActionId.MissileCommand], P2Duration.BruteJusticeHoldsAfterMissileCommand,
            TeaP2Source.Constants, "float BruteJusticeHoldsAfterMissileCommand ="),
        ("Brute Justice after J Kick, until both take their targets", false, [P2ActionId.JKick], P2Duration.JKickHolds,
            TeaP2Source.Constants, "float JKickHolds ="),
        ("Cruise Chaser after Optical Sight, on into Photon's bar", true, [P2ActionId.OpticalSight], P2Duration.CruiseChaserHoldsThroughOpticalSight,
            TeaP2Source.Constants, "float CruiseChaserHoldsThroughOpticalSight ="),
        ("Cruise Chaser after Limit Cut, on into Whirlwind's bar", true, [P2ActionId.LimitCut], P2Duration.CruiseChaserHoldsAfterLimitCut,
            TeaP2Source.Constants, "float CruiseChaserHoldsAfterLimitCut ="),
        ("Brute Justice after Gavel", false, [P2ActionId.Gavel], P2Duration.BruteJusticeHolds, TeaP2Source.Actions,
            "public static readonly EnemyAction Gavel ="),
        ("Brute Justice after Double Rocket Punch", false, [P2ActionId.DoubleRocketPunch], P2Duration.BruteJusticeHolds, TeaP2Source.Actions,
            "public static readonly EnemyAction DoubleRocketPunch ="),
    ];

    // Bars after which the fight holds a boss on into its next bar.
    private static readonly uint[] HeldIntoTheNextBar = [P2ActionId.OpticalSight, P2ActionId.LimitCut, P2ActionId.SuperJump];

    private sealed record Hold(double Seconds, double Needed, double? NextBar, string Detail);

    private readonly List<string> warps = [], targets = [], stillDetails = [];
    private readonly List<Vector2> bruteJusticeSpots = [], cruiseChaserSpots = [];
    private readonly List<double> bruteJusticeHeadings = [], cruiseChaserHeadings = [], warpK = [];
    private int warpsOnBruteJustice, pullsWithTheirTargets, targetsOnTanks;
    private readonly List<double> speeds = [], bruteJusticeStops = [], cruiseChaserStops = [], bruteJusticeAutos = [], cruiseChaserAutos = [];
    private readonly List<double> setOff = [], movedInABar = [], turnedInABar = [], provokesTakeHold = [];
    private readonly Dictionary<string, List<Hold>> holds = [];

    public void Observe(TeaPull pull)
    {
        if (TeaP2Fight.Of(pull) is not { } fight) return;
        ObserveTheArrival(fight);
        ObserveTheTargets(fight);
        ObserveTheProvokes(fight);
        foreach (var (boss, hitbox, stops, autos) in new[]
                 {
                     ((uint?)fight.BruteJustice, TeaP2LogIds.BruteJusticeHitbox, bruteJusticeStops, bruteJusticeAutos),
                     (fight.CruiseChaser, TeaP2LogIds.CruiseChaserHitbox, cruiseChaserStops, cruiseChaserAutos),
                 })
        {
            if (boss is not { } actor) continue;
            var autoAttack = pull.Hits.Where(h => h.Source == actor && TeaP2LogIds.AutoAttacks.Contains(h.Action)).Select(h => h.Action).FirstOrDefault();
            TeaP1ActorsPullLogs.ObserveWalking(pull, actor, autoAttack, speeds, stops, autos);
            ObserveTheSetOff(fight, actor, hitbox);
        }
        ObserveTheBars(fight);
        foreach (var hold in Holds)
            if ((hold.Chaser ? fight.CruiseChaser : fight.BruteJustice) is { } boss)
                ObserveTheHold(fight, boss, hold.Chaser ? TeaP2LogIds.CruiseChaserHitbox : TeaP2LogIds.BruteJusticeHitbox, hold.Name, hold.Bars);
    }

    private void ObserveTheArrival(TeaP2Fight fight)
    {
        void Placed(uint? boss, List<Vector2> spots, List<double> headings)
        {
            if (boss is not { } actor
                || fight.Pull.Moves.Where(m => m.Placed && m.Actor == actor && fight.K(m.Time) is > -1 and <= 0.2).Cast<ActMove?>().LastOrDefault() is not { } placed)
                return;
            spots.Add(placed.Position);
            headings.Add(placed.Heading);
        }
        Placed(fight.BruteJustice, bruteJusticeSpots, bruteJusticeHeadings);
        Placed(fight.CruiseChaser, cruiseChaserSpots, cruiseChaserHeadings);
        foreach (var warp in fight.Pull.Timelines.Where(t => t.Timeline == TeaP2LogIds.WarpEnd && fight.K(t.Time) is > -1.5 and < 1))
        {
            if (warp.Actor == fight.BruteJustice) warpsOnBruteJustice++;
            else if (warp.Actor == fight.CruiseChaser)
            {
                warpK.Add(fight.K(warp.Time));
                warps.Add($"{fight.Name}: Cruise Chaser's WarpEnd at K {Spread.F(fight.K(warp.Time))}");
            }
        }
    }

    // Whom each boss is turned to as the first Whirlwind goes out, once the tanks have Provoked, while both tanks live.
    private void ObserveTheTargets(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        var at = fight.At(TargetsTakenBy);
        var tanks = pull.Players.Where(pull.IsTank).ToList();
        if (tanks.Count != 2 || tanks.Any(t => !pull.IsAlive(t, at)) || at >= (fight.Wiped ?? pull.End ?? at)) return;
        if (pull.TargetOf(fight.BruteJustice, at) is not { } bruteJustice || fight.CruiseChaser is not { } chaser || pull.TargetOf(chaser, at) is not { } cruiseChaser) return;
        pullsWithTheirTargets++;
        if (pull.IsTank(bruteJustice) && pull.IsTank(cruiseChaser) && bruteJustice != cruiseChaser) targetsOnTanks++;
        targets.Add($"{fight.Name}: Brute Justice on {pull.Who(bruteJustice)}, Cruise Chaser on {pull.Who(cruiseChaser)}");
    }

    private const double TargetsTakenBy = 12.1;

    // A tank's Provoke on a boss, and when the boss's own target line first shows the tank after it.
    private void ObserveTheProvokes(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        foreach (var provoke in pull.Hits.Where(h => h.Action == TeaLogIds.Provoke && ActorIds.IsPlayer(h.Source) && h.Time >= fight.JKick && fight.InP2(h.Time)
                                                     && (h.Target == fight.BruteJustice || h.Target == fight.CruiseChaser)))
        {
            if (pull.TargetOf(provoke.Target, provoke.Time.AddSeconds(-0.05)) == provoke.Source) continue;
            var turned = pull.TargetChanges.Where(t => t.Actor == provoke.Target && t.Time > provoke.Time && PullLog.Seconds(provoke.Time, t.Time) < 2)
                             .Cast<ActTargetChange?>().FirstOrDefault();
            if (turned is not { } change || change.Target != provoke.Source) continue;
            provokesTakeHold.Add(PullLog.Seconds(provoke.Time, change.Time));
        }
    }

    // How far past the two hitboxes a free boss let a target that stood still stand without setting off: every half second
    // from the targets taken on, outside its bars and the holds after them.
    private void ObserveTheSetOff(TeaP2Fight fight, uint boss, float hitbox)
    {
        var pull = fight.Pull;
        var casts = pull.Casts.Where(c => c.Source == boss && c.Time >= fight.JKick && fight.InP2(c.Time)).ToList();
        var held = casts.Select((c, i) => (From: c.Time,
                                           To: HeldIntoTheNextBar.Contains(c.Action) ? i + 1 < casts.Count ? casts[i + 1].Time : DateTimeOffset.MaxValue
                                               : c.Time.AddSeconds(c.Seconds + 0.3 + 3.5)))
                        .ToList();
        var moves = pull.Moves.Where(m => m.Actor == boss && m.Time >= fight.JKick && fight.InP2(m.Time)).Select(m => m.Time).ToList();
        var end = fight.P3Begins is { } p3 && p3 < (fight.Wiped ?? pull.End ?? p3) ? p3 : fight.Wiped ?? pull.End ?? fight.JKick;
        var farthest = (double?)null;
        for (var t = fight.At(5); t < end; t = t.AddSeconds(0.5))
        {
            var at = t;
            if (held.Any(h => at >= h.From && at <= h.To) || moves.Any(m => Math.Abs(PullLog.Seconds(m, at)) < 1)) continue;
            if (pull.TargetOf(boss, t) is not { } target || !pull.IsAlive(target, t) || fight.StillAt(target, t) is not { } spot
                || pull.ServerAt(boss, t) is not { } stands)
                continue;
            var past = Vector2.Distance(stands, spot) - hitbox - TeaP2LogIds.PlayerHitbox;
            if (farthest is null || past > farthest) farthest = past;
        }
        if (farthest is { } most) setOff.Add(most);
    }

    // Through each of its bars a boss holds its spot and facing: how far its own lines move or turn it from the cast's
    // start to the bar's end.
    private void ObserveTheBars(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        foreach (var cast in pull.Casts.Where(c => c.Time >= fight.JKick && fight.InP2(c.Time) && (c.Source == fight.BruteJustice || c.Source == fight.CruiseChaser)))
        {
            var lines = pull.Moves.Where(m => m.Actor == cast.Source && m.Time > cast.Time && PullLog.Seconds(cast.Time, m.Time) < cast.Seconds).ToList();
            if (lines.Count == 0 || pull.CastAt(cast) is not { } from) continue;
            var moved = lines.Max(m => Vector2.Distance(m.Position, from.Position));
            var turned = lines.Max(m => TeaPull.Degrees(PullLog.AngleBetween(m.Heading, from.Heading)));
            movedInABar.Add(moved);
            turnedInABar.Add(turned);
            if (moved > 0.1 || turned > 1)
                stillDetails.Add($"{fight.Name}: {pull.ActionName(cast.Action)} at K {Spread.F(fight.K(cast.Time))}: moved {Spread.F(moved)} y, turned {Spread.F(turned, "0.0")} degrees");
        }
    }

    // After each release, the first of the boss's own lines that moves or turns it, and when its target first needed it
    // to: more than 20 degrees off its facing or 3 y past the two hitboxes. With no need in the six seconds after, the
    // release says nothing of the hold.
    private void ObserveTheHold(TeaP2Fight fight, uint boss, float hitbox, string name, uint[] bars)
    {
        var pull = fight.Pull;
        var lines = pull.Moves.Where(m => m.Actor == boss).ToList();
        var end = fight.P3Begins is { } p3 && p3 < (fight.Wiped ?? pull.End ?? p3) ? p3 : fight.Wiped ?? pull.End ?? fight.JKick;
        foreach (var release in PullLog.Clusters(pull.Hits.Where(h => h.Source == boss && bars.Contains(h.Action) && h.Time >= fight.JKick && fight.InP2(h.Time)), h => h.Time, 1)
                                       .Select(v => v[0]))
        {
            if (release.Time >= end || pull.ServerAt(boss, release.Time) is not { } spot || fight.HeadingOf(boss, release.Time) is not { } facing) continue;
            var next = pull.Casts.Where(c => c.Source == boss && c.Time > release.Time).Select(c => (DateTimeOffset?)c.Time).FirstOrDefault();
            var first = lines.Where(m => PullLog.Seconds(release.Time, m.Time) > 0.05
                                         && (Vector2.Distance(m.Position, spot) >= 0.05 || TeaPull.Degrees(PullLog.AngleBetween(m.Heading, facing)) >= 2))
                             .Select(m => (DateTimeOffset?)m.Time).FirstOrDefault();
            DateTimeOffset? needed = null;
            for (var t = release.Time; t < release.Time.AddSeconds(6) && t < end; t = t.AddSeconds(0.05))
            {
                if (pull.TargetOf(boss, t) is not { } target || !pull.IsAlive(target, t) || pull.Positions.At(target, t) is not { Gap.TotalSeconds: < 0.5 } pose)
                    continue;
                if (TeaP2Fight.OffTheFacing(spot, facing, pose.Position) > NeedsATurn
                    || Vector2.Distance(spot, pose.Position) - hitbox - TeaP2LogIds.PlayerHitbox > NeedsAWalk)
                {
                    needed = t;
                    break;
                }
            }
            if (first is not { } moved || needed is not { } need) continue;
            var nextBar = next is { } n ? PullLog.Seconds(release.Time, n) : (double?)null;
            var (seconds, wanted) = (PullLog.Seconds(release.Time, moved), PullLog.Seconds(release.Time, need));
            if (!holds.TryGetValue(name, out var list)) holds[name] = list = [];
            list.Add(new Hold(seconds, wanted, nextBar,
                $"{fight.Name}: {pull.ActionName(release.Action)} at K {Spread.F(fight.K(release.Time))}: first moved or turned {Spread.F(seconds)} s after, "
                + $"its target needing it {Spread.F(wanted)} s after" + (nextBar is { } bar ? $"; its next bar {Spread.F(bar)} s after" : "")));
        }
    }

    public IEnumerable<LogFinding> Findings()
    {
        yield return Arrival("Brute Justice's spot and facing as J Kick comes (0 faces south)", "Placement BruteJusticeAtJKick =",
            P2Geometry.BruteJusticeAtJKick, bruteJusticeSpots, bruteJusticeHeadings);
        yield return Arrival("Cruise Chaser's spot and facing as J Kick comes (0 faces south)", "Placement CruiseChaserAtJKick =",
            P2Geometry.CruiseChaserAtJKick, cruiseChaserSpots, cruiseChaserHeadings);

        var warp = new Spread(warpK);
        yield return new LogFinding(Section, "Cruise Chaser warps in before J Kick, and Brute Justice shows with J Kick itself",
            TeaP2Source.Constant("float CruiseChaserShowsBeforeJKick ="),
            $"Cruise Chaser's WarpEnd at K {Spread.F(-P2Duration.CruiseChaserShowsBeforeJKick)}; none on Brute Justice",
            warp.Count + warpsOnBruteJustice == 0 ? "no WarpEnd round J Kick"
                : $"Cruise Chaser's at K {warp.Describe(" s", "0.000")}; {warpsOnBruteJustice} on Brute Justice",
            warp.Count + warpsOnBruteJustice == 0 ? Verdict.NotInTheseLogs
            : warpsOnBruteJustice == 0 && LogFinding.Compare(warp, -P2Duration.CruiseChaserShowsBeforeJKick, 0.1) == Verdict.Matches ? Verdict.Matches
            : Verdict.Differs)
        {
            Details = warps,
        };

        yield return new LogFinding(Section, "Each boss on a tank of its own: whom each is turned to as the first Whirlwind goes out",
            SimSource.Line(TeaP2Source.Mechanics, "No enmity is played: Brute Justice on the main tank's seat"),
            "no enmity is played: Brute Justice on the main tank's seat, Cruise Chaser on the off tank's, from K 3.0",
            pullsWithTheirTargets == 0 ? "no pull with both tanks alive then"
                : $"{targetsOnTanks} of {pullsWithTheirTargets} pulls: one tank each. Enmity decides it in the fight, so a pull that shows otherwise shows the party",
            pullsWithTheirTargets == 0 ? Verdict.NotInTheseLogs : targetsOnTanks == pullsWithTheirTargets ? Verdict.Matches : Verdict.Inconclusive)
        {
            Details = targets,
        };

        var provoked = new Spread(provokesTakeHold);
        yield return new LogFinding(Section, "A Provoke takes hold: when the boss's own target line first shows the tank that pressed it",
            TeaP2Source.Constant("float ProvokeTakesHold ="), $"{P2Duration.ProvokeTakesHold} s after the press",
            provoked.Count == 0 ? "no Provoke turned a boss" : $"{provoked.Describe(" s")}, median {Spread.F(provoked.Median)}: a target line is read from the client's memory, which the plugin scans",
            provoked.Count == 0 ? Verdict.NotInTheseLogs : provoked.Count < 5 ? Verdict.Inconclusive
            : Math.Abs(provoked.Median - P2Duration.ProvokeTakesHold) <= 0.15 ? Verdict.Matches : Verdict.Differs);

        var walk = new Spread(speeds);
        yield return new LogFinding(Section, "The bosses' walking speed: over the full steps between two of a boss's own move lines",
            TeaP2Source.Constant("float BossWalkSpeed ="), $"{P2Rules.BossWalkSpeed} y/s",
            walk.Count == 0 ? "no boss walked" : $"median {Spread.F(walk.Median)} y/s ({walk.Describe(" y/s")})",
            walk.Count == 0 ? Verdict.NotInTheseLogs : Math.Abs(walk.Median - P2Rules.BossWalkSpeed) <= 0.5 ? Verdict.Matches : Verdict.Differs);

        var bruteJusticeStop = TeaP2LogIds.BruteJusticeHitbox + TeaP2LogIds.PlayerHitbox + P2Rules.BossStopsPastTheHitboxes;
        var cruiseChaserStop = TeaP2LogIds.CruiseChaserHitbox + TeaP2LogIds.PlayerHitbox + P2Rules.BossStopsPastTheHitboxes;
        var (bruteJusticeRests, cruiseChaserRests) = (new Spread(bruteJusticeStops), new Spread(cruiseChaserStops));
        yield return new LogFinding(Section, "The bosses' stand-off: how far from a target that stands still a boss's walk ends, centre to centre",
            TeaP2Source.Constant("float BossStopsPastTheHitboxes ="),
            $"Brute Justice {Spread.F(bruteJusticeStop, "0.0")} y and Cruise Chaser {Spread.F(cruiseChaserStop, "0.0")} y: {P2Rules.BossStopsPastTheHitboxes} y "
            + $"past the two hitboxes ({TeaP2LogIds.BruteJusticeHitbox} and {TeaP2LogIds.CruiseChaserHitbox} y, a player's {TeaP2LogIds.PlayerHitbox})",
            bruteJusticeRests.Count + cruiseChaserRests.Count == 0 ? "no walk ended on a target standing still"
                : $"Brute Justice {bruteJusticeRests.Describe(" y")}, Cruise Chaser {cruiseChaserRests.Describe(" y")}; as an auto-attack goes off, with tanks who walk "
                  + $"in: Brute Justice {new Spread(bruteJusticeAutos).Describe(" y")}, Cruise Chaser {new Spread(cruiseChaserAutos).Describe(" y")}. The boss's "
                  + "spot is the server's, its target's the client's",
            bruteJusticeRests.Count + cruiseChaserRests.Count == 0 ? Verdict.NotInTheseLogs
            : (bruteJusticeRests.Count == 0 || Math.Abs(bruteJusticeRests.Median - bruteJusticeStop) <= 0.3)
              && (cruiseChaserRests.Count == 0 || Math.Abs(cruiseChaserRests.Median - cruiseChaserStop) <= 0.3)
                ? bruteJusticeRests.Count + cruiseChaserRests.Count >= 4 ? Verdict.Matches : Verdict.Inconclusive
                : Verdict.Differs);

        var stood = new Spread(setOff);
        yield return new LogFinding(Section, "The bosses' set-off: how far past the two hitboxes a free boss let a target that stood still stand",
            TeaP2Source.Constant("float BossSetsOffPastTheHitboxes ="), $"{P2Rules.BossSetsOffPastTheHitboxes} y past them: farther, it walks",
            stood.Count == 0 ? "no target stood still beside a free boss"
                : $"the farthest in each pull, past the hitboxes: {stood.Describe(" y")}. A bound from below: where it does set off is not seen",
            stood.Count == 0 ? Verdict.NotInTheseLogs : stood.Max > P2Rules.BossSetsOffPastTheHitboxes + 0.75 ? Verdict.Differs : Verdict.Inconclusive);

        var (moved, turned) = (new Spread(movedInABar), new Spread(turnedInABar));
        yield return new LogFinding(Section, "Through a bar a boss neither moves nor turns: its own lines from the cast's start to the bar's end",
            SimSource.Line(TeaP2Source.Boss, "and holds still while it casts"), "it holds its spot and facing",
            moved.Count == 0 ? "no move line inside a bar" : $"moved {moved.Describe(" y")}, turned {turned.Describe(" degrees", "0.0")} over {moved.Count} bars",
            moved.Count == 0 ? Verdict.NotInTheseLogs : moved.Max <= 0.1 && turned.Max <= 1 ? Verdict.Matches : Verdict.Differs)
        {
            Details = stillDetails,
        };

        foreach (var (name, _, _, hold, file, text) in Holds)
        {
            var seen = holds.GetValueOrDefault(name) ?? [];
            // The sim's hold, or the boss's next bar if that comes first: a bar holds it on.
            double Allowed(Hold h) => h.NextBar is { } next && next < hold ? next : hold;
            var early = seen.Where(h => h.Seconds < Allowed(h) - 0.15).ToList();
            // Where its target needed it before the hold ran out and no bar came first, the first move times the hold.
            var timed = new Spread(seen.Where(h => h.Needed <= hold - 0.2 && (h.NextBar is not { } next || next >= hold + 0.5)).Select(h => h.Seconds));
            var intoTheBar = seen.Count(h => h.NextBar is { } next && h.Seconds >= next);
            var verdict = seen.Count == 0 ? Verdict.NotInTheseLogs
                : early.Count > 0 ? Verdict.Differs
                : timed.Count > 0 ? timed.Median <= hold + MoveLineEvery + 0.15 ? Verdict.Matches : Verdict.Differs
                : seen.All(h => h.NextBar is { } next && next < hold) ? Verdict.Matches
                : Verdict.Inconclusive;
            yield return new LogFinding(Section, $"The hold after a release: {name}", SimSource.Line(file, text),
                $"{hold} s after the release, or until the boss's next bar if that begins first",
                seen.Count == 0 ? "no release where its target needed a move or turn"
                    : $"the first move or turn after the release {new Spread(seen.Select(h => h.Seconds)).Describe(" s")}; where it times the hold, "
                      + $"{timed.Describe(" s")}; {intoTheBar} ran into the boss's next bar. A move line comes about every {MoveLineEvery} s",
                verdict)
            {
                Details = seen.Select(h => h.Detail).ToList(),
            };
        }
    }

    private static LogFinding Arrival(string name, string constant, Placement sim, List<Vector2> spots, List<double> headings)
    {
        var spot = TeaPull.Centre + new Vector2(sim.Position.X, sim.Position.Z);
        var off = new Spread(spots.Select(s => (double)Vector2.Distance(s, spot)));
        var turned = new Spread(headings.Select(h => TeaPull.Degrees(PullLog.AngleBetween(h, sim.Rotation))));
        return new LogFinding(Section, name, TeaP2Source.Constant(constant), $"{TeaPull.Spot(spot)}, facing {Spread.F(sim.Rotation)} rad",
            spots.Count == 0 ? "no placement as J Kick comes"
                : $"{TeaP1ActorsPullLogs.Tally(spots.Select(TeaPull.Spot))}: {off.Describe(" y")} off the sim's, facing {turned.Describe(" degrees", "0.0")} off its facing",
            spots.Count == 0 ? Verdict.NotInTheseLogs : off.Max <= 0.1 && turned.Max <= 3 ? Verdict.Matches : Verdict.Differs);
    }
}
