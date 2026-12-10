using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Tests;

// Ids the P2 measures read the pulls by that the sim has no name of its own for.
internal static class TeaP2LogIds
{
    public const uint Tornado = TeaP1Constants.P1BNpcBaseId.LiquidRage;
    public const uint WarpEnd = ActionTimelineId.WarpEnd;
    public const uint DrainageTether = TeaP1Constants.P1TetherId.Drainage;
    public const uint TornadoWater = TeaP1Constants.P1EObjId.LiquidRagePuddle;
    public const uint DamageDown = 2092;
    public const uint Nullified = 7;

    // The bosses' auto-attacks, Brute Justice's and Cruise Chaser's.
    public static readonly uint[] AutoAttacks = [18810, 18811];

    public static readonly uint[] Nisi =
        [P2StatusId.FinalDecreeNisiAlpha, P2StatusId.FinalDecreeNisiBeta, P2StatusId.FinalDecreeNisiGamma, P2StatusId.FinalDecreeNisiDelta];

    public static readonly uint[] Judgments =
    [
        P2StatusId.FinalJudgmentDecreeNisiAlpha, P2StatusId.FinalJudgmentDecreeNisiBeta, P2StatusId.FinalJudgmentDecreeNisiGamma,
        P2StatusId.FinalJudgmentDecreeNisiDelta,
    ];

    public static readonly uint[] Compressed = [P2StatusId.CompressedWater, P2StatusId.CompressedLightning];
    public static readonly uint[] ResistanceDowns = [P2StatusId.WaterResistanceDown, P2StatusId.LightningResistanceDown];

    // The bosses' hitboxes, which the sim reads off the game's model.
    public const float BruteJusticeHitbox = 5.4f, CruiseChaserHitbox = 5f, PlayerHitbox = 0.5f;

    // The Action sheet's cast seconds of the bars P2 plays.
    public static readonly IReadOnlyDictionary<uint, double> SheetCast = new Dictionary<uint, double>
    {
        [P2ActionId.Whirlwind] = 4, [P2ActionId.JudgmentNisi] = 4, [P2ActionId.LinkUp] = 3, [P2ActionId.EyeOfTheChakram] = 6,
        [P2ActionId.OpticalSight] = 2, [P2ActionId.HawkBlaster] = 5, [P2ActionId.Photon] = 3, [P2ActionId.SpinCrusher] = 3,
        [P2ActionId.MissileCommand] = 3, [P2ActionId.EarthMissile] = 3, [P2ActionId.HiddenMinefield] = 3, [P2ActionId.Verdict] = 4,
        [P2ActionId.LimitCut] = 2, [P2ActionId.Flarethrower] = 3.9, [P2ActionId.PropellerWind] = 6, [P2ActionId.Gavel] = 5,
        [P2ActionId.DoubleRocketPunch] = 4, [P2ActionId.SuperJump] = 3.9,
    };
}

// One tornado of P2's, from its appearing until the client dropped it; the Crashing Wave that raised it, if the log shows
// one in the two seconds before.
internal sealed record TeaP2LoggedTornado(uint Actor, DateTimeOffset Appeared, Vector2 Position, DateTimeOffset? Left, DateTimeOffset? Wave);

// One pull's second phase, from J Kick on. Its times are on the fight's own clock, K: seconds from J Kick's ability line,
// as the scenario's parts are laid out from it.
internal sealed class TeaP2Fight
{
    private TeaP2Fight(TeaPull pull, DateTimeOffset jKick, uint bruteJustice)
    {
        Pull = pull;
        JKick = jKick;
        BruteJustice = bruteJustice;
        CruiseChaser = pull.Casts.Where(c => c.Time >= jKick && pull.BaseOf(c.Source) == P2BNpcBaseId.CruiseChaser).Select(c => (uint?)c.Source).FirstOrDefault()
                       ?? pull.Standing.Concat(pull.Combatants).Where(c => c.Added && c.BNpcBase == P2BNpcBaseId.CruiseChaser && c.Time < jKick)
                              .OrderBy(c => c.Time).Select(c => (uint?)c.Actor).LastOrDefault();
        var p2Runs = jKick.AddSeconds(P2RunsAtLeast);
        P3Begins = pull.Casts.Where(c => c.Time > p2Runs && pull.BaseOf(c.Source) == TeaConstants.BNpcBaseId.AlexanderPrime).Select(c => c.Time)
                       .Concat(pull.Hits.Where(h => h.Time > p2Runs && pull.BaseOf(h.Source) == TeaConstants.BNpcBaseId.AlexanderPrime).Select(h => h.Time))
                       .Select(t => (DateTimeOffset?)t).Min();
        Wiped = pull.Players.Any() && pull.Players.All(p => pull.Deaths.Any(d => d.Player == p && d.Raised is null))
            ? pull.Players.Max(p => pull.Deaths.Last(d => d.Player == p).Died)
            : null;
        Tornadoes = pull.Combatants.Where(c => c.Added && c.BNpcBase == TeaP2LogIds.Tornado && c.Time >= jKick && c.Position is not null)
            .Select(c => new TeaP2LoggedTornado(c.Actor, c.Time, c.Position!.Value, LeftAt(c.Actor, c.Time),
                PullLog.Clusters(pull.Hits.Where(h => h.Action == P2ActionId.CrashingWave && h.Time < c.Time && PullLog.Seconds(h.Time, c.Time) < 2), h => h.Time, 0.5)
                       .Select(v => (DateTimeOffset?)v[0].Time).LastOrDefault()))
            .ToList();
    }

