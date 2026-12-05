using System.Numerics;
using AnoMech.Scenarios.Tea;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// Fate Calibration beta, from its Fate Projection: his clones and what they show and do, the shows at the projections by
// the roles the Ordain reveals, the futures between the projections and on the players, the Plaints and the J Jumps. The
// march is read with the Final Word's, every Ordain alike, and the times are the timeline's.
internal sealed class TeaP4BetaPullLogs : ITeaPullLogMeasures
{
    private const string Section = "P4 beta";

    private const double BetaLasts = 80;

    // A player's drawn spot is good to about a yalm.
    private const double DrawnWithin = 1.0;

    // When a J Jump read its player: while the drawn track stood this near the landing the server placed. Another player's
    // drawn track trails the server's, the logging player's runs ahead of it, by up to ReadLag.
    private const float ReadWithin = 0.5f;
    private const double ReadLag = 0.4;

    private sealed record Caster(string Name, uint[] Actions, string Kind, int? Count, string Sim, string Anchor);

    private static readonly Caster[] Casters =
    [
        new("The dark resolves shown", [P4ActionId.ShownDarkResolve], "a helper", 1, "a helper on one projection each time",
            SimSource.LineOnce(TeaP4Source.Projections, "=> ShowOn(at, roles.SeatsOf(role), P4ActionId.ShownDarkResolve")),
        new("The light resolves shown", [P4ActionId.ShownLightResolve], "a helper", 2, "two helpers, each on a light pair member's projection",
            SimSource.LineOnce(TeaP4Source.Projections, "=> ShowOn(at, roles.SeatsOf(TeaP4BetaRole.LightLong, TeaP4BetaRole.LightShort), P4ActionId.ShownLightResolve")),
        new("Beta's Shared Sentence shown", [P4ActionId.ShownSharedSentence], "a helper", 1, "a helper on the Shared Sentence's projection",
            SimSource.LineOnce(TeaP4Source.Projections, "=> ShowOn(at, roles.SeatsOf(TeaP4BetaRole.LightSharedSentence), P4ActionId.ShownSharedSentence")),
        new("The J Jumps shown", [P4ActionId.ShownJJump], "a clone", 3, "the three clones but the north one",
            SimSource.LineOnce(TeaP4Source.Projections, "clone.Cast(Actions.ShownJJump, landing);")),
        new("Optical Sight shown", [P4ActionId.ShownOpticalSightSpread, P4ActionId.ShownOpticalSightStack], "a clone", 1, "the north clone",
            SimSource.LineOnce(TeaP4Source.Projections, "=> CastOn(at, northClone, kind == TeaP4OpticalSightKind.Spread ? Actions.ShownOpticalSightSpread")),
        new("The Reprobation shown", [P4ActionId.ShownIndividualReprobation, P4ActionId.ShownCollectiveReprobation], "a helper", 2,
            "two helpers, each on a beacon's projection",
            SimSource.LineOnce(TeaP4Source.Projections, "=> ShowOn(at, roles.SeatsOf(TeaP4BetaRole.LightBeacon, TeaP4BetaRole.DarkBeacon),")),
        new("Radiant Sacrament shown", [P4ActionId.ShownRadiantSacrament], "a clone", 1, "its jumper, from its shown landing",
            SimSource.LineOnce(TeaP4Source.Projections, "=> CastOn(at, jumper, Actions.ShownRadiantSacrament")),
        new("Beta's Plaint of Solidarity", [TeaPlaintIds.Solidarity], "a helper", 1, "a helper at the living Shared Sentence holder",
            SimSource.LineOnce(TeaP4Source.Plaints, "foreach (var holder in sharedSentences) castFromHelper(TeaPlaintActions.Solidarity, holder);")),
        new("Beta's Plaint of Surety", [TeaPlaintIds.Surety], "a helper", 2, "a helper on each of the two pairs, naming its living members",
            SimSource.LineOnce(TeaP4Source.Plaints, "castFromHelper(TeaPlaintActions.SuretyOn(pair), alive, alive.Placement());")),
        new("The J Jumps", [P4ActionId.JJump], "a clone", 3, "the three clones but the north one",
            SimSource.LineOnce(TeaP4Source.Projections, "clone.Cast(Actions.JJump, spot);")),
    ];

    // Each of beta's roles' player, as the Ordain and the Plaints' statuses on the players reveal them.
    private sealed record Roles(uint LightBeacon, uint DarkBeacon, uint LightLong, uint DarkLong, uint LightShort, uint DarkShort,
                                uint LightSharedSentence, uint DarkNothing);

    // A show's targets checked against the roles: the projections it should go on, in order where `ordered`.
    private sealed record Shown(string Name, uint[] Actions, Func<Roles, uint[][]> Expected, string Sim, string Anchor);

    private static readonly Shown[] Shows =
    [
        new("The dark resolves: the dark long's projection, then the dark short's", [P4ActionId.ShownDarkResolve], r => [[r.DarkLong], [r.DarkShort]],
            "the dark long's projection, then the dark short's",
            SimSource.LineOnce(TeaP4Source.Scenario, "fight.Projections.ShowDarkResolve(start + 22.40f, TeaP4BetaRole.DarkLong, state.BetaRoles);")),
        new("The light resolves: both light pair members' projections", [P4ActionId.ShownLightResolve], r => [[r.LightLong, r.LightShort]],
            "the light long's and the light short's projections together",
            SimSource.LineOnce(TeaP4Source.Projections, "=> ShowOn(at, roles.SeatsOf(TeaP4BetaRole.LightLong, TeaP4BetaRole.LightShort), P4ActionId.ShownLightResolve")),
        new("Beta's Shared Sentence: its holder's projection", [P4ActionId.ShownSharedSentence], r => [[r.LightSharedSentence]],
            "the light Shared Sentence holder's projection",
            SimSource.LineOnce(TeaP4Source.Projections, "=> ShowOn(at, roles.SeatsOf(TeaP4BetaRole.LightSharedSentence), P4ActionId.ShownSharedSentence")),
        new("The Reprobation shown: the two beacons' projections", [P4ActionId.ShownIndividualReprobation, P4ActionId.ShownCollectiveReprobation],
            r => [[r.LightBeacon, r.DarkBeacon]], "the two beacons' projections, a spread or a stack",
            SimSource.LineOnce(TeaP4Source.Projections, "=> ShowOn(at, roles.SeatsOf(TeaP4BetaRole.LightBeacon, TeaP4BetaRole.DarkBeacon),")),
    ];

