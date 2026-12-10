using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using Parts = AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Tests;

// P3's timeline on the fight's clock, S, from Temporal Stasis's cast line: each part's literals, with the part's place on
// that clock, held against what the pulls show. Each kind of event is numbered within the part it falls in, by where the
// parts start on S. When the robots and he fall in the add phase is the party's doing, so those rows are picks.
internal sealed class TeaP3TimelinePullLogs : ITeaPullLogMeasures
{
    private const string Section = "P3 timeline";
    private const double Tolerance = 0.25;

    // A spawn reaches the client 0.1 to 0.45 s after the server makes it, and its add line is the client's.
    private const double AppearsUpTo = 0.55, AppearsFrom = -0.15;

    // A row: the event's key within its part, the call of the line that plays it, the occurrence of that call in the
    // scenario and which of the line's literals, what comes after it and where that is kept, whether the pulls show it as
    // an actor appearing, and whether its time is the party's doing. A row timed From another row's event is held to its
    // time after that event in each pull, as the sim's own lines are.
    private sealed record Row(string Key, string Name, Parts Part, string Call, int Occurrence = 1, int Literal = 1, double Plus = 0,
                              string Note = "", string? Constant = null, bool Appears = false, bool Pick = false)
    {
        public string? From { get; init; }
    }

    private const string FrozenFor = "public const float FrozenFor =";

    // When the sim tethers the orbs to their players and lets go, on S.
    private static (double At, double Until) OrbTethers
        => (TeaP3Source.Part(Parts.Inception, "Plasmaspheres.Tether").S ?? double.NaN,
            TeaP3Source.Part(Parts.Inception, "Plasmaspheres.Untether").S ?? double.NaN);

    // Too few pulls showing a line to time a row by.
    private const string OrbTethersKey = "orb tethers 1";

