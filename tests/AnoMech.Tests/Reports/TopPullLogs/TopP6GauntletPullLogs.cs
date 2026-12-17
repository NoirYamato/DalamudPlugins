using System.Numerics;
using AnoMech.Scenarios.Top.P6Gauntlet;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP6Constants;

namespace AnoMech.Tests;

// P6, the Gauntlet: its boss casts timed from Alpha Omega's Cosmo Memory cast, and each mechanic's own steps from its cast.
internal sealed class TopP6GauntletPullLogs : ITopPullLogMeasures
{
    private const string Section = "P6 Gauntlet";
    private const string Constants = "AnoMech/Scenarios/Top/TopP6Constants.cs";
    private const string Mechanics = "AnoMech/Scenarios/Top/TopP6Mechanics.cs";
    private const string Scenario = "AnoMech/Scenarios/Top/P6Gauntlet/TopP6GauntletScenario.cs";

    // A step's casts or hits closer than this are one.
    private const double Together = 0.5;

    // How far an add may stand from the sim's spot, in yalms and degrees round the centre, and still match it.
    private const double AddSlack = 0.5, BearingSlack = 5;

    // An explosion this close to an exaflare's lane is on it, unless it is this close to the centre, where every lane crosses.
    private const double OnALane = 2, AtTheCentre = 2;

    private static readonly Lazy<DataminingGameData> Data = new(() => new DataminingGameData(new FakeRsvFunctions()));

    // One of Alpha Omega's casts on the Gauntlet's timeline: its occurrence in the phase, its part, and the line that says
    // how far into the part it starts.
    private sealed record Step(string Name, uint Action, int Occurrence, TopP6GauntletPart Part, Func<(string Where, float? Seconds)> Sim);

    private static readonly Step[] Timeline =
    [
        new("Cosmo Arrow 1", ActionId.CosmoArrow, 1, TopP6GauntletPart.CosmoMemory,
            () => SimSource.PartTime(Scenario, "state.Arrow1InFirst, start + ")),
        new("Cosmo Dive 1", ActionId.CosmoDive, 1, TopP6GauntletPart.CosmoMemory, () => SimSource.PartTime(Scenario, "alphaOmega.CosmoDive(start + ")),
        new("Unlimited Wave Cannon 1", ActionId.UnlimitedWaveCannon, 1, TopP6GauntletPart.Exaflares1,
            () => SimSource.Assigned(Scenario, "private const float UnlimitedWaveCannonAt =")),
        new("Wave Cannon 1", ActionId.WaveCannon_7BA9, 1, TopP6GauntletPart.Exaflares1, () => SimSource.PartTime(Scenario, "alphaOmega.WaveCannon(start + ")),
        new("Cosmo Arrow 2", ActionId.CosmoArrow, 2, TopP6GauntletPart.CosmoArrow2,
            () => SimSource.PartTime(Scenario, "state.Arrow2InFirst, start + ")),
        new("Wave Cannon 2", ActionId.WaveCannon_7BA9, 2, TopP6GauntletPart.CosmoArrow2,
            () => SimSource.PartTime(Scenario, "alphaOmega.WaveCannon(start + ", 2)),
        new("Unlimited Wave Cannon 2", ActionId.UnlimitedWaveCannon, 2, TopP6GauntletPart.Exaflares2,
            () => SimSource.Assigned(Scenario, "private const float UnlimitedWaveCannonAt =")),
        new("Cosmo Dive 2", ActionId.CosmoDive, 2, TopP6GauntletPart.Exaflares2, () => SimSource.PartTime(Scenario, "alphaOmega.CosmoDive(start + ", 2)),
        new("Cosmo Meteor", P6ActionId.CosmoMeteor, 1, TopP6GauntletPart.CosmoMeteor,
            () => SimSource.FightTime(Scenario, "CosmoMeteorWithItsLines(parts.Start(CosmoMeteor) + ")),
        new("Magic Number 1", P6ActionId.MagicNumber, 1, TopP6GauntletPart.MagicNumber, () => SimSource.PartTime(Scenario, "alphaOmega.MagicNumber(start + ")),
        new("Magic Number 2", P6ActionId.MagicNumber, 2, TopP6GauntletPart.MagicNumber, () => SimSource.PartTime(Scenario, "var magicNumber2At = start + ")),
        new("Run: ****mi*", P6ActionId.RunMi, 1, TopP6GauntletPart.MagicNumber, () => SimSource.PartTime(Scenario, "var runMiAt = start + ")),
    ];

    private readonly Dictionary<string, List<double>> times = [];
    private readonly List<double> exaflareFirstSteps = [], exaflareSteps = [], exaflareAdvances = [], exaflareStarts = [], puddleBlasts = [], diveHits = [], magicNumberHits = [], markAfterHit = [], markLasts = [];
    private readonly List<(double At, int Killed)> runMiBarHits = [];
    private readonly List<double> spreadVulnerability = [], spreadVulnerabilityAfterHit = [], markerToFlare = [], tankLimitBreak3Lasts = [];
    private readonly List<double> meteorDistances = [], cometDistances = [], meteorOffBearing = [], cometOffBearing = [];
    private readonly List<(int Meteors, int Comets)> addCounts = [];
    private readonly List<string> exaflareDetails = [], diveDetails = [], flareDetails = [], stackDetails = [], addDetails = [], runMiDetails = [];
    private int divesJudged, bustersOnTheClosestAtTheHit, bustersOnTheClosestAtTheBarEnd;

    // Each player a Cosmo Meteor's flares hit: how far the nearest flare's target stood, and whether a flare killed them.
    private readonly List<(double Nearest, bool Died)> flareTakers = [];

    // Each Cosmo Meteor stack: how many it hit, and how many of those not under an invulnerability it killed and how many lived.
    private readonly List<(int Hit, int Killed, int Survived)> stacks = [];

