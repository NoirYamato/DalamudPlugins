using System.Numerics;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Tests;

// P5: each Run: ****mi*'s timeline from its own cast, the Delta eye's cardinal, and where Sigma's far towers stand.
internal sealed class TopP5PullLogs : ITopPullLogMeasures
{
    private const string Section = "P5";
    private const string Delta = "AnoMech/Scenarios/Top/P5Delta/TopP5DeltaScenario.cs";
    private const string DeltaState = "AnoMech/Scenarios/Top/P5Delta/TopP5DeltaState.cs";
    private const string Sigma = "AnoMech/Scenarios/Top/P5Sigma/TopP5SigmaScenario.cs";
    private const string SigmaState = "AnoMech/Scenarios/Top/P5Sigma/TopP5SigmaState.cs";
    private const string Omega = "AnoMech/Scenarios/Top/P5Omega/TopP5OmegaScenario.cs";

    // How long a version's timeline runs from its cast.
    private const double VersionLasts = 70;

    // The map effect that shows the Delta eye, in the slot of its cardinal.
    private const uint EyeShows = 0x00020001;

    // How far a far tower may stand from the sim's spot and still match it, in yalms and in degrees round the centre.
    private const double TowerSlack = 0.5, TowerBearingSlack = 3;

    // One version: its cast, the scenario line that casts it, and its steps, each the first cast or ability of any of
    // its actions after the version's cast, against the scenario's world.Events.Add line.
    private sealed record Version(string Name, uint Cast, string File, string CastLine, (string Name, uint[] Actions, string Line, int Occurrence)[] Steps);

    private static readonly Version[] Versions =
    [
        new("Delta", ActionId.RunMiDeltaVersion, Delta, "omega?.Cast(Actions.RunMiDeltaVersion)",
        [
            ("Peripheral Synthesis", [ActionId.PeripheralSynthesis], "beetle?.Cast(ActionId.PeripheralSynthesis", 1),
            ("Archive Peripheral", [ActionId.ArchivePeripheral], "finalHelper?.Cast(ActionId.ArchivePeripheral", 1),
            ("Optical Laser", [ActionId.OpticalLaser], "opticalUnit?.Cast(Actions.OpticalLaser)", 1),
            ("The rocket punches' explosions", [ActionId.DeltaExplosion, ActionId.DeltaUnmitigatedExplosion], "StartPunchExplosions);", 1),
            ("Beyond Defense and Oversampled Wave Cannon", [ActionId.BeyondDefense], "StartMonitors);", 1),
            ("Hyper Pulse", [ActionId.HyperPulseDeltaCharging], "StartHyperPulse);", 1),
            ("Pile Pitch", [ActionId.PilePitch], "FirePilePitch);", 1),
            ("Swivel Cannon", [ActionId.SwivelCannonR, ActionId.SwivelCannonL], "StartSwivelCannon);", 1),
        ]),
        new("Sigma", ActionId.RunMiSigmaVersion, Sigma, "omegaM?.Cast(Actions.RunMiSigmaVersion)",
        [
            ("Omega's Wave Cannon", [ActionId.WaveCannon], "omega_4000A690?.Cast(ActionId.WaveCannon,", 1),
            ("Subject Simulation F", [ActionId.SubjectSimulationFDynamis], "omegaM?.Cast(ActionId.SubjectSimulationFDynamis", 1),
            ("Program Loop", [ActionId.ProgramLoop], "beetle?.Cast(ActionId.ProgramLoop", 1),
            ("Omega-F's warp down", [ActionId.SubjectSimulationFWarpDown], "omegaM?.Cast(ActionId.SubjectSimulationFWarpDown", 1),
            ("Discharger", [ActionId.Discharger], "omegaM?.Cast(Actions.Discharger)", 1),
        ]),
        new("Omega", ActionId.RunMiOmegaVersion, Omega, "omegaM?.Cast(Actions.RunMiOmegaVersion)",
        [
            ("Omega-M's first auto", [ActionId.Unknown7c02], "omegaM?.Cast(TopP5Actions.OmegaMAutoAttack, target", 1),
            ("Omega's Diffuse Wave Cannon", [ActionId.OmegaDiffuseWaveCannonFront, ActionId.OmegaDiffuseWaveCannonSides], "finalOmega?.Cast(waveCannonId", 1),
            ("Its repeat", [ActionId.OmegaDiffuseWaveCannonRepeatFront, ActionId.OmegaDiffuseWaveCannonRepeatSides], "finalOmega?.Cast(repCannonId", 1),
            ("Blaster's tethers", [ActionId.Blaster], "omega_4000A72E?.Cast(ActionId.Blaster,", 1),
            ("Blaster", [ActionId.BlasterEffect], "omega_4000A72E?.Cast(ActionId.BlasterEffect", 1),
        ]),
    ];

