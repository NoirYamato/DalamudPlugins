using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using Parts = AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// P4's timeline on the fight's clock, P, from his first targetable line: each part's literals, with the part's place on
// that clock, held against what the pulls show. Where beta begins on P is the party's doing (how soon alpha's adds fall),
// so each pull's beta events are moved onto beta's own clock first, by where that pull cast Fate Projection beta against
// the sim's; that cast, and the alpha part's end 2 s before it, are held on P alone, as a pick.
internal sealed class TeaP4TimelinePullLogs : ITeaPullLogMeasures
{
    private const string Section = "P4 timeline";
    private const double Tolerance = 0.25;

    // A spawn reaches the client 0.1 to 0.45 s after the server makes it, and its add line is the client's.
    private const double AppearsUpTo = 0.55, AppearsFrom = -0.15;

    // A row: the event's key in Events, the part and call of the line that plays it, the occurrence of that call in the
    // scenario and which of the line's literals, what comes after it and where that is kept, and whether the pulls show
    // it as an actor appearing.
    private sealed record Row(string Key, string Name, TeaP4PerfectAlexanderPart Part, string Call, int Occurrence = 1, int Literal = 1, double Plus = 0,
                              string Note = "", string? Constant = null, bool Appears = false, bool BeginsBeta = false);

    private const string BetaCast = "Fate Projection beta cast 1";

