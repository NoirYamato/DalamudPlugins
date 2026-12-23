using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Motion;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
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

    // A human only from then on, standing where the bots' moves left it (the debug driver walks it until then), playing
    // only the parts that begin from then on; null: a human from the first frame.
    public float? AHumanFrom { get; init; }

    // Seats it never steps near while they walk, beside those a part's rules keep it from.
    public IReadOnlyCollection<PartyRole> KeepsClearOf { get; init; } = [];

    // Circles it never steps into while they stand, beside those a part's rules keep it out of.
    public Func<ScenarioProbe, IEnumerable<(Vector2 Centre, float Radius)>>? KeepsOutOf { get; init; }
}

// The sunny-day soak drives the player's seat with the bots' own AI. Here the seat is a human from the first frame,
// who plays the strat from what a player can see: the casts and hits on screen, the actors that appear, and where
// everyone and both bosses stand. At each cue it sets off for its seat's next spot the strat's own beat and a reaction
// time later, at a player's pace, straight there or by the way the strat goes. Each part's file says what that part
// shows it and where it goes.
//
// It looks before it crosses: it does not step within 2.5 y of where the client draws someone it must not meet who is
// walking, but waits, as a player does. The client draws a walking character a send interval of its walk behind its
// sim spot (ModelSync.SendInterval). It goes round someone it must not meet who stands, 2.5 y off them (the touch and
// a yalm and a half), on the side that keeps it as far from another who stands, and stops short of the touch and half
// a yalm of one standing where it is going, unless the leg walks straight through on purpose; a point of its way that one
// stands that near, as it sets off or once it has, it drops for the next. Whom it must not meet:
// the seats its play names, and anyone a touch would hand a Final Decree Nisi on to or from, but the seat it passes its
// own with. A knockback has it until the slide lets go, and it goes on a reaction time later.
internal sealed partial class TeaP2BjccHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;
    private const float AYalm = 1f;
    private const float KeepsClearOfTheDrawnSpotBy = 2.5f;
    private const float GoesRoundAStandingSeatBy = 2.5f, AimsNoNearerThanTheTouchBy = 0.5f;
    private const float SqueezesBetweenTwoStandingSeatsBy = TeaP2Constants.P2Geometry.NisiContact + AimsNoNearerThanTheTouchBy;
    // A walk onto a seat is aimed again this often, half the touch short of it, until it is that near.
    private const float LooksAgainForTheSeatItWalksOntoEvery = 0.25f;
    private static readonly float WalksOntoASeatTo = TeaP2Constants.P2Geometry.NisiContact / 2f;
    // A faster move is a teleport, not a walk.
    private const float NoWalkIsFaster = 12f;

    private const string Start = "start";

    // `To` null: the cue moves it nowhere this time. `TowardItsEdge`: from the spot, the way the yalm off it goes.
    // `Via`: the points it walks by on its way, read as it sets off. `Onto`: a seat it walks onto, after `Via`, in
    // place of `To`; `OntoWhom` the same, read as it sets off; `StopsFrom`: how far short of that seat it stops, in place
    // of half the touch. `Sprints`: a walk the strat sprints, sprinted at either pace. `WalksThrough`: straight through a
    // standing seat it must not meet.
    private sealed record Leg(string Cue, float Beat, Func<ScenarioProbe, Vector2?> To, Func<ScenarioProbe, Vector2, Vector2>? TowardItsEdge = null)
    {
        public Func<ScenarioProbe, IReadOnlyList<Vector2>>? Via { get; init; }
        public PartyRole? Onto { get; init; }
        public Func<ScenarioProbe, PartyRole?>? OntoWhom { get; init; }
        public float? StopsFrom { get; init; }
        public bool Sprints { get; init; }
        public bool WalksThrough { get; init; }
        public bool SetOff { get; set; }
    }

    // What an actor appearing ("spawn"), a bar starting ("cast") or an action going off ("ability") on screen tells it.
    private static readonly Dictionary<(string Kind, uint ActionId), string> Cues =
        SuperJumpsCues().Concat(ChakramsCues()).Concat(MissileCommandsCues()).Concat(VerdictsCues()).ToDictionary(cue => cue.Row, cue => cue.Cue);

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
    private readonly List<Func<ScenarioProbe, IEnumerable<(Vector2 Centre, float Radius)>>> keepsOutOf = [];
    // Circles it walks round rather than waits at, beside those it keeps out of: a part adds its own.
    private readonly List<Func<ScenarioProbe, IEnumerable<(Vector2 Centre, float Radius)>>> goesRound = [];

    private int rowsRead;
    private readonly Queue<Vector2> theRestOfTheWay = new();
    private Vector2? goal;
    private PartyRole? walksOnto, thenOnto;
    private float looksAgainAt;
    private float walksOntoTo = WalksOntoASeatTo;
    private bool walksThrough;
    private float speed = WalkSpeed;
    private float lastTick;
    private Vector2? put;
    private Vector2 stoodBefore;
    private bool sliding;
    private float freeAt;

    public PartyRole Seat => seat;
    public int FramesItWaitedForSomeoneToPass { get; private set; }
    public int FramesItWentRoundSomeone { get; private set; }
    public int FramesItWaitedOutsideACircle { get; private set; }
    public int FramesItWentRoundACircle { get; private set; }
    public int Slides { get; private set; }
    public IEnumerable<string> WalksNeverSetOffOn => legs.Where(leg => !leg.SetOff).Select(leg => $"{leg.Cue} + {leg.Beat}");

    public TeaP2BjccHuman(TeaP2BjccParts parts, TeaP2BjccHumanPlay play)
    {
        this.parts = parts;
        this.play = play;
        seat = play.Seat;
        late = play.Late;
        if (play.KeepsOutOf is { } circles) keepsOutOf.Add(circles);
        if (PlaysAsAHuman(Chakrams)) legs.AddRange(ThroughTheChakrams());
        if (PlaysAsAHuman(MissileCommand))
        {
            goesRound.Add(TheCirclesOfMissileCommand);
            legs.AddRange(ThroughMissileCommand());
        }
        if (PlaysAsAHuman(TeaP2BjccPart.Verdict))
        {
            goesRound.Add(TheCirclesOfTheVerdict);
            legs.AddRange(ThroughTheVerdict());
        }
        if (PlaysAsAHuman(SuperJump)) legs.AddRange(ThroughSuperJump());
    }

    // One run of the parts `stage` pins, under its godmode, the human in its seat from the first frame (or from its
    // play's AHumanFrom), as the plugin has it: nothing but that tells the strat to press nothing for it. A tank's own
    // cooldowns count: the sim resolves a tank's actions unless `resolved` says not. `pin` changes the stage's pins: a
    // pin it sets to null is left to the roll.
    public static (ScenarioRun Run, TeaP2BjccHuman Human) Play(TeaP2BjccHumanPlay play, int seed, bool mayLose = false,
        Action<ScenarioProbe>? probe = null, float? stopAt = null, bool? resolved = null, Action<Configuration>? configure = null, Stage? stage = null,
        Action<TeaP2BjccStateOverrides>? pin = null)
    {
        stage ??= new Stage();
        var human = new TeaP2BjccHuman(new TeaP2BjccParts(stage.First, stage.Last), play);
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            StopAt = stopAt,
            GodMode = stage.GodMode,
            UserActionsEnabled = resolved ?? play.Seat.IsTank(),
            WriteArtifactsOnFailure = !mayLose,
            Configure = config =>
            {
                configure?.Invoke(config);
                if (play.Job is { } job) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            },
            Overrides = o =>
            {
                // A later start puts a human where the part before left it, a human R1 with the first lightning on its
                // way to its bait among them, as it starts: the seat is a human before the takeover at 0, which lands
                // after the first frame.
                if (play.AHumanFrom is null && stage.First is MissileCommand or TeaP2BjccPart.Verdict) DebugBotControl.Enabled = false;
                var overrides = (TeaP2BjccStateOverrides)o;
                stage.Pin(overrides);
                pin?.Invoke(overrides);
            },
            Takeovers = [new Takeover(play.AHumanFrom ?? 0f, null)],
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
        if (play.AHumanFrom is { } from && p.Time < from)
        {
            See(p, at);
            put = stoodBefore = at;
            return;
        }
        put ??= at;
        See(p, at);
        if (StillSliding(p, at)) return;
        if (PlaysAsAHuman(Chakrams) && PlaysNow(p, Chakrams)) PlayChakrams(p, at);
        if (PlaysAsAHuman(MissileCommand)) PlayMissileCommand(p, at);
        if (PlaysAsAHuman(TeaP2BjccPart.Verdict)) PlayVerdict(p, at);
        if (PlaysAsAHuman(SuperJump)) PlaySuperJump(p);
        SetOffOnWhatItHasSeen(p, at);
        LookForTheSeatItWalksOnto(p, at);
        if (p.Time >= freeAt) Walk(p, me, at, delta);
    }

    // -- What it sees --

    private void See(ScenarioProbe p, Vector2 at)
    {
        var rows = p.Fake.Timeline.Rows;
        for (; rowsRead < rows.Count; rowsRead++)
        {
            var row = rows[rowsRead];
            if (row["kind"] is not ("spawn" or "cast" or "ability") || !uint.TryParse(row["id"], out var id)) continue;
            if (Cues.TryGetValue((row["kind"], id), out var cue)) Count(cue, p, at);
        }
    }

    // One more of `cue`, unless the last was within half a second: several hits of one kind go off as one.
    private void Count(string cue, ScenarioProbe p, Vector2 at)
    {
        var (count, last) = counted.GetValueOrDefault(cue, (0, float.NegativeInfinity));
        if (p.Time - last > 0.5f) count++;
        counted[cue] = (count, p.Time);
        foreach (var name in new[] { cue, $"{cue} {count}" }) Saw(name, p, at);
    }

    // What it sees for itself, the first time.
    private void Saw(string cue, ScenarioProbe p, Vector2 at)
    {
        seen.TryAdd(cue, p.Time);
        stoodAsItSaw.TryAdd(cue, at);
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

    private bool MustNotMeet(ScenarioProbe p, PartyRole role)
    {
        if (play.KeepsClearOf.Contains(role)) return true;
        if (role == walksOnto || role == thenOnto || role == PassesWith) return false;
        return p.Member(seat) is { } me && p.Member(role) is { } them && Stage.Fight(p).Nisi.MustNotMeet(me, them);
    }

    // Somewhere it did not put itself: a knockback has it. It can do nothing until that has let go, and goes on a
    // reaction time later.
    private bool StillSliding(ScenarioProbe p, Vector2 at)
    {
        if (!sliding && put is { } last && Vector2.Distance(at, last) > 0.02f)
        {
            sliding = true;
            Slides++;
        }
        else if (sliding && Vector2.Distance(at, stoodBefore) < 1e-4f)
        {
            sliding = false;
            put = at;
            freeAt = p.Time + late;
        }
        stoodBefore = at;
        return sliding;
    }

    // -- Walking --

    private void SetOffOnWhatItHasSeen(ScenarioProbe p, Vector2 at)
    {
        foreach (var leg in legs)
        {
            if (leg.SetOff || !seen.TryGetValue(leg.Cue, out var cue) || p.Time < MathF.Max(cue + leg.Beat + late, freeAt)) continue;
            leg.SetOff = true;
            var via = (leg.Via?.Invoke(p) ?? []).Where(point => leg.WalksThrough || !WithinReachOfSomeoneItMustNotMeet(p, point)).ToList();
            if ((leg.Onto ?? leg.OntoWhom?.Invoke(p)) is { } onto)
            {
                WalkOnto(p, at, via, onto, leg);
                continue;
            }
            if (leg.To(p) is not { } spot) continue;
            var stands = play.Stance == TeaP2HumanStance.AYalmTowardTheEdge && leg.TowardItsEdge is { } toward ? spot + toward(p, spot) * AYalm : spot;
            WalkTo(at, [.. via, stands], leg.Sprints, leg.WalksThrough);
        }
    }

    // A point of its way that someone it must not meet stands within the touch and half a yalm of: it aims at no such point.
    private bool WithinReachOfSomeoneItMustNotMeet(ScenarioProbe p, Vector2 point)
        => PerRole.All.Any(role => role != seat && MustNotMeet(p, role) && p.Member(role).IsAlive() && walks.GetValueOrDefault(role) == Vector2.Zero
                                   && Vector2.Distance(Flat(p.Member(role)!.Position), point) < TeaP2Constants.P2Geometry.NisiContact + AimsNoNearerThanTheTouchBy);

    private void WalkTo(Vector2 at, IReadOnlyList<Vector2> way, bool sprints, bool through)
    {
        walksOnto = thenOnto = null;
        walksOntoTo = WalksOntoASeatTo;
        theRestOfTheWay.Clear();
        foreach (var point in way.Skip(1)) theRestOfTheWay.Enqueue(point);
        goal = way[0];
        walksThrough = through;
        speed = sprints || (play.Pace == TeaP2HumanPace.Sprinting && Length(at, way) >= SprintsWalksOf) ? SprintSpeed : WalkSpeed;
    }

    private void WalkOnto(ScenarioProbe p, Vector2 at, IReadOnlyList<Vector2> via, PartyRole onto, Leg leg)
    {
        if (via.Count > 0)
        {
            WalkTo(at, via, leg.Sprints, leg.WalksThrough);
            thenOnto = onto;
            walksOntoTo = leg.StopsFrom ?? WalksOntoASeatTo;
            return;
        }
        WalkTo(at, [at], leg.Sprints, leg.WalksThrough);
        goal = null;
        walksOnto = onto;
        walksOntoTo = leg.StopsFrom ?? WalksOntoASeatTo;
        looksAgainAt = p.Time;
    }

    // A human only from its play's AHumanFrom stands where the bots left it, and plays only the parts that begin from then on.
    private bool PlaysAsAHuman(TeaP2BjccPart part) => parts.Plays(part) && (play.AHumanFrom is not { } from || from <= parts.Start(part));

    // Whether `part` is the part being played now: from its start until the next part played begins.
    private bool PlaysNow(ScenarioProbe p, TeaP2BjccPart part)
    {
        if (!parts.Plays(part) || p.Time < parts.Start(part)) return false;
        var next = Enum.GetValues<TeaP2BjccPart>().Where(each => each > part).Select(each => (TeaP2BjccPart?)each).FirstOrDefault();
        return next is not { } later || !parts.Plays(later) || p.Time < parts.Start(later);
    }

    // Each look aims it again at the seat it walks onto, half the touch short of it, until it is that near.
    private void LookForTheSeatItWalksOnto(ScenarioProbe p, Vector2 at)
    {
        if (walksOnto is not { } onto) return;
        if (p.Member(onto) is not { } them || !them.IsAlive())
        {
            walksOnto = null;
            goal = null;
            return;
        }
        var there = Flat(them.Position);
        if (Vector2.Distance(at, there) <= walksOntoTo + 0.01f)
        {
            walksOnto = null;
            goal = null;
            return;
        }
        if (p.Time < looksAgainAt) return;
        looksAgainAt = p.Time + LooksAgainForTheSeatItWalksOntoEvery;
        goal = OutsideTheCirclesItGoesRound(p, there, there + Toward(there, at) * walksOntoTo);
        if (play.Pace == TeaP2HumanPace.Sprinting && Vector2.Distance(at, there) >= SprintsWalksOf) speed = SprintSpeed;
    }

    // Where `aim`, half the touch short of a seat at `there`, lies in a circle it walks round that the seat stands at the
    // edge of, half the touch from the seat on the circle's far side instead.
    private Vector2 OutsideTheCirclesItGoesRound(ScenarioProbe p, Vector2 there, Vector2 aim)
    {
        foreach (var (centre, radius) in goesRound.SelectMany(circles => circles(p)))
            if (Vector2.Distance(aim, centre) < radius && Vector2.Distance(there, centre) >= radius - walksOntoTo)
                aim = there + Toward(centre, there) * walksOntoTo;
        return aim;
    }

    private void Walk(ScenarioProbe p, SimCharacter me, Vector2 at, float delta)
    {
        DropThePointsSomeoneHasComeToStandBy(p);
        if (goal is not { } to) return;
        var step = speed * delta;
        var arrives = Vector2.Distance(at, to) <= step;
        var next = arrives ? to : at + RoundWhoStands(p, at, to) * step;
        if (RoundTheCirclesItGoesRound(p, at, to, next, step) is not { } round)
        {
            FramesItWaitedOutsideACircle++;
            return;
        }
        if (round != next) (next, arrives) = (round, false);
        if (WaitsForSomeoneToPass(p, at, next) || !walksThrough && StepsTowardSomeoneStandingWhereItIsGoing(p, at, next))
        {
            FramesItWaitedForSomeoneToPass++;
            return;
        }
        if (StepsIntoACircleItKeepsOutOf(p, at, next))
        {
            FramesItWaitedOutsideACircle++;
            return;
        }
        if (arrives) Arrived(p);
        var heading = Vector2.Distance(next, at) > 1e-4f ? MathF.Atan2(next.X - at.X, next.Y - at.Y) : me.Rotation;
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), heading));
        put = next;
        stoodBefore = next;
    }

    // A point of its way short of its end that someone it must not meet has come to stand within the touch and half a yalm
    // of since it set off: it aims at the next instead, as it drops such a point setting off.
    private void DropThePointsSomeoneHasComeToStandBy(ScenarioProbe p)
    {
        while (!walksThrough && goal is { } point && (theRestOfTheWay.Count > 0 || thenOnto is not null) && WithinReachOfSomeoneItMustNotMeet(p, point))
            Arrived(p);
    }

    private void Arrived(ScenarioProbe p)
    {
        if (theRestOfTheWay.TryDequeue(out var next))
        {
            goal = next;
            return;
        }
        goal = null;
        if (thenOnto is not { } onto) return;
        thenOnto = null;
        walksOnto = onto;
        looksAgainAt = p.Time;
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

    // A step that would take it deeper into a circle it keeps out of.
    private bool StepsIntoACircleItKeepsOutOf(ScenarioProbe p, Vector2 at, Vector2 next)
        => keepsOutOf.SelectMany(circles => circles(p)).Any(circle => Deeper(circle, at, next));

    // A step that would take it deeper into a circle it walks round goes along the circle instead, on the side its way lies,
    // as a player walks round a puddle; null, to wait at the edge, where it is going lies inside it, where going along one
    // circle takes it deeper into another, or where it takes it toward someone standing it must not meet, within the touch
    // and half a yalm.
    private Vector2? RoundTheCirclesItGoesRound(ScenarioProbe p, Vector2 at, Vector2 to, Vector2 next, float step)
    {
        var circles = goesRound.SelectMany(each => each(p)).ToList();
        if (circles.Where(circle => Deeper(circle, at, next)).OrderBy(circle => Vector2.Distance(at, circle.Centre) - circle.Radius).FirstOrDefault() is not
            { Radius: > 0f } entered)
            return next;
        var (centre, radius) = entered;
        if (Vector2.Distance(to, centre) < radius) return null;
        var inward = Toward(at, centre);
        var side = Cross(inward, Toward(at, to)) >= 0f ? 1f : -1f;
        var along = at + Turned(inward, side * MathF.PI / 2f) * step;
        var stepped = centre + Toward(centre, along) * MathF.Max(Vector2.Distance(along, centre), MathF.Min(radius, Vector2.Distance(at, centre)));
        if (circles.Any(circle => Deeper(circle, at, stepped)) || !walksThrough && StepsTowardSomeoneStandingItMustNotMeet(p, at, stepped)) return null;
        FramesItWentRoundACircle++;
        return stepped;
    }

    // A step within the touch and half a yalm of someone standing it must not meet who stands that near where its walk ends,
    // the seat it walks onto after its way included.
    private bool StepsTowardSomeoneStandingWhereItIsGoing(ScenarioProbe p, Vector2 at, Vector2 next)
    {
        var end = thenOnto is { } onto && p.Member(onto) is { } partner ? Flat(partner.Position) : theRestOfTheWay.Count > 0 ? theRestOfTheWay.Last() : goal ?? next;
        return PerRole.All.Any(role => role != seat && MustNotMeet(p, role) && p.Member(role).IsAlive() && walks.GetValueOrDefault(role) == Vector2.Zero
                                       && Flat(p.Member(role)!.Position) is var them
                                       && Vector2.Distance(end, them) < TeaP2Constants.P2Geometry.NisiContact + AimsNoNearerThanTheTouchBy
                                       && Vector2.Distance(next, them) < TeaP2Constants.P2Geometry.NisiContact + AimsNoNearerThanTheTouchBy
                                       && Vector2.Distance(next, them) < Vector2.Distance(at, them));
    }

    private bool StepsTowardSomeoneStandingItMustNotMeet(ScenarioProbe p, Vector2 at, Vector2 next)
        => PerRole.All.Any(role => role != seat && MustNotMeet(p, role) && p.Member(role).IsAlive() && walks.GetValueOrDefault(role) == Vector2.Zero
                                   && Flat(p.Member(role)!.Position) is var them
                                   && Vector2.Distance(next, them) < TeaP2Constants.P2Geometry.NisiContact + AimsNoNearerThanTheTouchBy
                                   && Vector2.Distance(next, them) < Vector2.Distance(at, them));

    private static bool Deeper((Vector2 Centre, float Radius) circle, Vector2 at, Vector2 next)
        => Vector2.Distance(next, circle.Centre) < circle.Radius && Vector2.Distance(next, circle.Centre) < Vector2.Distance(at, circle.Centre) - 1e-5f;

    // Straight on, unless someone it must not meet stands within 2.5 y of the way: then round them, on the shorter side.
    // One whose 2.5 y holds where it is going is gone round as far off as that spot lies from them.
    private Vector2 RoundWhoStands(ScenarioProbe p, Vector2 at, Vector2 to)
    {
        var straight = Toward(at, to);
        if (walksThrough) return straight;
        var length = Vector2.Distance(at, to);
        foreach (var centre in PerRole.All
                     .Where(role => role != seat && MustNotMeet(p, role) && p.Member(role).IsAlive() && walks.GetValueOrDefault(role) == Vector2.Zero)
                     .Select(role => Flat(p.Member(role)!.Position))
                     .OrderBy(centre => Vector2.Distance(at, centre)))
        {
            var by = MathF.Min(GoesRoundAStandingSeatBy, Vector2.Distance(to, centre) - 0.05f);
            if (by <= 0f) continue;
            var toCentre = centre - at;
            var along = Vector2.Dot(toCentre, straight);
            if (along <= 0f || along >= length) continue;
            if (MathF.Abs(Cross(straight, toCentre)) >= by) continue;
            FramesItWentRoundSomeone++;
            var distance = toCentre.Length();
            var inward = toCentre / distance;
            var side = Cross(inward, straight) >= 0f ? 1f : -1f;
            Vector2 Round(float s) => distance <= by + 0.01f
                ? Vector2.Normalize(Turned(inward, s * MathF.PI / 2f) - 0.3f * inward)
                : Turned(inward, s * MathF.Asin(by / distance));
            if (!IntoAnotherStandingSeat(p, at, centre, Round(side), by)) return Round(side);
            var wide = by;
            by = MathF.Min(wide, SqueezesBetweenTwoStandingSeatsBy);
            if (MathF.Abs(Cross(straight, toCentre)) >= by) return straight;
            if (!IntoAnotherStandingSeat(p, at, centre, Round(side), by)) return Round(side);
            by = wide;
            if (!IntoAnotherStandingSeat(p, at, centre, Round(-side), by)) return Round(-side);
            by = MathF.Min(wide, SqueezesBetweenTwoStandingSeatsBy);
            return Round(side);
        }
        return straight;
    }

    // Whether going `way` from `at` round the seat standing at `round` by `by` brings it within that of another standing
    // seat it must not meet. Then it first squeezes through the gap on its own side, half a yalm past the touch of each, as
    // a player walks through a conga line standing 3.5 y apart; only where that gap is closed too does it go round the
    // other side of the first. Turning back to the other side would have it swing between the two sides frame by frame.
    private bool IntoAnotherStandingSeat(ScenarioProbe p, Vector2 at, Vector2 round, Vector2 way, float by)
    {
        var ahead = at + way * by;
        return PerRole.All.Any(role => role != seat && MustNotMeet(p, role) && p.Member(role).IsAlive() && walks.GetValueOrDefault(role) == Vector2.Zero
                                       && Flat(p.Member(role)!.Position) is var them && Vector2.Distance(them, round) > 0.05f
                                       && Vector2.Distance(ahead, them) < by);
    }

    // -- Its buttons --

    // Only a tank's seat on a tank's job, its client's, has a tank's cooldowns to press.
    private bool HasATanksCooldowns(ScenarioProbe p) => seat.IsTank() && p.Member(seat) is { } me && TankPresses.OnATankJob(me);

    // A tank's cooldown for a hit that asks one, as its client lets it press: Rampart while it is back, 90 s after its last
    // press, else its job's own long one.
    private const float RampartRecasts = 90f;
    private float rampartPressedAt = float.NegativeInfinity;

    private void PressATanksCooldown(ScenarioProbe p)
    {
        if (p.Time - rampartPressedAt >= RampartRecasts)
        {
            rampartPressedAt = p.Time;
            TopP6HumanMitigation.PressNow(p.World, [TopP6HumanMitigation.Rampart]);
            return;
        }
        TopP6HumanMitigation.PressNow(p.World, [(play.Job ?? (JobId)PartyPresets.Standard[(int)seat].ClassJob) switch
        {
            JobId.Warrior => TopP6HumanMitigation.Vengeance,
            JobId.DarkKnight => TopP6HumanMitigation.ShadowWall,
            JobId.Gunbreaker => TopP6HumanMitigation.Nebula,
            _ => TopP6HumanMitigation.Sentinel,
        }]);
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

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    private static Vector2 Turned(Vector2 v, float radians)
    {
        var (sin, cos) = MathF.SinCos(radians);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    private static Vector2 Toward(Vector2 from, Vector2 to) => Vector2.Distance(from, to) < 1e-4f ? Vector2.Zero : Vector2.Normalize(to - from);
}