    private readonly Dictionary<string, (List<string> Details, int Right, int Seen)> casts = Casters.ToDictionary(c => c.Name, _ => (new List<string>(), 0, 0));
    private readonly Dictionary<string, (List<string> Details, int Right, int Seen)> shows = Shows.ToDictionary(s => s.Name, _ => (new List<string>(), 0, 0));
    private readonly List<string> clones = [], landings = [], stood = [], jumpers = [], radiant = [], projectionTethers = [], futures = [], picks = [],
                                  doubles = [], splashes = [], singles = [], jumpVulnerability = [], solidarity = [], stacks = [], deathsShow = [],
                                  judged = [], jumpDeathsShow = [], radiantReach = [], reads = [];
    private readonly List<(double Latest, double Earliest)> readWindows = [];
    private readonly List<double> cloneRadii = [], cloneBearingsOff = [], landingsOff = [], stoodOff = [], jumpSeconds = [], magic = [], physical = [],
                                  deathDelays = [], jumpDeathDelays = [], radiantHit = [], radiantMissed = [];
    private int jumperPulls, jumpersRight, radiantSeen, radiantRight, tetherPulls, tethersRight, futurePulls, futuresRight, picksSeen, picksRight,
                doublesSeen, doublesKilled, splashesClean, splashesDied, splashesLeftOut, singlesClean, singlesLived, singlesLeftOut,
                singlesVulnerableDied, stacksSeen,
                stacksHeld, judgedSeen, judgedRight;

    public void Observe(TeaPull pull)
    {
        if (TeaP4Fight.Of(pull) is not { } fight) return;
        if (fight.Bars(TeaP4LogIds.FateProjectionBeta).FirstOrDefault() is not { } projection) return;
        var from = projection[0].Time;
        var until = from.AddSeconds(BetaLasts);
        Clones(fight, from, until);
        foreach (var caster in Casters) Casts(fight, caster, from, until);
        if (RolesOf(fight, from, until) is { } roles)
        {
            foreach (var show in Shows) Showed(fight, show, roles, from, until);
            ProjectionTethers(fight, roles, from, until);
            Plaints(fight, roles, from, until);
        }
        Futures(fight, from, until);
        JJumps(fight, from, until);
        Radiant(fight, from, until);
    }

    // The beacons by their Ordained statuses; the pairs by House Arrest (the shorts) and Restraining Order (the longs), each
    // with one light and one dark follower; the follower of each colour in neither, the light Shared Sentence and the dark
    // nothing.
    private static Roles? RolesOf(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var ordain = fight.Gains(TeaP4LogIds.Ordained).Where(s => s.Time > from && s.Time <= until).ToList();
        if (ordain.Count == 0) return null;
        ordain = ordain.Where(s => PullLog.Seconds(ordain[0].Time, s.Time) < 0.5).ToList();
        uint[] Of(ushort status) => ordain.Where(s => s.Status == status).Select(s => s.Target).Distinct().ToArray();
        var (lightBeacon, darkBeacon) = (Of(P4StatusId.ContactRegulationOrdained), Of(P4StatusId.EscapeDetectionOrdained));
        var (light, dark) = (Of(P4StatusId.ContactProhibitionOrdained), Of(P4StatusId.EscapeProhibitionOrdained));
        var pairs = fight.Gains(TeaPlaintIds.HouseArrest, TeaPlaintIds.RestrainingOrder).Where(s => PullLog.Seconds(ordain[0].Time, s.Time) is > -0.5 and < 0.5).ToList();
        uint[] Holding(ushort status, uint[] colour) => pairs.Where(s => s.Status == status && colour.Contains(s.Target)).Select(s => s.Target).Distinct().ToArray();
        var (lightShort, darkShort) = (Holding(TeaPlaintIds.HouseArrest, light), Holding(TeaPlaintIds.HouseArrest, dark));
        var (lightLong, darkLong) = (Holding(TeaPlaintIds.RestrainingOrder, light), Holding(TeaPlaintIds.RestrainingOrder, dark));
        var lightRest = light.Except(lightShort).Except(lightLong).ToArray();
        var darkRest = dark.Except(darkShort).Except(darkLong).ToArray();
        uint[][] all = [lightBeacon, darkBeacon, lightLong, darkLong, lightShort, darkShort, lightRest, darkRest];
        return all.All(each => each.Length == 1)
            ? new Roles(lightBeacon[0], darkBeacon[0], lightLong[0], darkLong[0], lightShort[0], darkShort[0], lightRest[0], darkRest[0])
            : null;
    }