    private static readonly Row[] Rows =
    [
        new("targetable 1", "He turns targetable: P 0", Parts.FinalWord, "TurnsTargetable"),
        new("Final Word cast 1", "The Final Word, cast", Parts.FinalWord, "TheFinalWord"),
        new("Final Word ability 1", "The Final Word goes out", Parts.FinalWord, "TheFinalWord", Plus: 4, Note: ", the sheet's 4 s after the cast"),
        new("Final Word statuses 1", "The Final Word's statuses land", Parts.FinalWord, "March.DealTheFinalWord"),
        new("order cast 1", "The first order, cast", Parts.FinalWord, "OrdainedMotionOrStillness"),
        new("order ability 1", "The first order resolves: his ability", Parts.FinalWord, "Ordained.Resolve"),
        new("verdicts 1", "The first order's verdicts on the players", Parts.FinalWord, "Ordained.Resolve"),
        new("Ordain 1", "The Ordained statuses land", Parts.FinalWord, "March.Ordain"),
        new("order cast 2", "The second order, cast", Parts.FinalWord, "OrdainedMotionOrStillness", 2),
        new("order ability 2", "The second order resolves: his ability", Parts.FinalWord, "Ordained.Resolve", 2),
        new("verdicts 2", "The second order's verdicts on the players", Parts.FinalWord, "Ordained.Resolve", 2),
        new("markers 1", "The first Optical Sight's markers", Parts.FinalWord, "OpticalSight.Mark"),
        new("Optical Sight cast 1", "The first Optical Sight, cast", Parts.FinalWord, "OpticalSightBar"),
        new("Reprobation 1", "The first Reprobation", Parts.FinalWord, "OpticalSight.Reprobation"),
        new("markers 2", "The second Optical Sight's markers", Parts.FinalWord, "OpticalSight.Mark", 2),
        new("Optical Sight cast 2", "The second Optical Sight, cast", Parts.FinalWord, "OpticalSightBar", 2),
        new("Reprobation 2", "The second Reprobation", Parts.FinalWord, "OpticalSight.Reprobation", 2),
        new("own ability 1", "His ability on his own spot before Fate Projection alpha (18581)", Parts.FinalWord, "AheadOfAFateProjection"),
        new("Final Word part ends 1", "The Final Word part ends: 2 s before Fate Projection alpha's cast", Parts.FinalWord, "EndsHere"),
        new("Fate Projection alpha cast 1", "Fate Projection alpha, cast", Parts.Alpha, "FateProjectionAlpha"),
        new("Fate Projection alpha ability 1", "Fate Projection alpha goes out", Parts.Alpha, "FateProjectionAlpha", Plus: 5, Note: ", the sheet's 5 s after the cast"),
        new("arena slots set 1", "The arena's slots 1, 4 and 5 set for the Calibration", Parts.Alpha, "SetsTheFloor"),
        new("projection tethers 1", "The projections' tethers", Parts.Alpha, "Projections.Project"),
        new("projections appear 1", "The projections appear", Parts.Alpha, "Projections.Project", Literal: 2, Note: ", shown by a warp-in, spawned hidden 2 s before the tethers",
            Appears: true),
        new("his model state 1", "His model state 4", Parts.Alpha, "TakesModelState"),
        new("clones shown 1", "The clones are shown: the first warp-in on a clone", Parts.Alpha, "Clones.Spawn"),
        new("Fate Calibration alpha cast 1", "Fate Calibration alpha, cast", Parts.Alpha, "FateCalibrationAlpha"),
        new("clone tell 1", "A clone's first tell (18584), cast", Parts.Alpha, "Clones.TellTheFirstOrder"),
        new("first order shown 1", "The first order shown at the projections", Parts.Alpha, "Projections.ShowTheFirstOrder"),
        new("defamation shown 1", "The defamation shown", Parts.Alpha, "Projections.ShowTheDefamation"),
        new("shared sentence shown 1", "The Shared Sentence shown", Parts.Alpha, "Projections.ShowTheSharedSentence"),
        new("assaults shown 1", "The Aggravated Assaults shown", Parts.Alpha, "Projections.ShowTheAggravatedAssaults"),
        new("safe clone tell 1", "The safe clone's tell (18858), cast", Parts.Alpha, "Clones.TheSafeOneTells"),
        new("second order shown 1", "The second order shown at the projections", Parts.Alpha, "Projections.ShowTheSecondOrder"),
        new("cross shown 1", "The first cross shown", Parts.Alpha, "Clones.ShowTheirCrosses"),
        new("cross shown 2", "The second cross shown", Parts.Alpha, "Clones.ShowTheirCrosses", Literal: 2),
        new("cross shown 3", "The third cross shown", Parts.Alpha, "Clones.ShowTheirCrosses", Literal: 3),
        new("clones warp out 1", "The clones warp out before the Calibration goes out", Parts.Alpha, "Clones.WarpOut"),
        new("Fate Calibration alpha ability 1", "Fate Calibration alpha goes out", Parts.Alpha, "FateCalibrationAlpha", Plus: 22, Note: ", the sheet's 22 s after the cast"),
        new("clones warp in 1", "The clones warp in again", Parts.Alpha, "Clones.WarpIn"),
        new("arena slots back 1", "The arena's slots back", Parts.Alpha, "SetsTheFloor", 2),
        new("his model state back 1", "His model state back to 0", Parts.Alpha, "TakesModelState", 2),
        new("projections leave 1", "The projections leave: the Shared Sentence's", Parts.Alpha, "Projections.TheSharedSentenceLeaves"),
        new("projections leave 2", "The projections leave: the Aggravated Assaults'", Parts.Alpha, "Projections.TheAssaultsLeave"),
        new("warps out 1", "He warps out: untargetable", Parts.Alpha, "WarpsOut"),
        new("projections leave 3", "The projections leave: the rest", Parts.Alpha, "Projections.TheRestLeave"),
        new("alpha order 1", "Alpha's first order goes out", Parts.Alpha, "OrdainedAlpha"),
        new("Obloquy 1", "Plaint of Obloquy", Parts.Alpha, "ThePlaints"),
        new("Solidarity 1", "Plaint of Solidarity", Parts.Alpha, "ThePlaints", 2),
        new("Severity 1", "Plaint of Severity", Parts.Alpha, "ThePlaints", 3),
        new("alpha order 2", "Alpha's second order goes out", Parts.Alpha, "OrdainedAlpha", 2),
        new("cross fires 1", "The first cross fires", Parts.Alpha, "Clones.FireTheirCrosses"),
        new("cross fires 2", "The second cross fires", Parts.Alpha, "Clones.FireTheirCrosses", Literal: 2),
        new("cross fires 3", "The third cross fires", Parts.Alpha, "Clones.FireTheirCrosses", Literal: 3),
        new("clones leave 1", "The clones leave: their warp-out after the crosses", Parts.Alpha, "Clones.WarpOut", 2),
        new("warps in 1", "He warps back in: targetable", Parts.Alpha, "WarpsIn"),
        new("Capital Punishment cast 1", "Ordained Capital Punishment, cast", Parts.Alpha, "Busters.CapitalPunishment"),
        new("Capital Punishment ability 1", "Ordained Capital Punishment goes out", Parts.Alpha, "Busters.CapitalPunishment", Plus: 3, Note: ", the sheet's 3 s after the cast"),
        new("Capital Punishment hit 1", "Capital Punishment's first hit", Parts.Alpha, "Busters.CapitalPunishment", Plus: 3 + P4Duration.CapitalPunishmentHits[0],
            Note: $", {P4Duration.CapitalPunishmentHits[0]} s after its ability", Constant: "float[] CapitalPunishmentHits ="),
        new("Capital Punishment hit 2", "Capital Punishment's second hit", Parts.Alpha, "Busters.CapitalPunishment", Plus: 3 + P4Duration.CapitalPunishmentHits[1],
            Note: $", {P4Duration.CapitalPunishmentHits[1]} s after its ability", Constant: "float[] CapitalPunishmentHits ="),
        new("Capital Punishment hit 3", "Capital Punishment's third hit", Parts.Alpha, "Busters.CapitalPunishment", Plus: 3 + P4Duration.CapitalPunishmentHits[2],
            Note: $", {P4Duration.CapitalPunishmentHits[2]} s after its ability", Constant: "float[] CapitalPunishmentHits ="),
        new("Punishment cast 1", "Ordained Punishment, cast", Parts.Alpha, "Busters.Punishment"),
        new("Punishment hit 1", "Ordained Punishment goes off", Parts.Alpha, "Busters.Punishment", Plus: 5, Note: ", the sheet's 5 s after the cast"),
        new("own ability 2", "His ability on his own spot before Fate Projection beta (18581)", Parts.Alpha, "AheadOfAFateProjection", 2),
        new("alpha part ends 1", "The alpha part ends: 2 s before Fate Projection beta's cast", Parts.Alpha, "EndsHere", 2, BeginsBeta: true),
        new(BetaCast, "Fate Projection beta, cast: where beta begins on P", Parts.Beta, "FateProjectionBeta", BeginsBeta: true),
        new("Fate Projection beta ability 1", "Fate Projection beta goes out", Parts.Beta, "FateProjectionBeta", Plus: 5, Note: ", the sheet's 5 s after the cast"),
        new("beta arena slots set 1", "Beta: the arena's slots 1, 4 and 5 set for the Calibration", Parts.Beta, "SetsTheFloor", 3),
        new("projection tethers 2", "Beta: the projections' tethers", Parts.Beta, "Projections.Project", 2),
        new("projections appear 2", "Beta: the projections appear", Parts.Beta, "Projections.Project", 2, Literal: 2,
            Note: ", shown by a warp-in, spawned hidden 2 s before the tethers", Appears: true),
        new("beta his model state 1", "Beta: his model state 4", Parts.Beta, "TakesModelState", 3),
        new("beta clones shown 1", "Beta: the clones warp in where alpha left them", Parts.Beta, "Clones.WarpIn", 2),
        new("Fate Calibration beta cast 1", "Fate Calibration beta, cast", Parts.Beta, "FateCalibrationBeta"),
        new("futures between projections 1", "Beta: the tethers between projections", Parts.Beta, "Projections.TetherFutures"),
        new("dark resolve shown 1", "Beta: the dark long's resolve shown", Parts.Beta, "Projections.ShowDarkResolve"),
        new("dark resolve shown 2", "Beta: the dark short's resolve shown", Parts.Beta, "Projections.ShowDarkResolve", 2),
        new("light resolve shown 1", "Beta: the light pair's resolves shown", Parts.Beta, "Projections.ShowLightResolve"),
        new("shared sentence shown 2", "Beta: the Shared Sentence shown", Parts.Beta, "Projections.ShowSharedSentence"),
        new("shown J Jumps 1", "Beta: the J Jumps shown", Parts.Beta, "Clones.ShowJJumps"),
        new("shown Optical Sight 1", "Beta: Optical Sight shown", Parts.Beta, "Clones.ShowOpticalSight"),
        new("shown Reprobation 1", "Beta: the Reprobation shown", Parts.Beta, "Projections.ShowReprobation"),
        new("beta projections leave 1", "Beta: the projections leave: the dark long's", Parts.Beta, "Projections.Leave"),
        new("beta projections leave 2", "Beta: the projections leave: both pairs' others", Parts.Beta, "Projections.Leave", 2),
        new("beta projections leave 3", "Beta: the projections leave: the Shared Sentence's", Parts.Beta, "Projections.Leave", 3),
        new("beta projections leave 4", "Beta: the projections leave: the dark nothing's", Parts.Beta, "Projections.Leave", 4),
        new("shown Radiant Sacrament 1", "Beta: Radiant Sacrament shown", Parts.Beta, "Clones.ShowRadiantSacrament"),
        new("beta clones warp out 1", "Beta: the clones warp out before the Calibration goes out", Parts.Beta, "Clones.WarpOut", 3),
        new("beta projections leave 5", "Beta: the projections leave: the beacons'", Parts.Beta, "Projections.Leave", 5),
        new("beta clones back 1", "Beta: the clones stood back on their bearings", Parts.Beta, "Clones.ReturnToTheirBearings"),
        new("Fate Calibration beta ability 1", "Fate Calibration beta goes out", Parts.Beta, "FateCalibrationBeta", Plus: 35, Note: ", the sheet's 35 s after the cast"),
        new("beta clones warp in 1", "Beta: the clones warp in again", Parts.Beta, "Clones.WarpIn", 3),
        new("beta arena slots back 1", "Beta: the arena's slots back", Parts.Beta, "SetsTheFloor", 4),
        new("beta his model state back 1", "Beta: his model state back to 0", Parts.Beta, "TakesModelState", 4),
        new("beta warps out 1", "Beta: he warps out: untargetable", Parts.Beta, "WarpsOut", 2),
        new("Ordain 2", "Beta: the Ordained statuses land", Parts.Beta, "March.Ordain", 2),
        new("futures on the players 1", "Beta: House Arrest and Restraining Order on the players, tethered", Parts.Beta, "BetaPlaints"),
        new("futures off 1", "Beta: House Arrest and Restraining Order off the living", Parts.Beta, "BetaPlaints", Literal: 2),
        new("Solidarity 2", "Beta: Plaint of Solidarity", Parts.Beta, "ThePlaints", 4),
        new("Surety 1", "Beta: Plaint of Surety", Parts.Beta, "ThePlaints", 4),
        new("J Jumps 1", "Beta: the J Jumps", Parts.Beta, "Clones.JJumps"),
        new("beta Optical Sight visual 1", "Beta: Optical Sight's visual from the north clone", Parts.Beta, "Clones.OpticalSightVisual"),
        new("Reprobation 3", "Beta: the Reprobation", Parts.Beta, "BetaReprobation"),
        new("Radiant Sacrament 1", "Beta: Radiant Sacrament", Parts.Beta, "Clones.RadiantSacrament"),
        new("beta clones leave 1", "Beta: the clones leave: their warp-out after Radiant Sacrament", Parts.Beta, "Clones.WarpOut", 4),
        new("beta warps in 1", "Beta: he warps back in: targetable", Parts.Beta, "WarpsIn", 2),
    ];

