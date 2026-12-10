using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Tests;

// One pull's third phase from Temporal Stasis. Its times are on the fight's own clock, S: seconds from Temporal Stasis's
// cast line, as the scenario's parts are laid out from it.
internal sealed class TeaP3Fight
{
    private TeaP3Fight(TeaPull pull, DateTimeOffset zero, uint alexander)
    {
        Pull = pull;
        Zero = zero;
        Alexander = alexander;
        Ends = TeaP4Fight.Of(pull) is { } p4 && p4.Zero > zero ? p4.Zero : null;
        var deaths = pull.Deaths.Where(d => In(d.Died)).ToList();
        Wiped = pull.Players.Any() && pull.Players.All(p => deaths.Any(d => d.Player == p && d.Raised is null))
            ? pull.Players.Max(p => deaths.Last(d => d.Player == p).Died)
            : null;
    }

    public static TeaP3Fight? Of(TeaPull pull)
        => pull.Casts.Where(c => c.Action == P3ActionId.TemporalStasis).Cast<ActCast?>().FirstOrDefault() is { } stasis
            ? new TeaP3Fight(pull, stasis.Time, stasis.Source)
            : null;

    public TeaPull Pull { get; }
    public DateTimeOffset Zero { get; }
    public uint Alexander { get; }

    // Where Perfect Alexander first turns targetable, in a pull that reaches P4: nothing from then on is P3's.
    public DateTimeOffset? Ends { get; }

    // When the last of the party died in P3, if they all did.
    public DateTimeOffset? Wiped { get; }

    // From two seconds before S 0, where the Stasis part starts, until P4 begins.
    public bool In(DateTimeOffset at) => at >= Zero.AddSeconds(-2) && (Ends is not { } ends || at < ends);

    public string Name => Pull.Name;

    public double S(DateTimeOffset at) => PullLog.Seconds(Zero, at);

    public DateTimeOffset At(double s) => Zero.AddSeconds(s);

    public bool BeforeTheWipe(DateTimeOffset at) => Wiped is not { } wiped || at < wiped;

    // Whether the player is dead or dying at the moment: fallen by half a second after it and not raised before it.
    public bool Dying(uint player, DateTimeOffset at)
        => Pull.Deaths.Any(d => d.Player == player && d.Died <= at.AddSeconds(0.5) && (d.Raised is not { } raised || raised > at));

    // Which part of the phase a moment falls in, by where each part starts on S.
    public static TeaP3AlexanderPrimePart PartAt(double s)
        => s >= TeaP3AlexanderPrimeParts.FightClock(TeaP3AlexanderPrimePart.Judgment) ? TeaP3AlexanderPrimePart.Judgment
            : s >= TeaP3AlexanderPrimeParts.FightClock(TeaP3AlexanderPrimePart.Wormhole) ? TeaP3AlexanderPrimePart.Wormhole
            : s >= TeaP3AlexanderPrimeParts.FightClock(TeaP3AlexanderPrimePart.Inception) ? TeaP3AlexanderPrimePart.Inception
            : TeaP3AlexanderPrimePart.Stasis;

    public IEnumerable<uint> Actors(uint bnpcBase)
        => Pull.Standing.Concat(Pull.Combatants).Where(c => c.Added && c.BNpcBase == bnpcBase).Select(c => c.Actor).Distinct();

    public IReadOnlyList<ActCast> Casts(params uint[] actions) => Pull.Casts.Where(c => actions.Contains(c.Action) && In(c.Time)).ToList();

    public IReadOnlyList<ActHit> Hits(params uint[] actions) => Pull.Hits.Where(h => actions.Contains(h.Action) && In(h.Time)).ToList();

    // The actions' hits, grouped into the times they went off.
    public List<List<ActHit>> Volleys(uint[] actions, double window = 0.3) => PullLog.Clusters(Hits(actions), h => h.Time, window);

    // The casts of the actions, one per bar: a cast from several actors at once is one.
    public List<List<ActCast>> Bars(params uint[] actions) => PullLog.Clusters(Casts(actions), c => c.Time, 0.3);

    public IEnumerable<ActStatus> Gains(params uint[] statuses) => Pull.Statuses.Where(s => s.Gained && In(s.Time) && statuses.Contains(s.Status));

    public IEnumerable<ActStatus> Losses(params uint[] statuses) => Pull.Statuses.Where(s => !s.Gained && In(s.Time) && statuses.Contains(s.Status));

    public IEnumerable<ActCombatant> Appearing(params uint[] bases) => Pull.Combatants.Where(c => c.Added && bases.Contains(c.BNpcBase) && In(c.Time));

    // The actor's turns targetable or untargetable from S 0 on.
    public IEnumerable<DateTimeOffset> Turns(uint actor, bool targetable)
        => Pull.Targetables.Where(t => t.Actor == actor && t.Targetable == targetable && t.Time >= Zero && In(t.Time)).Select(t => t.Time);
}

// Where the plugin keeps TEA's third phase.
internal static class TeaP3Source
{
    public const string Constants = "AnoMech/Scenarios/Tea/TeaP3Constants.cs";
    public const string Stasis = "AnoMech/Scenarios/Tea/TeaP3Stasis.cs";
    public const string Inception = "AnoMech/Scenarios/Tea/TeaP3Inception.cs";
    public const string Actions = "AnoMech/Scenarios/Tea/TeaP3Actions.cs";
    public const string DivineJudgment = "AnoMech/Scenarios/Tea/TeaP3DivineJudgment.cs";
    public const string Scenario = "AnoMech/Scenarios/Tea/P3AlexanderPrime/TeaP3AlexanderPrimeScenario.cs";

    // A line of a part's timeline, `fight.Call(start + 4.8f)` (or a local's, `wormhole.` or `judgment.`), and its time on the
    // fight's clock: where the part starts on it, and the line's literal-th "start +" literal.
    public static (string Where, float? S) Part(TeaP3AlexanderPrimePart part, string call, int occurrence = 1, int literal = 1)
    {
        var (where, seconds) = SimSource.PartTime(Scenario, Locals.Any(call.StartsWith) ? $"{call}(start + " : $"fight.{call}(start + ", occurrence, literal);
        return (where, seconds + TeaP3AlexanderPrimeParts.FightClock(part));
    }

    private static readonly string[] Locals = ["wormhole.", "judgment."];

    public static string Constant(string text) => SimSource.Line(Constants, text);
}