    public static TeaP2Fight? Of(TeaPull pull)
        => pull.Hits.Where(h => h.Action == P2ActionId.JKick).Cast<ActHit?>().FirstOrDefault() is { } kick ? new TeaP2Fight(pull, kick.Time, kick.Source) : null;

    public TeaPull Pull { get; }
    public DateTimeOffset JKick { get; }

    // Where P3 begins, at Alexander Prime's first cast or ability after J Kick, if the pull got there. P3's Wormhole plays a
    // Super Jump, a ray and its own Brute Justice and Cruise Chaser by P2's ids, so every P2 measure stops here. No party's
    // damage ends P2 before Gavel (K 131.2), so nothing of his before then is read.
    public DateTimeOffset? P3Begins { get; }
    private const double P2RunsAtLeast = 131;

    // From a second before J Kick, where Cruise Chaser warps in, until P3 begins.
    public bool InP2(DateTimeOffset at) => at >= JKick.AddSeconds(-1) && (P3Begins is not { } p3 || at < p3);
    public uint BruteJustice { get; }
    public uint? CruiseChaser { get; }

    // When the last of the party died, if they all did: what the bosses do over a dead party says nothing of the fight.
    public DateTimeOffset? Wiped { get; }

    public IReadOnlyList<TeaP2LoggedTornado> Tornadoes { get; }

    public string Name => Pull.Name;

    public double K(DateTimeOffset at) => PullLog.Seconds(JKick, at);

    public DateTimeOffset At(double k) => JKick.AddSeconds(k);

    public bool BeforeTheWipe(DateTimeOffset at) => Wiped is not { } wiped || at < wiped;

    public IReadOnlyList<ActCast> Casts(uint action) => Pull.Casts.Where(c => c.Action == action && InP2(c.Time)).ToList();

    public IReadOnlyList<ActHit> Hits(uint action) => Pull.Hits.Where(h => h.Action == action && InP2(h.Time)).ToList();

    // The action's hits, grouped into the times it went off.
    public List<List<ActHit>> Volleys(uint action, double window = 0.5) => PullLog.Clusters(Hits(action), h => h.Time, window);

    // The casts of the action, one per bar: a cast from several helpers at once is one.
    public List<List<ActCast>> Bars(uint action) => PullLog.Clusters(Casts(action), c => c.Time, 0.5);

    public IEnumerable<ActStatus> Gains(params uint[] statuses) => Pull.Statuses.Where(s => s.Gained && s.Time >= JKick && InP2(s.Time) && statuses.Contains(s.Status));

    public IEnumerable<ActStatus> Losses(params uint[] statuses) => Pull.Statuses.Where(s => !s.Gained && s.Time >= JKick && InP2(s.Time) && statuses.Contains(s.Status));

    public IEnumerable<ActCombatant> Appearing(uint bnpcBase) => Pull.Combatants.Where(c => c.Added && c.BNpcBase == bnpcBase && c.Time >= JKick && InP2(c.Time));

    public IEnumerable<ActObject> ObjectsAppearing(uint eobj) => Pull.Objects.Where(o => o.Added && o.BaseId == eobj && o.Time >= JKick && InP2(o.Time));

    // When the client dropped an actor or an object: its 04 line or its 261 Remove, whichever came first.
    public DateTimeOffset? LeftAt(uint actor, DateTimeOffset after)
        => Pull.Combatants.Where(c => !c.Added && c.Actor == actor && c.Time > after).Select(c => (DateTimeOffset?)c.Time)
               .Concat(Pull.Objects.Where(o => !o.Added && o.Actor == actor && o.Time > after).Select(o => (DateTimeOffset?)o.Time))
               .Min();

    // The heading a boss had at the time, from its last server line that carries one: a move, a placement or a cast's own.
    public double? HeadingOf(uint actor, DateTimeOffset at)
        => Pull.Moves.Where(m => m.Actor == actor && m.Time <= at).Select(m => (m.Time, Heading: (double)m.Heading))
               .Concat(Pull.CastsAt.Where(c => c.Source == actor && c.Time <= at).Select(c => (c.Time, Heading: (double)c.Heading)))
               .OrderBy(s => s.Time).Select(s => (double?)s.Heading).LastOrDefault();