    private readonly Dictionary<string, List<(string Pull, double P)>> times = [];
    private readonly List<double> releases = [];
    private readonly List<string> releaseDetails = [];

    public void Observe(TeaPull pull)
    {
        if (TeaP4Fight.Of(pull) is not { } fight) return;
        var events = Events(fight);
        foreach (var (key, measured) in events)
        {
            var p = measured;
            if (OnBetasClock.Contains(key))
            {
                if (!events.TryGetValue(BetaCast, out var cast) || SimBetaCast is not { } simCast) continue;
                p -= cast - simCast;
            }
            if (!times.TryGetValue(key, out var list)) times[key] = list = [];
            list.Add((pull.Name, p));
        }
        foreach (var (action, sheet) in TeaP4LogIds.SheetCast)
            foreach (var cast in fight.Casts(action))
            {
                if (fight.Hits(action).Where(h => h.Source == cast.Source && PullLog.Seconds(cast.Time, h.Time) is > 0 and < 30).Cast<ActHit?>().FirstOrDefault() is not { } release)
                    continue;
                var off = PullLog.Seconds(cast.Time, release.Time) - sheet;
                releases.Add(off);
                if (Math.Abs(off) > 0.1)
                    releaseDetails.Add($"{pull.Name}: {pull.ActionName(action)} at P {Spread.F(fight.P(cast.Time))}, released {Spread.F(PullLog.Seconds(cast.Time, release.Time))} s after its cast line");
            }
    }