    // Each player's projection, by the tether from the player to it.
    private static Dictionary<uint, uint> ProjectionsOf(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
        => fight.Pull.Tethers.Where(t => t.Id == P4TetherId.Projection && t.Time > from && t.Time <= until)
               .Select(t => ActorIds.IsPlayer(t.Source) ? (Player: t.Source, Projection: t.Target) : (Player: t.Target, Projection: t.Source))
               .Where(t => ActorIds.IsPlayer(t.Player) && fight.IsProjection(t.Projection))
               .GroupBy(t => t.Player).ToDictionary(g => g.Key, g => g.First().Projection);

    private void Clones(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        foreach (var clone in fight.Clones)
            foreach (var warpIn in fight.Timelines(TeaP4LogIds.WarpEnd, a => a == clone).Where(t => t.Time > from && t.Time <= until))
            {
                if (pull.Moves.Where(m => m.Actor == clone && m.Placed && PullLog.Seconds(warpIn.Time, m.Time) is >= -1.5 and <= 0.5)
                        .Cast<ActMove?>().LastOrDefault() is not { } placed) continue;
                var bearing = TeaPull.Bearing(placed.Position);
                var radius = TeaPull.Local(placed.Position).Length();
                cloneRadii.Add(radius);
                cloneBearingsOff.Add(P4Geometry.AlphaCloneBearings.Min(b => TeaP4Fight.Apart(b, bearing)));
                clones.Add($"{fight.Name}: placed at P {Spread.F(fight.P(placed.Time))}, {Spread.F(radius)} y out on {Spread.F(bearing, "0.0")}");
            }

        var north = fight.Hits(P4ActionId.ShownOpticalSightSpread, P4ActionId.ShownOpticalSightStack)
            .Where(h => h.Time > from && h.Time <= until && fight.IsClone(h.Source)).Select(h => (uint?)h.Source).FirstOrDefault();
        var shown = fight.Hits(P4ActionId.ShownJJump).Where(h => h.Time > from && h.Time <= until && fight.IsClone(h.Source)).ToList();
        if (shown.Count == 0) return;
        var leapt = shown.Select(h => h.Source).Distinct().ToList();
        jumperPulls++;
        if (north is { } n && leapt.Count == 3 && !leapt.Contains(n) && fight.Clones.Except(leapt).SequenceEqual([n])) jumpersRight++;
        jumpers.Add($"{fight.Name}: {leapt.Count} clones leapt, "
                    + (north is { } nb && pull.Where(nb, shown[0].Time) is { } at ? $"the north one, on {Spread.F(TeaPull.Bearing(at), "0.0")}, " : "no shown Optical Sight, ")
                    + $"{(north is { } nc && leapt.Contains(nc) ? "among them" : "not among them")}");

        var landed = new Dictionary<uint, Vector2>();
        foreach (var jump in shown)
        {
            if (pull.Where(jump.Source, jump.Time.AddSeconds(-0.1)) is not { } spot) continue;
            if (pull.AbilitiesAt.Where(a => a.Source == jump.Source && a.Action == P4ActionId.ShownJJump && Math.Abs(PullLog.Seconds(a.Time, jump.Time)) < 0.1)
                    .Cast<ActAbilityAt?>().FirstOrDefault() is not { } ability) continue;
            var local = TeaPull.Local(spot);
            var across = TeaPull.Centre - P4Geometry.ShownJJumpLandsOut * Vector2.Normalize(local);
            var off = Vector2.Distance(ability.Position, across);
            landingsOff.Add(off);
            landed[jump.Source] = ability.Position;
            landings.Add($"{fight.Name}: the clone on {Spread.F(TeaPull.Bearing(spot), "0.0")} landed {Spread.F(TeaPull.Local(ability.Position).Length())} y out "
                         + $"on {Spread.F(TeaPull.Bearing(ability.Position), "0.0")}, {Spread.F(off)} y from straight across the middle");
        }
        foreach (var (clone, landing) in landed)
        {
            var outAt = fight.Timelines(TeaP4LogIds.WarpStart, a => a == clone).Where(t => t.Time > shown[0].Time && t.Time <= until).Select(t => (DateTimeOffset?)t.Time).FirstOrDefault();
            if (outAt is not { } o || pull.Where(clone, o) is not { } there) continue;
            var off = Vector2.Distance(there, landing);
            stoodOff.Add(off);
            stood.Add($"{fight.Name}: the clone that landed on {Spread.F(TeaPull.Bearing(landing), "0.0")} stood {Spread.F(off)} y from its landing as it warped out at P {Spread.F(fight.P(o))}");
        }
        foreach (var radiantShown in fight.Hits(P4ActionId.ShownRadiantSacrament).Where(h => h.Time > from && h.Time <= until && fight.IsClone(h.Source)))
        {
            radiantSeen++;
            var on = landed.TryGetValue(radiantShown.Source, out var landing) && pull.Where(radiantShown.Source, radiantShown.Time) is { } stands
                ? Vector2.Distance(stands, landing)
                : (double?)null;
            if (on is <= 0.3) radiantRight++;
            radiant.Add($"{fight.Name}: from " + (on is { } d ? $"a jumper, {Spread.F(d)} y from its shown landing" : "a clone that did not leap"));
        }
    }

    private void Casts(TeaP4Fight fight, Caster caster, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var (details, right, seen) = casts[caster.Name];
        foreach (var volley in PullLog.Clusters(fight.Hits(caster.Actions).Where(h => h.Time > from && h.Time <= until).ToList(), h => h.Time, 0.3))
        {
            var sources = volley.Select(h => h.Source).Distinct().ToList();
            var kinds = sources.Select(fight.Kind).Distinct().ToList();
            seen++;
            if (kinds.SequenceEqual([caster.Kind]) && (caster.Count is not { } n || sources.Count == n)) right++;
            details.Add($"{fight.Name} at P {Spread.F(fight.P(volley[0].Time))}: {sources.Count} from {string.Join(" and ", kinds)}"
                        + $", on {volley.Count(h => h.HitSomeone)} target(s)");
        }
        casts[caster.Name] = (details, right, seen);
    }

    private void Showed(TeaP4Fight fight, Shown show, Roles roles, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var projections = ProjectionsOf(fight, from, until);
        var expected = show.Expected(roles);
        var volleys = PullLog.Clusters(fight.Hits(show.Actions).Where(h => h.Time > from && h.Time <= until && h.HitSomeone).ToList(), h => h.Time, 0.3);
        if (volleys.Count == 0) return;
        var (details, right, seen) = shows[show.Name];
        seen++;
        var owners = projections.ToDictionary(p => p.Value, p => p.Key);
        var got = volleys.Select(v => v.Select(h => owners.GetValueOrDefault(h.Target)).ToHashSet()).ToList();
        if (got.Count == expected.Length && got.Zip(expected).All(pair => pair.First.SetEquals(pair.Second))) right++;
        details.Add($"{fight.Name}: " + string.Join("; then ", volleys.Select((v, i) =>
            $"at P {Spread.F(fight.P(v[0].Time))} on the projections of {string.Join(", ", got[i].Select(p => p == 0 ? "no player's" : $"{pull.Who(p)} ({RoleOf(roles, p)})"))}")));
        shows[show.Name] = (details, right, seen);
    }

    // The futures between the projections: House Arrest's between the shorts', Restraining Order's between the longs', each
    // from the dark one.
    private void ProjectionTethers(TeaP4Fight fight, Roles roles, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var projections = ProjectionsOf(fight, from, until);
        var drawn = pull.Tethers.Where(t => t.Time > from && t.Time <= until && t.Id is P4TetherId.HouseArrest or P4TetherId.RestrainingOrder
                                            && fight.IsProjection(t.Source)).ToList();
        if (drawn.Count == 0) return;
        tetherPulls++;
        var want = new HashSet<(uint, uint, uint)>
        {
            (projections.GetValueOrDefault(roles.DarkShort), projections.GetValueOrDefault(roles.LightShort), P4TetherId.HouseArrest),
            (projections.GetValueOrDefault(roles.DarkLong), projections.GetValueOrDefault(roles.LightLong), P4TetherId.RestrainingOrder),
        };
        if (drawn.Select(t => (t.Source, t.Target, t.Id)).ToHashSet().SetEquals(want)) tethersRight++;
        var owners = projections.ToDictionary(p => p.Value, p => p.Key);
        foreach (var tether in drawn)
            projectionTethers.Add($"{fight.Name} at P {Spread.F(fight.P(tether.Time))}: {tether.Id} from {RoleOf(roles, owners.GetValueOrDefault(tether.Source))}'s projection "
                                  + $"to {RoleOf(roles, owners.GetValueOrDefault(tether.Target))}'s");
    }

    // House Arrest and Restraining Order at the Ordain: each on a light and a dark follower, tethered from the light one,
    // and off the living as the Plaints are judged.
    private void Futures(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var gains = fight.Gains(TeaPlaintIds.HouseArrest, TeaPlaintIds.RestrainingOrder).Where(s => s.Time > from && s.Time <= until).ToList();
        if (gains.Count == 0) return;
        futurePulls++;
        var ordain = fight.Gains(TeaP4LogIds.Ordained).Where(s => s.Time > from && s.Time <= until).ToList();
        var light = ordain.Where(s => s.Status == P4StatusId.ContactProhibitionOrdained).Select(s => s.Target).ToHashSet();
        var dark = ordain.Where(s => s.Status == P4StatusId.EscapeProhibitionOrdained).Select(s => s.Target).ToHashSet();
        var right = true;
        foreach (var (status, tetherId) in new[] { (TeaPlaintIds.HouseArrest, TeaPlaintIds.HouseArrestTether), (TeaPlaintIds.RestrainingOrder, TeaPlaintIds.RestrainingOrderTether) })
        {
            var holders = gains.Where(s => s.Status == status).Select(s => s.Target).Distinct().ToList();
            var lightOne = holders.Where(light.Contains).ToList();
            var darkOne = holders.Where(dark.Contains).ToList();
            var tether = pull.Tethers.Where(t => t.Id == tetherId && t.Time > from && t.Time <= until && ActorIds.IsPlayer(t.Source)).Cast<ActTether?>().FirstOrDefault();
            var ok = holders.Count == 2 && lightOne.Count == 1 && darkOne.Count == 1 && tether is { } t && t.Source == lightOne[0] && t.Target == darkOne[0];
            right &= ok;
            futures.Add($"{fight.Name}: {pull.StatusName(status)} on {string.Join(" and ", holders.Select(h => $"{pull.Who(h)} ({(light.Contains(h) ? "light" : dark.Contains(h) ? "dark" : "no colour")})"))}"
                        + (holders.Count == 0 ? ", none, " : $" at P {Spread.F(fight.P(gains.First(s => s.Status == status).Time))}, ")
                        + (tether is { } drawn ? $"tethered from {pull.Who(drawn.Source)} to {pull.Who(drawn.Target)}" : "no tether"));
        }
        if (right) futuresRight++;
    }

    // Surety and Solidarity: each pair judged by where its members stand, a fallen one where its body lies at the judgment; Solidarity's statuses;
    // a Shared Sentence of three or more; and when a Plaint's death shows.
    private void Plaints(TeaP4Fight fight, Roles roles, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var plaints = fight.Hits(TeaPlaintIds.Surety, TeaPlaintIds.Solidarity).Where(h => h.Time > from && h.Time <= until).ToList();
        if (plaints.Count == 0) return;
        var at = plaints.Min(h => h.Time);
        var volley = plaints.Where(h => PullLog.Seconds(at, h.Time) < 0.3).ToList();

        foreach (var (kind, first, second) in new[] { ("House Arrest", roles.LightShort, roles.DarkShort), ("Restraining Order", roles.LightLong, roles.DarkLong) })
        {
            var (firstAlive, secondAlive) = (pull.IsAlive(first, at), pull.IsAlive(second, at));
            if (!firstAlive && !secondAlive) continue;
            var (survivor, partner) = firstAlive ? (first, second) : (second, first);
            var partnerSpot = secondAlive && firstAlive ? fight.Fresh(partner, at)
                : pull.Deaths.Where(d => d.Player == partner && d.Died <= at).Select(_ => pull.Positions.At(partner, at)?.Position).LastOrDefault();
            var survivorSpot = volley.Where(h => h.Target == survivor && h.TargetPosition is not null).Select(h => h.TargetPosition).FirstOrDefault() ?? fight.Fresh(survivor, at);
            if (partnerSpot is not { } p || survivorSpot is not { } s) continue;
            var apart = Vector2.Distance(p, s);
            var simKills = kind == "House Arrest" ? apart > TeaPlaintRules.HouseArrestHoldsWithin : apart < TeaPlaintRules.RestrainingOrderHoldsBeyond;
            var surety = volley.Where(h => h.Action == TeaPlaintIds.Surety && h.Target == survivor).Cast<ActHit?>().FirstOrDefault();
            var died = surety is { } hit && pull.Outcome(hit) == HitOutcome.Killed;
            judgedSeen++;
            if (died == simKills) judgedRight++;
            judged.Add($"{fight.Name}: {kind}, {pull.Who(survivor)} {Spread.F(apart)} y from {pull.Who(partner)}"
                       + (firstAlive && secondAlive ? "" : ", where it lay at the judgment") + $": {(died ? "Surety killed it" : "it lived")}; the sim {(simKills ? "kills" : "spares")} it"
                       + (volley.Any(h => h.Action == TeaPlaintIds.Solidarity && h.Target == survivor) ? ", taken by Solidarity too" : ""));
        }

        foreach (var hit in volley.Where(h => h.Action == TeaPlaintIds.Surety && pull.Outcome(h) == HitOutcome.Killed))
            if (pull.Deaths.Where(d => d.Player == hit.Target && d.Died >= hit.Time).Select(d => (DateTimeOffset?)d.Died).FirstOrDefault() is { } died)
            {
                deathDelays.Add(PullLog.Seconds(hit.Time, died));
                deathsShow.Add($"{fight.Name}: {pull.Who(hit.Target)} at 0 HP {Spread.F(PullLog.Seconds(hit.Time, died))} s after Surety");
            }

        var stack = volley.Where(h => h.Action == TeaPlaintIds.Solidarity && h.HitSomeone).ToList();
        if (stack.Count > 0)
        {
            var judgedToo = volley.Where(h => h.Action == TeaPlaintIds.Surety).Select(h => h.Target).ToHashSet();
            var clean = stack.Where(h => !judgedToo.Contains(h.Target)).ToList();
            stacksSeen++;
            if (stack.Count >= TeaPlaintRules.SharedSentenceNeeds && clean.Count > 0 && clean.All(h => pull.Outcome(h) != HitOutcome.Killed)) stacksHeld++;
            stacks.Add($"{fight.Name}: Solidarity on {stack.Count}: " + string.Join(", ", stack.Select(h => $"{pull.Who(h.Target)} {pull.Describe(h)}"
                                                                                                     + (judgedToo.Contains(h.Target) ? " (judged by its pair's Surety too: left out)" : ""))));
            // Not past 0.8 s: the J Jumps land about a second after and leave a Physical Vulnerability Up of their own.
            foreach (var hit in stack)
                foreach (var gain in pull.Statuses.Where(s => s.Gained && s.Target == hit.Target && PullLog.Seconds(hit.Time, s.Time) is >= -0.1 and <= 0.8
                                                               && s.Status is TeaPlaintIds.MagicVulnerabilityUp or TeaPlaintIds.PhysicalVulnerabilityUp))
                {
                    (gain.Status == TeaPlaintIds.MagicVulnerabilityUp ? magic : physical).Add(gain.Duration);
                    solidarity.Add($"{fight.Name}: {gain.Status} on {pull.Who(gain.Target)} for {Spread.F(gain.Duration)} s");
                }
        }
    }

    // Each jumper's pick, two landings, the splash and a single landing, and the landings' vulnerability. A player hit while
    // it carried Physical Vulnerability Up from before is listed and left out of the kill rules: the sim plays no damage. A
    // player landed on once that also stood within another landing's 10 y, as the server placed the two, is a splash, as the
    // sim judges it.
    private void JJumps(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var hits = fight.Hits(P4ActionId.JJump).Where(h => h.Time > from && h.Time <= until && fight.IsClone(h.Source)).ToList();
        if (hits.Count == 0) return;
        var at = hits.Min(h => h.Time);
        var landedOn = new Dictionary<uint, uint>();
        var landingSpots = new Dictionary<uint, Vector2>();
        foreach (var jump in hits.GroupBy(h => h.Source))
        {
            var ability = pull.AbilitiesAt.Where(a => a.Source == jump.Key && a.Action == P4ActionId.JJump && Math.Abs(PullLog.Seconds(a.Time, at)) < 0.3)
                .Cast<ActAbilityAt?>().FirstOrDefault();
            var placed = jump.Where(h => h.HitSomeone && h.TargetPosition is not null).ToList();
            ActHit? target = ability is { } a && placed.Count > 0 ? placed.MinBy(h => Vector2.Distance(h.TargetPosition!.Value, a.Position))
                : jump.Where(h => h.HitSomeone && h.TargetIndex == 0).Cast<ActHit?>().FirstOrDefault();
            if (target is not { } t) continue;
            landedOn[jump.Key] = t.Target;
            if (ability is { } landing) landingSpots[jump.Key] = landing.Position;
            if (pull.Where(jump.Key, at.AddSeconds(-0.2)) is not { } clone) continue;
            var living = pull.Living(at).Select(p => (Player: p, Spot: fight.Fresh(p, at))).Where(p => p.Spot is not null).ToList();
            if (living.Count == 0) continue;
            var farthest = living.MaxBy(p => Vector2.Distance(p.Spot!.Value, clone));
            var picked = living.FirstOrDefault(p => p.Player == t.Target);
            if (picked.Spot is null) continue;
            picksSeen++;
            var short_ = Vector2.Distance(farthest.Spot!.Value, clone) - Vector2.Distance(picked.Spot.Value, clone);
            if (short_ <= DrawnWithin) picksRight++;
            picks.Add($"{fight.Name}: the clone on {Spread.F(TeaPull.Bearing(clone), "0.0")} landed on {pull.Who(t.Target)}, "
                      + $"{Spread.F(Vector2.Distance(picked.Spot.Value, clone))} y from it; the farthest living, {pull.Who(farthest.Player)}, "
                      + $"{Spread.F(Vector2.Distance(farthest.Spot!.Value, clone))} y");
        }

        foreach (var (clone, spot) in landingSpots) ReadOf(fight, landedOn[clone], spot, at);

        bool Vulnerable(uint player) => pull.Statuses.Any(s => s.Gained && s.Target == player && s.Status == TeaPlaintIds.PhysicalVulnerabilityUp
                                                             && s.Time < at && PullLog.Seconds(s.Time, at) < s.Duration
                                                             && !pull.Statuses.Any(l => !l.Gained && l.Target == player && l.Status == s.Status && l.Time > s.Time && l.Time < at));
        bool Died(uint player) => hits.Any(h => h.Target == player && pull.Outcome(h) == HitOutcome.Killed);

        foreach (var player in hits.Where(h => h.HitSomeone).Select(h => h.Target).Distinct())
        {
            var onIt = landedOn.Where(l => l.Value == player).Select(l => l.Key).ToList();
            var landings = onIt.Count;
            var inAnothers = landings == 1 && landingSpots.TryGetValue(onIt[0], out var own)
                             && landingSpots.Any(l => l.Key != onIt[0] && landedOn.GetValueOrDefault(l.Key) != player && Vector2.Distance(l.Value, own) <= P4Geometry.JJumpReach);
            var vulnerable = Vulnerable(player);
            var died = Died(player);
            var line = $"{fight.Name}: {pull.Who(player)}, {landings} landing(s) on it" + (inAnothers ? " and within another's 10 y" : "") + $", {(died ? "died" : "lived")}"
                       + (vulnerable ? ", carrying Physical Vulnerability Up from before: left out" : "");
            if (landings >= 2)
            {
                doublesSeen++;
                if (died) doublesKilled++;
                doubles.Add(line);
            }
            else if (landings == 1 && !inAnothers)
            {
                singles.Add(line);
                if (vulnerable)
                {
                    singlesLeftOut++;
                    if (died) singlesVulnerableDied++;
                }
                else
                {
                    singlesClean++;
                    if (!died) singlesLived++;
                }
            }
            else
            {
                splashes.Add(line);
                if (vulnerable) splashesLeftOut++;
                else
                {
                    splashesClean++;
                    if (died) splashesDied++;
                }
            }
        }

        foreach (var hit in hits.Where(h => h.HitSomeone && pull.Outcome(h) == HitOutcome.Killed).GroupBy(h => h.Target).Select(g => g.MinBy(h => h.Time)!))
            if (pull.Deaths.Where(d => d.Player == hit.Target && d.Died >= hit.Time).Select(d => (DateTimeOffset?)d.Died).FirstOrDefault() is { } died)
            {
                jumpDeathDelays.Add(PullLog.Seconds(hit.Time, died));
                jumpDeathsShow.Add($"{fight.Name}: {pull.Who(hit.Target)} at 0 HP {Spread.F(PullLog.Seconds(hit.Time, died))} s after the J Jump");
            }

        var struck = hits.Where(h => h.HitSomeone).Select(h => h.Target).ToHashSet();
        foreach (var gain in pull.Statuses.Where(s => s.Gained && struck.Contains(s.Target) && s.Status == TeaPlaintIds.PhysicalVulnerabilityUp
                                                      && PullLog.Seconds(at, s.Time) is >= -0.05 and <= 1))
        {
            jumpSeconds.Add(gain.Duration);
            jumpVulnerability.Add($"{fight.Name}: on {pull.Who(gain.Target)} for {Spread.F(gain.Duration)} s");
        }
    }

    // The stretch of its drawn track around the J Jumps in which a landed-on player stood within ReadWithin of its landing,
    // as seconds before the jumps: the read came between its two ends, give or take the drawn track's lag.
    private void ReadOf(TeaP4Fight fight, uint player, Vector2 landing, DateTimeOffset at)
    {
        var pull = fight.Pull;
        var samples = pull.Positions.Samples(player, at.AddSeconds(-3), at.AddSeconds(0.5));
        if (samples.Count == 0) return;
        var nearest = samples.Select((s, i) => (Index: i, Apart: Vector2.Distance(s.Position, landing))).MinBy(s => s.Apart);
        if (nearest.Apart > ReadWithin)
        {
            reads.Add($"{fight.Name}: {pull.Who(player)} drawn no nearer its landing than {Spread.F(nearest.Apart)} y");
            return;
        }
        var (first, last) = (nearest.Index, nearest.Index);
        while (first > 0 && Vector2.Distance(samples[first - 1].Position, landing) <= ReadWithin) first--;
        while (last < samples.Count - 1 && Vector2.Distance(samples[last + 1].Position, landing) <= ReadWithin) last++;
        var (latest, earliest) = (PullLog.Seconds(samples[last].Time, at), PullLog.Seconds(samples[first].Time, at));
        readWindows.Add((latest, first == 0 ? double.PositiveInfinity : earliest));
        reads.Add($"{fight.Name}: {pull.Who(player)} drawn on its landing from {(first == 0 ? "3 s or more" : Spread.F(earliest) + " s")} before the J Jumps "
                  + (latest < 0 ? $"to {Spread.F(-latest)} s after them" : $"to {Spread.F(latest)} s before them"));
    }

    // Radiant Sacrament's safe circle: how far from its clone each living player stood, and whether the donut took it in.
    private void Radiant(TeaP4Fight fight, DateTimeOffset from, DateTimeOffset until)
    {
        var pull = fight.Pull;
        var hits = fight.Hits(P4ActionId.RadiantSacrament).Where(h => h.Time > from && h.Time <= until && fight.IsClone(h.Source)).ToList();
        if (hits.Count == 0) return;
        var at = hits.Min(h => h.Time);
        if (pull.Where(hits[0].Source, at) is not { } clone) return;
        var taken = hits.Where(h => h.HitSomeone).Select(h => h.Target).ToHashSet();
        foreach (var player in pull.Living(at))
        {
            if (fight.Fresh(player, at) is not { } spot) continue;
            var apart = Vector2.Distance(spot, clone);
            (taken.Contains(player) ? radiantHit : radiantMissed).Add(apart);
            radiantReach.Add($"{fight.Name}: {pull.Who(player)} {Spread.F(apart)} y from the clone, {(taken.Contains(player) ? "hit" : "not hit")}");
        }
    }

    private static string RoleOf(Roles roles, uint player)
        => player == roles.LightBeacon ? "the light beacon" : player == roles.DarkBeacon ? "the dark beacon" : player == roles.LightLong ? "the light long"
            : player == roles.DarkLong ? "the dark long" : player == roles.LightShort ? "the light short" : player == roles.DarkShort ? "the dark short"
            : player == roles.LightSharedSentence ? "the light Shared Sentence" : player == roles.DarkNothing ? "the dark nothing" : "no role";

    public IEnumerable<LogFinding> Findings()
    {
        var radius = new Spread(cloneRadii);
        var bearingOff = new Spread(cloneBearingsOff);
        yield return new LogFinding(Section, "Beta's clones: placed on alpha's spots as they warp in, and again for the second",
            SimSource.LineOnce(TeaP4Source.Projections, "foreach (var (bearing, clone) in clones) clone.SetPosition(Config(bearing).Placement);"),
            $"{P4Geometry.CloneRadius} y out on {string.Join(", ", P4Geometry.AlphaCloneBearings)}",
            radius.Count == 0 ? "no clone placed" : $"{radius.Describe(" y")} out, {Spread.F(bearingOff.Max, "0.0")} degrees off the nearest bearing at most",
            radius.Count == 0 ? Verdict.NotInTheseLogs : bearingOff.Max > 2 ? Verdict.Differs : LogFinding.Compare(radius, P4Geometry.CloneRadius, 0.2))
        {
            Details = clones,
        };

        yield return new LogFinding(Section, "The clones that leap: every one but the north one, which shows Optical Sight",
            SimSource.LineOnce(TeaP4Source.Projections, "=> P4Geometry.AlphaCloneBearings.Where(bearing => bearing != northClone).ToList();"),
            "three leap; the fourth shows Optical Sight",
            jumperPulls == 0 ? "no shown J Jump" : $"so in {jumpersRight} of {jumperPulls} pulls",
            jumperPulls == 0 ? Verdict.NotInTheseLogs : jumpersRight == jumperPulls ? Verdict.Matches : Verdict.Differs)
        {
            Details = jumpers,
        };

        var landing = new Spread(landingsOff);
        yield return new LogFinding(Section, "The shown J Jumps land straight across the middle", TeaP4Source.Constant("public const float ShownJJumpLandsOut ="),
            $"{P4Geometry.ShownJJumpLandsOut} y out, opposite the clone", landing.Count == 0 ? "no shown landing" : $"{landing.Describe(" y")} from there",
            LogFinding.Compare(landing, 0, 0.3))
        {
            Details = landings,
        };

        var stoodThere = new Spread(stoodOff);
        yield return new LogFinding(Section, "The jumpers stand on their shown landings until they warp out",
            SimSource.LineOnce(TeaP4Source.Projections, "clone.SetPosition(new Placement(landing, clone.Rotation));"),
            "on the landing", stoodThere.Count == 0 ? "no jumper seen warping out" : $"{stoodThere.Describe(" y")} from it", LogFinding.Compare(stoodThere, 0, 0.3))
        {
            Details = stood,
        };

        yield return new LogFinding(Section, "Radiant Sacrament shown from a jumper's shown landing",
            SimSource.LineOnce(TeaP4Source.Projections, "=> CastOn(at, jumper, Actions.ShownRadiantSacrament"),
            "a jumper, where it landed", radiantSeen == 0 ? "not shown" : $"so {radiantRight} of {radiantSeen} times",
            radiantSeen == 0 ? Verdict.NotInTheseLogs : radiantRight == radiantSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = radiant,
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

        foreach (var show in Shows)
        {
            var (details, right, seen) = shows[show.Name];
            yield return new LogFinding(Section, show.Name, show.Anchor, show.Sim,
                seen == 0 ? "not shown on a projection whose role the Ordain revealed" : $"so in {right} of {seen} pulls",
                seen == 0 ? Verdict.NotInTheseLogs : right == seen ? Verdict.Matches : Verdict.Differs)
            {
                Details = details,
            };
        }

        yield return new LogFinding(Section, "The tethers between projections: House Arrest's between the shorts', Restraining Order's between the longs', from the dark one",
            SimSource.LineOnce(TeaP4Source.Projections, "Future(roles, TeaP4BetaRole.DarkShort, TeaP4BetaRole.LightShort, P4TetherId.HouseArrest);"),
            $"{P4TetherId.HouseArrest} and {P4TetherId.RestrainingOrder}, each from the dark member's projection",
            tetherPulls == 0 ? "no such tether between projections" : $"so in {tethersRight} of {tetherPulls} pulls",
            tetherPulls == 0 ? Verdict.NotInTheseLogs : tethersRight == tetherPulls ? Verdict.Matches : Verdict.Differs)
        {
            Details = projectionTethers,
        };

        yield return new LogFinding(Section, "House Arrest and Restraining Order on the players: each on a light and a dark follower, tethered from the light one",
            SimSource.LineOnce(TeaP4Source.Mechanics, "world.Tether(first, second, tetherId)"),
            "at the Ordain, on the two pairs", futurePulls == 0 ? "not seen" : $"so in {futuresRight} of {futurePulls} pulls",
            futurePulls == 0 ? Verdict.NotInTheseLogs : futuresRight == futurePulls ? Verdict.Matches : Verdict.Differs)
        {
            Details = futures,
        };

        yield return new LogFinding(Section, "A pair's Plaint judged by its members' distance, a fallen member where it fell",
            SimSource.LineOnce(TeaP4Source.Plaints, "that a pair member dead before the judgment is judged where it fell"),
            $"House Arrest kills past {TeaPlaintRules.HouseArrestHoldsWithin} y, Restraining Order under {TeaPlaintRules.RestrainingOrderHoldsBeyond} y",
            judgedSeen == 0 ? "no pair judged" : $"{judgedRight} of {judgedSeen} as the sim judges",
            judgedSeen == 0 ? Verdict.NotInTheseLogs : judgedRight == judgedSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = judged,
        };

        yield return new LogFinding(Section, "Beta's Shared Sentence of three or more kills nobody", SimSource.LineOnce(TeaP4Source.Plaints, "public const string SharedSentenceTooFew ="),
            $"fewer than {TeaPlaintRules.SharedSentenceNeeds} in it kill those in it, else nobody",
            stacksSeen == 0 ? "no Solidarity" : $"held, killing nobody it alone judged, in {stacksHeld} of {stacksSeen}",
            stacksSeen == 0 ? Verdict.NotInTheseLogs : stacksHeld == stacksSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = stacks,
        };

        var magicUp = new Spread(magic);
        yield return new LogFinding(Section, "Beta's Solidarity: its Magic Vulnerability Up", SimSource.LineOnce(TeaP4Source.Plaints, "public const float SeverityMagicVulnerability ="),
            $"{TeaPlaintRules.SeverityMagicVulnerability} s", magicUp.Describe(" s"), LogFinding.Compare(magicUp, TeaPlaintRules.SeverityMagicVulnerability, 0.05))
        {
            Details = solidarity,
        };

        var physicalUp = new Spread(physical);
        yield return new LogFinding(Section, "Beta's Solidarity: its Physical Vulnerability Up", SimSource.LineOnce(TeaP4Source.Plaints, "public const float SeverityPhysicalVulnerability ="),
            $"{TeaPlaintRules.SeverityPhysicalVulnerability} s", physicalUp.Describe(" s"), LogFinding.Compare(physicalUp, TeaPlaintRules.SeverityPhysicalVulnerability, 0.05));

        var delays = new Spread(deathDelays);
        yield return new LogFinding(Section, "Beta's Surety: its death shows after the hit", SimSource.LineOnce(TeaP4Source.Plaints, "public const float DeathShowsAfter ="),
            $"{TeaPlaintRules.DeathShowsAfter} s", delays.Count == 0 ? "no death of Surety" : $"{delays.Describe(" s")} to the first 0 HP line",
            LogFinding.Compare(delays, TeaPlaintRules.DeathShowsAfter, 0.1))
        {
            Details = deathsShow,
        };

        yield return new LogFinding(Section, "Each J Jump leaps onto the living player farthest from its clone",
            SimSource.LineOnce(TeaP4Source.Projections, "fight.World.Party.Find.Farest(clone.Position)"),
            "the farthest living player as it leaps", picksSeen == 0 ? "no J Jump" : $"{picksRight} of {picksSeen} within a yalm of the farthest, as drawn",
            picksSeen == 0 ? Verdict.NotInTheseLogs : picksRight == picksSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = picks,
        };

        yield return new LogFinding(Section, "Two J Jumps on one player kill it", SimSource.LineOnce(TeaP4Source.Projections, "public const string TwoJJumpsOnOne ="),
            "dies", doublesSeen == 0 ? "no double landing" : $"{doublesKilled} of {doublesSeen} died",
            doublesSeen == 0 ? Verdict.NotInTheseLogs : doublesKilled == doublesSeen ? Verdict.Matches : Verdict.Differs)
        {
            Details = doubles,
        };

        yield return new LogFinding(Section, "Anyone else within a J Jump's 10 y dies", SimSource.LineOnce(TeaP4Source.Projections, "public const string CaughtInAJJump ="),
            "dies", splashesClean + splashesLeftOut == 0 ? "nobody else hit" : $"{splashesDied} of {splashesClean} died; {splashesLeftOut} carrying Physical Vulnerability Up left out",
            splashesClean > 0 ? splashesDied == splashesClean ? Verdict.Matches : Verdict.Differs : splashesLeftOut > 0 ? Verdict.Inconclusive : Verdict.NotInTheseLogs)
        {
            Details = splashes,
        };

        yield return new LogFinding(Section, "The player a single J Jump lands on lives", SimSource.LineOnce(TeaP4Source.Projections, ": member.HasStatus(TeaPlaintIds.PhysicalVulnerabilityUp) ? JJumpOnAVulnerable : null;"),
            "not hurt", singlesClean + singlesLeftOut == 0 ? "no single landing" : $"{singlesLived} of {singlesClean} lived; {singlesLeftOut} carrying Physical Vulnerability Up left out",
            singlesClean > 0 ? singlesLived == singlesClean ? Verdict.Matches : Verdict.Differs : singlesLeftOut > 0 ? Verdict.Inconclusive : Verdict.NotInTheseLogs)
        {
            Details = singles,
        };

        yield return new LogFinding(Section, "The player a single J Jump lands on dies if it already carries Physical Vulnerability Up",
            SimSource.LineOnce(TeaP4Source.Projections, "public const string JJumpOnAVulnerable ="),
            "dies", singlesLeftOut == 0 ? "no single landing on a carrier" : $"{singlesVulnerableDied} of {singlesLeftOut} died",
            singlesLeftOut == 0 ? Verdict.NotInTheseLogs : singlesVulnerableDied == singlesLeftOut ? Verdict.Matches : Verdict.Differs)
        {
            Details = singles,
        };

        var readLatest = readWindows.Count == 0 ? double.NaN : readWindows.Max(w => w.Latest);
        var readEarliest = readWindows.Count == 0 ? double.NaN : readWindows.Min(w => w.Earliest);
        var readBefore = (double)P4Duration.JJumpTargetReadBefore;
        yield return new LogFinding(Section, "Each J Jump reads its player as it goes out", TeaP4Source.Constant("public const float JJumpTargetReadBefore ="),
            $"{readBefore} s before", readWindows.Count == 0 ? "no landed-on player drawn near its landing"
                : $"between {Spread.F(Math.Max(0, readLatest - ReadLag))} and {(double.IsPositiveInfinity(readEarliest) ? "3 or more" : Spread.F(readEarliest + ReadLag))} s before, "
                  + $"the drawn tracks' {ReadLag} s lag counted (n={readWindows.Count})",
            readWindows.Count == 0 ? Verdict.NotInTheseLogs
                : readLatest > readEarliest + 2 * ReadLag || readLatest > readBefore + ReadLag || readEarliest < readBefore - ReadLag ? Verdict.Differs
                : readEarliest - readLatest <= 0.5 ? Verdict.Matches
                : Verdict.Inconclusive)
        {
            Details = reads,
        };

        var jumpDelays = new Spread(jumpDeathDelays);
        yield return new LogFinding(Section, "A J Jump's death shows after the hit", TeaP4Source.Constant("public const float JJumpDeathShowsAfter ="),
            $"{P4Duration.JJumpDeathShowsAfter} s", jumpDelays.Count == 0 ? "no death of a J Jump" : $"{jumpDelays.Describe(" s")} to the first 0 HP line",
            LogFinding.Compare(jumpDelays, P4Duration.JJumpDeathShowsAfter, 0.1))
        {
            Details = jumpDeathsShow,
        };

        var hitFrom = new Spread(radiantHit);
        var missedTo = new Spread(radiantMissed);
        var safe = P4Geometry.RadiantSacramentSafeWithin;
        yield return new LogFinding(Section, "Radiant Sacrament spares whoever stands within its safe circle round the clone",
            TeaP4Source.Constant("public const float RadiantSacramentSafeWithin ="),
            $"{safe} y", hitFrom.Count + missedTo.Count == 0 ? "no Radiant Sacrament"
                : $"not hit up to {(missedTo.Count == 0 ? "none" : Spread.F(missedTo.Max) + " y")} (n={missedTo.Count}), hit from {(hitFrom.Count == 0 ? "none" : Spread.F(hitFrom.Min) + " y")} (n={hitFrom.Count})",
            hitFrom.Count + missedTo.Count == 0 ? Verdict.NotInTheseLogs
                : (missedTo.Count > 0 && missedTo.Max > safe + DrawnWithin) || (hitFrom.Count > 0 && hitFrom.Min < safe - DrawnWithin) ? Verdict.Differs
                : missedTo.Count > 0 && hitFrom.Count > 0 && missedTo.Max >= safe - 2 * DrawnWithin && hitFrom.Min <= safe + 2 * DrawnWithin ? Verdict.Matches
                : Verdict.Inconclusive)
        {
            Details = radiantReach,
        };

        var jumpUp = new Spread(jumpSeconds);
        yield return new LogFinding(Section, "A J Jump's Physical Vulnerability Up", TeaP4Source.Constant("public const float JJumpVulnerability ="),
            $"{P4Duration.JJumpVulnerability} s", jumpUp.Describe(" s"), LogFinding.Compare(jumpUp, P4Duration.JJumpVulnerability, 0.05))
        {
            Details = jumpVulnerability,
        };
    }
}