    private readonly Dictionary<string, List<double>> times = [];
    private readonly List<uint> eyeSlots = [];
    private readonly List<string> eyeDetails = [], towerDetails = [];
    private readonly List<double> farRadii = [], farOffBearing = [], apexOffTheCompass = [], midRadii = [], midOffTheGrid = [];
    private int farSets, midSets;

    public void Observe(TopPull pull)
    {
        foreach (var version in Versions)
        {
            if (pull.FirstCast(version.Cast) is not { } cast) continue;
            bool InVersion(DateTimeOffset at) => TopPull.Seconds(cast.Time, at) is > 0 and < VersionLasts;
            foreach (var (name, actions, _, occurrence) in version.Steps)
            {
                var uses = TopPull.Clusters(pull.Casts.Where(c => actions.Contains(c.Action) && InVersion(c.Time)).Select(c => c.Time)
                                                .Concat(pull.Hits.Where(h => actions.Contains(h.Action) && InVersion(h.Time)).Select(h => h.Time))
                                                .Order(), t => t, 1);
                if (uses.Skip(occurrence - 1).FirstOrDefault() is { } use)
                    Time($"{version.Name}: {name}", TopPull.Seconds(cast.Time, use[0]));
            }
            if (version.Cast == ActionId.RunMiDeltaVersion) ObserveTheEye(pull, cast);
            if (version.Cast == ActionId.RunMiSigmaVersion) ObserveTheTowers(pull, cast);
        }
    }

    private void Time(string key, double seconds)
    {
        if (!times.TryGetValue(key, out var list)) times[key] = list = [];
        list.Add(seconds);
    }

    private void ObserveTheEye(TopPull pull, ActCast cast)
    {
        if (pull.MapEffects.Where(m => m.Flags == EyeShows && TopPull.Seconds(cast.Time, m.Time) is > 0 and < 20).Cast<ActMapEffect?>().FirstOrDefault()
            is not { } eye) return;
        eyeSlots.Add(eye.Slot);
        eyeDetails.Add($"{pull.Name}: slot {eye.Slot} at {Spread.F(TopPull.Seconds(cast.Time, eye.Time))} s");
    }

    // Each set of towers goes off together, each tower a helper's ability on itself where it stands: a far set is five,
    // three of them pairs, an apex and two at its base, and a mid set six, two of them pairs.
    private void ObserveTheTowers(TopPull pull, ActCast cast)
    {
        var towers = pull.Hits.Where(h => h.Action is ActionId.StorageViolationSolo or ActionId.StorageViolationPair
                                          && TopPull.Seconds(cast.Time, h.Time) is > 0 and < VersionLasts)
                         .GroupBy(h => (h.Source, h.Time)).Select(g => g.First())
                         .Select(h => (h.Action, h.Time, At: h.SourcePosition ?? pull.Positions.At(h.Source, h.Time)?.Position))
                         .Where(t => t.At is not null).Select(t => new Tower(t.Action, t.Time, t.At!.Value));
        foreach (var set in TopPull.Clusters(towers, t => t.Time, 1))
        {
            var spots = set.GroupBy(t => (Math.Round(t.At.X), Math.Round(t.At.Y))).Select(g => g.First()).ToList();
            var radii = spots.Select(s => (double)Vector2.Distance(s.At, TopPull.Centre)).ToList();
            var pairs = spots.Where(s => s.Action == ActionId.StorageViolationPair).ToList();
            var solos = spots.Where(s => s.Action == ActionId.StorageViolationSolo).ToList();
            towerDetails.Add($"{pull.Name}: {pairs.Count} pairs at {Bearings(pairs)} and {solos.Count} solos at {Bearings(solos)} degrees, "
                             + $"{Spread.F(radii.Min())} to {Spread.F(radii.Max())} y out");
            if (pairs.Count == 3 && solos.Count == 2)
            {
                farSets++;
                farRadii.AddRange(radii);
                var bearings = pairs.Select(p => TopPull.Bearing(p.At)).ToList();
                var apex = bearings.MaxBy(b => bearings.Where(o => o != b).Sum(o => Apart(b, o)));
                apexOffTheCompass.Add(Apart(apex, Math.Round(apex / 45) * 45));
                foreach (var (spot, sim) in pairs.Select(p => (p, new[] { 0.0, 135, 225 })).Concat(solos.Select(s => (s, new[] { 90.0, 270 }))))
                {
                    var off = ((TopPull.Bearing(spot.At) - apex) % 360 + 360) % 360;
                    farOffBearing.Add(sim.Min(s => Apart(off, s)));
                }
            }
            else if (pairs.Count == 2 && solos.Count == 4)
            {
                midSets++;
                midRadii.AddRange(radii);
                midOffTheGrid.AddRange(spots.Select(s => TopPull.Bearing(s.At)).Select(b => Apart(b, Math.Round((b - 22.5) / 45) * 45 + 22.5)));
            }
        }
    }