    public void Observe(TopPull pull)
    {
        if (pull.FirstCast(ActionId.CosmoMemory) is not { } memory) return;
        List<ActCast> CastsOf(uint action) => TopPull.Clusters(pull.Casts.Where(c => c.Action == action && c.Time >= memory.Time), c => c.Time, 1)
                                                     .Select(c => c[0]).ToList();

        foreach (var step in Timeline)
            if (CastsOf(step.Action).Skip(step.Occurrence - 1).Cast<ActCast?>().FirstOrDefault() is { } cast)
                Time(step.Name, TopPull.Seconds(memory.Time, cast.Time));

        foreach (var cast in CastsOf(ActionId.CosmoArrow)) ObserveCosmoArrow(pull, cast);
        foreach (var cast in CastsOf(ActionId.CosmoDive)) ObserveCosmoDive(pull, cast);
        foreach (var cast in CastsOf(ActionId.UnlimitedWaveCannon)) ObserveUnlimitedWaveCannon(pull, cast);
        foreach (var cast in CastsOf(ActionId.WaveCannon_7BA9)) ObserveWaveCannon(pull, cast);
        foreach (var cast in CastsOf(P6ActionId.CosmoMeteor)) ObserveCosmoMeteor(pull, cast);
        foreach (var cast in CastsOf(P6ActionId.MagicNumber)) ObserveMagicNumber(pull, cast);
        foreach (var cast in CastsOf(P6ActionId.RunMi)) ObserveRunMi(pull, cast);

        tankLimitBreak3Lasts.AddRange(pull.Statuses.Where(s => s.Gained && s.Time >= memory.Time && P6StatusId.TankLimitBreak3.Contains((ushort)s.Status)
                                                               && pull.Jobs.ContainsKey(s.Target))
                                                   .Select(s => (double)s.Duration));
    }

    private void Time(string key, double seconds)
    {
        if (!times.TryGetValue(key, out var list)) times[key] = list = [];
        list.Add(seconds);
    }

    private static List<List<T>> Within<T>(IEnumerable<T> items, Func<T, DateTimeOffset> time, ActCast cast, double from, double to)
        => TopPull.Clusters(items.Where(i => TopPull.Seconds(cast.Time, time(i)) is var s && s >= from && s < to), time, Together);

    // The 10 y lines' casts, both sets, then the 5 y lines rolling on, a set every 2 s: they have no cast, only their hits.
    private void ObserveCosmoArrow(TopPull pull, ActCast cast)
    {
        var sets = Within(pull.Casts.Where(c => c.Action == ActionId.CosmoArrowOmen), c => c.Time, cast, -0.5, 6);
        if (sets.Count > 0) Time("Cosmo Arrow's first set", TopPull.Seconds(cast.Time, sets[0][0].Time));
        if (sets.Count > 1) Time("Cosmo Arrow's second set", TopPull.Seconds(cast.Time, sets[1][0].Time));
        var rolls = Within(pull.Hits.Where(h => h.Action == ActionId.CosmoArrowDamage), h => h.Time, cast, 6, 32);
        if (rolls.Count > 0) Time("Cosmo Arrow's first rolling lines", TopPull.Seconds(cast.Time, rolls[0][0].Time));
        for (var i = 1; i < rolls.Count; i++) Time("Cosmo Arrow's rolling lines apart", TopPull.Seconds(rolls[i - 1][0].Time, rolls[i][0].Time));
    }

    // A buster on each of the two players closest to Alpha Omega and a stack on the farthest of the rest. Which two were
    // closest as the hits landed, and as the bar ended, against whom the busters hit.
    private void ObserveCosmoDive(TopPull pull, ActCast cast)
    {
        var busters = pull.Hits.Where(h => h.Action == ActionId.CosmoDive_7BA7 && h.HitSomeone && TopPull.Seconds(cast.Time, h.Time) is > 0 and < 12).ToList();
        var stack = pull.FirstHit(h => h.Action == ActionId.CosmoDive_7BA8 && TopPull.Seconds(cast.Time, h.Time) is > 0 and < 12);
        var first = busters.Select(b => (DateTimeOffset?)b.Time).Concat(new[] { stack?.Time }).Where(t => t is not null).Min();
        if (first is not { } hitAt) return;
        diveHits.Add(TopPull.Seconds(cast.Time, hitAt));
        if (busters.Count == 0) return;

        var barEnd = cast.Time.AddSeconds(cast.Seconds);
        HashSet<uint> TwoClosest(DateTimeOffset at)
        {
            var boss = pull.Positions.At(cast.Source, at)?.Position ?? TopPull.Centre;
            return pull.Players.Where(p => pull.IsAlive(p, at) && pull.Positions.At(p, at) is not null)
                       .OrderBy(p => Vector2.Distance(pull.Positions.At(p, at)!.Value.Position, boss)).Take(2).ToHashSet();
        }
        var hit = busters.Select(b => b.Target).ToHashSet();
        var (atTheHit, atTheBarEnd) = (TwoClosest(hitAt), TwoClosest(barEnd));
        divesJudged++;
        if (atTheHit.IsSubsetOf(hit)) bustersOnTheClosestAtTheHit++;
        if (atTheBarEnd.IsSubsetOf(hit)) bustersOnTheClosestAtTheBarEnd++;
        string Names(IEnumerable<uint> players) => string.Join(" + ", players.Select(pull.Who));
        diveDetails.Add($"{pull.Name} at {Spread.F(TopPull.Seconds(cast.Time, hitAt))} s: busters on {Names(hit)}; the two closest to Alpha Omega "
                        + $"at the hit {Names(atTheHit)}, at the bar's end {Names(atTheBarEnd)}");
    }

