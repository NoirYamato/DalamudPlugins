using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Motion;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// A player's speeds; a sprinter sprints the long walks.
public enum TeaP4HumanPace { Walk, Sprint }

// How a scripted human plays its seat: its pace, how late it sets off after each cue, and where it stands on the spots the
// strat gives it. Each part extends the stance with its own ways of getting a spot right or wrong.
internal sealed partial record TeaP4PerfectAlexanderHumanPlay(PartyRole Seat, TeaP4HumanPace Pace, float Late)
{
    public TeaP4HumanStance Stance { get; init; } = TeaP4HumanStance.OnItsSpots;
}

// Where it stands: on every spot the strat gives it unless the part's own options say otherwise.
internal sealed partial record TeaP4HumanStance
{
    public static readonly TeaP4HumanStance OnItsSpots = new();
}

// The scripted human the human suites seat from the first frame. It sees only what a player sees: the statuses its own
// party list shows, his bars, the head markers over each seat, the hits on screen, the tethers between any two actors,
// the statuses drawn on another actor, and its own lock. At each cue it sets
// off for its seat's next spot the strat's own beat and its reaction time later, walking at 6 y/s or sprinting the walks
// of 10 y and more at 7.8, straight there, and stops exactly on it. It holds its movement key while it steps. Nothing
// moves it while a lock holds it or a push carries it, and it turns nothing then; it does not stand off from anyone, since
// a P4 rule asks nobody to keep from anyone on the way. Each part's file says what that part shows it and where it goes.
internal sealed partial class TeaP4PerfectAlexanderHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;
    // Hits of one kind within half a second of each other are one cue.
    private const float OneCueWithin = 0.5f;

    private readonly TeaP4PerfectAlexanderHumanPlay play;
    private readonly PartyRole seat;
    private readonly float late;
    private readonly TeaP4HumanStance stance;
    private readonly List<Step> steps = [];
    private readonly Dictionary<string, (int Count, float Last)> counted = [];
    private readonly List<string> seen = [];
    private readonly Dictionary<string, PartyRole> seats = [];

    private FakePlayerPresses? presses;
    private int rowsRead;
    private readonly Queue<Vector2> theRestOfTheWay = new();
    private Vector2? goal;
    private float speed = WalkSpeed;
    private float lastTick;
    private Vector2? put;

    // Something it means to do at a time: set off for a spot, or press its key or a button.
    private sealed record Step(string Name, float At, Action<ScenarioProbe, Vector2> Does)
    {
        public bool Done { get; set; }
    }

    public PartyRole Seat => seat;

    // The frames a lock or a push had it.
    public int FramesItWasCarried { get; private set; }

    public IEnumerable<string> StepsNeverTaken => steps.Where(step => !step.Done).Select(step => $"{step.Name} at {F(step.At)}");

    public IReadOnlyList<string> Seen => seen;

    public TeaP4PerfectAlexanderHuman(TeaP4PerfectAlexanderHumanPlay play)
    {
        this.play = play;
        seat = play.Seat;
        late = play.Late;
        stance = play.Stance;
    }

    // One run of the parts `first` to `last` (the Final Word part alone unless a case says), the human in its seat from the
    // first frame, as the plugin has it: nothing but that tells the strat to press nothing for it. `pin` sets the rolls a
    // case fixes; the rest are the seed's. In a run that plays alpha a tank's own actions are resolved unless `resolved`
    // says not, so that its cooldowns count under the busters.
    public static (ScenarioRun Run, TeaP4PerfectAlexanderHuman Human) Play(TeaP4PerfectAlexanderHumanPlay play, int seed,
        Action<TeaP4PerfectAlexanderStateOverrides>? pin = null, Action<ScenarioProbe>? probe = null, bool mayLose = false, float? stopAt = null,
        TeaP4PerfectAlexanderPart first = TeaP4PerfectAlexanderPart.FinalWord, TeaP4PerfectAlexanderPart? last = null, bool? resolved = null,
        Action<Configuration>? configure = null)
    {
        var parts = new TeaP4PerfectAlexanderParts(first, last ?? first);
        var human = new TeaP4PerfectAlexanderHuman(play);
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            StopAt = stopAt,
            UserActionsEnabled = resolved ?? (parts.Plays(TeaP4PerfectAlexanderPart.Alpha) && play.Seat.IsTank()),
            WriteArtifactsOnFailure = !mayLose,
            Configure = config =>
            {
                configure?.Invoke(config);
                if (play.Job is { } job) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            },
            Overrides = o =>
            {
                var overrides = (TeaP4PerfectAlexanderStateOverrides)o;
                overrides.Parts = (parts.First, parts.Last);
                pin?.Invoke(overrides);
            },
            Takeovers = [new Takeover(0f, null)],
            Probe = p =>
            {
                human.Tick(p);
                probe?.Invoke(p);
            },
        });
        return (run, human);
    }

    public void Tick(ScenarioProbe p)
    {
        presses ??= FakePlayerPresses.Install();
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        if (seats.Count == 0)
            foreach (var role in PerRole.All)
                if (p.Member(role) is { } member) seats[member.EntityId.ToString("X8")] = role;
        if (p.Member(seat) is not { } me || !me.IsAlive())
        {
            presses.MovementInputActive = false;
            return;
        }
        var at = Stage.Flat(me.Position);
        put ??= at;
        See(p);
        foreach (var step in steps.Where(step => !step.Done && p.Time >= step.At).ToList())
        {
            step.Done = true;
            step.Does(p, at);
        }
        var stepped = !Carried(me, at) && Walk(p, me, at, delta);
        presses.MovementInputActive = stepped || HoldsItsKey(p);
    }

    // -- What it sees --

    private void See(ScenarioProbe p)
    {
        var rows = p.Fake.Timeline.Rows;
        for (; rowsRead < rows.Count; rowsRead++)
        {
            var row = rows[rowsRead];
            var mine = row["actor"] == p.Member(seat)!.EntityId.ToString("X8");
            switch (row["kind"])
            {
                case "cast" or "ability" when uint.TryParse(row["id"], out var id):
                    SawAnAction(p, row["kind"], id, row);
                    SawAnAlphaAction(p, row["kind"], id, row);
                    SawABetaAction(p, row["kind"], id, row);
                    break;
                case "status_gain" when mine && ushort.TryParse(row["id"], out var status):
                    SawItsOwnStatus(p, status);
                    break;
                case "status_gain" when ushort.TryParse(row["id"], out var status):
                    SawAStatusOnAnother(row["actor"], status, row);
                    break;
                case "status_lose" when mine && ushort.TryParse(row["id"], out var status):
                    SawItsOwnStatusLost(p, status);
                    break;
                case "ac" or "ac_self" when row["id"] == "0x22" && seats.TryGetValue(row["actor"], out var marked):
                    SawAHeadMarker(p, marked, Convert.ToUInt32(row["p"].Split(',')[0], 16));
                    break;
                case "ac" or "ac_self" when row["id"] == "0x23":
                    if (mine) SawItsTether(p, Params(row));
                    SawATether(p, row["actor"], Params(row));
                    break;
                case "ac" or "ac_self" when row["id"] == "0x197":
                    SawAWarp(p, row["actor"], Params(row));
                    SawABetaWarp(p, row["actor"], Params(row));
                    break;
            }
        }
    }

    // One more of `cue`, unless the last was within half a second: several hits of one kind go off as one. Its count.
    private int Count(string cue, ScenarioProbe p)
    {
        var (count, last) = counted.GetValueOrDefault(cue, (0, float.NegativeInfinity));
        if (p.Time - last > OneCueWithin)
        {
            count++;
            seen.Add($"{cue} {count}");
        }
        counted[cue] = (count, p.Time);
        return count;
    }

    // An ActorControl row's arguments; the row drops trailing zeros.
    private static uint[] Params(Dictionary<string, string> row)
        => row["p"].Length == 0 ? [] : row["p"].Split(',').Select(each => Convert.ToUInt32(each, 16)).ToArray();

    // How long the bar a cast row shows runs.
    private static float BarOf(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["cast=".Length..].TrimEnd('s'), CultureInfo.InvariantCulture);

    // -- What it does --

    private void At(string name, float at, Action<ScenarioProbe, Vector2> does) => steps.Add(new Step(name, at, does));

    // Sets off for `way`'s points in turn, sprinting if `sprints` or, at a sprinter's pace, if the walk is 10 y or more.
    private void WalkTo(Vector2 at, bool sprints, params Vector2[] way)
    {
        theRestOfTheWay.Clear();
        foreach (var point in way.Skip(1)) theRestOfTheWay.Enqueue(point);
        goal = way[0];
        speed = sprints || (play.Pace == TeaP4HumanPace.Sprint && Length(at, way) >= SprintsWalksOf) ? SprintSpeed : WalkSpeed;
    }

    // A lock holds it, or something it did not do moved it: either way it takes no step and turns nothing.
    private bool Carried(SimCharacter me, Vector2 at)
    {
        var carried = me.MovementLocked || (put is { } last && Vector2.Distance(at, last) > 0.02f);
        put = at;
        if (carried) FramesItWasCarried++;
        return carried;
    }

    // Whether it took a step.
    private bool Walk(ScenarioProbe p, SimCharacter me, Vector2 at, float delta)
    {
        if (goal is not { } to || delta <= 0f || StandsStillNow(p)) return false;
        var step = speed * delta;
        var arrives = Vector2.Distance(at, to) <= step;
        var next = arrives ? to : at + Vector2.Normalize(to - at) * step;
        if (arrives) goal = theRestOfTheWay.TryDequeue(out var then) ? then : null;
        var heading = Vector2.Distance(next, at) > 1e-4f ? MathF.Atan2(next.X - at.X, next.Y - at.Y) : me.Rotation;
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), heading));
        put = next;
        return true;
    }

    private static float Length(Vector2 from, IEnumerable<Vector2> way)
    {
        var length = 0f;
        foreach (var point in way)
        {
            length += Vector2.Distance(from, point);
            from = point;
        }
        return length;
    }

    private static Vector2 Toward(Vector2 from, Vector2 to) => Vector2.Distance(from, to) < 1e-4f ? Vector2.Zero : Vector2.Normalize(to - from);

    private static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
