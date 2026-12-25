using AnoMech.Scenarios.Tea.P2Bjcc;
using Parts = AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// P2's timeline on the fight's clock, K, from J Kick's ability line: each part's literals, with the part's place on that
// clock, held against what the pulls show from J Kick to the bosses leaving.
internal sealed class TeaP2TimelinePullLogs : ITeaPullLogMeasures
{
    private const string Section = "P2 timeline";
    private const double Tolerance = 0.25;

    // A spawn reaches the client 0.1 to 0.45 s after the server makes it, and its add line is the client's.
    private const double AppearsUpTo = 0.55, AppearsFrom = -0.15;

    // What fades is off the client this long after its fade begins.
    internal const double GoneAfterItsFade = 0.5;

    // A row: the event's key in Events, the part and call of the line that plays it, the occurrence of that call in the
    // scenario, what comes after the line's literal and where that is kept, and whether the pulls show it as an actor or
    // an object appearing. A row timed From another event is held to its time after that event in each pull; a Pick is
    // the party's doing, which the sim stands in for with one time.
    private sealed record Row(string Key, string Name, TeaP2BjccPart Part, string Call, int Occurrence = 1, double Plus = 0, string Note = "",
                              string? Constant = null, bool Appears = false)
    {
        public string? From { get; init; }
        public double FromPlus { get; init; }
        public bool Pick { get; init; }
    }