    // Four exaflares a second apart, each from a compass point on the rim through the centre to the far side, and six
    // sets of puddles under everyone. An explosion belongs to the lane it lies on, where its first cast stood heading for
    // the centre, and its step to how far along it stands; one at the centre, where every lane crosses, to none. An
    // explosion is where its hit line puts its helper, since one helper serves many spots. Two lanes on one line, from
    // opposite points, cannot tell their explosions apart and are left out.
    private void ObserveUnlimitedWaveCannon(TopPull pull, ActCast cast)
    {
        var firsts = Within(pull.Casts.Where(c => c.Action == ActionId.WaveCannon_7BAD), c => c.Time, cast, -0.5, 8);
        foreach (var (exaflare, n) in firsts.Take(TopP6UnlimitedWaveCannonExaflares).Select((e, i) => (e, i + 1)))
            Time($"Exaflare {n}'s first cast", TopPull.Seconds(cast.Time, exaflare[0].Time));

        var starts = firsts.SelectMany(f => f).Select(c => pull.CastAt(c)?.Position ?? pull.Positions.At(c.Source, c.Time)?.Position).OfType<Vector2>()
                           .GroupBy(p => (Math.Round(p.X), Math.Round(p.Y))).Select(g => g.First())
                           .Where(p => Vector2.Distance(p, TopPull.Centre) > AtTheCentre).ToList();
        var explosions = pull.Hits.Where(h => h.Action is ActionId.WaveCannon_7BAD or ActionId.WaveCannon_7BAE && TopPull.Seconds(cast.Time, h.Time) is > 0 and < 25)
                             .GroupBy(h => (h.Source, h.Time)).Select(g => g.First())
                             .Select(h => (h.Time, At: h.SourcePosition)).Where(e => e.At is not null)
                             .Select(e => (e.Time, At: e.At!.Value)).Where(e => Vector2.Distance(e.At, TopPull.Centre) > AtTheCentre).ToList();
        var lanes = new List<string>();
        foreach (var start in starts)
        {
            var way = Vector2.Normalize(TopPull.Centre - start);
            var bearing = Spread.F(TopPull.Bearing(start), "0");
            if (starts.Any(other => other != start && Vector2.Dot(Vector2.Normalize(TopPull.Centre - other), way) < -0.99))
            {
                lanes.Add($"{bearing} degrees: shares its line with another lane");
                continue;
            }
            exaflareStarts.Add(Vector2.Distance(start, TopPull.Centre));
            var steps = explosions.Select(e => (e.Time, Along: (double)Vector2.Dot(e.At - start, way), Off: Math.Abs(Cross(e.At - start, way))))
                                  .Where(e => e.Off < OnALane && e.Along > -OnALane)
                                  .GroupBy(e => (int)Math.Round(e.Along / P6Geometry.ExaflareAdvance))
                                  .Select(g => (Step: g.Key, Time: g.Min(e => e.Time), Along: g.MinBy(e => e.Time).Along)).OrderBy(e => e.Step).ToList();
            for (var i = 1; i < steps.Count; i++)
            {
                var (before, after) = (steps[i - 1], steps[i]);
                if (before.Step == 0 && after.Step == 1) exaflareFirstSteps.Add(TopPull.Seconds(before.Time, after.Time));
                else if (before.Step >= 1) exaflareSteps.Add(TopPull.Seconds(before.Time, after.Time) / (after.Step - before.Step));
                exaflareAdvances.Add((after.Along - before.Along) / (after.Step - before.Step));
            }
            lanes.Add($"{bearing} degrees, {Spread.F(Vector2.Distance(start, TopPull.Centre))} y out: "
                      + string.Join(" ", steps.Select(e => $"{Spread.F(e.Along, "0.0")} y at {Spread.F(TopPull.Seconds(cast.Time, e.Time))} s")));
        }
        exaflareDetails.Add($"{pull.Name} at {Spread.F(TopPull.Seconds(pull.Start, cast.Time), "0")} s into the pull: {string.Join("; ", lanes)}");

        var drops = Within(pull.Casts.Where(c => c.Action == ActionId.WaveCannon_7BAF), c => c.Time, cast, 5, 25);
        foreach (var (drop, n) in drops.Select((d, i) => (d, i + 1)))
            Time($"Puddle set {n}", TopPull.Seconds(cast.Time, drop[0].Time));
        foreach (var puddle in drops.SelectMany(d => d))
            if (pull.FirstHit(h => h.Action == ActionId.WaveCannon_7BAF && h.Source == puddle.Source && TopPull.Seconds(puddle.Time, h.Time) is > 0 and < 5) is { } blast)
                puddleBlasts.Add(TopPull.Seconds(puddle.Time, blast.Time));
    }

    private const int TopP6UnlimitedWaveCannonExaflares = AnoMech.Scenarios.Top.TopP6UnlimitedWaveCannon.Exaflares;

    private static double Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    private static string ByTheMedian(Spread steps) => steps.Count < 2 ? steps.Describe(" s") : $"median {Spread.F(steps.Median)} s ({steps.Describe(" s")})";

    private static Verdict ByTheMedian(Spread steps, double sim)
        => steps.Count == 0 ? Verdict.NotInTheseLogs : Math.Abs(steps.Median - sim) <= 0.05 ? Verdict.Matches : Verdict.Differs;

    private void ObserveWaveCannon(TopPull pull, ActCast cast)
    {
        var lasers = Within(pull.Hits.Where(h => h.Action == ActionId.WaveCannonProtean), h => h.Time, cast, 0, 10);
        foreach (var (set, n) in lasers.Take(P6Duration.LasersAfterWaveCannon.Count).Select((s, i) => (s, i + 1)))
            Time($"Wave Cannon's lasers {n}", TopPull.Seconds(cast.Time, set[0].Time));
        if (pull.FirstHit(h => h.Action == ActionId.WaveCannonWildCharge && TopPull.Seconds(cast.Time, h.Time) is > 0 and < 20) is { } charge)
            Time("Wild Charge", TopPull.Seconds(cast.Time, charge.Time));
    }

