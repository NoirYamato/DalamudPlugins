using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P2OmegaMF;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Tests;

public enum TopP2HumanPace { Walking, Sprinting }

// How a scripted human plays its seat in Limitless Synergy: its pace, how late it reacts to what it sees, how far off its
// spots it stands, a yalm toward `AsideBearing` when `Aside` is one, and as a tank which side of the shield clone it
// baits Beyond Defense on (clockwise of it from the middle, or not), how far past its clone it takes its tether, and
// whether it keeps the tether it is dealt, or takes the one the other tank leaves, rather than its own clone's.
internal sealed record TopP2HumanPlay(PartyRole Seat, TopP2HumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    bool Clockwise = true, float PastItsClone = 27f, bool KeepsEither = false);

// The scripted human the suite seats from the start of Limitless Synergy. It plays LPDU's steps from what a player sees,
// on spots of its own: the bar, the tethers, the arrow once its strip shows, the cones going off, the jump.
internal sealed class TopP2OmegaMFHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;

    private const float TheBarStarts = 78.6f, TheTethersShow = 88.81f, TheArrowShows = 88.99f + 5f, TheConesGoOff = 97.05f;
    private const float TheRuinShows = 108.7f, PilePitchLands = 111.6f;

    private const float TakesItsTetherAheadBy = 2f, HoldsItsTetherOut = 19f;
    private const float OffTheStripBy = 6.5f, OffTheConesBy = 50f;

    private static readonly Vector2 AtC = new(0f, 5.5f);

    private readonly TopP2HumanPlay play;
    private readonly HashSet<string> problems = [];
    private TopP2OmegaMFState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;

    private TopP2OmegaMFHuman(TopP2HumanPlay play) => this.play = play;

    public IReadOnlyCollection<string> Problems => problems;

    public static (ScenarioRun Run, TopP2OmegaMFHuman Human) Play(TopP2HumanPlay play, int seed, Action<TopP2OmegaMFStateOverrides>? pin = null)
    {
        var human = new TopP2OmegaMFHuman(play);
        var run = ScenarioRun.Execute(typeof(TopP2OmegaMFScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o =>
            {
                var overrides = (TopP2OmegaMFStateOverrides)o;
                overrides.StartFrom = TopP2OmegaMFPart.LimitlessSynergy;
                pin?.Invoke(overrides);
            },
            Takeovers = [new Takeover(0f, null)],
            Probe = human.Tick,
        });
        return (run, human);
    }

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((TopP2OmegaMFScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(p, me), delta);
    }

    private Vector2 Goal(ScenarioProbe p, SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        var tank = play.Seat.IsTank();
        return seen switch
        {
            < TheBarStarts => Flat(me.Position),
            < TheTethersShow => Aside(AtC),
            < TheConesGoOff when tank => TheTether(p, me, seen),
            < TheArrowShows => Aside(AtC),
            < TheConesGoOff => Aside(OutOfTheStripAndTheCones()),
            < TheRuinShows when tank => Aside(TheBait()),
            < PilePitchLands when tank && me.HasStatus(StatusId.TwiceComeRuin) => AwayFromTheLandedClone(),
            < PilePitchLands => Aside(Vector2.Zero),
            _ => Aside(new(0f, -6f)),
        };
    }

    // The main tank the northern clone's and the off tank the southern's: onto its line just ahead of whoever holds it,
    // then out past the clone. A tank that holds the other too waits for the other tank to take it.
    private Vector2 TheTether(ScenarioProbe p, SimCharacter me, float seen)
    {
        var ofMIsNorthern = Bearing(state.BladedanceMBearing).Y < 0f;
        var otherTank = p.Member(play.Seat == MainTank ? OffTank : MainTank);
        var takesOfM = play.KeepsEither && (state.TetherOfM?.B == me || state.TetherOfF?.B == me) ? state.TetherOfM?.B == me
            : play.KeepsEither && (state.TetherOfM?.B == otherTank || state.TetherOfF?.B == otherTank) ? state.TetherOfF?.B == otherTank
            : ofMIsNorthern == (play.Seat == MainTank);
        var (mine, other) = takesOfM ? (state.TetherOfM, state.TetherOfF) : (state.TetherOfF, state.TetherOfM);
        var bearing = takesOfM ? state.BladedanceMBearing : state.BladedanceFBearing;
        if (mine is not { IsActive: true, A: { } clone, B: { } holder }) return Flat(me.Position);
        if (holder != me)
        {
            if (seen > TheArrowShows + 2f) problems.Add($"the human never got its tether, still on another player");
            var ahead = Flat(clone.Position) - Flat(holder.Position);
            return Flat(holder.Position) + Vector2.Normalize(ahead) * TakesItsTetherAheadBy;
        }
        if (other is { IsActive: true } && other.B == me)
        {
            if (seen > TheArrowShows + 1f) problems.Add("nobody took the other tether off the human");
            return Flat(me.Position);
        }
        var out_ = seen < TheArrowShows
            ? play.PastItsClone
            : Enumerable.Range(0, 60).Select(angle => (float)angle).OrderBy(angle => MathF.Abs(angle - play.PastItsClone))
                .First(angle => OffTheStrip(Bearing(bearing + angle) * HoldsItsTetherOut) >= OffTheStripBy);
        return Bearing(bearing + out_) * HoldsItsTetherOut;
    }

    private Vector2 OutOfTheStripAndTheCones()
    {
        var spots = from r in Enumerable.Range(0, 20)
            from turn in Enumerable.Range(0, 36)
            let spot = Bearing(10f * turn) * (0.5f * r)
            where OffTheStrip(spot) >= OffTheStripBy && !InACone(spot)
            orderby spot.LengthSquared()
            select (Vector2?)spot;
        if (spots.FirstOrDefault() is { } safe) return safe;
        problems.Add("nowhere near the middle was clear of the arrow and both cones");
        return AtC;
    }

    private bool InACone(Vector2 spot)
        => new[] { state.TetherOfM, state.TetherOfF }.Any(tether =>
        {
            if (tether is not { IsActive: true, A: { } clone, B: { } holder }) return false;
            var axis = Vector2.Normalize(Flat(holder.Position) - Flat(clone.Position));
            var toSpot = Vector2.Normalize(spot - Flat(clone.Position));
            return Vector2.Dot(axis, toSpot) > MathF.Cos(OffTheConesBy * MathF.PI / 180f);
        });

    private float OffTheStrip(Vector2 spot)
    {
        if (state.ArrowLine is not { } line) return float.MaxValue;
        var along = new Vector2(MathF.Sin(line.Rotation), MathF.Cos(line.Rotation));
        var from = spot - Flat(line.Position);
        return MathF.Abs(from.X * along.Y - from.Y * along.X);
    }

    private Vector2 TheBait() => Bearing(state.ShieldBearing) * 7f + ItsSide() * 4f;

    private Vector2 AwayFromTheLandedClone() => Bearing(state.ShieldBearing) * -3f + ItsSide() * 11f;

    private Vector2 ItsSide()
    {
        var toTheShield = Bearing(state.ShieldBearing);
        var clockwise = new Vector2(-toTheShield.Y, toTheShield.X);
        return play.Clockwise ? clockwise : -clockwise;
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f) return;
        var speed = play.Pace == TopP2HumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot) => play.Aside == 0f ? spot : spot + Bearing(play.AsideBearing) * play.Aside;

    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
