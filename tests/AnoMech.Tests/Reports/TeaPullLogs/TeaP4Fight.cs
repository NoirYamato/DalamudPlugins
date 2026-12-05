using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// Ids the P4 measures read the pulls by that the sim has no name of its own for.
internal static class TeaP4LogIds
{
    public const uint WarpStart = ActionTimelineId.WarpStart;
    public const uint WarpEnd = ActionTimelineId.WarpEnd;
    public const uint Helper = TeaP1Constants.P1BNpcBaseId.Helper;

    // His ability on his own spot with no target, a few seconds before each Fate Projection.
    public const uint HisOwnAbility = 18581;
    public const uint FateProjectionBeta = 19219;

    // His model state through a Fate Calibration, and the flags three of the arena's slots take then.
    public const uint CalibrationState = 4;
    public const uint CalibrationSlots = 0x00800040;

    public static readonly uint[] FinalWord =
        [P4StatusId.ContactProhibition, P4StatusId.ContactRegulation, P4StatusId.EscapeProhibition, P4StatusId.EscapeDetection];

    public static readonly uint[] Ordained =
    [
        P4StatusId.ContactProhibitionOrdained, P4StatusId.ContactRegulationOrdained, P4StatusId.EscapeProhibitionOrdained,
        P4StatusId.EscapeDetectionOrdained,
    ];

    public static readonly uint[] Orders = [P4ActionId.OrdainedMotion, P4ActionId.OrdainedStillness];
    public static readonly uint[] AlphaOrders = [P4ActionId.AlphaMotion, P4ActionId.AlphaStillness];

    public static readonly uint[] Verdicts =
        [P4ActionId.OrdainedMotionFailed, P4ActionId.OrdainedStillnessFailed, P4ActionId.OrdainedMotionKept, P4ActionId.OrdainedStillnessKept];

    public static readonly uint[] Retributions = [P4ActionId.DivineRetributionLight, P4ActionId.DivineRetributionDark];
    public static readonly uint[] OpticalSights = [P4ActionId.OpticalSightSpread, P4ActionId.OpticalSightStack];
    public static readonly uint[] Reprobations = [P4ActionId.IndividualReprobation, P4ActionId.CollectiveReprobation];
    public static readonly uint[] ShownFirstOrders = [P4ActionId.ShownFirstMotion, P4ActionId.ShownFirstStillness];
    public static readonly uint[] ShownSecondOrders = [P4ActionId.ShownSecondMotion, P4ActionId.ShownSecondStillness];

    // The Action sheet's cast seconds of the bars P4 plays.
    public static readonly IReadOnlyDictionary<uint, double> SheetCast = new Dictionary<uint, double>
    {
        [P4ActionId.FinalWord] = 4, [P4ActionId.OrdainedMotion] = 4, [P4ActionId.OrdainedStillness] = 4, [P4ActionId.OpticalSightSpread] = 3,
        [P4ActionId.OpticalSightStack] = 3, [P4ActionId.FateProjectionAlpha] = 5, [P4ActionId.FateCalibrationAlpha] = 22,
        [P4ActionId.CapitalPunishment] = 3, [P4ActionId.Punishment] = 5, [P4ActionId.CloneFirstTell] = 1, [P4ActionId.SafeCloneTell] = 1,
    };
}

// One pull's fourth phase, from Perfect Alexander turning targetable. Its times are on the fight's own clock, P: seconds
// from his first targetable line, as the scenario's parts are laid out from it. His clones share his base, and the
// projections and clones may reach the log as memory lines alone, so actors are told apart by the base either kind of
// line names.
internal sealed class TeaP4Fight
{
    private readonly Dictionary<uint, uint> bases;