    private void ObserveCosmoMeteor(TopPull pull, ActCast cast)
    {
        bool InMeteor(DateTimeOffset at) => TopPull.Seconds(cast.Time, at) is > -1 and < 36;
        var adds = pull.Combatants.Where(c => c.Added && c.BNpcBase is P6BNpcBaseId.CosmoMeteor or P6BNpcBaseId.CosmoComet && InMeteor(c.Time)).ToList();
        if (adds.Count > 0)
        {
            Time("The adds join", TopPull.Seconds(cast.Time, adds.Min(a => a.Time) + pull.LagOfMemory));
            var meteors = adds.Where(a => a.BNpcBase == P6BNpcBaseId.CosmoMeteor).ToList();
            var comets = adds.Where(a => a.BNpcBase == P6BNpcBaseId.CosmoComet).ToList();
            addCounts.Add((meteors.Count, comets.Count));
            void Place(List<ActCombatant> kind, List<double> distances, List<double> offBearing, IReadOnlyList<float> bearings)
            {
                foreach (var add in kind.Where(a => a.Position is not null))
                {
                    distances.Add(Vector2.Distance(add.Position!.Value, TopPull.Centre));
                    var bearing = TopPull.Bearing(add.Position!.Value);
                    offBearing.Add(bearings.Min(b => Math.Min(Math.Abs(bearing - b), 360 - Math.Abs(bearing - b))));
                }
            }
            Place(meteors, meteorDistances, meteorOffBearing, P6Geometry.CosmoMeteorBearings);
            Place(comets, cometDistances, cometOffBearing, P6Geometry.CosmoCometBearings);
            string Spots(List<ActCombatant> kind) => string.Join(", ", kind.Where(a => a.Position is not null)
                .Select(a => $"{Spread.F(TopPull.Bearing(a.Position!.Value), "0")} degrees at {Spread.F(Vector2.Distance(a.Position!.Value, TopPull.Centre))} y"));
            addDetails.Add($"{pull.Name}: meteors {Spots(meteors)}; comets {Spots(comets)}");
            var untargetable = pull.Targetables.Any(t => !t.Targetable && adds.Any(a => a.Actor == t.Actor) && InMeteor(t.Time));
            var shown = pull.Targetables.Where(t => t.Targetable && adds.Any(a => a.Actor == t.Actor) && InMeteor(t.Time)).Select(t => (DateTimeOffset?)t.Time).Min();
            if (shown is { } at) Time("The adds turn targetable", TopPull.Seconds(cast.Time, at));
            else if (!untargetable) Time("The adds turn targetable", TopPull.Seconds(cast.Time, adds.Min(a => a.Time) + pull.LagOfMemory));
            foreach (var (kind, key) in new[] { (meteors, "The meteors' enrage"), (comets, "The comets' enrage") })
                if (pull.Casts.Where(c => c.Action == P6ActionId.CosmoMeteorEnrage && kind.Any(a => a.Actor == c.Source) && InMeteor(c.Time))
                        .Cast<ActCast?>().FirstOrDefault() is { } enrage)
                    Time(key, TopPull.Seconds(cast.Time, enrage.Time));
        }

        var spreads = Within(pull.Hits.Where(h => h.Action == P6ActionId.CosmoMeteorSpread), h => h.Time, cast, 5, 22);
        foreach (var (wave, n) in spreads.Take(P6Duration.CosmoMeteorSpreads.Count).Select((w, i) => (w, i + 1)))
        {
            Time($"Spreads {n}", TopPull.Seconds(cast.Time, wave[0].Time));
            foreach (var hit in wave.Where(h => h.HitSomeone))
                if (pull.FirstStatus(s => s.Gained && s.Status == StatusId.MagicVulnerabilityUp && s.Target == hit.Target
                                          && TopPull.Seconds(hit.Time, s.Time) is >= -0.1 and < 1.5) is { } vulnerability)
                {
                    spreadVulnerability.Add(vulnerability.Duration);
                    spreadVulnerabilityAfterHit.Add(TopPull.Seconds(hit.Time, vulnerability.Time));
                }
        }

        var markers = pull.HeadMarkers.Where(m => TopPull.Seconds(cast.Time, m.Time) is >= 18 and < 27).ToList();
        if (markers.Count > 0) Time("The flare markers", TopPull.Seconds(cast.Time, markers.Min(m => m.Time)));
        var flares = pull.Hits.Where(h => h.Action == P6ActionId.CosmoMeteorFlare && TopPull.Seconds(cast.Time, h.Time) is > 22 and < 34).ToList();
        if (flares.Count > 0)
        {
            Time("The flares", TopPull.Seconds(cast.Time, flares.Min(f => f.Time)));
            foreach (var marker in markers.Where(m => flares.Any(f => f.Target == m.Target)))
                markerToFlare.Add(TopPull.Seconds(marker.Time, flares.Where(f => f.Target == marker.Target).Min(f => f.Time)));
            ObserveFlares(pull, flares, markers.Select(m => m.Target).ToHashSet());
        }
        var stackHits = pull.Hits.Where(h => h.Action == P6ActionId.CosmoMeteorStack && TopPull.Seconds(cast.Time, h.Time) is > 22 and < 34).ToList();
        if (stackHits.Count > 0)
        {
            Time("The stack", TopPull.Seconds(cast.Time, stackHits.Min(s => s.Time)));
            ObserveStack(pull, stackHits.Where(h => h.HitSomeone).ToList());
        }
        if (pull.FirstHit(h => h.Action == P6ActionId.CosmoMeteorFinish && TopPull.Seconds(cast.Time, h.Time) is > 22 and < 36) is { } finish)
            Time("The last visual", TopPull.Seconds(cast.Time, finish.Time));
    }

