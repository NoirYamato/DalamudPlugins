using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// The Verdict part's attacks: Limit Cut and the Plasma Shield, Flarethrower, the second Whirlwind and Propeller Wind.
internal sealed class TeaP2VerdictPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P2 Verdict, the shield, Flarethrower and Propeller Wind";

    private readonly List<double> limitCutOffTarget = [], shieldAhead = [], shieldRight = [], shieldTurned = [], damagedFrom = [], nullifiedFrom = [];
    private readonly List<double> coneOffClosest = [], coneOffTarget = [], coneHit = [], coneMissed = [], fireSeconds = [];
    private readonly List<string> shields = [], cones = [], winds = [], whirlwinds = [], frontHits = [];
    private readonly Dictionary<string, int> shieldHp = [];
    private int shieldsJudged, shieldsBrokeWithThree, shieldsStood, conesWithTheClosestNotTheTarget, coneHits, coneKills;
    private int whirlwindHits, whirlwindKills, windSeen, windSeenDied, windHidden, windHiddenLived;

    public void Observe(TeaPull pull)
    {
        if (TeaP2Fight.Of(pull) is not { } fight) return;
        ObserveTheShield(fight);
        ObserveFlarethrower(fight);
        ObserveTheSecondWhirlwind(fight);
        ObservePropellerWind(fight);
    }

    private void ObserveTheShield(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        if (fight.Casts(P2ActionId.LimitCut).Cast<ActCast?>().FirstOrDefault() is not { } limitCut || pull.CastAt(limitCut) is not { } faced) return;
        if (pull.TargetOf(limitCut.Source, limitCut.Time) is { } target && pull.Positions.At(target, limitCut.Time) is { Gap.TotalSeconds: < 0.5 } pose)
            limitCutOffTarget.Add(TeaP2Fight.OffTheFacing(faced.Position, faced.Heading, pose.Position));
        if (fight.Appearing(P2BNpcBaseId.PlasmaShield).Cast<ActCombatant?>().FirstOrDefault() is not { Position: { } at } shield) return;
        var ahead = new Vector2(MathF.Sin(faced.Heading), MathF.Cos(faced.Heading));
        var right = new Vector2(-ahead.Y, ahead.X);
        var offset = at - faced.Position;
        shieldAhead.Add(Vector2.Dot(offset, ahead));
        shieldRight.Add(Vector2.Dot(offset, right));
        if (shield.Heading is { } heading) shieldTurned.Add(TeaPull.Degrees(PullLog.AngleBetween(heading, faced.Heading)));
        if (pull.MaxHp(shield.Actor) is { } max) shieldHp[$"{max}"] = shieldHp.GetValueOrDefault($"{max}") + 1;
        var front = new Vector2(MathF.Sin(shield.Heading ?? faced.Heading), MathF.Cos(shield.Heading ?? faced.Heading));
        // A hit that lands once the killing blow has, a moment before its 0-HP line, is nullified whichever side it comes from.
        var killed = pull.HitPoints.Where(h => h.Actor == shield.Actor && h.Hp == 0 && h.Time > shield.Time).Select(h => h.Time.AddSeconds(-0.5)).DefaultIfEmpty(DateTimeOffset.MaxValue).First();
        foreach (var hit in pull.Hits.Where(h => h.Target == shield.Actor && ActorIds.IsPlayer(h.Source) && (h.Damage is > 0 || h.Nullified) && h.Time < killed))
        {
            if (pull.Positions.At(hit.Source, hit.Time) is not { Gap.TotalSeconds: < 0.5 } from || Vector2.Distance(from.Position, at) < 0.5f) continue;
            var seen = TeaPull.Degrees(Math.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(from.Position - at), front), -1, 1)));
            (hit.Nullified ? nullifiedFrom : damagedFrom).Add(seen);
            if (hit.Nullified && seen < TeaPull.Degrees(P2Geometry.ShieldFrontHalfAngle) + 10)
                frontHits.Add($"{fight.Name} at K {Spread.F(fight.K(hit.Time))}: {pull.ActionName(hit.Action)} from {pull.Who(hit.Source)}, {Spread.F(seen, "0.0")} degrees off its "
                              + $"facing, {Spread.F(PullLog.Seconds(shield.Time, hit.Time))} s after it appeared, nullified");
        }
        // The shield breaks at 0 HP, which the party's damage brings: who stood in front of it then. One that never broke
        // shows what an unbroken shield does: his invincibility's end, Damage Up, and what the second Whirlwind did.
        var ended = fight.Losses(P2StatusId.Invincibility).Where(s => s.Target == limitCut.Source).Select(s => (DateTimeOffset?)s.Time).FirstOrDefault();
        var broke = pull.HitPoints.Where(h => h.Actor == shield.Actor && h.Hp == 0 && h.Time > shield.Time).Select(h => (DateTimeOffset?)h.Time).FirstOrDefault();
        var over = fight.Wiped ?? pull.End;
        if (broke is { } brokeAt && (over is null || brokeAt < over))
        {
            shieldsJudged++;
            var inFront = pull.Living(brokeAt).Count(p => pull.Positions.At(p, brokeAt) is { } stands && Vector2.Distance(stands.Position, at) >= P2Geometry.ShieldCountsFrom
                                                         && Vector2.Dot(Vector2.Normalize(stands.Position - at), front) >= MathF.Cos(P2Geometry.ShieldFrontHalfAngle));
            if (inFront >= P2Rules.ShieldBreaksWith) shieldsBrokeWithThree++;
            shields.Add($"{fight.Name}: the shield {Spread.F(Vector2.Dot(offset, ahead))} y ahead of Cruise Chaser and {Spread.F(Vector2.Dot(offset, right))} y to his right; "
                        + $"broken at K {Spread.F(fight.K(brokeAt))} with {inFront} living in front of it"
                        + (ended is { } e ? $"; his invincibility ended {Spread.F(PullLog.Seconds(brokeAt, e))} s after" : ""));
        }
        else if (ended is { } endedAt && (over is null || endedAt < over))
        {
            shieldsStood++;
            var damageUp = fight.Gains(P2StatusId.DamageUp).Any(s => s.Target == limitCut.Source && s.Time >= endedAt.AddSeconds(-0.5));
            var whirlwind = fight.Volleys(P2ActionId.Whirlwind).Where(v => v[0].Time > endedAt).Select(v => v.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).ToList())
                                 .FirstOrDefault();
            shields.Add($"{fight.Name}: the shield never broke; his invincibility ended at K {Spread.F(fight.K(endedAt))}, {PullLog.Seconds(limitCut.Time, endedAt):0.00} s "
                        + $"after Limit Cut's cast, {pull.Living(endedAt).Count()} alive; {(damageUp ? "Damage Up on him" : "no Damage Up")}; "
                        + (whirlwind is null ? "no Whirlwind followed in the pull"
                            : $"the second Whirlwind hit {whirlwind.Count}, killing {whirlwind.Count(h => pull.Outcome(h) == HitOutcome.Killed)}"));
        }
    }

    // The cone's direction against the closest living player as its bar ended and against Brute Justice's target; and how
    // far off that direction those it hit and missed stood.
    private void ObserveFlarethrower(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        foreach (var volley in fight.Volleys(P2ActionId.FlarethrowerCone))
        {
            var cone = volley[0];
            var source = cone.Source;
            if (pull.ServerAt(source, cone.Time) is not { } from) continue;
            var direction = cone.Rotation ?? (float?)fight.HeadingOf(source, cone.Time);
            if (direction is not { } heading) continue;
            var cast = fight.Casts(P2ActionId.Flarethrower).Where(c => c.Source == source && c.Time < cone.Time).Cast<ActCast?>().LastOrDefault();
            if (cast is { } bar)
            {
                var barEnds = bar.Time.AddSeconds(bar.Seconds);
                var near = pull.Living(barEnds).Select(p => (Player: p, Pose: pull.Positions.At(p, barEnds))).Where(p => p.Pose is { Gap.TotalSeconds: < 0.5 }).ToList();
                var closest = near.Count == 0 ? default : near.MinBy(p => Vector2.Distance(p.Pose!.Value.Position, from));
                var target = pull.TargetOf(source, cone.Time);
                if (closest.Pose is { } nearest)
                {
                    coneOffClosest.Add(TeaP2Fight.OffTheFacing(from, heading, nearest.Position));
                    if (target is { } t && t != closest.Player) conesWithTheClosestNotTheTarget++;
                }
                if (target is { } aimed && pull.Positions.At(aimed, cone.Time) is { } aimedAt) coneOffTarget.Add(TeaP2Fight.OffTheFacing(from, heading, aimedAt.Position));
                cones.Add($"{fight.Name} at K {Spread.F(fight.K(cone.Time))}: the closest as the bar ended {(closest.Pose is null ? "unknown" : pull.Who(closest.Player))}, "
                          + $"his target {(target is { } who ? pull.Who(who) : "none")}");
            }
            var struck = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target)).Select(h => h.Target).ToHashSet();
            // Only players standing still: a bearing off a boss a few yalms away turns ten degrees for a yalm.
            foreach (var player in pull.Living(cone.Time))
                if (fight.StillAround(player, cone.Time, 0.3, 0.2f) is { } spot)
                    (struck.Contains(player) ? coneHit : coneMissed).Add(TeaP2Fight.OffTheFacing(from, heading, spot));
            foreach (var hit in volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target) && pull.Outcome(h) is HitOutcome.Killed or HitOutcome.Survived && fight.Whole(h.Target, h.Time)))
            {
                coneHits++;
                if (pull.Outcome(hit) == HitOutcome.Killed) coneKills++;
                if (hit.AppliesStatus(P2StatusId.FireResistanceDownII)
                    && pull.Statuses.Where(s => s.Gained && s.Status == P2StatusId.FireResistanceDownII && s.Target == hit.Target && Math.Abs(PullLog.Seconds(hit.Time, s.Time)) < 1)
                           .Cast<ActStatus?>().FirstOrDefault() is { } fire)
                    fireSeconds.Add(fire.Duration);
            }
        }
    }

    private void ObserveTheSecondWhirlwind(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        foreach (var volley in fight.Volleys(P2ActionId.Whirlwind).Where(v => fight.K(v[0].Time) > 60))
        {
            var hits = volley.Where(h => h.HitSomeone && ActorIds.IsPlayer(h.Target) && pull.Outcome(h) is HitOutcome.Killed or HitOutcome.Survived).ToList();
            whirlwindHits += hits.Count;
            whirlwindKills += hits.Count(h => pull.Outcome(h) == HitOutcome.Killed);
            whirlwinds.Add($"{fight.Name} at K {Spread.F(fight.K(volley[0].Time))}: hit {hits.Count}, killed {hits.Count(h => pull.Outcome(h) == HitOutcome.Killed)}");
        }
    }

    // As Propeller Wind goes off: Cruise Chaser's spot, the gaol's and each living player's, by the sim's sight line past
    // the gaol, against who it hit or killed.
    private void ObservePropellerWind(TeaP2Fight fight)
    {
        var pull = fight.Pull;
        foreach (var wind in fight.Volleys(P2ActionId.PropellerWind).Select(v => v[0]))
        {
            if (fight.CruiseChaser is not { } chaser || pull.ServerAt(chaser, wind.Time) is not { } from) continue;
            var gaol = fight.Appearing(P2BNpcBaseId.GelidGaol).Where(g => g.Time < wind.Time && g.Position is not null).Select(g => g.Position).FirstOrDefault();
            var struck = fight.Hits(P2ActionId.PropellerWind).Where(h => Math.Abs(PullLog.Seconds(wind.Time, h.Time)) < 0.3 && h.HitSomeone).Select(h => h.Target).ToHashSet();
            foreach (var player in pull.Living(wind.Time.AddSeconds(-0.05)))
            {
                if (pull.Positions.At(player, wind.Time) is not { Gap.TotalSeconds: < 0.5 } pose || pull.Invulnerability(player, wind.Time) is not null) continue;
                var hidden = gaol is { } g && HiddenFrom(from, g, pose.Position);
                var died = struck.Contains(player);
                if (hidden)
                {
                    windHidden++;
                    if (!died) windHiddenLived++;
                }
                else
                {
                    windSeen++;
                    if (died) windSeenDied++;
                }
                winds.Add($"{fight.Name} at K {Spread.F(fight.K(wind.Time))}: {pull.Who(player)} {(hidden ? "hidden by" : "in sight past")} the gaol "
                          + (gaol is { } at ? $"({Spread.F(Vector2.Distance(from, at))} y from Cruise Chaser)" : "(none standing)") + $", {(died ? "hit" : "untouched")}");
            }
        }
    }

    // The sim's rule (TeaP2GelidGaol.HiddenFrom) on the log's spots.
    private static bool HiddenFrom(Vector2 from, Vector2 gaol, Vector2 member)
    {
        var toTheGaol = gaol - from;
        var apart = toTheGaol.Length();
        if (apart <= P2Geometry.GelidGaolShadow) return true;
        var toTheMember = member - from;
        var reach = toTheMember.Length();
        if (reach <= apart) return false;
        return Vector2.Dot(toTheGaol / apart, toTheMember / reach) >= MathF.Cos(MathF.Asin(P2Geometry.GelidGaolShadow / apart));
    }

    public IEnumerable<LogFinding> Findings()
    {
        var faced = new Spread(limitCutOffTarget);
        yield return new LogFinding(Section, "Limit Cut's facing, which the shield keeps: Cruise Chaser's as its cast begins, on his target",
            SimSource.Line(TeaP2Source.Mechanics, "Shield.KeepTheFacing(cruiseChaser.Placement());"), "the facing he has as the cast begins, turned to his target",
            faced.Count == 0 ? "no Limit Cut with his target alive" : $"{faced.Describe(" degrees", "0.0")} off the bearing to his target",
            faced.Count == 0 ? Verdict.NotInTheseLogs : faced.Median <= 5 ? Verdict.Matches : Verdict.Differs);

        var (ahead, right, turned) = (new Spread(shieldAhead), new Spread(shieldRight), new Spread(shieldTurned));
        yield return new LogFinding(Section, "The Plasma Shield stands ahead of Cruise Chaser and to his right, along his Limit Cut facing, turned as he was",
            TeaP2Source.Constant("float ShieldAhead ="), $"{P2Geometry.ShieldAhead} y ahead, {P2Geometry.ShieldRight} y right, facing as he did",
            ahead.Count == 0 ? "no shield appeared"
                : $"{ahead.Describe(" y")} ahead, {right.Describe(" y")} right; its facing {turned.Describe(" degrees", "0.0")} off his",
            ahead.Count == 0 ? Verdict.NotInTheseLogs
            : Math.Abs(ahead.Mean - P2Geometry.ShieldAhead) <= 0.1 && Math.Abs(right.Mean - P2Geometry.ShieldRight) <= 0.1 && (turned.Count == 0 || turned.Max <= 2)
                ? Verdict.Matches : Verdict.Differs)
        {
            Details = shields,
        };

        var (damaged, nullified) = (new Spread(damagedFrom), new Spread(nullifiedFrom));
        yield return new LogFinding(Section, "Only the shield's front takes damage: how far off its facing, seen from its centre, the hits that hurt it and those that did not came from",
            TeaP2Source.Constant("float ShieldFrontHalfAngle ="), $"{Spread.F(TeaPull.Degrees(P2Geometry.ShieldFrontHalfAngle), "0.0")} degrees either side of its facing",
            damaged.Count + nullified.Count == 0 ? "nobody hit a shield"
                : $"damaged from up to {(damaged.Count == 0 ? "none" : Spread.F(damaged.Max, "0.0"))} degrees (n={damaged.Count}); nothing done from "
                  + $"{(nullified.Count == 0 ? "none" : Spread.F(nullified.Min, "0.0"))} degrees (n={nullified.Count}). Client positions",
            damaged.Count == 0 || nullified.Count == 0 ? damaged.Count + nullified.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive
            : damaged.Max > TeaPull.Degrees(P2Geometry.ShieldFrontHalfAngle) + 5 || nullified.Min < TeaPull.Degrees(P2Geometry.ShieldFrontHalfAngle) - 5 ? Verdict.Differs
            : Verdict.Matches)
        {
            Details = frontHits,
        };

        yield return new LogFinding(Section, "The shield breaks under the party's damage: who stood in front of it as it broke, and what one left standing did",
            TeaP2Source.Constant("int ShieldBreaksWith ="),
            $"no damage is played: at K 96.06 it breaks with {P2Rules.ShieldBreaksWith} or more living in front of it, else it stands, he loses his Invincibility and gains Damage Up, and Whirlwind kills everyone",
            shieldsJudged + shieldsStood == 0 ? "no shield stood with anyone alive"
                : $"{shieldsBrokeWithThree} of {shieldsJudged} broken had {P2Rules.ShieldBreaksWith} or more living in front of it then; {shieldsStood} never broke, below",
            shieldsJudged + shieldsStood == 0 ? Verdict.NotInTheseLogs : shieldsBrokeWithThree < shieldsJudged ? Verdict.Differs : Verdict.Inconclusive)
        {
            Details = shields,
        };

        yield return new LogFinding(Section, "The shield's hit points", TeaP2Source.Constant("int ShieldBreaksWith ="), "no damage is played: a count of players stands in for it",
            shieldHp.Count == 0 ? "no shield" : string.Join(", ", shieldHp.Select(h => $"{h.Key} x{h.Value}")), LogFinding.Unplayed(shieldHp.Count));

        yield return new LogFinding(Section, "The second Whirlwind kills nobody once the shield broke",
            SimSource.Line(TeaP2Source.Mechanics, "if (Played && Shield.Stood) world.Party.WipeAllPlayers(P2ActionId.Whirlwind,"),
            "it hurts nobody; with the shield standing it kills everyone",
            whirlwindHits == 0 ? "no second Whirlwind hit a living player" : $"{whirlwindKills} of {whirlwindHits} hits killed",
            whirlwindHits == 0 ? Verdict.NotInTheseLogs : whirlwindKills == 0 ? Verdict.Matches : Verdict.Differs)
        {
            Details = whirlwinds,
        };

        var (closest, target) = (new Spread(coneOffClosest), new Spread(coneOffTarget));
        yield return new LogFinding(Section, "Flarethrower's cone goes at the closest player as its bar ends",
            SimSource.Line(TeaP2Source.Mechanics, "if (Played) FlarethrowerPick = BruteJusticesCone.Closest();"),
            "toward the living player closest to Brute Justice as the bar ended",
            closest.Count == 0 ? "no cone went out"
                : $"{closest.Describe(" degrees", "0.0")} off the bearing to the closest as the bar ended; {target.Describe(" degrees", "0.0")} off his target's; "
                  + $"{conesWithTheClosestNotTheTarget} cones with the two players apart",
            closest.Count == 0 ? Verdict.NotInTheseLogs
            : closest.Max > 15 ? Verdict.Differs
            : conesWithTheClosestNotTheTarget > 0 ? Verdict.Matches
            : Verdict.Inconclusive)
        {
            Details = cones,
        };

        var (hit, missed) = (new Spread(coneHit), new Spread(coneMissed));
        var half = TeaPull.Degrees(P2Geometry.FlarethrowerHalfAngle);
        yield return new LogFinding(Section, "Flarethrower's half-angle: how far off the cone's direction those it hit and missed stood",
            TeaP2Source.Constant("float FlarethrowerHalfAngle ="), $"{Spread.F(half, "0.0")} degrees either side",
            hit.Count + missed.Count == 0 ? "no cone went out"
                : $"hit up to {(hit.Count == 0 ? "none" : Spread.F(hit.Max, "0.0"))} degrees; missed from {(missed.Count == 0 ? "none" : Spread.F(missed.Min, "0.0"))} "
                  + "degrees. Client positions",
            hit.Count == 0 || missed.Count == 0 ? hit.Count + missed.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive
            : hit.Max > half + 5 || missed.Min < half - 5 ? Verdict.Differs : Verdict.Matches);

        var fire = new Spread(fireSeconds);
        yield return new LogFinding(Section, "Flarethrower's cone leaves Fire Resistance Down II", TeaP2Source.Constant("float FireResistanceDown ="),
            $"{P2Duration.FireResistanceDown} s on whoever it covers", fire.Describe(" s"), LogFinding.Compare(fire, P2Duration.FireResistanceDown, 0.05));

        yield return new LogFinding(Section, "Flarethrower's cone hurts nobody", SimSource.Line(TeaP2Source.Actions, "public static readonly EnemyAction FlarethrowerCone ="),
            "it kills nobody", coneHits == 0 ? "it hit no living player" : $"{coneKills} of {coneHits} hits killed",
            coneHits == 0 ? Verdict.NotInTheseLogs : coneKills == 0 ? Verdict.Matches : Verdict.Differs);

        yield return new LogFinding(Section, "Propeller Wind kills whoever Cruise Chaser can see: only the Gelid Gaol hides anyone",
            TeaP2Source.Constant("float GelidGaolShadow ="),
            $"hidden within asin({P2Geometry.GelidGaolShadow} / d) of the gaol's bearing past it, everyone hidden while his centre stands within {P2Geometry.GelidGaolShadow} y of it",
            windSeen + windHidden == 0 ? "no Propeller Wind with anyone alive"
                : $"{windHiddenLived} of {windHidden} hidden by that rule lived; {windSeenDied} of {windSeen} in his sight died",
            windSeen + windHidden == 0 ? Verdict.NotInTheseLogs
            : windHiddenLived < windHidden || windSeenDied < windSeen ? Verdict.Differs
            : windSeen > 0 && windHidden > 0 ? Verdict.Matches
            : Verdict.Inconclusive)
        {
            Details = winds,
        };
    }
}