    private static readonly Row[] Rows =
    [
        new("targetable 1", "Both bosses turn targetable", Parts.Chakrams, "BothTurnTargetable"),
        new("Whirlwind cast 1", "Whirlwind, cast", Parts.Chakrams, "Whirlwind"),
        new("Judgment Nisi cast 1", "Judgment Nisi, cast", Parts.Chakrams, "JudgmentNisi"),
        new("Nisi land 1", "The Final Decree Nisi land", Parts.Chakrams, "JudgmentNisi", Plus: 4 + P2Duration.NisiLandAfterItsBar,
            Note: $", the sheet's 4 s and {P2Duration.NisiLandAfterItsBar} s after it goes out", Constant: "float NisiLandAfterItsBar ="),
        new("Link-up cast 1", "Link-up, cast", Parts.Chakrams, "LinkUp"),
        new("compressed land 1", "Compressed Water and Lightning land", Parts.Chakrams, "LinkUp", Plus: 3 + P2Duration.CompressedLandAfterLinkUp,
            Note: $", the sheet's 3 s and {P2Duration.CompressedLandAfterLinkUp} s after it goes out", Constant: "float CompressedLandAfterLinkUp ="),
        new("chakrams appear 1", "The Steam Chakrams appear, with the debuffs", Parts.Chakrams, "LinkUp", Plus: 3 + P2Duration.CompressedLandAfterLinkUp,
            Note: ", spawned as the debuffs land", Constant: "float CompressedLandAfterLinkUp =", Appears: true),
        new("Eye of the Chakram cast 1", "Eye of the Chakram, cast", Parts.Chakrams, "EyeOfTheChakram"),
        new("Eye of the Chakram hit 1", "Eye of the Chakram goes off", Parts.Chakrams, "EyeOfTheChakram", Plus: 6, Note: ", the sheet's 6 s after the cast"),
        new("Optical Sight cast 1", "Optical Sight, cast", Parts.Chakrams, "OpticalSight"),
        new("Optical Sight ability 1", "Optical Sight goes out", Parts.Chakrams, "OpticalSight", Plus: 2, Note: ", the sheet's 2 s after the cast"),
        new("Hawk Blaster cast 1", "The Hawk Blasters, cast", Parts.Chakrams, "HawkBlasters"),
        new("Hawk Blaster lands 1", "The Hawk Blasters go off", Parts.Chakrams, "HawkBlasters", Plus: 5, Note: ", the sheet's 5 s after the cast"),
        new("Photon cast 1", "Photon, cast", Parts.Chakrams, "Photon"),
        new("Photon ability 1", "Photon goes out", Parts.Chakrams, "Photon", Plus: 3, Note: ", the sheet's 3 s after the cast"),
        new("Photon hits 1", "Photon's hits", Parts.Chakrams, "Photon", Plus: 3 + P2Duration.PhotonHitsAfterItsBar,
            Note: $", {P2Duration.PhotonHitsAfterItsBar} s after it goes out", Constant: "float PhotonHitsAfterItsBar ="),
        new("Spin Crusher cast 1", "Spin Crusher, cast", Parts.Chakrams, "SpinCrusher"),
        new("Spin Crusher ability 1", "Spin Crusher goes off", Parts.Chakrams, "SpinCrusher", Plus: 3, Note: ", the sheet's 3 s after the cast"),
        new("go-off 1", "The first water and lightning go off", Parts.Chakrams, "WaterAndLightningGoOff"),
        new("Resistance Down 1", "The first Resistance Downs land", Parts.Chakrams, "WaterAndLightningGoOff", Plus: P2Duration.ResistanceDownAfterItGoesOff,
            Note: $", {P2Duration.ResistanceDownAfterItGoesOff} s after", Constant: "float ResistanceDownAfterItGoesOff ="),
        new("compressed moves 1", "The first water and lightning move on", Parts.Chakrams, "WaterAndLightningGoOff", Plus: P2Duration.CompressedMovesAfterItGoesOff,
            Note: $", {P2Duration.CompressedMovesAfterItGoesOff} s after", Constant: "float CompressedMovesAfterItGoesOff ="),
        new("tornado appears 1", "The first tornado rises", Parts.Chakrams, "WaterAndLightningGoOff", Plus: P2Duration.TornadoRisesAfterTheWater,
            Note: $", {P2Duration.TornadoRisesAfterTheWater} s after the water", Constant: "float TornadoRisesAfterTheWater =", Appears: true),
        new("Missile Command cast 1", "Missile Command, cast", Parts.MissileCommand, "MissileCommand"),
        new("Missile Command ability 1", "Missile Command goes out", Parts.MissileCommand, "MissileCommand", Plus: 3, Note: ", the sheet's 3 s after the cast"),
        new("Earth Missile read 1", "The Earth Missiles' helpers are placed on the two farthest", Parts.MissileCommand, "EarthMissiles",
            Plus: -P2Duration.EarthMissilesAreReadBeforeTheirCast, Note: $", {P2Duration.EarthMissilesAreReadBeforeTheirCast} s before their cast",
            Constant: "float EarthMissilesAreReadBeforeTheirCast ="),
        new("Earth Missile cast 1", "The Earth Missiles, cast", Parts.MissileCommand, "EarthMissiles"),
        new("Earth Missile lands 1", "The Earth Missiles land", Parts.MissileCommand, "EarthMissiles", Plus: 3, Note: ", the sheet's 3 s after the cast"),
        new("sludge appears 1", "The sludge appears", Parts.MissileCommand, "EarthMissiles", Plus: 3 + P2Duration.SludgeAfterItsMissile,
            Note: $", {P2Duration.SludgeAfterItsMissile} s after its missile lands", Constant: "float SludgeAfterItsMissile =", Appears: true),
        new("markers 1", "The ice and Enumeration markers", Parts.MissileCommand, "TheMarkers"),
        new("Hidden Minefield read 1", "The minefield's helpers are placed on the two farthest", Parts.MissileCommand, "HiddenMinefield",
            Plus: -P2Duration.TheMinefieldIsReadBeforeItsCast, Note: $", {P2Duration.TheMinefieldIsReadBeforeItsCast} s before its cast",
            Constant: "float TheMinefieldIsReadBeforeItsCast ="),
        new("Hidden Minefield cast 1", "Hidden Minefield, cast", Parts.MissileCommand, "HiddenMinefield"),
        new("Hidden Minefield lands 1", "Hidden Minefield lands, the mines with it", Parts.MissileCommand, "HiddenMinefield", Plus: 3,
            Note: ", the sheet's 3 s after the cast"),
        new("Enumeration 1", "Enumeration and the Ice Missile", Parts.MissileCommand, "EnumerationsAndTheIceMissile"),
        new("small ice appears 1", "The ice's small puddle appears", Parts.MissileCommand, "EnumerationsAndTheIceMissile", Plus: P2Duration.IcePuddleAfterTheMissile,
            Note: $", {P2Duration.IcePuddleAfterTheMissile} s after the Ice Missile", Constant: "float IcePuddleAfterTheMissile =", Appears: true),
        new("small ice freezes 1", "The small puddle freezes a tornado it reaches: its gaol appears", Parts.MissileCommand, "TheSmallIceFreezes", Appears: true),
        new("large ice appears 1", "The ice grows: its large puddle appears", Parts.MissileCommand, "TheIceGrows", Appears: true),
        new("grown ice freezes 1", "The grown puddle freezes a tornado the small one did not: its gaol appears", Parts.MissileCommand, "TheGrownIceFreezes",
            Appears: true),
        new("Verdict cast 1", "Verdict, cast", Parts.Verdict, "Verdict"),
        new("go-off 2", "The second water and lightning go off", Parts.Verdict, "WaterAndLightningGoOff", 2),
        new("tornado appears 2", "The second tornado rises", Parts.Verdict, "WaterAndLightningGoOff", 2, P2Duration.TornadoRisesAfterTheWater,
            $", {P2Duration.TornadoRisesAfterTheWater} s after the water", "float TornadoRisesAfterTheWater =", true),
        new("Verdict ability 1", "Verdict goes out", Parts.Verdict, "Verdict", Plus: 4, Note: ", the sheet's 4 s after the cast"),
        new("Final Judgment 1", "The Final Judgments and Penalty III land", Parts.Verdict, "Verdict", Plus: 4 + P2Duration.FinalJudgmentAfterVerdict,
            Note: $", {P2Duration.FinalJudgmentAfterVerdict} s after Verdict goes out", Constant: "float FinalJudgmentAfterVerdict ="),
        new("Limit Cut cast 1", "Limit Cut, cast", Parts.Verdict, "LimitCut"),
        new("Flarethrower cast 1", "Flarethrower, cast", Parts.Verdict, "Flarethrower"),
        new("Limit Cut ability 1", "Limit Cut goes out", Parts.Verdict, "LimitCut", Plus: 2, Note: ", the sheet's 2 s after the cast"),
        new("invincible 1", "Cruise Chaser's Invincibility", Parts.Verdict, "LimitCut", Plus: 2 + P2Duration.InvincibleAfterLimitCut,
            Note: $", {P2Duration.InvincibleAfterLimitCut} s after Limit Cut goes out", Constant: "float InvincibleAfterLimitCut ="),
        new("Flarethrower ability 1", "Flarethrower goes out", Parts.Verdict, "Flarethrower", Plus: 3.9, Note: ", the sheet's 3.9 s after the cast"),
        new("Flarethrower cone 1", "Flarethrower's cone", Parts.Verdict, "Flarethrower", Plus: 3.9 + P2Duration.FlarethrowerConeAfterItsBar,
            Note: $", {P2Duration.FlarethrowerConeAfterItsBar} s after it goes out", Constant: "float FlarethrowerConeAfterItsBar ="),
        new("shield appears 1", "The Plasma Shield appears", Parts.Verdict, "LimitCut", Plus: 2 + P2Duration.PlasmaShieldAfterLimitCut,
            Note: $", {P2Duration.PlasmaShieldAfterLimitCut} s after Limit Cut goes out", Constant: "float PlasmaShieldAfterLimitCut =", Appears: true),
        new("invincibility ends 1", "Cruise Chaser's Invincibility ends: the shield is judged", Parts.Verdict, "ThePlasmaShieldIsJudged") { Pick = true },
        new("Whirlwind cast 2", "The second Whirlwind, cast", Parts.Verdict, "Whirlwind", 2),
        new("go-off 3", "The third water and lightning go off", Parts.Verdict, "WaterAndLightningGoOff", 3),
        new("tornado appears 3", "The third tornado rises", Parts.Verdict, "WaterAndLightningGoOff", 3, P2Duration.TornadoRisesAfterTheWater,
            $", {P2Duration.TornadoRisesAfterTheWater} s after the water", "float TornadoRisesAfterTheWater =", true),
        new("Propeller Wind cast 1", "Propeller Wind, cast", Parts.Verdict, "PropellerWind"),
        new("Propeller Wind ability 1", "Propeller Wind goes off", Parts.Verdict, "PropellerWind", Plus: 6, Note: ", the sheet's 6 s after the cast"),
        new("Gavel cast 1", "Gavel, cast", Parts.Verdict, "Gavel"),
        new("Gavel ability 1", "Gavel goes out", Parts.Verdict, "Gavel", Plus: 5, Note: ", the sheet's 5 s after the cast"),
        new("gaol leaves 1", "The gaol and the tornado standing leave after Propeller Wind", Parts.Verdict, "PropellerWind",
            Plus: 6 + P2Duration.GelidGaolFadesAfterTheWind + GoneAfterItsFade,
            Note: $", {P2Duration.GelidGaolFadesAfterTheWind} s after it goes off and a fade of {GoneAfterItsFade} s", Constant: "float GelidGaolFadesAfterTheWind =")
        {
            From = "Propeller Wind ability 1", FromPlus = 6,
        },
        new("Gavel clears 1", "Gavel's clearing: every Final Judgment comes off", Parts.Verdict, "Gavel", Plus: 5 + P2Duration.GavelClearsAfter,
            Note: $", {P2Duration.GavelClearsAfter} s after it goes out", Constant: "float GavelClearsAfter =")
        {
            From = "Gavel ability 1", FromPlus = 5,
        },
        new("Photon cast 2", "Photon 2, cast", Parts.SuperJump, "Photon", 2),
        new("Photon hits 2", "Photon 2's hits", Parts.SuperJump, "Photon", 2, 3 + P2Duration.PhotonHitsAfterItsBar,
            $", {P2Duration.PhotonHitsAfterItsBar} s after it goes out", "float PhotonHitsAfterItsBar ="),
        new("Double Rocket Punch cast 1", "Double Rocket Punch, cast", Parts.SuperJump, "DoubleRocketPunch"),
        new("Double Rocket Punch lands 1", "Double Rocket Punch goes off", Parts.SuperJump, "DoubleRocketPunch", Plus: 4, Note: ", the sheet's 4 s after the cast"),
        new("Super Jump cast 1", "Super Jump, cast", Parts.SuperJump, "SuperJump"),
        new("Super Jump lands 1", "Super Jump lands", Parts.SuperJump, "SuperJump", Plus: 3.9 + P2Duration.SuperJumpLandsAfterItsBar,
            Note: $", {P2Duration.SuperJumpLandsAfterItsBar} s after it goes out", Constant: "float SuperJumpLandsAfterItsBar ="),
        new("Apocalyptic Ray 1", "Apocalyptic Ray starts", Parts.SuperJump, "ApocalypticRay"),
        new("ray hit 1", "The ray's first hit", Parts.SuperJump, "ApocalypticRay", Plus: P2Duration.ApocalypticRayFirstHitAfterItStarts,
            Note: $", {P2Duration.ApocalypticRayFirstHitAfterItStarts} s after it starts", Constant: "float ApocalypticRayFirstHitAfterItStarts ="),
        new("bosses leave 1", "Both bosses fall and leave", Parts.SuperJump, "BothFall") { Pick = true },
    ];