    private static readonly Row[] Rows =
    [
        new("Temporal Stasis cast 1", "Temporal Stasis, cast: S 0", Parts.Stasis, "TemporalStasis"),
        new("Temporal Stasis ability 1", "Temporal Stasis goes out", Parts.Stasis, "TemporalStasis", Plus: 8, Note: ", the sheet's 8 s after the cast"),
        new("futures 1", "The Stasis's futures land on the players", Parts.Stasis, "Stasis.Deal"),
        new("robots show 1", "Brute Justice and Cruise Chaser show for the Stasis", Parts.Stasis, "TheRobotsShow", Appears: true),
        new("time stands still 1", "Time stands still: Temporal Displacement on the players", Parts.Stasis, "Stasis.Freeze"),
        new("music 724 1", "The music while time stands still (724)", Parts.Stasis, "Stasis.TheWeatherAndTheTrackTurn"),
        new("Plaints 1", "The Stasis's Plaints judged", Parts.Stasis, "Stasis.Judge"),
        new("Alpha Sword 1", "The Stasis's first Alpha Sword", Parts.Stasis, "Stasis.AlphaSword"),
        new("Flarethrower 1", "The Stasis's first Flarethrower", Parts.Stasis, "Stasis.Flarethrower"),
        new("Alpha Sword 2", "The Stasis's second Alpha Sword", Parts.Stasis, "Stasis.AlphaSword", 2),
        new("Alpha Sword 3", "The Stasis's third Alpha Sword", Parts.Stasis, "Stasis.AlphaSword", 3),
        new("Flarethrower 2", "The Stasis's second Flarethrower", Parts.Stasis, "Stasis.Flarethrower", 2),
        new("untargetable 1", "He warps out after the Stasis: untargetable", Parts.Stasis, "WarpsOut"),
        new("thaw 1", "The thaw: Temporal Displacement off the players", Parts.Stasis, "Stasis.Freeze", Plus: P3Duration.FrozenFor,
            Note: $", {P3Duration.FrozenFor} s after time stands still", Constant: FrozenFor),
        new("music 725 1", "The phase's music from the thaw (725)", Parts.Stasis, "Stasis.Freeze", Plus: P3Duration.FrozenFor,
            Note: $", {P3Duration.FrozenFor} s after time stands still", Constant: FrozenFor),
        new("targetable 1", "He warps in on the main tank: targetable", Parts.Stasis, "WarpsIn"),
        new("Chastening Heat cast 1", "The first Chastening Heat, cast", Parts.Stasis, "Busters.ChasteningHeat"),
        new("Chastening Heat hit 1", "The first Chastening Heat goes off", Parts.Stasis, "Busters.ChasteningHeat", Plus: 5, Note: ", the sheet's 5 s after the cast"),
        new("Divine Spear 1", "The first Divine Spear", Parts.Stasis, "Busters.DivineSpear"),
        new("Divine Spear 2", "The second Divine Spear", Parts.Stasis, "Busters.DivineSpear", 2),
        new("Divine Spear 3", "The third Divine Spear", Parts.Stasis, "Busters.DivineSpear", 3),

        new("Inception Formation cast 1", "Inception Formation, cast", Parts.Inception, "InceptionFormation", 2),
        new("Inception Formation ability 1", "Inception Formation goes out", Parts.Inception, "InceptionFormation", 2, Plus: 4,
            Note: ", the sheet's 4 s after the cast"),
        new("untargetable 1", "He warps out after Inception Formation: untargetable", Parts.Inception, "WarpsOut", 2),
        new("Shanoa appears 1", "Shanoa appears", Parts.Inception, "ShanoaShows", Appears: true),
        new("Cruise Chaser's Inception 1", "Cruise Chaser's Inception (18545)", Parts.Inception, "CruiseChasersInception"),
        new("orbs appear 1", "The Plasmaspheres appear", Parts.Inception, "Plasmaspheres.Show", Appears: true),
        new("orb tethers 1", "The Plasmaspheres' tethers", Parts.Inception, "Plasmaspheres.Tether"),
        new("Judgment Crystal cast 1", "Judgment Crystal, cast", Parts.Inception, "JudgmentCrystal"),
        new("crystal markers 1", "The crystals' markers", Parts.Inception, "TrueHeart.Mark"),
        new("crystal drops 1", "The crystals drop", Parts.Inception, "TrueHeart.Drop"),
        new("Undying Affection 1", "Shanoa's Undying Affection", Parts.Inception, "UndyingAffection"),
        new("True Heart appears 1", "The True Heart appears", Parts.Inception, "TrueHeart.Show", Appears: true),
        new("crystals appear 1", "The crystals appear", Parts.Inception, "TrueHeart.Lay", Appears: true),
        new("orbs burst 1", "The orbs nobody set off burst", Parts.Inception, "Plasmaspheres.BurstTheRest"),
        new("Flarethrower 1", "Inception's first Flarethrower", Parts.Inception, "Inception.Flarethrower"),
        new("Flarethrower 2", "Inception's second Flarethrower", Parts.Inception, "Inception.Flarethrower", 2),
        new("Flarethrower 3", "Inception's third Flarethrower", Parts.Inception, "Inception.Flarethrower", 3),
        new("futures 1", "Inception's futures land on the players", Parts.Inception, "Inception.Deal"),
        new("Inception cast 1", "Inception, cast", Parts.Inception, "InceptionsBar"),
        new("Inception ability 1", "Inception goes out", Parts.Inception, "InceptionsBar", Plus: 5, Note: ", the sheet's 5 s after the cast"),
        new("True Heart's gift 1", "The True Heart's gift", Parts.Inception, "TrueHeart.Gift"),
        new("Plaints 1", "Inception's Plaints judged", Parts.Inception, "Inception.Judge"),
        new("Sacrament 1", "Sacrament", Parts.Inception, "Inception.Sacrament"),
        new("Super Jump cast 1", "Inception's Super Jump, cast", Parts.Inception, "Inception.SuperJump"),
        new("Super Jump landing 1", "Inception's Super Jump lands", Parts.Inception, "Inception.SuperJump", Plus: 3.9 + P3Duration.SuperJumpLandsAfterItsBar,
            Note: $", the sheet's 3.9 s and {P3Duration.SuperJumpLandsAfterItsBar} s after the cast", Constant: "public const float SuperJumpLandsAfterItsBar ="),
        new("Alpha Sword 1", "Inception's first Alpha Sword", Parts.Inception, "Inception.AlphaSword"),
        new("Alpha Sword 2", "Inception's second Alpha Sword", Parts.Inception, "Inception.AlphaSword", 2),
        new("Alpha Sword 3", "Inception's third Alpha Sword", Parts.Inception, "Inception.AlphaSword", 3),
        new("targetable 1", "He shows again in the middle: targetable", Parts.Inception, "ShowsAgainInTheMiddle"),
        new("Chastening Heat cast 1", "The second Chastening Heat, cast", Parts.Inception, "Busters.ChasteningHeat", 2),
        new("Chastening Heat hit 1", "The second Chastening Heat goes off", Parts.Inception, "Busters.ChasteningHeat", 2, Plus: 5,
            Note: ", the sheet's 5 s after the cast"),
        new("Divine Spear 1", "The fourth Divine Spear", Parts.Inception, "Busters.DivineSpear", 4),
        new("Divine Spear 2", "The fifth Divine Spear", Parts.Inception, "Busters.DivineSpear", 5),
        new("Divine Spear 3", "The sixth Divine Spear", Parts.Inception, "Busters.DivineSpear", 6),

        new("Wormhole Formation cast 1", "Wormhole Formation, cast", Parts.Wormhole, "WormholeFormation"),
        new("Wormhole Formation ability 1", "Wormhole Formation goes out", Parts.Wormhole, "WormholeFormation", Plus: 4, Note: ", the sheet's 4 s after the cast"),
        new("untargetable 1", "He leaves for Wormhole: untargetable", Parts.Wormhole, "LeavesForWormhole"),
        new("Limit Cut cast 1", "Cruise Chaser's Limit Cut, cast", Parts.Wormhole, "CruiseChasersLimitCut"),
        new("Link-up cast 1", "Link-up, cast", Parts.Wormhole, "LinkUp"),
        new("Void of Repentance cast 1", "Void of Repentance, cast", Parts.Wormhole, "VoidOfRepentance"),
        new("numbers 1", "The Limit Cut numbers", Parts.Wormhole, "wormhole.MarkTheNumbers"),
        new("Eye of the Chakram cast 1", "Eye of the Chakram, cast", Parts.Wormhole, "wormhole.EyeOfTheChakram"),
        new("Super Jump cast 1", "Wormhole's Super Jump, cast", Parts.Wormhole, "BruteJusticesSuperJump"),
        new("Cruise Chaser's hit 1", "Cruise Chaser's hit on number 1", Parts.Wormhole, "wormhole.CruiseChaserHits"),
        new("Super Jump landing 1", "Wormhole's Super Jump lands on the farthest", Parts.Wormhole, "wormhole.SuperJumpOnTheFarthest"),
        new("Sacrament 1", "Wormhole's Sacrament goes off", Parts.Wormhole, "wormhole.Sacrament", Plus: 6, Note: ", the sheet's 6 s after the cast"),
        new("Cruise Chaser's hit 2", "Cruise Chaser's hit on number 2", Parts.Wormhole, "wormhole.CruiseChaserHits", 2),
        new("ray 1", "The ray starts", Parts.Wormhole, "BruteJusticesApocalypticRay"),
        new("ray hit 1", "The ray's first hit", Parts.Wormhole, "wormhole.RayHits"),
        new("Cruise Chaser's hit 3", "Cruise Chaser's hit on number 3", Parts.Wormhole, "wormhole.CruiseChaserHits", 3),
        new("Repentance 1", "The first Repentance", Parts.Wormhole, "wormhole.Repentance"),
        new("Cruise Chaser's hit 4", "Cruise Chaser's hit on number 4", Parts.Wormhole, "wormhole.CruiseChaserHits", 4),
        new("Cruise Chaser's hit 5", "Cruise Chaser's hit on number 5", Parts.Wormhole, "wormhole.CruiseChaserHits", 5),
        new("Repentance 2", "The second Repentance", Parts.Wormhole, "wormhole.Repentance", 2),
        new("Cruise Chaser's hit 6", "Cruise Chaser's hit on number 6", Parts.Wormhole, "wormhole.CruiseChaserHits", 6),
        new("Missile Command cast 1", "Missile Command, cast", Parts.Wormhole, "MissileCommand"),
        new("Cruise Chaser's hit 7", "Cruise Chaser's hit on number 7", Parts.Wormhole, "wormhole.CruiseChaserHits", 7),
        new("Repentance 3", "The third Repentance", Parts.Wormhole, "wormhole.Repentance", 3),
        new("Incinerating Heat 1", "Incinerating Heat goes off", Parts.Wormhole, "wormhole.IncineratingHeat", Plus: 5, Note: ", the sheet's 5 s after the cast"),
        new("Cruise Chaser's hit 8", "Cruise Chaser's hit on number 8", Parts.Wormhole, "wormhole.CruiseChaserHits", 8),
        new("Enumeration markers 1", "The Enumerations' markers", Parts.Wormhole, "wormhole.MarkTheEnumerations"),
        new("targetable 1", "He warps in to the middle: targetable", Parts.Wormhole, "WarpsIn", 2),
        new("Enumerations 1", "The Enumerations", Parts.Wormhole, "wormhole.Enumerations"),

        new("Mega Holy cast 1", "The first Mega Holy, cast", Parts.Judgment, "judgment.MegaHoly"),
        new("Mega Holy cast 2", "The second Mega Holy, cast", Parts.Judgment, "judgment.MegaHoly", 2),
        new("Summon Alexander cast 1", "Summon Alexander, cast", Parts.Judgment, "judgment.SummonAlexander"),
        new("untargetable 1", "He turns untargetable with the add phase's layout", Parts.Judgment, "judgment.TheAddPhaseLayout"),
        new("J Storm 1", "J Storm", Parts.Judgment, "judgment.JStorm"),
        new("targetable 1", "He turns targetable for the add phase", Parts.Judgment, "judgment.HeAndCruiseChaserTurnTargetable"),
        new("Divine Judgment cast 1", "Divine Judgment's bar", Parts.Judgment, "judgment.DivineJudgmentsBar"),
        new("J Wave 1", "The first J Wave", Parts.Judgment, "judgment.JWave"),
        new("J Wave 2", "The second J Wave", Parts.Judgment, "judgment.JWave", 2),
        new("J Wave 3", "The third J Wave", Parts.Judgment, "judgment.JWave", 3),
        new("J Wave 4", "The fourth J Wave", Parts.Judgment, "judgment.JWave", 4),
        new("J Wave 5", "The fifth J Wave", Parts.Judgment, "judgment.JWave", 5),
        new("J Wave 6", "The sixth J Wave", Parts.Judgment, "judgment.JWave", 6),
        new("J Wave 7", "The seventh J Wave", Parts.Judgment, "judgment.JWave", 7),
        new("Cruise Chaser falls 1", "Cruise Chaser falls: untargetable", Parts.Judgment, "judgment.CruiseChaserFalls", Pick: true),
        new("J Wave 8", "The eighth J Wave", Parts.Judgment, "judgment.JWave", 8),
        new("J Wave 9", "The ninth J Wave", Parts.Judgment, "judgment.JWave", 9),
        new("J Wave 10", "The tenth J Wave", Parts.Judgment, "judgment.JWave", 10),
        new("J Wave 11", "The eleventh J Wave", Parts.Judgment, "judgment.JWave", 11),
        new("Brute Justice falls 1", "Brute Justice falls: untargetable", Parts.Judgment, "judgment.BruteJusticeFalls", Pick: true),
        new("success 1", "Divine Judgment's success as he falls", Parts.Judgment, "judgment.Success", Pick: true),
        new("countdown 1", "The countdown, cast", Parts.Judgment, "judgment.CountdownBegins") { From = "success 1" },
        new("last blow 1", "Divine Judgment's last blow", Parts.Judgment, "judgment.LastBlow") { From = "success 1" },
    ];