    // Bearing of `to` from `from` in degrees clockwise from north, set against a heading, which faces south at 0.
    public static double OffTheFacing(Vector2 from, double heading, Vector2 to)
        => TeaPull.Degrees(PullLog.AngleBetween(heading, PullLog.HeadingTo(from, to)));

    public bool IsHealer(uint player) => Pull.Jobs.TryGetValue(player, out var job) && TeaP2Jobs.Healers.Contains(job);

    public bool IsDamageDealer(uint player) => Pull.Jobs.ContainsKey(player) && !Pull.IsTank(player) && !IsHealer(player);

    public string Role(uint player) => Pull.IsTank(player) ? "tank" : IsHealer(player) ? "healer" : IsDamageDealer(player) ? "damage dealer" : "unknown";

    // A player stood still over the second before the time: its spot then, else null.
    public Vector2? StillAt(uint player, DateTimeOffset at, double over = 1, float within = 0.3f)
        => Pull.Positions.At(player, at) is { Gap.TotalSeconds: < 0.5 } now && Pull.Positions.At(player, at.AddSeconds(-over)) is { } before
           && Vector2.Distance(now.Position, before.Position) < within
            ? now.Position
            : null;

    // A player stood still from `over` before the time to `over` after it, its drawn spot still both sides: a walker the
    // client draws late stands still in the drawing a moment after it has set off.
    public Vector2? StillAround(uint player, DateTimeOffset at, double over = 0.5, float within = 0.15f)
        => StillAt(player, at, over, within) is { } spot && Pull.Positions.At(player, at.AddSeconds(over)) is { } after
           && Vector2.Distance(after.Position, spot) < within
            ? spot
            : null;

    // A player whole as a hit lands: not just raised, and with at least this share of its hit points before it. The sim
    // plays no health, so only a whole player's death says what a hit's rule does.
    public bool Whole(uint player, DateTimeOffset at, double share = 0.8)
        => !Pull.Statuses.Any(s => s.Gained && s.Target == player && s.Status is Weakness or BrinkOfDeath && s.Time <= at && s.Time.AddSeconds(s.Duration) > at)
           && Pull.HpAt(player, at.AddSeconds(-0.05)) is { } hp && Pull.MaxHp(player) is { } max && max > 0 && hp >= share * max;

    private const uint Weakness = 43, BrinkOfDeath = 44;
}

internal static class TeaP2Jobs
{
    public static readonly JobId[] Healers = [JobId.WhiteMage, JobId.Scholar, JobId.Astrologian, JobId.Sage];
}

// Where the plugin keeps TEA's second phase.
internal static class TeaP2Source
{
    public const string Constants = "AnoMech/Scenarios/Tea/TeaP2Constants.cs";
    public const string Actions = "AnoMech/Scenarios/Tea/TeaP2Actions.cs";
    public const string Mechanics = "AnoMech/Scenarios/Tea/TeaP2Mechanics.cs";
    public const string Scenario = "AnoMech/Scenarios/Tea/P2Bjcc/TeaP2BjccScenario.cs";
    public const string State = "AnoMech/Scenarios/Tea/P2Bjcc/TeaP2BjccState.cs";
    public const string Nisi = "AnoMech/Scenarios/Tea/TeaP2Nisi.cs";
    public const string Compressed = "AnoMech/Scenarios/Tea/TeaP2Compressed.cs";
    public const string Tornado = "AnoMech/Scenarios/Tea/TeaP2Tornado.cs";
    public const string Mines = "AnoMech/Scenarios/Tea/TeaP2Mines.cs";
    public const string Sludge = "AnoMech/Scenarios/Tea/TeaP2Sludge.cs";
    public const string Ice = "AnoMech/Scenarios/Tea/TeaP2Ice.cs";
    public const string Enumerations = "AnoMech/Scenarios/Tea/TeaP2Enumerations.cs";
    public const string Shield = "AnoMech/Scenarios/Tea/TeaP2PlasmaShield.cs";
    public const string Gaol = "AnoMech/Scenarios/Tea/TeaP2GelidGaol.cs";
    public const string Boss = "AnoMech/Scenarios/Tea/TeaBoss.cs";
    public const string LiquidRage = "AnoMech/Scenarios/Tea/TeaLiquidRage.cs";

    // A line of a part's timeline, `fight.Call(start + 4.8f)`, and its time on the fight's clock: where the part starts on
    // it, and the literal.
    public static (string Where, float? K) Part(TeaP2BjccPart part, string call, int occurrence = 1)
    {
        var (where, seconds) = SimSource.PartTime(Scenario, $"fight.{call}(start + ", occurrence);
        return (where, seconds + TeaP2BjccParts.FightClock(part));
    }

    public static string NoHealthPlayed => SimSource.Line(Scenario, "which the timeline brings: no health is played");

    public static string NoAutoAttacksPlayed => SimSource.Line(Scenario, "Neither boss's auto-attacks are played.");

    public static string Constant(string text) => SimSource.Line(Constants, text);
}
