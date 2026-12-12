using AnoMech.Scenarios.Ucob;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Tests;

// One UCoB pull read into typed events, with what the timeline measures ask of it: the times of a cast's bars, of an
// ability's uses, of a head marker or a tether going out, of an enemy turning targetable and of an actor or an object
// appearing. Lines a moment apart count as one: the helpers that cast together, or the players one marker lands on,
// share a time. The lines are read on the stamps ACT gave them, those written from the client's memory (the combat
// flag, an actor's or an object's appearing) not moved onto the packets' clock: the scenarios' times were measured so.
internal sealed class UcobPull : PullLog
{
    // Lines this close are one event: the helpers' lines of one cast can come a few packets apart.
    public const double Together = 0.2;

    private readonly Dictionary<uint, uint> bases = [];

    // Every list asked for, kept: the timelines ask for the same few hundreds of times per pull.
    private readonly Dictionary<string, List<DateTimeOffset>> kept = [];

    public UcobPull(ActPull pull) : base(pull, standing: true)
    {
        foreach (var combatant in Read(StandingLines, ActCombatant.From).Concat(Combatants).Where(c => c.Added && ActorIds.IsEnemy(c.Actor)))
            bases[combatant.Actor] = combatant.BNpcBase;
    }

    // A combat segment where nothing of the fight cast or used an ability is no pull.
    public bool TheFightActed => Casts.Any(c => ActorIds.IsEnemy(c.Source)) || Hits.Any(h => ActorIds.IsEnemy(h.Source));

    public string Lasted => End is { } end ? $"{Spread.F(Seconds(Start, end), "0")} s" : "to the log's end";

    // The phase the pull got to, by the first cast or ability of each.
    public string Reached
        => FirstOf(ActionId.MornAfah, ActionId.AkhMorn) is not null ? "P5"
            : FirstOf(ActionId.BahamutPrimesFavor) is not null ? "P4"
            : FirstOf(ActionId.SeventhUmbralEra) is not null ? "P3"
            : FirstOf(ActionId.RavenDive, ActionId.IronChariot, ActionId.LunarDynamo, ActionId.Ravensbeak) is not null ? "P2"
            : "P1";

    public uint? BaseOf(uint actor) => bases.TryGetValue(actor, out var found) ? found : null;

    // When the action's bar started, each time.
    public List<DateTimeOffset> Bars(params uint[] actions)
        => Kept($"bars {string.Join(',', actions)}", () => Apart(Casts.Where(c => actions.Contains(c.Action)).Select(c => c.Time)));

    // When the action went off, each time: its first target's line, or its one line when it hit nobody.
    public List<DateTimeOffset> Uses(params uint[] actions)
        => Kept($"uses {string.Join(',', actions)}", () => Apart(Hits.Where(h => actions.Contains(h.Action) && h.TargetIndex == 0).Select(h => h.Time)));

    // Each use, however close to the last: single-target uses a few hundredths of a second apart.
    public List<DateTimeOffset> UsesOneByOne(uint action)
        => Hits.Where(h => h.Action == action && h.TargetIndex == 0).Select(h => h.Time).Order().ToList();

    // Each use by one actor's base.
    public List<DateTimeOffset> UsesBy(uint bnpcBase, uint action)
        => Apart(Hits.Where(h => h.Action == action && h.TargetIndex == 0 && BaseOf(h.Source) == bnpcBase).Select(h => h.Time));

    public List<DateTimeOffset> Markers(uint id) => Kept($"markers {id}", () => Apart(HeadMarkers.Where(m => m.Id == id).Select(m => m.Time)));

    public List<DateTimeOffset> TethersOf(uint id) => Kept($"tethers {id}", () => Apart(Tethers.Where(t => t.Id == id).Select(t => t.Time)));

    // When an enemy of the base turned targetable, or untargetable.
    public List<DateTimeOffset> Turns(uint bnpcBase, bool targetable)
        => Kept($"turns {bnpcBase} {targetable}", () => Apart(Targetables.Where(t => t.Targetable == targetable && BaseOf(t.Actor) == bnpcBase).Select(t => t.Time)));

    // When an actor that cast the action turned targetable, or untargetable.
    public List<DateTimeOffset> TurnsOfCaster(uint action, bool targetable)
    {
        var casters = Casts.Where(c => c.Action == action).Select(c => c.Source).ToHashSet();
        return Apart(Targetables.Where(t => t.Targetable == targetable && casters.Contains(t.Actor)).Select(t => t.Time));
    }

    // When an object of the EObj row appeared, each time.
    public List<DateTimeOffset> Appearing(uint eobj) => Kept($"appearing {eobj}", () => Apart(Objects.Where(o => o.Added && o.BaseId == eobj).Select(o => o.Time)));

    // When an enemy of the base joined, each time.
    public List<DateTimeOffset> Joining(uint bnpcBase) => Kept($"joining {bnpcBase}", () => Apart(Combatants.Where(c => c.Added && c.BNpcBase == bnpcBase).Select(c => c.Time)));

    // A bar or a use of the actors' own other than the auto-attack: what holds a swing back.
    public List<DateTimeOffset> ActsOf(IReadOnlySet<uint> actors, uint autoAttack)
        => Casts.Where(c => actors.Contains(c.Source)).Select(c => c.Time)
            .Concat(Hits.Where(h => h.Action != autoAttack && h.TargetIndex == 0 && actors.Contains(h.Source)).Select(h => h.Time)).Order().ToList();

    private DateTimeOffset? FirstOf(params uint[] actions)
        => Casts.Where(c => actions.Contains(c.Action)).Select(c => (DateTimeOffset?)c.Time)
            .Concat(Hits.Where(h => actions.Contains(h.Action)).Select(h => (DateTimeOffset?)h.Time)).Min();

    private List<DateTimeOffset> Kept(string key, Func<List<DateTimeOffset>> read)
    {
        if (!kept.TryGetValue(key, out var times)) kept[key] = times = read();
        return times;
    }

    private static List<DateTimeOffset> Apart(IEnumerable<DateTimeOffset> times)
        => Clusters(times.Order(), t => t, Together).Select(c => c[0]).ToList();
}
