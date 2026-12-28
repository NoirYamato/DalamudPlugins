using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

// What the enemies of one clean headless run did, for the checks every phase of the fight shares.
internal sealed class UmadPlayed
{
    private const float SameBeat = 0.1f;

    // How far a bot has to run follows from where it stood, which a later start only places it near.
    private const ushort Sprint = 50;

    private readonly IReadOnlyList<Dictionary<string, string>> rows;

    private UmadPlayed(IReadOnlyList<Dictionary<string, string>> rows) => this.rows = rows;

    public static UmadPlayed Of<TScenario, TOverrides>(int seed, Action<TOverrides>? set = null, PartyRole? player = null, float? stopAt = null,
        Action<ScenarioProbe>? probe = null, int strat = 0)
        where TScenario : IScenario
    {
        SimTimeline? timeline = null;
        var options = new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = stopAt,
            Overrides = o => set?.Invoke((TOverrides)o),
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                probe?.Invoke(p);
            },
        };
        if (player is { } seat) options = options with { PlayerRole = seat };
        var run = ScenarioRun.Execute(typeof(TScenario), strat, seed, options);
        Assert.That(run.Passed, run.ToString);
        return new UmadPlayed(timeline!.Rows);
    }

    public List<Dictionary<string, string>> Abilities(uint actionId) => Of("ability", actionId);

    public List<Dictionary<string, string>> Casts(uint actionId) => Of("cast", actionId);

    public List<Dictionary<string, string>> Gains(ushort statusId) => Of("status_gain", statusId);

    // Each time an event object of that row was laid.
    public List<Dictionary<string, string>> Props(uint eObjId) => Of("eobj_spawn", eObjId);

    // What the event object laid in `prop` played and when it went, up to the next one in its place.
    public List<Dictionary<string, string>> BeatsOf(Dictionary<string, string> prop)
    {
        var after = rows.SkipWhile(r => !ReferenceEquals(r, prop)).Skip(1).Where(r => r.GetValueOrDefault("actor") == prop["actor"]).ToList();
        return after.TakeWhile(r => r["kind"] != "eobj_spawn").ToList();
    }

    // The slots set to `flags` while it ran, in order.
    public List<byte> MapEffects(uint flags) => rows.Where(r => r["kind"] == "map_effect" && r["detail"].EndsWith($"flags=0x{flags:X}", StringComparison.Ordinal))
        .Select(r => byte.Parse(r["id"], CultureInfo.InvariantCulture)).ToList();

    private List<Dictionary<string, string>> Of(string kind, uint id) => rows.Where(r => r["kind"] == kind && r["id"] == $"{id}" && !IsOfAPhaseBefore(r)).ToList();

    // What FightSoFar's stand-ins do, 60 y beneath the floor.
    private static bool IsOfAPhaseBefore(Dictionary<string, string> row) => row.TryGetValue("y", out var y) && float.Parse(y, CultureInfo.InvariantCulture) < -50f;

    public static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    // Every cast, hit, line and status of a run that started at `startsAt` on the phase's clock against those of a whole
    // run of the same roll, once `settles` has passed for the party to reach its places. `besides` are the actions that only
    // set a later start's stage, and a cast already on its bar as the later start begins isn't in it.
    public static void SameFrom(UmadPlayed whole, UmadPlayed later, float startsAt, float settles = 0.5f, params uint[] besides)
    {
        var expected = whole.Beats(startsAt, settles, []);
        var actual = later.Beats(0f, settles, besides);
        var missing = Unmatched(expected, actual);
        var extra = Unmatched(actual, expected);

        Assert.Multiple(() =>
        {
            Assert.That(expected, Is.Not.Empty);
            Assert.That(missing, Is.Empty, "in a whole run but not in the later start, by the time since it starts");
            Assert.That(extra, Is.Empty, "in the later start but not in a whole run, by the time since it starts");
        });
    }

    private List<(float At, string What)> Beats(float startsAt, float settles, uint[] besides)
        => rows.Where(r => r["kind"] is "cast" or "ability" or "director" or "status_gain" or "weather" or "map_effect")
            .Where(r => r["kind"] is "director" or "weather" or "map_effect" or "status_gain" || r.GetValueOrDefault("actor", "").StartsWith("4000", StringComparison.Ordinal))
            .Where(r => r["kind"] != "status_gain" || r["id"] != $"{Sprint}")
            .Where(r => r["kind"] is not ("cast" or "ability") || !besides.Contains(uint.Parse(r["id"], CultureInfo.InvariantCulture)))
            .Where(r => r["kind"] != "ability" || Began(r) is not { } bar || bar >= startsAt)
            .Select(r => (At: Time(r) - startsAt, What: $"{r["kind"]} {r["id"]}{(r["kind"] == "status_gain" ? $" on {r["actor_name"]}" : "")}"))
            .Where(beat => beat.At > settles)
            .ToList();

    // When the bar of what lands in `ability` began; null for an instant one.
    private float? Began(Dictionary<string, string> ability)
        => rows.Where(r => r["kind"] == "cast" && r["id"] == ability["id"] && r["actor"] == ability["actor"] && Time(r) <= Time(ability))
            .Select(r => (float?)Time(r)).LastOrDefault();

    private static List<string> Unmatched(List<(float At, string What)> beats, List<(float At, string What)> among)
    {
        var left = among.ToList();
        var unmatched = new List<string>();
        foreach (var (at, what) in beats)
        {
            var i = left.FindIndex(other => other.What == what && MathF.Abs(other.At - at) <= SameBeat);
            if (i < 0) unmatched.Add($"{at:F2} {what}");
            else left.RemoveAt(i);
        }
        return unmatched;
    }
}