    // The Action sheet's cast seconds of the bars P3 plays that release as the same action.
    private static readonly IReadOnlyDictionary<uint, double> SheetCast = new Dictionary<uint, double>
    {
        [P3ActionId.TemporalStasis] = 8, [P3ActionId.ChasteningHeat] = 5, [P3ActionId.InceptionFormation] = 4, [P3ActionId.JudgmentCrystal] = 3,
        [P3ActionId.Inception] = 5, [P3ActionId.SuperJump] = 3.9, [P3ActionId.WormholeFormation] = 4, [P3ActionId.LimitCut] = 2,
        [P3ActionId.LinkUp] = 3, [P3ActionId.VoidOfRepentance] = 3, [P3ActionId.MissileCommand] = 3, [P3ActionId.MegaHoly] = 4,
        [P3ActionId.SummonAlexander] = 3, [TeaConstants.ActionId.SacramentWormhole] = 6, [TeaConstants.ActionId.IncineratingHeat] = 5,
    };

    private static readonly uint[] Futures = [TeaPlaintIds.AggravatedAssault, TeaPlaintIds.SharedSentence, TeaPlaintIds.HouseArrest, TeaPlaintIds.RestrainingOrder];
    private static readonly uint[] Plaints = [TeaPlaintIds.Obloquy, TeaPlaintIds.Severity, TeaPlaintIds.Solidarity, TeaPlaintIds.Surety];
    private static readonly uint[] Repentances = [TeaConstants.ActionId.Repentance1, TeaConstants.ActionId.Repentance2, TeaConstants.ActionId.Repentance3];
    private static readonly uint[] CruiseChasersHits = [TeaConstants.ActionId.AlphaSword, TeaConstants.ActionId.SuperBlasstyChargeP3];