    private readonly record struct Tower(uint Action, DateTimeOffset Time, Vector2 At);

    private static double Apart(double a, double b) => Math.Min(Math.Abs(a - b) % 360, 360 - Math.Abs(a - b) % 360);

    private static string Bearings(IEnumerable<Tower> spots) => string.Join("/", spots.Select(s => Spread.F(TopPull.Bearing(s.At), "0")));

    public IEnumerable<LogFinding> Findings()
    {
        foreach (var version in Versions)
        {
            var (castWhere, castAt) = SimSource.EventTime(version.File, version.CastLine);
            foreach (var (name, _, line, occurrence) in version.Steps)
            {
                var (where, seconds) = SimSource.EventTime(version.File, line, occurrence);
                double? sim = seconds is { } s && castAt is { } c ? s - c : null;
                var measured = new Spread(times.GetValueOrDefault($"{version.Name}: {name}", []));
                yield return new LogFinding(Section, $"{version.Name}: {name}, from Run: ****mi*'s cast ({castWhere})", where,
                    sim is { } simSeconds ? $"{Spread.F(simSeconds)} s" : "not found in the scenario", measured.Describe(" s"),
                    sim is { } at ? LogFinding.Compare(measured, at, 0.25) : Verdict.Inconclusive);
            }
        }

        var slots = eyeSlots.GroupBy(s => s).OrderBy(g => g.Key).Select(g => $"slot {g.Key} {g.Count()} times").ToList();
        var simSlots = AnoMech.Scenarios.Top.P5Delta.NorthSouth.Cardinals.Select(c => (uint)c.EffectIndex).ToList();
        yield return new LogFinding(Section, "Delta: the eye's map effect slot, one per cardinal, each a quarter of the time",
            SimSource.Line(DeltaState, "East's and West's"), $"slots {string.Join(", ", simSlots)} (north, east, south, west), each a quarter",
            eyeSlots.Count == 0 ? "no eye" : string.Join(", ", slots),
            eyeSlots.Count == 0 ? Verdict.NotInTheseLogs : eyeSlots.All(simSlots.Contains) ? Verdict.Matches : Verdict.Differs)
        {
            Details = eyeDetails,
        };

        var far = new Spread(farRadii);
        yield return new LogFinding(Section, "Sigma: the far towers 17 y out, the apex pair's on a compass point and the others 90 and 135 degrees round from it",
            SimSource.Line(SigmaState, "UNVERIFIED: radius 17 is assumed to match MidGlitch"), "17 y out; the apex on a compass point, the other pairs 135 and 225 degrees from it, solos 90 and 270",
            farSets == 0 ? "no far set"
                : $"{farSets} far sets, {far.Describe(" y")} out, the apex {new Spread(apexOffTheCompass).Describe(" degrees")} off a compass point and the "
                  + $"others {new Spread(farOffBearing).Describe(" degrees")} off the sim's bearings from it",
            farSets == 0 ? Verdict.NotInTheseLogs
            : farRadii.All(r => Math.Abs(r - 17) <= TowerSlack) && farOffBearing.All(o => o <= TowerBearingSlack)
              && apexOffTheCompass.All(o => o <= TowerBearingSlack) ? Verdict.Matches
            : Verdict.Differs)
        {
            Details = towerDetails,
        };
        yield return new LogFinding(Section, "Sigma: the mid towers 17 y out, each 22.5 degrees off a compass point",
            SimSource.Line(SigmaState, "MidGlitch: 6 towers on the 22.5°-offset inner ring at radius 17"), "17 y out, 22.5 degrees off the compass points",
            midSets == 0 ? "no mid set"
                : $"{midSets} mid sets, {new Spread(midRadii).Describe(" y")} out, {new Spread(midOffTheGrid).Describe(" degrees")} off the sim's bearings",
            midSets == 0 ? Verdict.NotInTheseLogs
            : midRadii.All(r => Math.Abs(r - 17) <= TowerSlack) && midOffTheGrid.All(o => o <= TowerBearingSlack) ? Verdict.Matches
            : Verdict.Differs);
    }
}