    private readonly Dictionary<string, List<(string Pull, double K)>> times = [];
    private readonly List<double> releases = [];
    private readonly List<string> releaseDetails = [];

    public void Observe(TeaPull pull)
    {
        if (TeaP2Fight.Of(pull) is not { } fight) return;
        foreach (var (key, k) in Events(fight))
        {
            if (!times.TryGetValue(key, out var list)) times[key] = list = [];
            list.Add((pull.Name, k));
        }
        // A bar's release after its cast line: the sheet's cast time, as the engine plays it.
        foreach (var (action, sheet) in TeaP2LogIds.SheetCast)
            foreach (var bar in fight.Bars(action))
            {
                var cast = bar[0];
                if (fight.Hits(action).Where(h => h.Source == cast.Source && PullLog.Seconds(cast.Time, h.Time) is > 0 and < 10).Cast<ActHit?>().FirstOrDefault() is not { } release)
                    continue;
                var off = PullLog.Seconds(cast.Time, release.Time) - sheet;
                releases.Add(off);
                if (Math.Abs(off) > 0.1)
                    releaseDetails.Add($"{pull.Name}: {pull.ActionName(action)} at K {Spread.F(fight.K(cast.Time))}, released {Spread.F(PullLog.Seconds(cast.Time, release.Time))} s after its cast line");
            }
    }