    private readonly Dictionary<string, List<(string Pull, double S)>> times = [];
    private readonly List<double> releases = [];
    private readonly List<string> releaseDetails = [];
    private readonly List<uint> orbTetherIds = [];
    private readonly List<string> orbTetherDetails = [];
    private int pullsPastTheOrbTethers, pullsWithAnOrbTether;

    public void Observe(TeaPull pull)
    {
        if (TeaP3Fight.Of(pull) is not { } fight) return;
        var orbs = fight.Actors(P3ActorId.PlasmasphereBase).ToHashSet();
        var onOrbs = fight.Pull.Tethers.Where(t => fight.In(t.Time) && (orbs.Contains(t.Source) || orbs.Contains(t.Target))).ToList();
        orbTetherIds.AddRange(onOrbs.Select(t => t.Id));
        if (onOrbs.Count > 0)
            orbTetherDetails.Add($"{pull.Name}: " + string.Join(", ", onOrbs.GroupBy(t => t.Id).Select(g => $"{g.Key} x{g.Count()} from S {Spread.F(fight.S(g.Min(t => t.Time)))}")));
        var (tethered, untethered) = (OrbTethers.At, OrbTethers.Until);
        if (fight.In(fight.At(untethered)) && fight.BeforeTheWipe(fight.At(untethered)) && (pull.End is not { } end || end > fight.At(untethered)))
        {
            pullsPastTheOrbTethers++;
            if (onOrbs.Count > 0) pullsWithAnOrbTether++;
            var around = fight.Pull.Tethers.Where(t => fight.S(t.Time) is var s && s >= tethered - 1 && s <= untethered + 0.5).ToList();
            string Kind(uint actor) => ActorIds.IsPlayer(actor) ? "a player" : pull.BaseOf(actor) is { } found ? $"base {found}" : "an unknown actor";
            orbTetherDetails.Add($"{pull.Name}, past the orbs' tethers: " + (around.Count == 0 ? "no tether line from S " + Spread.F(tethered - 1) + " to " + Spread.F(untethered + 0.5)
                : string.Join(", ", around.Select(t => $"{t.Id} at S {Spread.F(fight.S(t.Time))} from {Kind(t.Source)} to {Kind(t.Target)}"))));
        }
        foreach (var (key, s) in Events(fight))
        {
            if (!times.TryGetValue(key, out var list)) times[key] = list = [];
            list.Add((pull.Name, s));
        }
        foreach (var (action, sheet) in SheetCast)
            foreach (var cast in fight.Casts(action))
            {
                if (fight.Hits(action).Where(h => h.Source == cast.Source && PullLog.Seconds(cast.Time, h.Time) is > 0 and < 30).Cast<ActHit?>().FirstOrDefault() is not { } release)
                    continue;
                var off = PullLog.Seconds(cast.Time, release.Time) - sheet;
                releases.Add(off);
                if (Math.Abs(off) > 0.1)
                    releaseDetails.Add($"{pull.Name}: {pull.ActionName(action)} at S {Spread.F(fight.S(cast.Time))}, released {Spread.F(PullLog.Seconds(cast.Time, release.Time))} s after its cast line");
            }
    }