    // Every event of the phase the pull shows before the party fell, each kind numbered in the order it came.
    internal static Dictionary<string, double> Events(TeaP4Fight fight)
    {
        var events = new Dictionary<string, double>();
        void Number(string key, IEnumerable<DateTimeOffset> at)
        {
            var n = 1;
            foreach (var time in at.Where(fight.BeforeTheWipe).Order()) events[$"{key} {n++}"] = fight.P(time);
        }
        IEnumerable<DateTimeOffset> Starts(params uint[] actions) => fight.Bars(actions).Select(b => b[0].Time);
        IEnumerable<DateTimeOffset> Hits(params uint[] actions) => fight.Volleys(actions).Select(v => v[0].Time);
        IEnumerable<DateTimeOffset> His(params uint[] actions) => fight.Volleys(actions).Select(v => v.Where(h => h.Source == fight.Alexander).Select(h => (DateTimeOffset?)h.Time).Min()).OfType<DateTimeOffset>();
        IEnumerable<DateTimeOffset> Clustered(IEnumerable<DateTimeOffset> at, double window = 1) => PullLog.Clusters(at, t => t, window).Select(c => c[0]);
        var pull = fight.Pull;

        Number("targetable", [fight.Zero]);
        Number("Final Word cast", Starts(P4ActionId.FinalWord));
        Number("Final Word ability", Hits(P4ActionId.FinalWord));
        Number("Final Word statuses", Clustered(fight.Gains(TeaP4LogIds.FinalWord).Select(s => s.Time)));
        Number("order cast", Starts(TeaP4LogIds.Orders));
        Number("order ability", His(TeaP4LogIds.Orders));
        Number("verdicts", Hits(TeaP4LogIds.Verdicts));
        Number("Ordain", Clustered(fight.Gains(TeaP4LogIds.Ordained).Select(s => s.Time)));
        Number("markers", Clustered(pull.HeadMarkers.Where(m => m.Time >= fight.Zero && m.Id is P4LockonId.Spread or P4LockonId.Stack).Select(m => m.Time)));
        Number("Optical Sight cast", Starts(TeaP4LogIds.OpticalSights));
        Number("Reprobation", Hits(TeaP4LogIds.Reprobations));
        var projectionAlpha = Starts(P4ActionId.FateProjectionAlpha).Cast<DateTimeOffset?>().FirstOrDefault();
        Number("own ability", His(TeaP4LogIds.HisOwnAbility));
        if (projectionAlpha is { } fpa) Number("Final Word part ends", [fpa.AddSeconds(-2)]);
        Number("Fate Projection alpha cast", Starts(P4ActionId.FateProjectionAlpha));
        Number("Fate Projection alpha ability", His(P4ActionId.FateProjectionAlpha));
        Number("projection tethers", Clustered(pull.Tethers.Where(t => t.Id == P4TetherId.Projection && t.Time >= fight.Zero).Select(t => t.Time)));
        Number("projections appear", Clustered(fight.Projections.Select(p => p.Added)));
        Number("Fate Calibration alpha cast", Starts(P4ActionId.FateCalibrationAlpha));
        Number("Fate Calibration alpha ability", His(P4ActionId.FateCalibrationAlpha));
        if (projectionAlpha is { } from)
        {
            var shown = Clustered(fight.Timelines(TeaP4LogIds.WarpEnd, fight.IsClone).Where(t => t.Time > from).Select(t => t.Time)).ToList();
            Number("clones shown", shown.Take(1));
            Number("clones warp in", shown.Skip(1).Take(1));
            if (shown.Count > 1)
                Number("clones warp out", fight.Timelines(TeaP4LogIds.WarpStart, fight.IsClone).Where(t => t.Time > shown[0] && t.Time < shown[1]).Select(t => t.Time).Take(1));
            Number("projections leave", Clustered(fight.Projections.Select(p => fight.LeftAt(p.Actor, p.Added)).OfType<DateTimeOffset>().Where(t => t > from), 0.2).Take(3));
            Number("warps out", pull.Targetables.Where(t => !t.Targetable && t.Actor == fight.Alexander && t.Time > from).Select(t => t.Time).Take(1));
            var calibrating = PullLog.Clusters(pull.MapEffects.Where(m => m.Time > from && m.Flags == TeaP4LogIds.CalibrationSlots), m => m.Time, 1).FirstOrDefault();
            if (calibrating is { Count: > 0 })
            {
                Number("arena slots set", [calibrating[0].Time]);
                var slots = calibrating.Select(m => m.Slot).ToHashSet();
                Number("arena slots back", pull.MapEffects.Where(m => m.Time > calibrating[^1].Time && slots.Contains(m.Slot)).Select(m => m.Time).Take(1));
            }
            var states = pull.ModelStates.Where(m => m.Actor == fight.Alexander && m.Time > from).ToList();
            if (states.FirstOrDefault(m => m.State == TeaP4LogIds.CalibrationState) is { } calibrationState)
            {
                Number("his model state", [calibrationState.Time]);
                Number("his model state back", states.Where(m => m.Time > calibrationState.Time && m.State == 0).Select(m => m.Time).Take(1));
            }
        }
        Number("clone tell", Starts(P4ActionId.CloneFirstTell));
        Number("first order shown", Hits(TeaP4LogIds.ShownFirstOrders));
        Number("defamation shown", Hits(P4ActionId.ShownDefamation));
        Number("shared sentence shown", Hits(P4ActionId.ShownSharedSentence));
        Number("assaults shown", Hits(P4ActionId.ShownAssault));
        Number("safe clone tell", Starts(P4ActionId.SafeCloneTell));
        Number("second order shown", Hits(TeaP4LogIds.ShownSecondOrders));
        Number("cross shown", Hits(P4ActionId.ShownCross));
        Number("alpha order", Hits(TeaP4LogIds.AlphaOrders));
        Number("Obloquy", Hits(TeaPlaintIds.Obloquy));
        Number("Solidarity", Hits(TeaPlaintIds.Solidarity));
        Number("Severity", Hits(TeaPlaintIds.Severity));
        var crosses = Hits(P4ActionId.Sacrament).ToList();
        Number("cross fires", crosses);
        if (crosses.Count > 0)
        {
            Number("clones leave", fight.Timelines(TeaP4LogIds.WarpStart, fight.IsClone).Where(t => t.Time > crosses[Math.Min(2, crosses.Count - 1)]).Select(t => t.Time).Take(1));
            if (pull.Targetables.Where(t => !t.Targetable && t.Actor == fight.Alexander && t.Time < crosses[0]).Select(t => (DateTimeOffset?)t.Time).LastOrDefault() is { } outAt)
                Number("warps in", pull.Targetables.Where(t => t.Targetable && t.Actor == fight.Alexander && t.Time > outAt).Select(t => t.Time).Take(1));
        }
        Number("Capital Punishment cast", Starts(P4ActionId.CapitalPunishment));
        Number("Capital Punishment ability", Hits(P4ActionId.CapitalPunishment));
        Number("Capital Punishment hit", Hits(P4ActionId.CapitalPunishmentHit));
        Number("Punishment cast", Starts(P4ActionId.Punishment));
        Number("Punishment hit", Hits(P4ActionId.Punishment));
        Number("alpha part ends", Starts(TeaP4LogIds.FateProjectionBeta).Take(1).Select(t => t.AddSeconds(-2)));
        Number("Fate Projection beta cast", Starts(P4ActionId.FateProjectionBeta));
        Number("Fate Projection beta ability", His(P4ActionId.FateProjectionBeta));
        Number("Fate Calibration beta cast", Starts(P4ActionId.FateCalibrationBeta));
        Number("Fate Calibration beta ability", His(P4ActionId.FateCalibrationBeta));
        if (Starts(P4ActionId.FateProjectionBeta).Cast<DateTimeOffset?>().FirstOrDefault() is { } fpb)
        {
            var shown = Clustered(fight.Timelines(TeaP4LogIds.WarpEnd, fight.IsClone).Where(t => t.Time > fpb).Select(t => t.Time)).ToList();
            Number("beta clones shown", shown.Take(1));
            Number("beta clones warp in", shown.Skip(1).Take(1));
            if (shown.Count > 1)
                Number("beta clones warp out", fight.Timelines(TeaP4LogIds.WarpStart, fight.IsClone).Where(t => t.Time > shown[0] && t.Time < shown[1]).Select(t => t.Time).Take(1));
            var placed = fight.Clones.Select(clone => pull.Moves.Where(m => m.Actor == clone && m.Placed && m.Time > fpb).Select(m => m.Time).ToList()).ToList();
            Number("beta clones back", Clustered(placed.Where(times => times.Count > 1).Select(times => times[1])).Take(1));
            Number("beta projections leave", Clustered(fight.Projections.Where(p => p.Added > fpb).Select(p => fight.LeftAt(p.Actor, p.Added)).OfType<DateTimeOffset>(), 0.2));
            Number("beta warps out", pull.Targetables.Where(t => !t.Targetable && t.Actor == fight.Alexander && t.Time > fpb).Select(t => t.Time).Take(1));
            var calibrating = PullLog.Clusters(pull.MapEffects.Where(m => m.Time > fpb && m.Flags == TeaP4LogIds.CalibrationSlots), m => m.Time, 1).FirstOrDefault();
            if (calibrating is { Count: > 0 })
            {
                Number("beta arena slots set", [calibrating[0].Time]);
                var slots = calibrating.Select(m => m.Slot).ToHashSet();
                Number("beta arena slots back", pull.MapEffects.Where(m => m.Time > calibrating[^1].Time && slots.Contains(m.Slot)).Select(m => m.Time).Take(1));
            }
            var states = pull.ModelStates.Where(m => m.Actor == fight.Alexander && m.Time > fpb).ToList();
            if (states.FirstOrDefault(m => m.State == TeaP4LogIds.CalibrationState) is { } calibrationState)
            {
                Number("beta his model state", [calibrationState.Time]);
                Number("beta his model state back", states.Where(m => m.Time > calibrationState.Time && m.State == 0).Select(m => m.Time).Take(1));
            }
            Number("futures on the players", Clustered(fight.Gains(TeaPlaintIds.HouseArrest, TeaPlaintIds.RestrainingOrder).Where(s => s.Time > fpb).Select(s => s.Time)));
            Number("futures off", Clustered(fight.Losses(TeaPlaintIds.HouseArrest, TeaPlaintIds.RestrainingOrder)
                .Where(s => s.Time > fpb && pull.IsAlive(s.Target, s.Time)).Select(s => s.Time)));
            if (pull.Targetables.Where(t => !t.Targetable && t.Actor == fight.Alexander && t.Time > fpb).Select(t => (DateTimeOffset?)t.Time).FirstOrDefault() is { } away)
                Number("beta warps in", pull.Targetables.Where(t => t.Targetable && t.Actor == fight.Alexander && t.Time > away).Select(t => t.Time).Take(1));
            var radiant = Hits(P4ActionId.RadiantSacrament).Where(t => t > fpb).Take(1).ToList();
            if (radiant.Count > 0)
                Number("beta clones leave", fight.Timelines(TeaP4LogIds.WarpStart, fight.IsClone).Where(t => t.Time > radiant[0]).Select(t => t.Time).Take(1));
        }
        Number("futures between projections", Clustered(pull.Tethers.Where(t => (t.Id is P4TetherId.HouseArrest or P4TetherId.RestrainingOrder) && fight.IsProjection(t.Source))
            .Select(t => t.Time)));
        Number("dark resolve shown", Hits(P4ActionId.ShownDarkResolve));
        Number("light resolve shown", Hits(P4ActionId.ShownLightResolve));
        Number("shown J Jumps", Hits(P4ActionId.ShownJJump));
        Number("shown Optical Sight", Hits(P4ActionId.ShownOpticalSightSpread, P4ActionId.ShownOpticalSightStack));
        Number("shown Reprobation", Hits(P4ActionId.ShownIndividualReprobation, P4ActionId.ShownCollectiveReprobation));
        Number("shown Radiant Sacrament", Hits(P4ActionId.ShownRadiantSacrament));
        Number("Surety", Hits(TeaPlaintIds.Surety));
        Number("J Jumps", Hits(P4ActionId.JJump));
        Number("beta Optical Sight visual", Hits(P4ActionId.BetaOpticalSightSpread, P4ActionId.BetaOpticalSightStack));
        Number("Radiant Sacrament", Hits(P4ActionId.RadiantSacrament));
        return events;
    }