    // Every event of the phase the pull shows before the party fell, each kind numbered in the order it came.
    internal static Dictionary<string, double> Events(TeaP2Fight fight)
    {
        var events = new Dictionary<string, double>();
        void Number(string key, IEnumerable<DateTimeOffset> at)
        {
            var n = 1;
            foreach (var time in at.Where(fight.BeforeTheWipe).Order()) events[$"{key} {n++}"] = fight.K(time);
        }
        IEnumerable<DateTimeOffset> Starts(uint action) => fight.Bars(action).Select(b => b[0].Time);
        IEnumerable<DateTimeOffset> Hits(uint action) => fight.Volleys(action).Select(v => v[0].Time);
        IEnumerable<DateTimeOffset> Clustered(IEnumerable<DateTimeOffset> at, double window = 1) => PullLog.Clusters(at, t => t, window).Select(c => c[0]);
        var pull = fight.Pull;
        var bosses = new[] { fight.BruteJustice, fight.CruiseChaser ?? 0 };

        Number("targetable", pull.Targetables.Where(t => t.Targetable && bosses.Contains(t.Actor) && fight.K(t.Time) is > 0 and < 10).Select(t => t.Time).Take(1));
        Number("Whirlwind cast", Starts(P2ActionId.Whirlwind));
        Number("Judgment Nisi cast", Starts(P2ActionId.JudgmentNisi));
        Number("Nisi land", fight.Gains(TeaP2LogIds.Nisi).Select(s => s.Time).Take(1));
        Number("Link-up cast", Starts(P2ActionId.LinkUp));
        Number("compressed land", fight.Gains(TeaP2LogIds.Compressed).Select(s => s.Time).Take(1));
        Number("chakrams appear", Clustered(fight.Appearing(P2BNpcBaseId.SteamChakram).Select(c => c.Time)).Take(1));
        Number("Eye of the Chakram cast", Starts(P2ActionId.EyeOfTheChakram));
        Number("Eye of the Chakram hit", Hits(P2ActionId.EyeOfTheChakram));
        Number("Optical Sight cast", Starts(P2ActionId.OpticalSight));
        Number("Optical Sight ability", Hits(P2ActionId.OpticalSight));
        Number("Hawk Blaster cast", Starts(P2ActionId.HawkBlaster));
        Number("Hawk Blaster lands", Hits(P2ActionId.HawkBlaster));
        Number("Photon cast", Starts(P2ActionId.Photon));
        Number("Photon ability", Hits(P2ActionId.Photon));
        Number("Photon hits", Hits(P2ActionId.PhotonHit));
        Number("Spin Crusher cast", Starts(P2ActionId.SpinCrusher));
        Number("Spin Crusher ability", Hits(P2ActionId.SpinCrusher));
        var goOffs = Clustered(Hits(P2ActionId.CrashingWave).Concat(Hits(P2ActionId.CrashingThunder))).ToList();
        Number("go-off", goOffs);
        var after = goOffs.Select(g => (Go: g, Resistance: fight.Gains(TeaP2LogIds.ResistanceDowns).Where(s => PullLog.Seconds(g, s.Time) is > 0.2 and < 1.5)
                                                                .Select(s => (DateTimeOffset?)s.Time).Min(),
                                       Moves: fight.Gains(TeaP2LogIds.Compressed).Where(s => PullLog.Seconds(g, s.Time) is > 0.2 and < 1.5)
                                                   .Select(s => (DateTimeOffset?)s.Time).Min())).ToList();
        for (var n = 0; n < after.Count; n++)
        {
            if (after[n].Resistance is { } down && fight.BeforeTheWipe(down)) events[$"Resistance Down {n + 1}"] = fight.K(down);
            if (after[n].Moves is { } moved && fight.BeforeTheWipe(moved)) events[$"compressed moves {n + 1}"] = fight.K(moved);
        }
        Number("tornado appears", fight.Tornadoes.Select(t => t.Appeared));
        Number("Missile Command cast", Starts(P2ActionId.MissileCommand));
        Number("Missile Command ability", Hits(P2ActionId.MissileCommand));
        Number("Earth Missile read", Placed(fight, P2ActionId.EarthMissile));
        Number("Earth Missile cast", Starts(P2ActionId.EarthMissile));
        Number("Earth Missile lands", Hits(P2ActionId.EarthMissile));
        Number("sludge appears", Clustered(fight.ObjectsAppearing(P2EObjId.Sludge).Select(o => o.Time)).Take(1));
        Number("markers", Clustered(pull.HeadMarkers.Where(m => m.Time >= fight.JKick && fight.InP2(m.Time) && m.Id is P2LockonId.Enumeration or P2LockonId.IceMissile)
                                         .Select(m => m.Time)).Take(1));
        Number("Hidden Minefield read", Placed(fight, P2ActionId.HiddenMinefield));
        Number("Hidden Minefield cast", Starts(P2ActionId.HiddenMinefield));
        Number("Hidden Minefield lands", Hits(P2ActionId.HiddenMinefield));
        var iceMissile = Hits(P2ActionId.Enumeration).Concat(Hits(P2ActionId.EarthMissileIce)).Order().Cast<DateTimeOffset?>().FirstOrDefault();
        Number("Enumeration", iceMissile is { } enumeration ? [enumeration] : []);
        Number("small ice appears", Clustered(fight.ObjectsAppearing(P2EObjId.SmallIce).Select(o => o.Time)).Take(1));
        Number("large ice appears", Clustered(fight.ObjectsAppearing(P2EObjId.LargeIce).Select(o => o.Time)).Take(1));
        // Which puddle froze the tornado is told by when its gaol came: the small one's check comes 2.3 s after the
        // missile, the grown one's 6.25 s after it.
        foreach (var gaol in fight.Appearing(P2BNpcBaseId.GelidGaol).Take(1))
            if (iceMissile is { } hit)
                Number(PullLog.Seconds(hit, gaol.Time) < 4.3 ? "small ice freezes" : "grown ice freezes", [gaol.Time]);
        Number("Verdict cast", Starts(P2ActionId.Verdict));
        Number("Verdict ability", Hits(P2ActionId.Verdict));
        Number("Final Judgment", fight.Gains(TeaP2LogIds.Judgments).Select(s => s.Time).Take(1));
        Number("Limit Cut cast", Starts(P2ActionId.LimitCut));
        Number("Limit Cut ability", Hits(P2ActionId.LimitCut));
        Number("Flarethrower cast", Starts(P2ActionId.Flarethrower));
        Number("Flarethrower ability", Hits(P2ActionId.Flarethrower));
        Number("Flarethrower cone", Hits(P2ActionId.FlarethrowerCone));
        var chaser = fight.CruiseChaser ?? 0;
        Number("invincible", fight.Gains(P2StatusId.Invincibility).Where(s => s.Target == chaser).Select(s => s.Time).Take(1));
        Number("invincibility ends", fight.Losses(P2StatusId.Invincibility).Where(s => s.Target == chaser).Select(s => s.Time).Take(1));
        Number("shield appears", fight.Appearing(P2BNpcBaseId.PlasmaShield).Select(c => c.Time).Take(1));
        Number("Propeller Wind cast", Starts(P2ActionId.PropellerWind));
        Number("Propeller Wind ability", Hits(P2ActionId.PropellerWind));
        if (Hits(P2ActionId.PropellerWind).Cast<DateTimeOffset?>().FirstOrDefault() is { } wind)
        {
            var left = fight.Appearing(P2BNpcBaseId.GelidGaol).Select(c => c.Actor).Concat(fight.Tornadoes.Select(t => t.Actor))
                            .Select(actor => fight.LeftAt(actor, wind)).OfType<DateTimeOffset>().Where(t => PullLog.Seconds(wind, t) < 8).ToList();
            if (left.Count > 0) Number("gaol leaves", [left.Min()]);
        }
        Number("Gavel cast", Starts(P2ActionId.Gavel));
        Number("Gavel ability", Hits(P2ActionId.Gavel));
        if (Hits(P2ActionId.Gavel).Cast<DateTimeOffset?>().FirstOrDefault() is { } gavel)
        {
            Number("Gavel clears", fight.Losses(TeaP2LogIds.Judgments).Where(s => PullLog.Seconds(gavel, s.Time) is > 0 and < 6 && pull.IsAlive(s.Target, s.Time))
                                        .Select(s => s.Time).Order().Take(1));
        }
        Number("Double Rocket Punch cast", Starts(P2ActionId.DoubleRocketPunch));
        Number("Double Rocket Punch lands", Hits(P2ActionId.DoubleRocketPunch));
        Number("Super Jump cast", Starts(P2ActionId.SuperJump));
        Number("Super Jump lands", Hits(P2ActionId.SuperJumpLanding));
        Number("Apocalyptic Ray", Hits(P2ActionId.ApocalypticRay));
        Number("ray hit", Hits(P2ActionId.ApocalypticRayHit).Take(1));
        if (Hits(P2ActionId.ApocalypticRay).Cast<DateTimeOffset?>().FirstOrDefault() is { } ray)
            Number("bosses leave", pull.Targetables.Where(t => !t.Targetable && bosses.Contains(t.Actor) && t.Time > ray).Select(t => t.Time).Take(1));
        return events;
    }