    internal static string Key(Parts part, string key) => $"{part}: {key}";

    // Every event of the phase the pull shows before the party fell, each kind numbered within its part in the order it came.
    internal static Dictionary<string, double> Events(TeaP3Fight fight)
    {
        var events = new Dictionary<string, double>();
        void Number(string kind, IEnumerable<DateTimeOffset> at)
        {
            var counts = new Dictionary<Parts, int>();
            foreach (var time in at.Where(fight.BeforeTheWipe).Order())
            {
                var s = fight.S(time);
                var part = TeaP3Fight.PartAt(s);
                var n = counts[part] = counts.GetValueOrDefault(part) + 1;
                events[Key(part, $"{kind} {n}")] = s;
            }
        }
        IEnumerable<DateTimeOffset> Clustered(IEnumerable<DateTimeOffset> at, double window = 1) => PullLog.Clusters(at, t => t, window).Select(c => c[0]);
        IEnumerable<DateTimeOffset> Starts(params uint[] actions) => fight.Bars(actions).Select(b => b[0].Time);
        IEnumerable<DateTimeOffset> Hits(params uint[] actions) => fight.Volleys(actions).Select(v => v[0].Time);
        IEnumerable<DateTimeOffset> His(params uint[] actions) => fight.Hits(actions).Where(h => h.Source == fight.Alexander).Select(h => h.Time);
        IEnumerable<DateTimeOffset> Appearing(params uint[] bases) => Clustered(fight.Appearing(bases).Select(c => c.Time));
        IEnumerable<DateTimeOffset> Markers(params uint[] ids) => Clustered(fight.Pull.HeadMarkers.Where(m => m.Time >= fight.Zero && fight.In(m.Time) && ids.Contains(m.Id)).Select(m => m.Time));
        IEnumerable<DateTimeOffset> Music(uint bgm) => fight.Pull.Music.Where(m => m.Bgm == bgm && m.Time >= fight.Zero && fight.In(m.Time)).Select(m => m.Time);
        IEnumerable<DateTimeOffset> Falls(uint bnpcBase)
            => Starts(P3ActionId.DivineJudgment).Take(1).SelectMany(bar => fight.Actors(bnpcBase).SelectMany(actor => fight.Turns(actor, targetable: false)).Where(t => t > bar)
                .Order().Take(1));

        Number("Temporal Stasis cast", Starts(P3ActionId.TemporalStasis));
        Number("Temporal Stasis ability", His(P3ActionId.TemporalStasis));
        Number("futures", Clustered(fight.Gains(Futures).Select(s => s.Time)));
        Number("robots show", Appearing(P3ActorId.BruteJusticeBase, P3ActorId.CruiseChaserBase));
        Number("time stands still", Clustered(fight.Gains(P3StatusId.TemporalDisplacement).Select(s => s.Time)));
        // A player's statuses go with its death, so a loss on one dying then is no thaw.
        Number("thaw", Clustered(fight.Losses(P3StatusId.TemporalDisplacement).Where(s => !fight.Dying(s.Target, s.Time)).Select(s => s.Time)));
        Number("music 724", Music(P3Bgm.WhileTimeStandsStill));
        Number("music 725", Music(P3Bgm.FromTheThaw));
        Number("Plaints", Clustered(Hits(Plaints)));
        Number("Alpha Sword", Hits(P3ActionId.AlphaSword));
        Number("Flarethrower", Hits(P3ActionId.Flarethrower));
        Number("untargetable", Clustered(fight.Turns(fight.Alexander, targetable: false)));
        Number("targetable", Clustered(fight.Turns(fight.Alexander, targetable: true)));
        Number("Chastening Heat cast", Starts(P3ActionId.ChasteningHeat));
        Number("Chastening Heat hit", Hits(P3ActionId.ChasteningHeat));
        Number("Divine Spear", Hits(P3ActionId.DivineSpear));

        Number("Inception Formation cast", Starts(P3ActionId.InceptionFormation));
        Number("Inception Formation ability", His(P3ActionId.InceptionFormation));
        Number("Shanoa appears", Appearing(P3ActorId.ShanoaBase));
        Number("Cruise Chaser's Inception", Hits(P3ActionId.CruiseChasersInception));
        Number("orbs appear", Appearing(P3ActorId.PlasmasphereBase));
        var orbs = fight.Actors(P3ActorId.PlasmasphereBase).ToHashSet();
        Number("orb tethers", Clustered(fight.Pull.Tethers.Where(t => (orbs.Contains(t.Source) || orbs.Contains(t.Target)) && t.Time >= fight.Zero && fight.In(t.Time))
            .Select(t => t.Time)));
        Number("Judgment Crystal cast", Starts(P3ActionId.JudgmentCrystal));
        Number("crystal markers", Markers(P3LockonId.JudgmentCrystal));
        Number("crystal drops", Hits(P3ActionId.JudgmentCrystalDrop));
        Number("Undying Affection", Hits(P3ActionId.UndyingAffection));
        Number("True Heart appears", Appearing(P3ActorId.TrueHeartBase));
        Number("crystals appear", Appearing(P3ActorId.JudgmentCrystalBase));
        Number("orbs burst", Clustered(Hits(P3ActionId.Burst)));
        Number("Inception cast", Starts(P3ActionId.Inception));
        Number("Inception ability", His(P3ActionId.Inception));
        Number("True Heart's gift", Hits(P3ActionId.TrueHeartsGift));
        Number("Sacrament", Hits(P3ActionId.Sacrament, TeaConstants.ActionId.SacramentWormhole));
        Number("Super Jump cast", Starts(P3ActionId.SuperJump));
        Number("Super Jump landing", Hits(P3ActionId.SuperJumpLanding));

        Number("Wormhole Formation cast", Starts(P3ActionId.WormholeFormation));
        Number("Wormhole Formation ability", His(P3ActionId.WormholeFormation));
        Number("Limit Cut cast", Starts(P3ActionId.LimitCut));
        Number("Link-up cast", Starts(P3ActionId.LinkUp));
        Number("Void of Repentance cast", Starts(P3ActionId.VoidOfRepentance));
        Number("numbers", Markers([.. TeaConstants.LimitCutLockons]));
        Number("Eye of the Chakram cast", Starts(TeaConstants.ActionId.EyeOfTheChakram));
        Number("Cruise Chaser's hit", Hits(CruiseChasersHits));
        Number("ray", Hits(P3ActionId.ApocalypticRay));
        Number("ray hit", Hits(TeaConstants.ActionId.ApocalypticRayHit));
        Number("Repentance", Hits(Repentances));
        Number("Missile Command cast", Starts(P3ActionId.MissileCommand));
        Number("Incinerating Heat", Hits(TeaConstants.ActionId.IncineratingHeat));
        Number("Enumeration markers", Markers(TeaConstants.LockonId.Enumeration));
        Number("Enumerations", Hits(TeaConstants.ActionId.Enumeration));

        Number("Mega Holy cast", Starts(P3ActionId.MegaHoly));
        Number("Summon Alexander cast", Starts(P3ActionId.SummonAlexander));
        Number("J Storm", Hits(P3ActionId.JStorm));
        Number("Divine Judgment cast", Starts(P3ActionId.DivineJudgment));
        Number("J Wave", Hits(P3ActionId.JWave));
        Number("Cruise Chaser falls", Falls(P3ActorId.CruiseChaserBase));
        Number("Brute Justice falls", Falls(P3ActorId.BruteJusticeBase));
        Number("success", Hits(P3ActionId.DivineJudgmentSuccess));
        Number("countdown", Starts(P3ActionId.DivineJudgmentCountdown));
        Number("last blow", Hits(P3ActionId.DivineJudgmentsLastBlow));
        return events;
    }

