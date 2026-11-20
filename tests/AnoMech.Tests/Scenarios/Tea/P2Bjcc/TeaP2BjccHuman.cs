using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Motion;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// A player's speeds; a sprinter sprints the long walks.
public enum TeaP2HumanPace { Walking, Sprinting }

// Where it stands on each spot the strat gives it: on it, or a yalm off it toward the edge of the rule the spot is
// there for, which is how a player gets it wrong.
public enum TeaP2HumanStance { OnItsSpot, AYalmTowardTheEdge }

// How one scripted human plays its seat; the defaults are the strat's. Each part's file adds that part's options.
internal sealed partial record TeaP2BjccHumanPlay(PartyRole Seat, TeaP2HumanPace Pace, float Late)
{
    public TeaP2HumanStance Stance { get; init; }

    // The player's job as its client has it; null leaves its seat's own.
    public JobId? Job { get; init; }

    // Seats it never steps near while they walk, beside those a part's rules keep it from.
    public IReadOnlyCollection<PartyRole> KeepsClearOf { get; init; } = [];
}

// The sunny-day soak drives the player's seat with the bots' own AI. Here the seat is a human from the first frame,
// who plays the strat from what a player can see: the casts and hits on screen, and where everyone and both bosses
// stand. At each cue it sets off for its seat's next spot the strat's own beat and a reaction time later, at a
// player's pace, straight there. Each part's file says what that part shows it and where it goes.
//
// It looks before it crosses: it does not step within 2.5 y of where the client draws someone it must not meet who is
// walking, but waits, as a player does. The client draws a walking character a send interval of its walk behind its
// sim spot (ModelSync.SendInterval).
internal sealed partial class TeaP2BjccHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;
    private const float AYalm = 1f;
    private const float KeepsClearOfTheDrawnSpotBy = 2.5f;
    // A faster move is a teleport, not a walk.
    private const float NoWalkIsFaster = 12f;

    private const string Start = "start";

    // `To` null: the cue moves it nowhere this time. `TowardItsEdge`: from the spot, the way the yalm off it goes.
    private sealed record Leg(string Cue, float Beat, Func<ScenarioProbe, Vector2?> To, Func<ScenarioProbe, Vector2, Vector2>? TowardItsEdge = null)
    {
        public bool SetOff { get; set; }
    }

    // What a bar starting ("cast") or an action going off ("ability") on screen tells it.
    private static readonly Dictionary<(string Kind, uint ActionId), string> Cues = SuperJumpsCues().ToDictionary(cue => cue.Row, cue => cue.Cue);

    private readonly TeaP2BjccParts parts;
    private readonly TeaP2BjccHumanPlay play;
    private readonly PartyRole seat;
    private readonly float late;
    private readonly List<Leg> legs = [];
    private readonly Dictionary<string, float> seen = new() { [Start] = 0f };
    private readonly Dictionary<string, Vector2> stoodAsItSaw = [];
    private readonly Dictionary<string, (int Count, float Last)> counted = [];
    private readonly Dictionary<PartyRole, Vector2> stoodLastFrame = [];
    private readonly Dictionary<PartyRole, Vector2> walks = [];

    private int rowsRead;
    private Vector2? goal;
    private float speed = WalkSpeed;
    private float lastTick;

    public PartyRole Seat => seat;
    public int FramesItWaitedForSomeoneToPass { get; private set; }
    public IEnumerable<string> WalksNeverSetOffOn => legs.Where(leg => !leg.SetOff).Select(leg => $"{leg.Cue} + {leg.Beat}");

    public TeaP2BjccHuman(TeaP2BjccParts parts, TeaP2BjccHumanPlay play)
    {
        this.parts = parts;
        this.play = play;
        seat = play.Seat;
        late = play.Late;
        if (parts.Plays(SuperJump)) legs.AddRange(ThroughSuperJump());
    }

    // One run of the parts `stage` pins, the human in its seat from the first frame, as the plugin has it: nothing but
    // that tells the strat to press nothing for it. A tank's own cooldowns count: the sim resolves a tank's actions
    // unless `resolved` says not.
    public static (ScenarioRun Run, TeaP2BjccHuman Human) Play(TeaP2BjccHumanPlay play, int seed, bool mayLose = false,
        Action<ScenarioProbe>? probe = null, float? stopAt = null, bool? resolved = null, Action<Configuration>? configure = null, Stage? stage = null)
    {
        stage ??= new Stage();
        var human = new TeaP2BjccHuman(new TeaP2BjccParts(stage.First, stage.Last), play);
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            StopAt = stopAt,
            UserActionsEnabled = resolved ?? play.Seat.IsTank(),
            WriteArtifactsOnFailure = !mayLose,
            Configure = config =>
            {
                configure?.Invoke(config);
                if (play.Job is { } job) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            },
            Overrides = o => stage.Pin((TeaP2BjccStateOverrides)o),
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
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        SeeWhoWalks(p, delta);
        if (p.Member(seat) is not { } me || !me.IsAlive()) return;
        var at = Flat(me.Position);
        See(p, at);
        if (parts.Plays(SuperJump)) PlaySuperJump(p);
        SetOffOnWhatItHasSeen(p, at);
        Walk(p, me, at, delta);
    }

    // -- What it sees --

    private void See(ScenarioProbe p, Vector2 at)
    {
        var rows = p.Fake.Timeline.Rows;
        for (; rowsRead < rows.Count; rowsRead++)
        {
            var row = rows[rowsRead];
            if (row["kind"] is not ("cast" or "ability") || !uint.TryParse(row["id"], out var id)) continue;
            if (Cues.TryGetValue((row["kind"], id), out var cue)) Count(cue, p, at);
        }
    }

    // One more of `cue`, unless the last was within half a second: several hits of one kind go off as one.
    private void Count(string cue, ScenarioProbe p, Vector2 at)
    {
        var (count, last) = counted.GetValueOrDefault(cue, (0, float.NegativeInfinity));
        if (p.Time - last > 0.5f) count++;
        counted[cue] = (count, p.Time);
        foreach (var name in new[] { cue, $"{cue} {count}" })
        {
            seen.TryAdd(name, p.Time);
            stoodAsItSaw.TryAdd(name, at);
        }
    }

    // Each other seat's walk, from where it stood the frame before.
    private void SeeWhoWalks(ScenarioProbe p, float delta)
    {
        foreach (var role in PerRole.All)
        {
            if (p.Member(role) is not { } member) continue;
            var at = Flat(member.Position);
            var walk = delta > 0f && stoodLastFrame.TryGetValue(role, out var before) ? (at - before) / delta : Vector2.Zero;
            walks[role] = walk.Length() > NoWalkIsFaster ? Vector2.Zero : walk;
            stoodLastFrame[role] = at;
        }
    }

    // Where the client draws `role`.
    private Vector2 Drawn(ScenarioProbe p, PartyRole role) => Flat(p.Member(role)!.Position) - walks.GetValueOrDefault(role) * ModelSync.SendInterval;

    private bool MustNotMeet(ScenarioProbe p, PartyRole role) => play.KeepsClearOf.Contains(role);

    // -- Walking --

    private void SetOffOnWhatItHasSeen(ScenarioProbe p, Vector2 at)
    {
        foreach (var leg in legs)
        {
            if (leg.SetOff || !seen.TryGetValue(leg.Cue, out var cue) || p.Time < cue + leg.Beat + late) continue;
            leg.SetOff = true;
            if (leg.To(p) is not { } spot) continue;
            var stands = play.Stance == TeaP2HumanStance.AYalmTowardTheEdge && leg.TowardItsEdge is { } toward ? spot + toward(p, spot) * AYalm : spot;
            WalkTo(at, stands);
        }
    }

    private void WalkTo(Vector2 at, Vector2 to)
    {
        goal = to;
        speed = play.Pace == TeaP2HumanPace.Sprinting && Vector2.Distance(at, to) >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
    }

    private void Walk(ScenarioProbe p, SimCharacter me, Vector2 at, float delta)
    {
        if (goal is not { } to) return;
        var step = speed * delta;
        var arrives = Vector2.Distance(at, to) <= step;
        var next = arrives ? to : at + Vector2.Normalize(to - at) * step;
        if (WaitsForSomeoneToPass(p, at, next))
        {
            FramesItWaitedForSomeoneToPass++;
            return;
        }
        if (arrives) goal = null;
        var heading = Vector2.Distance(next, at) > 1e-4f ? MathF.Atan2(next.X - at.X, next.Y - at.Y) : me.Rotation;
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), heading));
    }

    // A step that would take it nearer than 2.5 y to where the client draws someone walking that it must not meet.
    private bool WaitsForSomeoneToPass(ScenarioProbe p, Vector2 at, Vector2 next)
    {
        foreach (var role in PerRole.All)
        {
            if (role == seat || !MustNotMeet(p, role) || !p.Member(role).IsAlive() || walks.GetValueOrDefault(role) == Vector2.Zero) continue;
            var drawn = Drawn(p, role);
            var after = Vector2.Distance(next, drawn);
            if (after < KeepsClearOfTheDrawnSpotBy && after < Vector2.Distance(at, drawn)) return true;
        }
        return false;
    }

    private static Vector2 Toward(Vector2 from, Vector2 to) => Vector2.Distance(from, to) < 1e-4f ? Vector2.Zero : Vector2.Normalize(to - from);
}