    private TeaP4Fight(TeaPull pull, DateTimeOffset zero, uint alexander, Dictionary<uint, uint> bases)
    {
        Pull = pull;
        Zero = zero;
        Alexander = alexander;
        this.bases = bases;
        Clones = bases.Where(b => b.Value == P4ActorId.PerfectAlexanderBase && b.Key != alexander).Select(b => b.Key).Order().ToList();
        Projections = pull.Objects.Where(o => o.Added && o.BaseId == P4ActorId.Projection).Select(o => (o.Actor, o.Time))
                          .Concat(pull.Combatants.Where(c => c.Added && c.BNpcBase == P4ActorId.Projection).Select(c => (c.Actor, c.Time)))
                          .Where(p => p.Time >= zero).GroupBy(p => p.Actor).Select(g => (g.Key, g.Min(p => p.Time))).OrderBy(p => p.Item2).ToList();
        Wiped = pull.Players.Any() && pull.Players.All(p => pull.Deaths.Any(d => d.Player == p && d.Raised is null))
            ? pull.Players.Max(p => pull.Deaths.Last(d => d.Player == p).Died)
            : null;
    }

    public static TeaP4Fight? Of(TeaPull pull)
    {
        var bases = new Dictionary<uint, uint>();
        foreach (var combatant in pull.Standing.Concat(pull.Combatants).Where(c => c.Added && c.BNpcBase != 0 && ActorIds.IsEnemy(c.Actor)))
            bases[combatant.Actor] = combatant.BNpcBase;
        foreach (var added in pull.StandingObjects.Concat(pull.Objects).Where(o => o.Added && o.BaseId is > 0 && ActorIds.IsEnemy(o.Actor)))
            bases.TryAdd(added.Actor, added.BaseId!.Value);
        return pull.Targetables.Where(t => t.Targetable && bases.GetValueOrDefault(t.Actor) == P4ActorId.PerfectAlexanderBase)
                   .Cast<ActTargetable?>().FirstOrDefault() is { } first
            ? new TeaP4Fight(pull, first.Time, first.Actor, bases)
            : null;
    }

    public TeaPull Pull { get; }
    public DateTimeOffset Zero { get; }
    public uint Alexander { get; }

    // His other actors, which stand hidden from the phase's start and show in each Fate Calibration.
    public IReadOnlyList<uint> Clones { get; }

    // Each projection and when it joined.
    public IReadOnlyList<(uint Actor, DateTimeOffset Added)> Projections { get; }

    // When the last of the party died, if they all did.
    public DateTimeOffset? Wiped { get; }

    public string Name => Pull.Name;

    public double P(DateTimeOffset at) => PullLog.Seconds(Zero, at);

    public DateTimeOffset At(double p) => Zero.AddSeconds(p);

    public bool BeforeTheWipe(DateTimeOffset at) => Wiped is not { } wiped || at < wiped;

    public uint? BaseOf(uint actor) => bases.TryGetValue(actor, out var found) ? found : null;

    public bool IsProjection(uint actor) => BaseOf(actor) == P4ActorId.Projection;

    public bool IsClone(uint actor) => Clones.Contains(actor);

    // Who an enemy line came from, as the sim names its casters.
    public string Kind(uint actor)
        => actor == Alexander ? "him" : IsClone(actor) ? "a clone" : IsProjection(actor) ? "a projection"
            : BaseOf(actor) == TeaP4LogIds.Helper ? "a helper" : ActorIds.IsPlayer(actor) ? "a player" : "another actor";

    // From a second before P 0.
    public IReadOnlyList<ActCast> Casts(params uint[] actions) => Pull.Casts.Where(c => actions.Contains(c.Action) && c.Time >= Zero.AddSeconds(-1)).ToList();

    public IReadOnlyList<ActHit> Hits(params uint[] actions) => Pull.Hits.Where(h => actions.Contains(h.Action) && h.Time >= Zero.AddSeconds(-1)).ToList();

    // The actions' hits, grouped into the times they went off.
    public List<List<ActHit>> Volleys(uint[] actions, double window = 0.3) => PullLog.Clusters(Hits(actions), h => h.Time, window);

    public List<List<ActHit>> Volleys(uint action, double window = 0.3) => Volleys([action], window);

    // The casts of the actions, one per bar: a cast from several actors at once is one.
    public List<List<ActCast>> Bars(params uint[] actions) => PullLog.Clusters(Casts(actions), c => c.Time, 0.3);

    public IEnumerable<ActStatus> Gains(params uint[] statuses) => Pull.Statuses.Where(s => s.Gained && s.Time >= Zero && statuses.Contains(s.Status));