    // When the server placed the helpers an action is then cast from: the first placement of each cast's helper in the
    // half second before its cast line.
    private static IEnumerable<DateTimeOffset> Placed(TeaP2Fight fight, uint action)
        => fight.Bars(action).Select(bar => bar.SelectMany(cast => fight.Pull.Moves.Where(m => m.Placed && m.Actor == cast.Source
                                                                                                  && PullLog.Seconds(m.Time, cast.Time) is >= 0 and < 0.5))
                                               .Select(m => (DateTimeOffset?)m.Time).Min())
                 .OfType<DateTimeOffset>();

    private Spread Measured(string key) => new((times.GetValueOrDefault(key) ?? []).Select(t => t.K));

    // Each pull's event after its own anchor event.
    private Spread After(string anchor, string key)
        => new((times.GetValueOrDefault(key) ?? []).Join(times.GetValueOrDefault(anchor) ?? [], t => t.Pull, a => a.Pull, (t, a) => t.K - a.K));

    private List<string> PerPull(string key)
        => times.GetValueOrDefault(key) is { Count: > 0 } list ? [string.Join("; ", list.Select(t => $"{t.Pull}: {Spread.F(t.K)}"))] : [];

    public IEnumerable<LogFinding> Findings()
    {
        foreach (var row in Rows)
        {
            var (where, k) = TeaP2Source.Part(row.Part, row.Call, row.Occurrence);
            var sim = k + row.Plus;
            // Timed from another event, the sim's own time after that event's.
            var after = row.From is null ? null : sim - (k + row.FromPlus);
            var measured = row.From is { } anchor ? After(anchor, row.Key) : Measured(row.Key);
            var expected = after ?? sim;
            var verdict = expected is not { } s ? Verdict.Inconclusive
                : measured.Count == 0 ? Verdict.NotInTheseLogs
                : row.Pick ? Verdict.Inconclusive
                : row.Appears ? measured.Mean - s is >= AppearsFrom and <= AppearsUpTo ? Verdict.Matches : Verdict.Differs
                : LogFinding.Compare(measured, s, Tolerance);
            yield return new LogFinding(Section, row.Name, row.Constant is { } constant ? TeaP2Source.Constant(constant) : where,
                sim is { } at
                    ? (after is { } gap ? $"{Spread.F(gap)} s after it goes out (K {Spread.F(at)}): " : $"K {Spread.F(at)}: ")
                      + $"the {Part(row.Part)} part's line at {Spread.F(at - row.Plus)}{row.Note}" + (row.Constant is null ? "" : $" ({where})")
                      + (row.Pick ? "; a pick: the party's damage decides it in the fight" : "")
                    : "not found in the scenario",
                (row.From is null ? $"K {measured.Describe(" s")}" : $"{measured.Describe(" s")} after it")
                + (row.Appears ? ": an add line, which comes 0.1 to 0.45 s after the server made it" : "")
                + (row.From is null ? "" : ", the client dropping the actor"),
                verdict)
            {
                Details = PerPull(row.Key),
            };
        }

        var released = new Spread(releases);
        yield return new LogFinding(Section, "A bar's release after its cast line", SimSource.Line(TeaP2Source.Actions, "public static readonly EnemyAction Whirlwind ="),
            "the sheet's cast seconds after the cast starts, its bar ending 0.3 s before",
            released.Count == 0 ? "no bar went out" : $"{released.Describe(" s")} off the sheet's seconds, over every bar of the phase's",
            released.Count == 0 ? Verdict.NotInTheseLogs : Math.Abs(released.Mean) <= 0.05 && released.Max - released.Min <= 0.2 ? Verdict.Matches : Verdict.Differs)
        {
            Details = releaseDetails,
        };
    }

    private static string Part(TeaP2BjccPart part) => part switch
    {
        Parts.Chakrams => "Chakrams",
        Parts.MissileCommand => "Missile Command",
        Parts.Verdict => "Verdict",
        _ => "Super Jump",
    };
}