    // Each flare is centred on its marked player and reaches everyone; its target is the marked player it hit hardest.
    private void ObserveFlares(TopPull pull, List<ActHit> flares, HashSet<uint> marked)
    {
        var centres = new List<(uint Source, uint Target, Vector2 At)>();
        foreach (var flare in flares.GroupBy(f => f.Source))
        {
            var onMarked = flare.Where(f => marked.Contains(f.Target) && f.TargetPosition is not null).ToList();
            if (onMarked.Count == 0) continue;
            var target = onMarked.MaxBy(f => f.Damage ?? 0);
            centres.Add((flare.Key, target.Target, target.TargetPosition!.Value));
        }
        foreach (var taken in flares.Where(f => f.HitSomeone && f.TargetPosition is not null).GroupBy(f => f.Target))
        {
            var outcomes = taken.Select(pull.Outcome).ToList();
            if (outcomes.All(o => o is HitOutcome.AlreadyDead or HitOutcome.Invulnerable)) continue;
            var from = centres.Where(c => c.Target != taken.Key).Select(c => (double)Vector2.Distance(c.At, taken.First().TargetPosition!.Value)).ToList();
            if (from.Count == 0) continue;
            var died = outcomes.Contains(HitOutcome.Killed);
            flareTakers.Add((from.Min(), died));
            var damage = string.Join(" + ", taken.Select(t => t.Damage is { } d ? d.ToString(System.Globalization.CultureInfo.InvariantCulture) : "?"));
            flareDetails.Add($"{pull.Name}: {pull.Who(taken.Key)}{(marked.Contains(taken.Key) ? " (marked)" : "")}, the nearest other flare "
                             + $"{Spread.F(from.Min())} y away, took {damage} and {(died ? "died" : "lived")}");
        }
    }

    private void ObserveStack(TopPull pull, List<ActHit> hits)
    {
        var outcomes = hits.Select(pull.Outcome).ToList();
        stacks.Add((hits.Count, outcomes.Count(o => o == HitOutcome.Killed), outcomes.Count(o => o == HitOutcome.Survived)));
        stackDetails.Add($"{pull.Name}: the stack hit {string.Join(" + ", hits.Select(h => $"{pull.Who(h.Target)} ({pull.Describe(h)})"))}");
    }

    // The enrage: its own hit as its bar ends, and its damage, which no hit line shows, read off the party dying together
    // (half of it or more within a second) after the bar. For its details, all that others did after its cast: each
    // action's first hit, how many it hit and killed, and the players' deaths and the pull's end.
    private void ObserveRunMi(TopPull pull, ActCast cast)
    {
        var barHits = pull.Hits.Where(h => h.Action == P6ActionId.RunMi && h.HitSomeone && TopPull.Seconds(cast.Time, h.Time) is > 0 and < 45).ToList();
        if (barHits.Count > 0)
            runMiBarHits.Add((TopPull.Seconds(cast.Time, barHits[0].Time), barHits.Count(h => pull.Outcome(h) == HitOutcome.Killed)));
        var wipe = TopPull.Clusters(pull.Deaths.Where(d => TopPull.Seconds(cast.Time, d.Died) is > 17 and < 45), d => d.Died, 1)
                          .FirstOrDefault(c => c.Count >= Math.Max(1, pull.Players.Count() / 2));
        if (wipe is not null) Time("Run: ****mi*'s damage", TopPull.Seconds(cast.Time, wipe[0].Died));
        bool After(DateTimeOffset at) => TopPull.Seconds(cast.Time, at) is > 0 and < 45;
        var casts = pull.Casts.Where(c => !pull.Jobs.ContainsKey(c.Source) && After(c.Time))
                        .Select(c => $"{pull.ActionName(c.Action)} ({c.Action}) cast at {Spread.F(TopPull.Seconds(cast.Time, c.Time))} s");
        var hits = pull.Hits.Where(h => !pull.Jobs.ContainsKey(h.Source) && After(h.Time)).GroupBy(h => h.Action)
                       .Select(g => $"{pull.ActionName(g.Key)} ({g.Key}) at {Spread.F(TopPull.Seconds(cast.Time, g.First().Time))} s hit {g.Count(h => h.HitSomeone)}, "
                                    + $"killed {g.Count(h => h.HitSomeone && pull.Outcome(h) == HitOutcome.Killed)}");
        var deaths = pull.Deaths.Where(d => After(d.Died)).Select(d => Spread.F(TopPull.Seconds(cast.Time, d.Died))).ToList();
        var end = pull.End is { } ended ? $"the pull ends at {Spread.F(TopPull.Seconds(cast.Time, ended))} s" : "the log ends first";
        runMiDetails.Add($"{pull.Name}: {string.Join("; ", casts.Concat(hits).DefaultIfEmpty("nothing from the enemies"))}; "
                         + $"{deaths.Count} deaths{(deaths.Count > 0 ? $" at {string.Join(", ", deaths)} s" : "")}; {end}");
    }

    // Its hit, then each mark on whoever it found.
    private void ObserveMagicNumber(TopPull pull, ActCast cast)
    {
        if (pull.FirstHit(h => h.Action == P6ActionId.MagicNumber && TopPull.Seconds(cast.Time, h.Time) is > 0 and < 10) is not { } hit) return;
        magicNumberHits.Add(TopPull.Seconds(cast.Time, hit.Time));
        foreach (var mark in pull.Statuses.Where(s => s.Gained && s.Status == P6StatusId.MagicNumber && TopPull.Seconds(hit.Time, s.Time) is > -0.5 and < 5))
        {
            markAfterHit.Add(TopPull.Seconds(hit.Time, mark.Time));
            markLasts.Add(mark.Duration);
        }
    }