    private static readonly HashSet<string> OnBetasClock = Rows.Where(row => row.Part == Parts.Beta && !row.BeginsBeta).Select(row => row.Key).ToHashSet();

    private static readonly float? SimBetaCast = TeaP4Source.Part(Parts.Beta, "FateProjectionBeta").P;

    private Spread Measured(string key) => new((times.GetValueOrDefault(key) ?? []).Select(t => t.P));

    private List<string> PerPull(string key)
        => times.GetValueOrDefault(key) is { Count: > 0 } list ? [string.Join("; ", list.Select(t => $"{t.Pull}: {Spread.F(t.P)}"))] : [];

    public IEnumerable<LogFinding> Findings()
    {
        foreach (var row in Rows)
        {
            var (where, p) = TeaP4Source.Part(row.Part, row.Call, row.Occurrence, row.Literal);
            var sim = p + row.Plus;
            var measured = Measured(row.Key);
            var verdict = sim is not { } s ? Verdict.Inconclusive
                : measured.Count == 0 ? Verdict.NotInTheseLogs
                : row.BeginsBeta ? Verdict.Inconclusive
                : row.Appears ? measured.Mean - s is >= AppearsFrom and <= AppearsUpTo ? Verdict.Matches : Verdict.Differs
                : LogFinding.Compare(measured, s, Tolerance);
            yield return new LogFinding(Section, row.Name, row.Constant is { } constant ? TeaP4Source.Constant(constant) : where,
                sim is { } at
                    ? $"P {Spread.F(at)}: the {Part(row.Part)} part's line at {Spread.F(at - row.Plus)}{row.Note}" + (row.Constant is null ? "" : $" ({where})")
                      + (row.BeginsBeta ? ", a pick: where beta begins on P is the party's doing" : "")
                    : "not found in the scenario",
                (OnBetasClock.Contains(row.Key) ? "on beta's own clock, put on P by the sim's beta: " : "") + $"P {measured.Describe(" s")}" + (measured.Count > 0 && sim is { } at2 ? $", {Spread.F(measured.Mean - at2, "+0.00;-0.00")} s off" : "")
                + (row.Appears ? ": an add line, which comes 0.1 to 0.45 s after the server made it" : ""),
                verdict)
            {
                Details = PerPull(row.Key),
            };
        }

        var released = new Spread(releases);
        yield return new LogFinding(Section, "A bar's release after its cast line", SimSource.Line(TeaP4Source.Constants, "public const uint FinalWord = 18557;"),
            "the sheet's cast seconds after the cast starts, its bar ending 0.3 s before",
            released.Count == 0 ? "no bar went out" : $"{released.Describe(" s")} off the sheet's seconds, over every bar of the phase's",
            released.Count == 0 ? Verdict.NotInTheseLogs : Math.Abs(released.Mean) <= 0.05 && released.Max - released.Min <= 0.2 ? Verdict.Matches : Verdict.Differs)
        {
            Details = releaseDetails,
        };
    }

    private static string Part(TeaP4PerfectAlexanderPart part) => part switch
    {
        Parts.FinalWord => "Final Word",
        Parts.Beta => "beta",
        _ => "alpha",
    };
}
