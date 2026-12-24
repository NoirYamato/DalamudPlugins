using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P2KingThordan;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Tests;

public enum DsrP2HumanPace { Walking, Sprinting }

// How a scripted human plays its seat in P2: its pace, how late it reacts to what it sees, how far off its spots it
// stands, toward `AsideBearing` (less where a spot leaves less room), and what it picks where the strat leaves the pick
// to the players, each the likeliest by default: where it takes its Skyward Leap (97, -97 or 180 degrees from King
// Thordan), which tower under him it soaks (0, 45, -45), which end it takes a paladin's tether to (17 or -17 degrees) and
// whether it crosses over with it, which inner tower and which corner of the last eight it takes. `TakesTheOther`: the
// tower of its quadrant that was its partner's. `StaysHome`: on its own cardinal with Prey, without the swap.
// `TankBearing`: which side of King Thordan it holds him on, degrees from north. On a `Job` it presses nothing as a tank.
internal sealed record DsrP2HumanPlay(PartyRole Seat, DsrP2HumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    float? Leaps = null, float? Shares = null, float? TankEnd = null, bool StaysUncrossed = false, float? Inner = null, int? Corner = null,
    bool TakesTheOther = false, bool StaysHome = false, float TankBearing = 0f, JobId? Job = null);

// The scripted human the suite seats from P2's first moment, or a later start's. It plays LPDU's steps from what a player
// sees, on spots of its own, and presses its own Provoke, cooldowns, and Arm's Length or Surecast.
internal sealed class DsrP2KingThordanHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;

    private const float TheFirstMercyLocks = 12.20f, HeJumpsBack = 21.5f, TheDiversAreHere = 34.4f, TheStormStrikes = 42.55f;
    private const float TheSecondMercyLocks = 47.47f, TheLeapsAreMarked = 49.39f, TheTethersShow = 53.75f, TheRageHits = 59.0f, TheTowersLand = 62.23f;
    private const float TheHeelIsNext = 74.2f, HeavensHeelHit = 80.2f, TheMightsAreDone = 87f, ZephirinIsHere = 102.4f, TheSwordsAreMarked = 103.14f;
    private const float BothGazesAreClose = 110.3f, TheLastOrbHasBurst = 117.7f, PreyIsMarked = 121.59f;
    private const float TheIceHits = 129.37f, TheFirstTowersLand = 133.64f, ThePushComes = 143.75f, ThePushLands = 144.7f, TheLastTowersLand = 146.97f;
    private const float HeWalksIn = 171.0f;

    private static readonly float[] RunTurns = [0f, 22f, 45f, 69f, 94f, 118f, 142f];
    private static readonly PartyRole[] NotTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private readonly DsrP2HumanPlay play;
    private readonly HashSet<string> problems = [];
    private readonly HashSet<string> pressed = [];
    private DsrP2KingThordanState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;
    private float? clearBearing;
    private float leapTurn;
    private DsrP2Tower tower;
    private float ranFrom, runTurn;
    private float? swingStarted;
    private float swingFront;

    private DsrP2KingThordanHuman(DsrP2HumanPlay play) => this.play = play;

    public IReadOnlyCollection<string> Problems => problems;

    // Its hits check its mitigation, as they do with the UserActions module on.
    public static (ScenarioRun Run, DsrP2KingThordanHuman Human) Play(DsrP2HumanPlay play, int seed, Action<DsrP2KingThordanStateOverrides>? pin = null)
    {
        var human = new DsrP2KingThordanHuman(play);
        var run = ScenarioRun.Execute(typeof(DsrP2KingThordanScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            UserActionsEnabled = true,
            Overrides = o =>
            {
                if (play.Job is { } job) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
                pin?.Invoke((DsrP2KingThordanStateOverrides)o);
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
            state = ((DsrP2KingThordanScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f) return;
        Presses(me);
        if (me.MovementLocked) return;
        Walk(me, Goal(p, me), delta);
        if (clock.Now - play.Late is > BothGazesAreClose and < 112.0f) LookAway(me);
    }

    private bool InGroupOne => DsrLpdu.InGroupOne(play.Seat);
    private bool Heals => play.Seat is RegenHealer or ShieldHealer;
    private bool Marked => state.Leapt.Contains(play.Seat);
    private bool HasPrey => state.Prey.Contains(play.Seat);
    private bool OfThePreysGroup => DsrP2KingThordanState.IsASupport(play.Seat) == (state.PreyOn == DsrP2PreyOn.Supports);

    private Vector2 Goal(ScenarioProbe p, SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        var here = Flat(me.Position);
        return seen switch
        {
            < 0.4f => here,
            < TheFirstMercyLocks => play.Seat == MainTank ? Aside(Boss + Spot(play.TankBearing, 4f)) : seen < 2.6f ? here : Aside(AcrossFromHisTarget()),
            < HeJumpsBack => StepsAside(here),
            < TheDiversAreHere => Forget(Aside(Middle)),
            < TheStormStrikes => Aside(OnTheLine, 0.4f),
            < TheSecondMercyLocks => WalksIn(seen),
            < TheLeapsAreMarked + 0.6f => StepsAside(here),
            < TheRageHits + 0.1f => ForTheLeaps(me, seen),
            < TheTowersLand + 0.1f => play.Seat.IsTank() ? here : Aside(StrengthTower, 1f),
            < TheHeelIsNext => Aside(play.Seat == MainTank ? Spot(play.TankBearing, 4f) : Middle),
            < HeavensHeelHit + 2f when play.Seat == OffTank => new(4.8f, 0f),
            < TheMightsAreDone when play.Seat == MainTank => Aside(Spot(play.TankBearing, 4f)),
            < TheMightsAreDone => Aside(Middle),
            < ZephirinIsHere => Aside(Middle),
            < TheSwordsAreMarked + 0.6f => Spot(state.ZephirinAt + (InGroupOne ? 180f : 0f), 12f),
            _ when seen < TheOrbInFrontHasBurst => Aside(Spot(Axis + 12f * state.BladesTurn, 20f), 0.4f),
            < TheLastOrbHasBurst => Aside(Spot(Axis + 33f * state.BladesTurn, 20f), 0.4f),
            < PreyIsMarked + 0.6f => Aside(Spot(DsrP2KingThordanState.Home(play.Seat) * 90f, 10.9f), 0.5f),
            < TheIceHits + 0.1f => Aside(Spot(Cardinal * 90f, 10.9f), 0.5f),
            < TheFirstTowersLand => FirstTower(p, here),
            _ when clock.Now < TheLastTowersLand + 0.2f => HasPrey ? Runs(p, here, seen) : ForTheLastTowers(here, seen),
            < HeWalksIn => Aside(play.Seat.IsTank() ? new(-0.5f, -13f) : Heals ? new(0f, -9f) : new(0f, -5.5f)),
            _ => RoundTheSwings(seen),
        };
    }

    private Vector2 Forget(Vector2 goal)
    {
        clearBearing = null;
        return goal;
    }

    private Vector2 Boss => state.Thordan is { } thordan ? Flat(thordan.Position) : Vector2.Zero;

    private Vector2 Middle => play.Seat == MainTank ? new(0f, -4f) : play.Seat == OffTank ? new(3f, 3f) : new(0f, 5f);

    private Vector2 AcrossFromHisTarget()
        => state.Thordan?.Target is { } target && Vector2.Distance(Flat(target.Position), Boss) > 0.5f
            ? Boss + Vector2.Normalize(Boss - Flat(target.Position)) * 5.5f : Boss + new Vector2(0f, 5.5f);

    // Clear of everyone it saw bunched up as the bar ended, the way that is nearest.
    private Vector2 StepsAside(Vector2 here)
    {
        if (clearBearing is null)
        {
            var from = Degrees(here - Boss);
            clearBearing = from;
            for (var turn = 0f; turn <= 180f && state.LockedCones.Any(cone => MathF.Abs(Turn(cone, clearBearing.Value)) < 23f); turn += 1f)
                clearBearing = state.LockedCones.All(cone => MathF.Abs(Turn(cone, from + turn)) >= 23f) ? from + turn
                    : state.LockedCones.All(cone => MathF.Abs(Turn(cone, from - turn)) >= 23f) ? from - turn : clearBearing;
        }
        return Boss + Spot(clearBearing.Value, MathF.Max(4f, Vector2.Distance(here, Boss)));
    }

    // ---- Strength of the Ward

    private float OwnEnd => state.SafeEnd + (InGroupOne ? 180f : 0f);

    private Vector2 OnTheLine => play.Seat.IsTank() ? Spot(OwnEnd, 20.2f) : Heals ? Spot(OwnEnd, 13.8f)
        : play.Seat is MeleeDpsA or MeleeDpsB ? Spot(OwnEnd + 18f, 19.7f) : Spot(OwnEnd - 18f, 19.9f);

    // Each ring passes before it steps in behind it.
    private Vector2 WalksIn(float seen)
    {
        var angle = MathF.Abs(Turn(OwnEnd, state.GuerriqueAt));
        var (waits, until) = angle switch
        {
            < 46f when Heals => (13.8f, 42.6f),
            < 1f => (19.6f, 44.35f),
            < 46f => (17.6f, 44.35f),
            < 91f => (13.6f, 44.35f),
            < 136f => (12.9f, 46.22f),
            _ => (11.7f, 46.22f),
        };
        return seen < until ? Spot(OwnEnd, waits) : Spot(OwnEnd, 5.5f);
    }

    private Vector2 FromHim(float turn, float radius) => Spot(state.LandsAt + turn, radius);

    private Vector2 ForTheLeaps(SimCharacter me, float seen)
    {
        clearBearing = null;
        if (play.Seat.IsTank()) return TheTether(me, seen);
        if (!Marked) return Aside(FromHim(0f, 20f), 0.8f);
        if (leapTurn == 0f)
            leapTurn = play.Leaps ?? new[] { 97f, -97f, 180f }.OrderBy(turn => Vector2.Distance(Flat(me.Position), FromHim(turn, 20f))).First();
        return Aside(FromHim(leapTurn, 20f), 0.8f);
    }

    // Onto the line from the paladin across, then to its end with it.
    private Vector2 TheTether(SimCharacter me, float seen)
    {
        var end = play.TankEnd ?? (play.Seat == MainTank ? 17f : -17f);
        var tethers = new[] { state.AdelphelsTether, state.JanlenouxsTether }.OfType<SimTether>().Where(tether => tether.IsActive).ToList();
        if (seen < TheTethersShow || tethers.Count == 0) return FromHim(-MathF.Sign(end) * 4f, 16.5f);
        if (tethers.FirstOrDefault(tether => tether.B == me) is { } mine)
            return Side(mine) == MathF.Sign(end) ? FromHim(MathF.Sign(end) * 16f, 20.4f) : FromHim(end, 20.2f);
        var wants = play.StaysUncrossed ? MathF.Sign(end) : -MathF.Sign(end);
        var fetches = tethers.OrderBy(tether => Side(tether) == wants ? 0 : 1).First();
        if (seen > TheTethersShow + 3f) problems.Add("the human never got a paladin's tether");
        return Flat(fetches.B!.Position) + Vector2.Normalize(Flat(fetches.A!.Position) - Flat(fetches.B.Position)) * 3.5f;
    }

    private float Side(SimTether tether) => MathF.Sign(Turn(state.LandsAt, Degrees(Flat(tether.A!.Position))));

    private Vector2 StrengthTower
    {
        get
        {
            if (Marked) return FromHim(leapTurn == 0f ? 180f : leapTurn == 180f ? 180f : MathF.Sign(leapTurn) * 90f, 12f);
            var spared = NotTanks.Where(role => !state.Leapt.Contains(role)).ToList();
            return FromHim(play.Shares ?? new[] { 0f, 45f, -45f }[spared.IndexOf(play.Seat)], 12f);
        }
    }

    // ---- Sanctity of the Ward

    // The sphere at the end of a charge that was in the way of its second spot.
    private float TheOrbInFrontHasBurst
        => (state.Zephirin is DsrP2Corner.Northeast or DsrP2Corner.Southwest) == (state.Blades == DsrP2Turn.CounterClockwise) ? 114.2f : 115.45f;

    // A sword on the wrong side changes places with its role partner.
    private float Axis
    {
        get
        {
            var pair = new[] { play.Seat, DsrLpdu.RolePartner(play.Seat) };
            var wrong = pair.Any(seat => seat == state.FirstSword && !DsrLpdu.InGroupOne(seat)) || pair.Any(seat => seat == state.SecondSword && DsrLpdu.InGroupOne(seat));
            return state.ZephirinAt + (InGroupOne != wrong ? 180f : 0f);
        }
    }

    private void LookAway(SimCharacter me)
    {
        var from = Flat(me.Position);
        var both = Vector2.Normalize(Spot(state.GazeAt, 25f) - from) + Vector2.Normalize(Spot(state.EyeAt, 40f) - from);
        var one = Spot(state.GazeAt, 25f) - from;
        var away = both.Length() < 0.05f ? new Vector2(-one.Y, one.X) : -both;
        me.SetRotation(MathF.Atan2(away.X, away.Y));
    }

    private int Cardinal => Cardinals()[play.Seat];

    // LPDU's, but for a human who stays home and leaves its place in the swap to whoever would have had its own.
    private IReadOnlyDictionary<PartyRole, int> Cardinals()
    {
        var at = DsrP2KingThordanState.CardinalsFor(state.Prey).ToDictionary(one => one.Key, one => one.Value);
        var home = DsrP2KingThordanState.Home(play.Seat);
        if (!play.StaysHome || at[play.Seat] == home) return at;
        var other = at.First(one => one.Value == home && DsrP2KingThordanState.IsASupport(one.Key) == DsrP2KingThordanState.IsASupport(play.Seat)).Key;
        (at[other], at[play.Seat]) = (at[play.Seat], home);
        return at;
    }

    private Vector2 FirstTower(ScenarioProbe p, Vector2 here)
    {
        if (!pressed.Contains("a tower"))
        {
            pressed.Add("a tower");
            tower = PickATower();
            var both = state.Towers.Where(one => one.Quadrant == Cardinal).ToList();
            if (play.TakesTheOther && both.Count == 2) tower = both.First(one => one != tower);
        }
        if (tower.Quadrant is not { } quadrant) return Aside(Spot(tower.Degrees, 3.6f), 0.4f);
        if (here.Length() < 12.4f) return Aside(Spot(quadrant * 90f, 13f), 0.3f);
        return Aside(Spot(quadrant * 90f + MathF.Sign(MathF.Round(Turn(quadrant * 90f, tower.Degrees))) * 25f, 18.8f), 0.4f);
    }

    private DsrP2Tower PickATower()
    {
        var cardinals = Cardinals();
        List<DsrP2Tower> Outer(PartyRole role) => state.Towers.Where(one => one.Quadrant == cardinals[role]).ToList();
        int Rank(PartyRole role, DsrP2Tower one) => MathF.Round(Turn(cardinals[role] * 90f, one.Degrees)) switch { 0f => 0, < 0f => 1, _ => 2 };
        var partner = PerRole.All.First(role => role != play.Seat && cardinals[role] == cardinals[play.Seat]);
        var taker = OfThePreysGroup ? play.Seat : partner;
        DsrP2Tower first;
        if (state.Prey.Contains(taker))
        {
            var other = state.Prey.First(role => role != taker);
            var (one, two) = taker < other ? (taker, other) : (other, taker);
            var pair = (from a in Outer(one) from b in Outer(two) orderby -MathF.Round(MathF.Abs(Turn(a.Degrees, b.Degrees))), Rank(one, a), Rank(two, b) select (a, b)).First();
            first = taker == one ? pair.a : pair.b;
        }
        else first = Outer(taker).OrderBy(one => Rank(taker, one)).First();
        if (OfThePreysGroup) return first;
        if (Outer(play.Seat).Where(one => one != first).Cast<DsrP2Tower?>().FirstOrDefault() is { } second) return second;
        var inner = state.Towers.Where(one => one.Quadrant is null).ToList();
        if (play.Inner is { } wants && inner.Where(one => MathF.Abs(Turn(cardinals[play.Seat] * 90f + wants, one.Degrees)) < 1f).Cast<DsrP2Tower?>().FirstOrDefault() is { } wanted)
            return wanted;
        // The one nobody else has clockwise of their own cardinal comes before one somebody has.
        var others = PerRole.All.Where(role => role != play.Seat && DsrP2KingThordanState.IsASupport(role) != (state.PreyOn == DsrP2PreyOn.Supports) && Outer(role).Count == 1);
        var spoken = others.Select(role => (cardinals[role] * 90f + 45f) % 360f).ToList();
        return inner.OrderBy(one => MathF.Round(Turn(cardinals[play.Seat] * 90f, one.Degrees)) == 45f ? 0 : spoken.Contains(one.Degrees) ? 2 : 1)
            .ThenBy(one => MathF.Abs(Turn(cardinals[play.Seat] * 90f, one.Degrees))).First();
    }

    // Seven drops round the wall, one step each, short enough to stop well behind the other Prey's first; then on to the
    // cardinal across.
    private Vector2 Runs(ScenarioProbe p, Vector2 here, float seen)
    {
        if (seen < CometsAppearAt[0] + 0.04f) return here;
        if (runTurn == 0f)
        {
            ranFrom = Degrees(here);
            var other = p.Member(state.Prey.First(role => role != play.Seat));
            var ahead = other is null || !other.IsAlive() ? 360f : (Turn(ranFrom, Degrees(Flat(other.Position))) + 360f) % 360f;
            runTurn = MathF.Max(96f, ahead - 38f);
        }
        var wave = CometsAppearAt.Count(at => seen >= at + 0.04f);
        if (wave >= RunTurns.Length) return AlongTheWall(here, Cardinal * 90f + 180f);
        return AlongTheWall(here, ranFrom + (runTurn >= RunTurns[^1] ? RunTurns[wave] : runTurn * wave / (RunTurns.Length - 1)));
    }

    private Vector2 ForTheLastTowers(Vector2 here, float seen)
    {
        var degrees = OfThePreysGroup ? Cardinal * 90f : play.Corner is { } corner ? corner * 90f + 45f : Cardinal * 90f + 45f;
        if (here.Length() > 10f) return seen > ThePushComes && here.Length() < 17f ? here : AlongTheWall(here, degrees);
        return clock.Now > ThePushComes ? here : Aside(Spot(degrees, 2.3f), 0.3f);
    }

    private static Vector2 AlongTheWall(Vector2 here, float degrees)
    {
        var turn = Turn(Degrees(here), degrees);
        return Spot(Degrees(here) + Math.Clamp(turn, -15f, 15f), 19.6f);
    }

    // ---- after Ultimate End

    private Vector2 RoundTheSwings(float seen)
    {
        if (state.Thordan is not { } thordan) return new(0f, -5f);
        if (state.Swinging is not { } swing)
        {
            swingStarted = null;
            return play.Seat == MainTank ? new(0f, -13.4f) : Aside(new(0f, -4.4f), 0.5f);
        }
        if (swingStarted is null)
        {
            swingStarted = clock.Now;
            swingFront = 180f - thordan.Rotation * 180f / MathF.PI;
        }
        var after = seen - swingStarted.Value;
        var side = swing == DsrP2Swing.RightFirst ? 1f : -1f;
        if (after < 0.2f) return play.Seat == MainTank ? new(0f, -13.4f) : new(0f, -4.4f);
        return Boss + Spot(swingFront + side * (after < 3.9f ? 145f : 90f), 4.4f);
    }

    // ---- its own presses

    private void Presses(SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        if (seen is > 142.8f and < 144f && Flat(me.Position).Length() > 10f) Once("Arm's Length", () => me.AddStatus(1209, 6f));
        if (!play.Seat.IsTank() || play.Job is not null) return;
        if (play.Seat == MainTank && seen is > 14.6f and < 18f) Once("the first Mights", () => me.AddStatus(82, 10f));
        if (seen is > 57.0f and < 58f) Once("the bash", () => Mitigates(me));
        if (play.Seat == OffTank && seen is > 75.0f and < 76f) Once("the Heel", () => Provokes(me));
        if (play.Seat == OffTank && seen is > 78.0f and < 79f) Once("the Heel's cooldowns", () => Mitigates(me));
        if (play.Seat == MainTank && seen is > 82.0f and < 83f) Once("the last Mights", () =>
        {
            Provokes(me);
            Mitigates(me);
        });
    }

    private void Provokes(SimCharacter me) => state.Thordan?.Provoke(me);

    // Rampart and Damnation.
    private static void Mitigates(SimCharacter me)
    {
        me.AddStatus(1191, 20f);
        me.AddStatus(3832, 15f);
    }

    private void Once(string what, Action press)
    {
        if (pressed.Add(what)) press();
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f) return;
        var speed = play.Pace == DsrP2HumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot, float most = 1f) => spot + Spot(play.AsideBearing, MathF.Min(play.Aside, most));

    private static Vector2 Spot(float degrees, float radius) => Flat(At(degrees, radius));

    private static float Degrees(Vector2 spot) => DegreesOf(new Vector3(spot.X, 0f, spot.Y));

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