    public IEnumerable<LogFinding> Findings()
    {
        var (memoryWhere, memoryAt) = SimSource.Assigned(Scenario, "private const float CosmoMemoryAt =");
        foreach (var step in Timeline)
        {
            var (where, seconds) = step.Sim();
            double? sim = seconds is { } s && memoryAt is { } m ? TopP6GauntletParts.GauntletStart(step.Part) + s - m : null;
            var measured = new Spread(times.GetValueOrDefault(step.Name, []));
            yield return new LogFinding(Section, $"Timeline: {step.Name}'s cast, from Cosmo Memory's cast ({memoryWhere})", where,
                sim is { } simSeconds ? $"{Spread.F(simSeconds)} s" : "not found in the scenario", measured.Describe(" s"),
                sim is { } at ? LogFinding.Compare(measured, at, 0.25) : Verdict.Inconclusive);
        }

        yield return Timed("Cosmo Arrow's first set", "from its cast", SimSource.Line(Mechanics, "public float FirstSetAt => CastAt;"), 0);
        yield return Timed("Cosmo Arrow's second set", "from its cast", SimSource.Line(Constants, "float SecondExasquareSet ="), P6Duration.SecondExasquareSet);
        yield return Timed("Cosmo Arrow's first rolling lines", "their hits, from its cast", SimSource.Line(Constants, "float FirstRollingLines ="),
            P6Duration.FirstRollingLines + (CastSeconds(ActionId.CosmoArrowDamage) ?? 0));
        yield return Timed("Cosmo Arrow's rolling lines apart", "", SimSource.Line(Constants, "float RollingLineInterval ="), P6Duration.RollingLineInterval);

        var diveCast = CastSeconds(ActionId.CosmoDive);
        yield return new LogFinding(Section, "Cosmo Dive's hits, from its cast", SimSource.Line(Constants, "float CosmoDiveHitsAfterCast ="),
            diveCast is { } dive ? $"{Spread.F(dive + P6Duration.CosmoDiveHitsAfterCast)} s, its {Spread.F(dive)} s bar and {P6Duration.CosmoDiveHitsAfterCast} s"
                : $"its bar and {P6Duration.CosmoDiveHitsAfterCast} s",
            new Spread(diveHits).Describe(" s"),
            diveCast is { } bar ? LogFinding.Compare(new Spread(diveHits), bar + P6Duration.CosmoDiveHitsAfterCast, 0.25) : Verdict.Inconclusive);
        yield return new LogFinding(Section, "Cosmo Dive's busters take the two closest to Alpha Omega as they land, not as its bar ends",
            SimSource.Line(Constants, "float CosmoDiveTargetsBeforeHits ="), "the two closest as the hits land",
            divesJudged == 0 ? "no busters"
                : $"the busters' targets were the two closest at the hit in {bustersOnTheClosestAtTheHit} of {divesJudged} dives and at the bar's end in "
                  + $"{bustersOnTheClosestAtTheBarEnd} (client positions)",
            divesJudged == 0 ? Verdict.NotInTheseLogs
            : bustersOnTheClosestAtTheHit == divesJudged && bustersOnTheClosestAtTheBarEnd < divesJudged ? Verdict.Matches
            : bustersOnTheClosestAtTheBarEnd == divesJudged && bustersOnTheClosestAtTheHit < divesJudged ? Verdict.Differs
            : Verdict.Inconclusive)
        {
            Details = diveDetails,
        };

        for (var exaflare = 1; exaflare <= TopP6UnlimitedWaveCannonExaflares; exaflare++)
            yield return Timed($"Exaflare {exaflare}'s first cast", "from Unlimited Wave Cannon's cast", SimSource.Line(Constants, "float ExaflaresApart ="),
                (exaflare - 1) * P6Duration.ExaflaresApart);
        // A reused helper's hit line now and then names a spot of another lane, so a lane can list another's explosion as
        // its own at the other's time: the steps are judged by their median, which such strays do not move.
        yield return new LogFinding(Section, "An exaflare's first step, its second explosion after its first", SimSource.Line(Constants, "float ExaflareFirstStep ="),
            $"{P6Duration.ExaflareFirstStep} s", ByTheMedian(new Spread(exaflareFirstSteps)), ByTheMedian(new Spread(exaflareFirstSteps), P6Duration.ExaflareFirstStep))
        {
            Details = exaflareDetails,
        };
        yield return new LogFinding(Section, "An exaflare's later steps apart, along its lane", SimSource.Line(Constants, "float ExaflareStep ="), $"{P6Duration.ExaflareStep} s",
            ByTheMedian(new Spread(exaflareSteps)), ByTheMedian(new Spread(exaflareSteps), P6Duration.ExaflareStep));
        yield return new LogFinding(Section, "An exaflare's first explosion, how far out", SimSource.Line(Constants, "float ExaflareStartRadius ="),
            $"{P6Geometry.ExaflareStartRadius} y", new Spread(exaflareStarts).Describe(" y"), LogFinding.Compare(new Spread(exaflareStarts), P6Geometry.ExaflareStartRadius, 0.5));
        yield return new LogFinding(Section, "An exaflare's explosions apart, along its lane", SimSource.Line(Constants, "float ExaflareAdvance ="),
            $"{P6Geometry.ExaflareAdvance} y", new Spread(exaflareAdvances).Describe(" y"), LogFinding.Compare(new Spread(exaflareAdvances), P6Geometry.ExaflareAdvance, 0.5));
        yield return new LogFinding(Section, "An exaflare's omen shows late in its first cast", SimSource.Line(Constants, "float ExaflareOmenDelay ="),
            $"{P6Duration.ExaflareOmenDelay} s into the cast", "what the client draws, and when, is not logged", Verdict.NotInTheseLogs);
        for (var set = 0; set < P6Duration.PuddleDrops.Count; set++)
            yield return Timed($"Puddle set {set + 1}", "from Unlimited Wave Cannon's cast", SimSource.Line(Constants, "PuddleDrops ="), P6Duration.PuddleDrops[set]);
        var puddleCast = CastSeconds(ActionId.WaveCannon_7BAF);
        yield return new LogFinding(Section, "A puddle's blast, after its cast starts", SimSource.Line(Constants, "A puddle's blast goes off as its 3 s"),
            puddleCast is { } puddle ? $"{Spread.F(puddle)} s, its cast" : "its cast", new Spread(puddleBlasts).Describe(" s"),
            puddleCast is { } p ? LogFinding.Compare(new Spread(puddleBlasts), p, 0.15) : Verdict.Inconclusive);

        for (var set = 0; set < P6Duration.LasersAfterWaveCannon.Count; set++)
            yield return Timed($"Wave Cannon's lasers {set + 1}", "from Wave Cannon's cast", SimSource.Line(Constants, "LasersAfterWaveCannon ="),
                P6Duration.LasersAfterWaveCannon[set]);
        yield return Timed("Wild Charge", "from Wave Cannon's cast", SimSource.Line(Constants, "float WildChargeAfterWaveCannon ="), P6Duration.WildChargeAfterWaveCannon);

        foreach (var finding in CosmoMeteorFindings()) yield return finding;

        var hitCast = CastSeconds(P6ActionId.MagicNumber);
        yield return new LogFinding(Section, "Magic Number's hit, from its cast", SimSource.Line(Mechanics, "var marksAt = castAt + Actions.MagicNumber.ReleasesAfter()"),
            hitCast is { } mn ? $"{Spread.F(mn)} s, its bar" : "its bar", new Spread(magicNumberHits).Describe(" s"),
            hitCast is { } mnBar ? LogFinding.Compare(new Spread(magicNumberHits), mnBar, 0.25) : Verdict.Inconclusive);
        yield return new LogFinding(Section, "Magic Number's mark, after its hit", SimSource.Line(Constants, "float MagicNumberMarkAfterTheHit ="),
            $"{P6Duration.MagicNumberMarkAfterTheHit} s", new Spread(markAfterHit).Describe(" s"),
            LogFinding.Compare(new Spread(markAfterHit), P6Duration.MagicNumberMarkAfterTheHit, 0.15));
        yield return new LogFinding(Section, "Magic Number's mark lasts", SimSource.Line(Constants, "float MagicNumberMark ="),
            $"{P6Duration.MagicNumberMark} s", new Spread(markLasts).Describe(" s, as its status line has it"),
            LogFinding.Compare(new Spread(markLasts), P6Duration.MagicNumberMark, 0.15));
        var runMiBar = CastSeconds(P6ActionId.RunMi);
        var barHit = new Spread(runMiBarHits.Select(h => h.At));
        yield return new LogFinding(Section, "Run: ****mi*'s own hit as its bar ends, which kills nobody", SimSource.Line(Constants, "float RunMiLands ="),
            runMiBar is { } runMiSeconds ? $"{Spread.F(runMiSeconds)} s, its bar, harmless" : "its bar, harmless",
            runMiBarHits.Count == 0 ? "no hit" : $"{barHit.Describe(" s")}, killing {runMiBarHits.Sum(h => h.Killed)}",
            runMiBarHits.Count == 0 ? Verdict.NotInTheseLogs
            : runMiBarHits.Any(h => h.Killed > 0) ? Verdict.Differs
            : runMiBar is { } runMiBarEnds ? LogFinding.Compare(barHit, runMiBarEnds, 0.25) : Verdict.Inconclusive);
        yield return Timed("Run: ****mi*'s damage", "the party dying together after its bar, from its cast", SimSource.Line(Constants, "float RunMiLands ="),
            P6Duration.RunMiLands) with { Details = runMiDetails };
        yield return new LogFinding(Section, "A tank's limit break 3 lasts", SimSource.Line(Constants, "float TankLimitBreak3Lasts ="),
            $"{P6Duration.TankLimitBreak3Lasts} s", new Spread(tankLimitBreak3Lasts).Describe(" s, as its status line has it"),
            LogFinding.Compare(new Spread(tankLimitBreak3Lasts), P6Duration.TankLimitBreak3Lasts, 0.15));
    }

