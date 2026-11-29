using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// P2's tornadoes, each a Liquid Rage the water raises: where it rises, its checks for a player to tether, Drainage, and
// how it goes: frozen in the Gelid Gaol, burnt by Flarethrower or cleared by Gavel, or left standing to flood the arena.
internal sealed class TeaP2TornadoesPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P2 tornadoes";

    // A carrier who moved less than this over the second after the wave stood still for it.
    private const float CarrierStill = 0.3f;

    // A tether line is a packet line, good to about this; within it of the moment a tornado may tether, it fell then.
    private const double OnTheBeat = 0.06;

    // Another player's drawn spot is good to about a yalm: one drawn this far inside the reach stood in it.
    private const float SurelyInItsReach = 1f;

    // A late tether is held to where its player stood this long before it, as well as at the moment the tornado might
    // first have tethered it: one already in its reach then was not tethered at once.
    private const double LookedAtBeforeItsTether = 0.5;

    private readonly List<double> onTheCarrier = [], movedCarrierFits = [], firstChecks = [], secondChecks = [], drainages = [], cameInFrom = [], inBefore = [];
    private readonly List<double> tetheredAt = [], untetheredAt = [], drainedFrom = [], sparedFrom = [], smallFroze = [], smallDidNot = [], grownFroze = [];
    private readonly List<double> frozenLeave = [], burntLeave = [], gaolOff = [], floods = [];
    private readonly List<string> rises = [], tethered = [], untethered = [], freezes = [], rows = [], early = [], late = [], floodRows = [];
    private int tornadoes, withWater, tethers, tethersOnTheNearest, onTime, lateOnTheStrictBeat, lateOffItWithASpot;
    private readonly LethalHits drainageHits = new();

    public void Observe(TeaPull pull)
    {
        if (TeaP2Fight.Of(pull) is not { } fight) return;
        var gaols = fight.Appearing(P2BNpcBaseId.GelidGaol).Where(g => g.Position is not null).ToList();
        var cone = fight.Hits(P2ActionId.FlarethrowerCone).Select(h => (DateTimeOffset?)h.Time).FirstOrDefault();
        var gavel = fight.Hits(P2ActionId.Gavel).Select(h => (DateTimeOffset?)h.Time).FirstOrDefault();
        foreach (var tornado in fight.Tornadoes)
        {
            tornadoes++;
            if (pull.Objects.Any(o => o.Added && o.BaseId == TeaP2LogIds.TornadoWater && Math.Abs(PullLog.Seconds(tornado.Appeared, o.Time)) < 1.5
                                      && pull.Where(o.Actor, o.Time) is { } at && Vector2.Distance(at, tornado.Position) < 0.5f))
                withWater++;
            if (tornado.Wave is not { } wave) continue;
            ObserveTheRise(fight, tornado, wave);
            if (fight.Hits(P2ActionId.SevereContamination).Where(h => h.Source == tornado.Actor).Cast<ActHit?>().FirstOrDefault() is { } flood)
            {
                floods.Add(PullLog.Seconds(wave, flood.Time));
                floodRows.Add($"{fight.Name}: the tornado of K {Spread.F(fight.K(wave))} floods the arena at K {Spread.F(fight.K(flood.Time))}, "
                              + $"{Spread.F(PullLog.Seconds(wave, flood.Time))} s after its wave");
            }
            var gaol = gaols.Where(g => Vector2.Distance(g.Position!.Value, tornado.Position) < 1).Cast<ActCombatant?>().FirstOrDefault();
            DateTimeOffset? burntAt = null;
            if (gaol is { Position: { } gaolAt } frozen)
            {
                gaolOff.Add(Vector2.Distance(gaolAt, tornado.Position));
                if (tornado.Left is { } left) frozenLeave.Add(PullLog.Seconds(frozen.Time, left));
            }
            else if (cone is { } burnt && tornado.Left is { } gone && PullLog.Seconds(burnt, gone) is > 0 and < 3 && tornado.Appeared < burnt)
            {
                burntLeave.Add(PullLog.Seconds(burnt, gone));
                burntAt = burnt;
            }
            // Its checks run from the wave + 4.69 while it stands: until its gaol, a cone that burnt it, Gavel or its leaving,
            // and no further than the log goes, a pull still being written included.
            var ends = new[] { gaol?.Time, burntAt, gavel, tornado.Left, fight.Wiped, pull.End ?? pull.LastLine }.OfType<DateTimeOffset>().Min();
            ObserveTheChecks(fight, tornado, wave, ends);
        }
        foreach (var hit in fight.Hits(P2ActionId.Drainage).Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target) && pull.Outcome(h) is HitOutcome.Survived or HitOutcome.Killed))
            rows.Add(hit.KnockbackRow is { } row ? $"row {row}" : pull.Outcome(hit) == HitOutcome.Killed ? "no throw, the hit itself killed" : "no throw");
        drainageHits.Observe(pull, fight.Hits(P2ActionId.Drainage).Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target) && fight.Whole(h.Target, h.Time)),
            h => $"Drainage at K {Spread.F(fight.K(h.Time))}");
        ObserveTheFreeze(fight, gaols);
    }

    // Where the tornado stands against its old carrier's track over the second after the wave: on its spot if it stood
    // still, else on the moment of its walk the spot fits.
    private void ObserveTheRise(TeaP2Fight fight, TeaP2LoggedTornado tornado, DateTimeOffset wave)
    {
        var pull = fight.Pull;
        if (pull.Statuses.Where(s => !s.Gained && s.Status == P2StatusId.CompressedWater && PullLog.Seconds(s.Time, wave) is >= 0 and < 0.3)
                .Select(s => (uint?)s.Target).LastOrDefault() is not { } carrier)
            return;
        var track = Enumerable.Range(0, 25).Select(k => wave.AddSeconds(k * 0.05))
                              .Select(t => (Time: t, Pose: pull.Positions.At(carrier, t))).Where(s => s.Pose is { Gap.TotalSeconds: < 0.5 }).ToList();
        if (track.Count < 10) return;
        var moved = Vector2.Distance(track[0].Pose!.Value.Position, track[^1].Pose!.Value.Position);
        var nearest = track.MinBy(s => Vector2.Distance(s.Pose!.Value.Position, tornado.Position));
        var apart = Vector2.Distance(nearest.Pose!.Value.Position, tornado.Position);
        if (moved < CarrierStill) onTheCarrier.Add(apart);
        else if (apart < 0.75) movedCarrierFits.Add(PullLog.Seconds(wave, nearest.Time));
        rises.Add($"{fight.Name}: the tornado of K {Spread.F(fight.K(wave))} on {pull.Who(carrier)}'s "
                  + (moved < CarrierStill ? $"spot, {Spread.F(apart)} y off it"
                      : $"track, nearest ({Spread.F(apart)} y) {Spread.F(PullLog.Seconds(wave, nearest.Time))} s after the wave, which it walked {Spread.F(moved)} y in the 1.2 s after"));
    }

    // Each tether from the tornado and its Drainage, held against the moment the tornado may tether: its first check at
    // the wave + 4.69, then 0.76 s after each tether. One later than that is on a player who came into its reach then,
    // so the player's spot at that moment and half a second before the tether is kept, and whether the tether also falls
    // on a strict beat from the first check, which it would whoever came in; and every 0.76 s while it may tether and
    // tethers nobody, the nearest living player then, standing still and not just thrown.
    private void ObserveTheChecks(TeaP2Fight fight, TeaP2LoggedTornado tornado, DateTimeOffset wave, DateTimeOffset ends)
    {
        var pull = fight.Pull;
        var own = pull.Tethers.Where(t => t.Source == tornado.Actor && t.Id == TeaP2LogIds.DrainageTether).OrderBy(t => t.Time).ToList();
        var drainage = fight.Volleys(P2ActionId.Drainage, 0.3).Where(v => v[0].Source == tornado.Actor).ToList();
        // A player a Drainage hit is thrown 10 y, which the client draws late: it is left out for a second and a half.
        var thrown = drainage.SelectMany(v => v.Where(h => h.HitSomeone).Select(h => (h.Target, h.Time))).ToList();
        var firstCheck = wave.AddSeconds(P2Duration.TornadoFirstChecksAfterTheWave);
        // The first check is timed only by a first tether on a player already in its reach as it fell due: one who came
        // in after is tethered as it comes.
        if (own.Count > 0 && Math.Abs(PullLog.Seconds(firstCheck, own[0].Time)) < 0.3
            && DrawnApart(pull, own[0].Target, firstCheck, tornado.Position, thrown) < P2Geometry.TornadoReach)
            firstChecks.Add(PullLog.Seconds(wave, own[0].Time));
        if (own.Count > 1) secondChecks.Add(PullLog.Seconds(own[0].Time, own[1].Time));
        var mayTether = firstCheck;
        for (var i = 0; i < own.Count; i++)
        {
            var tether = own[i];
            tethers++;
            var afterTheWave = PullLog.Seconds(wave, tether.Time);
            var after = PullLog.Seconds(mayTether, tether.Time);
            var row = $"{fight.Name}: the tornado of K {Spread.F(fight.K(wave))} tethers {pull.Who(tether.Target)} at the wave + {Spread.F(afterTheWave)} s, ";
            if (after < -OnTheBeat) early.Add(row + $"{Spread.F(-after)} s before it may");
            else if (after <= OnTheBeat) onTime++;
            else
            {
                var then = DrawnApart(pull, tether.Target, mayTether, tornado.Position, thrown);
                var before = after > LookedAtBeforeItsTether ? DrawnApart(pull, tether.Target, tether.Time.AddSeconds(-LookedAtBeforeItsTether), tornado.Position, thrown) : null;
                var onTheStrictBeat = Math.Abs(FromTheStrictBeat(afterTheWave)) <= OnTheBeat;
                if (then is { } stood) cameInFrom.Add(stood);
                if (before is { } was) inBefore.Add(was);
                if (onTheStrictBeat) lateOnTheStrictBeat++;
                else if (then is not null) lateOffItWithASpot++;
                late.Add(row + $"{Spread.F(after)} s after it may, " + (then is { } d ? $"{Spread.F(d)} y from it then" : "where the log does not say then")
                         + (before is { } b ? $", {Spread.F(b)} y half a second before its tether" : "") + (onTheStrictBeat ? "; on the strict beat too" : ""));
            }
            NobodyTethered(fight, tornado, wave, mayTether, tether.Time.AddSeconds(-0.25), thrown);
            mayTether = tether.Time.AddSeconds(P2Duration.TornadoChecksEvery);
            var distances = pull.Living(tether.Time).Select(p => (Player: p, Apart: pull.Positions.At(p, tether.Time) is { Gap.TotalSeconds: < 0.5 } pose
                                                                      ? Vector2.Distance(pose.Position, tornado.Position) : float.MaxValue))
                                .OrderBy(p => p.Apart).ToList();
            var mine = distances.Any(d => d.Player == tether.Target) ? distances.First(d => d.Player == tether.Target) : (Player: tether.Target, Apart: float.MaxValue);
            if (mine.Apart < float.MaxValue && (distances[0].Player == tether.Target || mine.Apart - distances[0].Apart < 0.5)) tethersOnTheNearest++;
            if (fight.StillAround(tether.Target, tether.Time, 0.3, 0.3f) is { } still) tetheredAt.Add(Vector2.Distance(still, tornado.Position));
            var next = i + 1 < own.Count ? own[i + 1].Time : DateTimeOffset.MaxValue;
            var drained = drainage.FirstOrDefault(v => v[0].Time > tether.Time && v[0].Time < next && PullLog.Seconds(tether.Time, v[0].Time) < 1.5);
            if (drained is not null)
            {
                drainages.Add(PullLog.Seconds(tether.Time, drained[0].Time));
                if (pull.Positions.At(tether.Target, drained[0].Time) is { } holder)
                    foreach (var player in pull.Living(drained[0].Time).Where(p => p != tether.Target))
                        if (fight.StillAround(player, drained[0].Time, 0.3, 0.3f) is { } other)
                            (drained.Any(h => h.Target == player) ? drainedFrom : sparedFrom).Add(Vector2.Distance(other, holder.Position));
            }
            tethered.Add($"{fight.Name}: the tornado of K {Spread.F(fight.K(wave))} tethers {pull.Who(tether.Target)} at the wave + {Spread.F(afterTheWave)} s, "
                         + (mine.Apart < float.MaxValue ? $"{Spread.F(mine.Apart)} y from it" : "where the log does not say")
                         + (distances.Count > 0 && distances[0].Apart < float.MaxValue ? $", the nearest at {Spread.F(distances[0].Apart)} y" : "")
                         + (drained is null ? "; no Drainage" : $"; Drainage {Spread.F(PullLog.Seconds(tether.Time, drained[0].Time))} s later on {drained.Count(h => h.HitSomeone)}"));
        }
        NobodyTethered(fight, tornado, wave, mayTether, ends, thrown);
    }

    // A player's drawn distance from the tornado at a moment, unless the player was dead or dying then, or a Drainage had
    // thrown it in the second and a half before, which the client draws late.
    private static float? DrawnApart(TeaPull pull, uint player, DateTimeOffset at, Vector2 centre, List<(uint Target, DateTimeOffset Time)> thrown)
        => pull.IsAlive(player, at) && !pull.IsDying(player, at) && !thrown.Any(h => h.Target == player && PullLog.Seconds(h.Time, at) is >= 0 and < 1.5)
           && pull.Positions.At(player, at) is { Gap.TotalSeconds: < 0.5 } pose
            ? Vector2.Distance(pose.Position, centre)
            : null;

    // How far a time after the wave lies from the nearest check of a strict beat, the first check and every 0.76 s on,
    // which a tornado that tethers only on its checks would keep: a late tether on it fits that rule too.
    private static double FromTheStrictBeat(double afterTheWave)
    {
        var beats = Math.Max(0, Math.Round((afterTheWave - P2Duration.TornadoFirstChecksAfterTheWave) / P2Duration.TornadoChecksEvery));
        return afterTheWave - (P2Duration.TornadoFirstChecksAfterTheWave + beats * P2Duration.TornadoChecksEvery);
    }

    // Every 0.76 s from `from` until `until`, while the tornado may tether and tethered nobody: the nearest living player
    // standing still, not just thrown.
    private void NobodyTethered(TeaP2Fight fight, TeaP2LoggedTornado tornado, DateTimeOffset wave, DateTimeOffset from, DateTimeOffset until,
        List<(uint Target, DateTimeOffset Time)> thrown)
    {
        var pull = fight.Pull;
        for (var check = from; check < until; check = check.AddSeconds(P2Duration.TornadoChecksEvery))
        {
            var at = check;
            var nearest = pull.Living(check)
                              .Where(p => !pull.IsDying(p, at) && pull.IsAlive(p, at.AddSeconds(1)) && !thrown.Any(h => h.Target == p && PullLog.Seconds(h.Time, at) is >= 0 and < 1.5))
                              .Select(p => (Player: p, Spot: fight.StillAround(p, at, 0.3, 0.3f))).Where(p => p.Spot is not null)
                              .Select(p => (p.Player, Apart: (double)Vector2.Distance(p.Spot!.Value, tornado.Position))).OrderBy(p => p.Apart)
                              .Cast<(uint Player, double Apart)?>().FirstOrDefault();
            if (nearest is not { } near) continue;
            untetheredAt.Add(near.Apart);
            if (near.Apart < P2Geometry.TornadoReach + 0.5)
                untethered.Add($"{fight.Name}: the tornado of K {Spread.F(fight.K(wave))}, free to tether at the wave + {Spread.F(PullLog.Seconds(wave, check))} s: "
                               + $"{pull.Who(near.Player)} standing still {Spread.F(near.Apart)} y from it, and no tether");
        }
    }

    // Which puddle froze the tornado, and how far the ice's centre stood from the tornado's: the small one's check at the
    // hit + 2.3 s, the grown one's at the hit + 6.27 s.
    private void ObserveTheFreeze(TeaP2Fight fight, List<ActCombatant> gaols)
    {
        var pull = fight.Pull;
        if (fight.Hits(P2ActionId.EarthMissileIce).Cast<ActHit?>().FirstOrDefault() is not { } ice || gaols.Count == 0) return;
        var centre = pull.Objects.Where(o => o.Added && o.BaseId == P2EObjId.SmallIce && o.Time > ice.Time).Select(o => pull.Where(o.Actor, o.Time)).OfType<Vector2>()
                         .Cast<Vector2?>().FirstOrDefault()
                     ?? ice.TargetPosition;
        if (centre is not { } middle || gaols[0].Position is not { } gaol) return;
        var apart = Vector2.Distance(middle, gaol);
        var after = PullLog.Seconds(ice.Time, gaols[0].Time);
        var small = after < 4.3;
        (small ? smallFroze : grownFroze).Add(apart);
        if (!small) smallDidNot.Add(apart);
        freezes.Add($"{fight.Name}: the ice {Spread.F(apart)} y from the tornado; its gaol {Spread.F(after)} s after the Ice Missile: the {(small ? "small" : "grown")} puddle froze it");
    }

    public IEnumerable<LogFinding> Findings()
    {
        yield return new LogFinding(Section, "No water under a P2 tornado",
            SimSource.Line(TeaP2Source.Tornado, "a tornado on no water"), "the tornado alone, on no water object",
            tornadoes == 0 ? "no P2 tornado" : $"{withWater} of {tornadoes} tornadoes had object {TeaP2LogIds.TornadoWater} added on their spot",
            tornadoes == 0 ? Verdict.NotInTheseLogs : withWater == 0 ? Verdict.Matches : Verdict.Differs);

        var (still, fits) = (new Spread(onTheCarrier), new Spread(movedCarrierFits));
        yield return new LogFinding(Section, "A tornado rises on its old carrier's spot, where it stood half a second after the wave",
            TeaP2Source.Constant("float TornadoTakesItsSpotAfterTheWater ="), $"its carrier's spot {P2Duration.TornadoTakesItsSpotAfterTheWater} s after the wave",
            still.Count + fits.Count == 0 ? "no tornado with its carrier's track"
                : $"{still.Count} on a carrier that stood still, {still.Describe(" y")} off its drawn spot; {fits.Count} on a carrier that walked, its drawn track "
                  + $"nearest the tornado {fits.Describe(" s")} after the wave. Another player's drawn track trails the server's by a tenth or two",
            still.Count + fits.Count == 0 ? Verdict.NotInTheseLogs
            : still.Count > 0 && still.Max > 0.75 ? Verdict.Differs
            : fits.Count >= 5 && fits.StdDev <= 0.2 ? Math.Abs(fits.Median - 0.15 - P2Duration.TornadoTakesItsSpotAfterTheWater) <= 0.3 ? Verdict.Matches : Verdict.Differs
            : Verdict.Inconclusive)
        {
            Details = rises,
        };

        var first = new Spread(firstChecks);
        yield return new LogFinding(Section, "A tornado's first check: its tether at the first chance, after the wave that raised it",
            TeaP2Source.Constant("float TornadoFirstChecksAfterTheWave ="), $"{P2Duration.TornadoFirstChecksAfterTheWave} s after the wave",
            $"{first.Describe(" s", "0.000")}: the first tethers within 0.3 s of it on a player drawn in its reach as it fell due",
            LogFinding.Compare(first, P2Duration.TornadoFirstChecksAfterTheWave, 0.05));

        var second = new Spread(secondChecks);
        yield return new LogFinding(Section, "A tornado's second tether after its first: 0.76 s on, or later with nobody in its reach then",
            TeaP2Source.Constant("float TornadoChecksEvery ="), $"{P2Duration.TornadoChecksEvery} s after the first, or as a player comes in after that",
            second.Describe(" s", "0.000"),
            second.Count == 0 ? Verdict.NotInTheseLogs
            : second.Min < P2Duration.TornadoChecksEvery - OnTheBeat ? Verdict.Differs
            : second.Min <= P2Duration.TornadoChecksEvery + OnTheBeat ? Verdict.Matches
            : Verdict.Inconclusive);

        // A tether on time fits a strict beat as well, and so does a late one on it; only a late tether off the beat, on a
        // player drawn outside the reach as the tornado might have tethered, tells the two rules apart.
        var (cameIn, wasIn) = (new Spread(cameInFrom), new Spread(inBefore));
        var surely = P2Geometry.TornadoReach - SurelyInItsReach;
        var (insideThen, insideBefore) = (cameInFrom.Count(d => d < surely), inBefore.Count(d => d < surely));
        yield return new LogFinding(Section,
            "A tornado tethers as soon as it may: at its first check, the wave + 4.69 s, and 0.76 s after each tether, or, with nobody in its reach then, as a player comes in",
            TeaP2Source.Constant("float TornadoChecksEvery ="),
            $"its first check at the wave + {P2Duration.TornadoFirstChecksAfterTheWave} s and each next {P2Duration.TornadoChecksEvery} s after a tether; "
            + "with nobody in its reach then, whoever comes in first, at once",
            tethers == 0 ? "no tether"
                : $"{onTime} of {tethers} tethers within {OnTheBeat} s of the moment it may; {late.Count} later, {lateOnTheStrictBeat} of them on a strict "
                  + $"{P2Duration.TornadoChecksEvery} s beat from the first check too; "
                  + (cameIn.Count == 0 ? "none with the player's drawn spot then" : $"the player {cameIn.Describe(" y")} from it at that moment, {insideThen} inside {Spread.F(surely)} y")
                  + (wasIn.Count == 0 ? "" : $", and {wasIn.Describe(" y")} half a second before its tether, {insideBefore} inside {Spread.F(surely)} y")
                  + (early.Count > 0 ? $"; {early.Count} before it may" : "") + ". Client positions",
            tethers == 0 ? Verdict.NotInTheseLogs
            : early.Count > 0 || insideThen > 0 || insideBefore > 0 ? Verdict.Differs
            : lateOffItWithASpot > 0 ? Verdict.Matches
            : Verdict.Inconclusive)
        {
            Details = [.. early, .. late],
        };

        var (taken, passed) = (new Spread(tetheredAt), new Spread(untetheredAt));
        var within = untetheredAt.Count(d => d < P2Geometry.TornadoReach - 0.3);
        yield return new LogFinding(Section, "Whom a tornado tethers: the nearest living player within its reach",
            TeaP2Source.Constant("float TornadoReach ="), $"the nearest within {P2Geometry.TornadoReach} y of its centre, whenever it may tether while it stands",
            tethers + passed.Count == 0 ? "no tornado checked"
                : $"{tethersOnTheNearest} of {tethers} tethers on the nearest; a player standing still tethered as far as "
                  + $"{(taken.Count == 0 ? "none" : $"{Spread.F(taken.Max)} y")}; while it was free to tether and tethered nobody, the nearest player standing still stood from "
                  + $"{(passed.Count == 0 ? "none" : $"{Spread.F(passed.Min)} y")}, {within} of them inside {Spread.F(P2Geometry.TornadoReach - 0.3)} y. Client positions",
            tethers + passed.Count == 0 ? Verdict.NotInTheseLogs
            : tethersOnTheNearest < tethers || taken.Count > 0 && taken.Max > P2Geometry.TornadoReach + 0.3 || within > 0 ? Verdict.Differs
            : taken.Count > 0 && passed.Count > 0 ? Verdict.Matches
            : Verdict.Inconclusive)
        {
            Details = [.. tethered, .. untethered],
        };

        var drain = new Spread(drainages);
        yield return new LogFinding(Section, "Drainage after its tether",
            TeaP2Source.Constant("float DrainageAfterItsTether ="), $"{P2Duration.DrainageAfterItsTether} s after it",
            drain.Describe(" s"), drain.Count == 0 ? Verdict.NotInTheseLogs
            : P2Duration.DrainageAfterItsTether >= drain.Min - 0.05 && P2Duration.DrainageAfterItsTether <= drain.Max + 0.05 ? Verdict.Inconclusive : Verdict.Differs);

        var (inIt, outOfIt) = (new Spread(drainedFrom), new Spread(sparedFrom));
        yield return new LogFinding(Section, "Drainage hits everyone near the tethered player: how far from it those it hit and spared stood",
            TeaP2Source.Constant("float DrainageReach ="), $"{P2Geometry.DrainageReach} y, centre to centre",
            inIt.Count + outOfIt.Count == 0 ? "no Drainage with anyone standing still near it"
                : $"hit up to {(inIt.Count == 0 ? "nobody" : $"{Spread.F(inIt.Max)} y")}; spared from {(outOfIt.Count == 0 ? "nobody" : $"{Spread.F(outOfIt.Min)} y")}. Players "
                  + "standing still, client positions",
            inIt.Count + outOfIt.Count == 0 ? Verdict.NotInTheseLogs
            : inIt.Count > 0 && inIt.Max > P2Geometry.DrainageReach + 0.5 || outOfIt.Count > 0 && outOfIt.Min < P2Geometry.DrainageReach - 0.5 ? Verdict.Differs
            : inIt.Count > 0 && outOfIt.Count > 0 ? Verdict.Matches
            : Verdict.Inconclusive);

        yield return drainageHits.Finding(Section, "Drainage kills whoever it hits, a player at full health too",
            SimSource.Line(TeaP2Source.Tornado, "UNVERIFIED for a tank: one was seen"), "it kills, a tank's invulnerability aside");

        yield return new LogFinding(Section, "Drainage's throw: the Knockback row its hit names",
            TeaP2Source.Constant("float DrainageKnockback ="),
            $"{P2Rules.DrainageKnockback} y at {P2Rules.DrainageKnockbackSpeed} y/s, the row the hit names (66: 10 y at 20 y/s)",
            rows.Count == 0 ? "Drainage hit no living player" : TeaP1ActorsPullLogs.Tally(rows),
            rows.Count == 0 ? Verdict.NotInTheseLogs : rows.Any(r => r.StartsWith("row ", StringComparison.Ordinal) && r != "row 66") ? Verdict.Differs
            : rows.Contains("row 66") ? Verdict.Matches : Verdict.Inconclusive);

        var smallest = smallDidNot.Count == 0 ? (double?)null : smallDidNot.Min();
        yield return new LogFinding(Section, "The ice's small puddle freezes a tornado it reaches as it settles: how far from the tornado the ice landed",
            TeaP2Source.Constant("float SmallIceFreezesWithin ="), $"within {P2Geometry.SmallIceFreezesWithin} y of the tornado's centre, at the hit + 2.3 s",
            smallFroze.Count + smallDidNot.Count == 0 ? "no ice froze a tornado"
                : $"froze from {(smallFroze.Count == 0 ? "none" : $"up to {Spread.F(smallFroze.Max())} y")}; did not from {(smallest is { } s ? $"{Spread.F(s)} y" : "none")}. "
                  + "The ice's and the tornado's own spots",
            smallFroze.Count + smallDidNot.Count == 0 ? Verdict.NotInTheseLogs
            : smallFroze.Count > 0 && smallFroze.Max() > P2Geometry.SmallIceFreezesWithin || smallest < P2Geometry.SmallIceFreezesWithin ? Verdict.Differs
            : smallFroze.Count > 0 && smallest is not null ? Verdict.Matches
            : Verdict.Inconclusive)
        {
            Details = freezes,
        };

        yield return new LogFinding(Section, "The grown puddle freezes a tornado the small one did not reach",
            TeaP2Source.Constant("float GrownIceFreezesWithin ="), $"within {P2Geometry.GrownIceFreezesWithin} y of the tornado's centre, at the hit + 6.25 s",
            grownFroze.Count == 0 ? "no grown puddle froze a tornado" : $"froze up to {Spread.F(grownFroze.Max())} y; a tornado left unfrozen was never seen. A bound from below",
            grownFroze.Count == 0 ? Verdict.NotInTheseLogs : grownFroze.Max() > P2Geometry.GrownIceFreezesWithin ? Verdict.Differs : Verdict.Inconclusive);

        var gaols = new Spread(gaolOff);
        yield return new LogFinding(Section, "The Gelid Gaol stands on the frozen tornado's spot", SimSource.Line(TeaP2Source.Mechanics, "Gaol.Stand(tornado.Centre);"),
            "on its centre", gaols.Count == 0 ? "no gaol" : $"{gaols.Describe(" y")} off it",
            gaols.Count == 0 ? Verdict.NotInTheseLogs : gaols.Max <= 0.1 ? Verdict.Matches : Verdict.Differs);

        var frozen = new Spread(frozenLeave);
        yield return new LogFinding(Section, "A frozen tornado leaves after its gaol stands",
            TeaP2Source.Constant("float FrozenTornadoLeavesAfter ="), $"{P2Duration.FrozenTornadoLeavesAfter} s after it",
            $"{frozen.Describe(" s")}: the client drops it", LogFinding.Compare(frozen, P2Duration.FrozenTornadoLeavesAfter, 0.25));

        var burnt = new Spread(burntLeave);
        yield return new LogFinding(Section, "A tornado Flarethrower's cone burnt leaves after the cone",
            TeaP2Source.Constant("float BurntTornadoLeavesAfter ="), $"{P2Duration.BurntTornadoLeavesAfter} s after it",
            $"{burnt.Describe(" s")}: the client drops it", LogFinding.Compare(burnt, P2Duration.BurntTornadoLeavesAfter, 0.25));

        var flooded = new Spread(floods);
        yield return new LogFinding(Section, "A tornado left standing floods the arena: Severe Contamination after the wave that raised it",
            TeaP2Source.Constant("float TornadoFloodsAfterItsWave ="), $"{P2Duration.TornadoFloodsAfterItsWave} s after its wave, unless frozen or burnt by then",
            flooded.Count == 0 ? "no tornado flooded" : flooded.Describe(" s"), LogFinding.Compare(flooded, P2Duration.TornadoFloodsAfterItsWave, 0.1))
        {
            Details = floodRows,
        };
    }
}