    public IEnumerable<ActStatus> Losses(params uint[] statuses) => Pull.Statuses.Where(s => !s.Gained && s.Time >= Zero && statuses.Contains(s.Status));

    public IEnumerable<ActTimeline> Timelines(uint timeline, Func<uint, bool> on)
        => Pull.Timelines.Where(t => t.Timeline == timeline && t.Time >= Zero && on(t.Actor));

    // When the client dropped an actor or an object: its 04 line or its 261 Remove, whichever came first.
    public DateTimeOffset? LeftAt(uint actor, DateTimeOffset after)
        => Pull.Combatants.Where(c => !c.Added && c.Actor == actor && c.Time > after).Select(c => (DateTimeOffset?)c.Time)
               .Concat(Pull.Objects.Where(o => !o.Added && o.Actor == actor && o.Time > after).Select(o => (DateTimeOffset?)o.Time))
               .Min();

    // An actor's heading as a compass bearing: a heading faces south at 0.
    public static double Facing(double heading) => ((180 - TeaPull.Degrees(heading)) % 360 + 360) % 360;

    // The smallest difference between two bearings in degrees, 0 to 180.
    public static double Apart(double a, double b)
    {
        var d = Math.Abs(a - b) % 360;
        return d > 180 ? 360 - d : d;
    }

    public bool IsHealer(uint player) => Pull.Jobs.TryGetValue(player, out var job) && TeaP2Jobs.Healers.Contains(job);

    public string Role(uint player) => Pull.IsTank(player) ? "tank" : IsHealer(player) ? "healer" : Pull.Jobs.ContainsKey(player) ? "damage dealer" : "unknown";

    // A player's drawn spot, from a line no more than half a second off the time.
    public Vector2? Fresh(uint player, DateTimeOffset at)
        => Pull.Positions.At(player, at) is { Gap.TotalSeconds: < 0.5 } pose ? pose.Position : null;
}

// Where the plugin keeps TEA's fourth phase.
internal static class TeaP4Source
{
    public const string Constants = "AnoMech/Scenarios/Tea/TeaP4Constants.cs";
    public const string Mechanics = "AnoMech/Scenarios/Tea/TeaP4Mechanics.cs";
    public const string FinalWord = "AnoMech/Scenarios/Tea/TeaP4FinalWord.cs";
    public const string Ordained = "AnoMech/Scenarios/Tea/TeaP4Ordained.cs";
    public const string OpticalSight = "AnoMech/Scenarios/Tea/TeaP4OpticalSight.cs";
    public const string Projections = "AnoMech/Scenarios/Tea/TeaP4Projections.cs";
    public const string Busters = "AnoMech/Scenarios/Tea/TeaP4Busters.cs";
    public const string Actions = "AnoMech/Scenarios/Tea/TeaP4Actions.cs";
    public const string Plaints = "AnoMech/Scenarios/Tea/TeaPlaints.cs";
    public const string Scenario = "AnoMech/Scenarios/Tea/P4PerfectAlexander/TeaP4PerfectAlexanderScenario.cs";
    public const string State = "AnoMech/Scenarios/Tea/P4PerfectAlexander/TeaP4PerfectAlexanderState.cs";
    public const string Parts = "AnoMech/Scenarios/Tea/P4PerfectAlexander/TeaP4PerfectAlexanderParts.cs";

    // A line of a part's timeline, `fight.Call(start + 4.8f)`, and its time on the fight's clock: where the part starts on
    // it, and the line's literal-th "start +" literal.
    public static (string Where, float? P) Part(TeaP4PerfectAlexanderPart part, string call, int occurrence = 1, int literal = 1)
    {
        var (where, seconds) = SimSource.PartTime(Scenario, $"fight.{call}(start + ", occurrence, literal);
        return (where, seconds + TeaP4PerfectAlexanderParts.FightClock(part));
    }

    public static string NoHealthPlayed => SimSource.Line(Scenario, "which the timeline brings: no health is played");

    public static string NoAutoAttacksPlayed => SimSource.Line(Scenario, "His auto-attacks are not played.");

    public static string Constant(string text) => SimSource.Line(Constants, text);
}