    private IEnumerable<LogFinding> CosmoMeteorFindings()
    {
        const string fromItsCast = "from Cosmo Meteor's cast";
        yield return Timed("The adds join", $"{fromItsCast}, their join lines put on the packets' clock, against their showing",
            SimSource.Line(Constants, "float CosmoMeteorAddsShow ="), P6Duration.CosmoMeteorAddsShow);
        yield return Timed("The adds turn targetable", $"{fromItsCast}, as they join where no line turns them", SimSource.Line(Constants, "float CosmoMeteorAddsShow ="),
            P6Duration.CosmoMeteorAddsShow);
        var counts = addCounts.Select(c => $"{c.Meteors} meteors and {c.Comets} comets").Distinct().ToList();
        yield return new LogFinding(Section, "Cosmo Meteor's adds: how many of each, how far out and on which compass points",
            $"{SimSource.Line(Constants, "float CosmoMeteorDistance =")}, {SimSource.Line(Constants, "CosmoCometBearings =")}",
            $"{P6Geometry.CosmoMeteorBearings.Count} meteors {P6Geometry.CosmoMeteorDistance} y out at {string.Join(", ", P6Geometry.CosmoMeteorBearings)} degrees; "
            + $"{P6Geometry.CosmoCometBearings.Count} comets {P6Geometry.CosmoCometDistance} y out at {string.Join(", ", P6Geometry.CosmoCometBearings)}",
            addCounts.Count == 0 ? "no adds"
                : $"{string.Join("; ", counts)}. Meteors {new Spread(meteorDistances).Describe(" y")} out, {new Spread(meteorOffBearing).Describe(" degrees")} "
                  + $"off the nearest of the sim's points; comets {new Spread(cometDistances).Describe(" y")} out, {new Spread(cometOffBearing).Describe(" degrees")} off",
            addCounts.Count == 0 ? Verdict.NotInTheseLogs
            : addCounts.All(c => c.Meteors == P6Geometry.CosmoMeteorBearings.Count && c.Comets == P6Geometry.CosmoCometBearings.Count)
              && Near(meteorDistances, P6Geometry.CosmoMeteorDistance) && Near(cometDistances, P6Geometry.CosmoCometDistance)
              && meteorOffBearing.All(o => o <= BearingSlack) && cometOffBearing.All(o => o <= BearingSlack) ? Verdict.Matches
            : Verdict.Differs)
        {
            Details = addDetails,
        };
        for (var wave = 0; wave < P6Duration.CosmoMeteorSpreads.Count; wave++)
            yield return Timed($"Spreads {wave + 1}", fromItsCast, SimSource.Line(Constants, "CosmoMeteorSpreads ="), P6Duration.CosmoMeteorSpreads[wave]);
        var vulnerability = new Spread(spreadVulnerability);
        yield return new LogFinding(Section, "A spread's Magic Vulnerability Up: when it lands on its target and how long it lasts",
            SimSource.Line(Constants, "float SpreadVulnerability ="), $"with the hit, {P6Duration.SpreadVulnerability} s",
            vulnerability.Count == 0 ? "none seen"
                : $"{new Spread(spreadVulnerabilityAfterHit).Describe(" s")} after the hit, lasting {vulnerability.Describe(" s")}",
            LogFinding.Compare(vulnerability, P6Duration.SpreadVulnerability, 0.15));
        yield return Timed("The flare markers", fromItsCast, SimSource.Line(Constants, "float CosmoMeteorFlareMarkers ="), P6Duration.CosmoMeteorFlareMarkers);
        var toFlare = new Spread(markerToFlare);
        var markerLead = P6Duration.CosmoMeteorFlaresAndStack - P6Duration.CosmoMeteorFlareMarkers;
        yield return new LogFinding(Section, "A flare lands on its marked player, after the marker", SimSource.Line(Constants, "uint Flare = 346;"),
            $"{Spread.F(markerLead)} s", toFlare.Describe(" s"), LogFinding.Compare(toFlare, markerLead, 0.25));
        yield return Timed("The flares", fromItsCast, SimSource.Line(Constants, "float CosmoMeteorFlaresAndStack ="), P6Duration.CosmoMeteorFlaresAndStack);
        yield return Timed("The stack", fromItsCast, SimSource.Line(Constants, "float CosmoMeteorFlaresAndStack ="), P6Duration.CosmoMeteorFlaresAndStack);
        yield return Timed("The last visual", fromItsCast, SimSource.Line(Constants, "float CosmoMeteorFinish ="), P6Duration.CosmoMeteorFinish);
        yield return Timed("The comets' enrage", fromItsCast, SimSource.Line(Constants, "float CometsEnrage ="), P6Duration.CometsEnrage);
        yield return Timed("The meteors' enrage", fromItsCast, SimSource.Line(Constants, "float MeteorsEnrage ="), P6Duration.MeteorsEnrage);

        var killed = new Spread(flareTakers.Where(t => t.Died).Select(t => t.Nearest));
        var lived = new Spread(flareTakers.Where(t => !t.Died).Select(t => t.Nearest));
        var lethal = P6Geometry.FlareLethalWithin;
        yield return new LogFinding(Section, "A flare kills everyone but its target within its lethal reach: how far from the nearest other flare those hit stood",
            SimSource.Line(Constants, "float FlareLethalWithin ="), $"everyone within {lethal} y of another's flare dies",
            flareTakers.Count == 0 ? "no flares"
                : $"died: {killed.Describe(" y")}; lived: {lived.Describe(" y")} (client positions; the game's damage falls off and mitigation counts)",
            flareTakers.Count == 0 ? Verdict.NotInTheseLogs
            : lived.Count > 0 && lived.Min < lethal - 1 || killed.Count > 0 && killed.Max > lethal + 1 ? Verdict.Differs
            : Verdict.Matches)
        {
            Details = flareDetails,
        };
        yield return StackMinimum();
    }