    private Spread Measured(string key) => new((times.GetValueOrDefault(key) ?? []).Select(t => t.S));

    // Each pull's event after its own anchor event.
    private Spread After(string anchor, string key)
        => new((times.GetValueOrDefault(key) ?? []).Join(times.GetValueOrDefault(anchor) ?? [], t => t.Pull, a => a.Pull, (t, a) => t.S - a.S));

    private List<string> PerPull(string key)
        => times.GetValueOrDefault(key) is { Count: > 0 } list ? [string.Join("; ", list.Select(t => $"{t.Pull}: {Spread.F(t.S)}"))] : [];

    public IEnumerable<LogFinding> Findings()
    {
        foreach (var row in Rows)
        {
            var (where, s) = TeaP3Source.Part(row.Part, row.Call, row.Occurrence, row.Literal);
            var sim = s + row.Plus;
            var key = Key(row.Part, row.Key);
            var anchor = row.From is { } from ? Rows.Single(r => r.Part == row.Part && r.Key == from) : null;
            var anchorAt = anchor is null ? null : TeaP3Source.Part(anchor.Part, anchor.Call, anchor.Occurrence, anchor.Literal).S + anchor.Plus;
            // Timed from another event, the sim's own time after that event's.
            var expected = anchor is null ? sim : sim - anchorAt;
            var measured = anchor is null ? Measured(key) : After(Key(row.Part, anchor.Key), key);
            // Most pulls log no tether line on an orb, so the few that do can't time the tethers.
            var fewShowIt = row.Key == OrbTethersKey && pullsWithAnOrbTether * 2 < pullsPastTheOrbTethers;
            var verdict = expected is not { } at ? Verdict.Inconclusive
                : measured.Count == 0 ? Verdict.NotInTheseLogs
                : fewShowIt ? Verdict.Inconclusive
                : row.Pick ? Verdict.Inconclusive
                : row.Appears ? measured.Mean - at is >= AppearsFrom and <= AppearsUpTo ? Verdict.Matches : Verdict.Differs
                : LogFinding.Compare(measured, at, Tolerance);
            var after = anchor is null ? "" : $" after {anchor.Name}";
            yield return new LogFinding(Section, row.Name, row.Constant is { } constant ? TeaP3Source.Constant(constant) : where,
                sim is { } line && expected is { } gap
                    ? (anchor is null ? $"S {Spread.F(line)}" : $"{Spread.F(gap)} s{after} (S {Spread.F(line)})")
                      + $": the {row.Part} part's line at {Spread.F(line - row.Plus)}{row.Note}" + (row.Constant is null ? "" : $" ({where})")
                      + (row.Pick ? ", a pick: the party's doing" : "")
                    : "not found in the scenario",
                (anchor is null ? $"S {measured.Describe(" s")}" : $"{measured.Describe(" s")}{after}")
                + (measured.Count > 0 && expected is { } line2 ? $", {Spread.F(measured.Mean - line2, "+0.00;-0.00")} s off" : "")
                + (row.Appears ? ": an add line, which comes 0.1 to 0.45 s after the server made it" : "")
                + (row.Key == OrbTethersKey ? $", tether lines on an orb in {pullsWithAnOrbTether} of the {pullsPastTheOrbTethers} pulls that ran past them" : ""),
                verdict)
            {
                Details = PerPull(key),
            };
        }

        var seen = orbTetherIds.Distinct().Order().ToList();
        yield return new LogFinding(Section, "The id of the Plasmaspheres' tethers", TeaP3Source.Constant("public const ushort Plasmasphere = 12;"),
            $"tether {P3TetherId.Plasmasphere}, from each orb to its player",
            seen.Count == 0 ? "no tether line on an orb" : $"{orbTetherIds.Count} tether lines on an orb, of {string.Join(", ", seen)}",
            seen.Count == 0 ? Verdict.NotInTheseLogs : seen.SequenceEqual([P3TetherId.Plasmasphere]) ? Verdict.Matches : Verdict.Differs)
        {
            Details = orbTetherDetails,
        };

        var released = new Spread(releases);
        yield return new LogFinding(Section, "A bar's release after its cast line", SimSource.Line(TeaP3Source.Constants, "public const uint TemporalStasis = 18522;"),
            "the sheet's cast seconds after the cast starts, its bar ending 0.3 s before",
            released.Count == 0 ? "no bar went out" : $"{released.Describe(" s")} off the sheet's seconds, over every bar of the phase's",
            released.Count == 0 ? Verdict.NotInTheseLogs : Math.Abs(released.Mean) <= 0.05 && released.Max - released.Min <= 0.2 ? Verdict.Matches : Verdict.Differs)
        {
            Details = releaseDetails,
        };
    }
}