    // A stack that killed puts the game's minimum above its size, and one all its targets lived through at or below it.
    private LogFinding StackMinimum()
    {
        var minimum = P6Rules.CosmoMeteorStack;
        var evidence = stacks.Where(s => s.Killed + s.Survived > 0).ToList();
        var killers = evidence.Where(s => s.Killed > 0).Select(s => s.Hit).ToList();
        var lived = evidence.Where(s => s.Killed == 0).Select(s => s.Hit).ToList();
        var lower = killers.Count == 0 ? 1 : killers.Max() + 1;
        int? upper = lived.Count == 0 ? null : lived.Min();
        return new LogFinding(Section, "Cosmo Meteor's stack needs five", SimSource.Line(Constants, "int CosmoMeteorStack ="), $"fewer than {minimum} die",
            stacks.Count == 0 ? "no stacks"
                : $"{string.Join(", ", stacks.GroupBy(s => s.Hit).OrderBy(g => g.Key).Select(g => $"{g.Count()} stacks hit {g.Key}"))}; "
                  + (killers.Count == 0 ? "none killed" : $"the largest that killed hit {killers.Max()}")
                  + (upper is { } most ? $", the smallest all lived through hit {most}" : ", none was lived through by all"),
            evidence.Count == 0 ? stacks.Count == 0 ? Verdict.NotInTheseLogs : Verdict.Inconclusive
            : minimum < lower || minimum > upper ? Verdict.Differs
            : lower == minimum && upper == minimum ? Verdict.Matches
            : Verdict.Inconclusive)
        {
            Details = stackDetails,
        };
    }

    private LogFinding Timed(string key, string from, string where, double sim)
    {
        var measured = new Spread(times.GetValueOrDefault(key, []));
        return new LogFinding(Section, from.Length == 0 ? key : $"{key}, {from}", where, $"{Spread.F(sim)} s", measured.Describe(" s"),
            LogFinding.Compare(measured, sim, 0.25));
    }

    private static bool Near(List<double> distances, double sim) => distances.All(d => Math.Abs(d - sim) <= AddSlack);

    private static double? CastSeconds(uint action) => Data.Value.Action(action)?.CastSeconds;
}
