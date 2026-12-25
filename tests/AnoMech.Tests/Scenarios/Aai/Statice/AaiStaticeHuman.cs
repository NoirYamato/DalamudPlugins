using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Aai.Statice;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// How a scripted human plays its seat against Statice: the strat it plays, its pace, how late it reacts to what it sees and how far off
// its spots it stands, toward `AsideBearing`, where there is room for it. A contrary one takes the other side or another place wherever two are as good.
internal sealed record AaiStaticeHumanPlay(PartyRole Seat, int Strat, AssHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    bool IsContrary = false)
{
    public bool IsEu => Strat == 0;
}

// It plays the party finder strats from what a player sees, on spots of its own: it reads the gun, the links, the board, the rings and the
// arms off the screen and works out where they leave room.
internal sealed class AaiStaticeHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;
    private const float Clear = 1.3f;
    private const float RoomByTheWall = 19.2f;
    private const ushort ArmsLength = 1209;
    private const float PressesArmsLengthAt = 149.4f;

    private readonly AaiStaticeHumanPlay play;
    private AaiStaticeState state = null!;
    private PhaseClock clock = null!;
    private ScenarioProbe probe = null!;
    private float lastTick;
    private bool pressed;
    private float? faces;

    private AaiStaticeHuman(AaiStaticeHumanPlay play) => this.play = play;

    public static ScenarioRun Play(AaiStaticeHumanPlay play, int seed, Action<AaiStaticeStateOverrides>? pin = null, float? stopAt = null, Action<ScenarioProbe>? look = null)
    {
        var human = new AaiStaticeHuman(play);
        return ScenarioRun.Execute(typeof(AaiStaticeScenario), play.Strat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((AaiStaticeStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            StopAt = stopAt,
            Probe = look is null ? human.Tick : human.Tick + look,
        });
    }

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        probe = p;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((AaiStaticeScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (!pressed && clock.Now is > PressesArmsLengthAt and < PressesArmsLengthAt + 1f)
        {
            pressed = true;
            me.AddStatus(ArmsLength, 6f);
        }
        if (delta <= 0f || me.MovementLocked) return;
        faces = null;
        Walk(me, Goal(me), delta);
    }

    private Vector2 Where(PartyRole role) => probe.Member(role) is { } member ? Flat(member.Position) : Vector2.Zero;

    private static IReadOnlyList<PartyRole> Seats => PartySeats.Light.Roles;

    private Vector2 Goal(SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        var at = Flat(me.Position);
        if (seen < 0.3f && state.StartsAt == 0f) return at;
        return seen switch
        {
            < 34.8f => Aside(Loose),
            < 42.4f => InTheTrap(0),
            < 45.2f => Aside(Loose),
            < 49.4f => Aside(InTheSlice(state.Guns[0])),
            < 60f => Aside(Loose),
            < 74.8f => InTheTrapAmongBombs(at, state.Trap(1), state.FirstBombs.LitSpots()),
            < 111.6f => Aside(Loose),
            < 125.1f => OnTheFirstDartboard(at, seen),
            < 148.1f => Aside(Loose),
            < 153.3f => Aside(InTheSlice(state.Guns[1])),
            < 155.8f => Aside(Loose),
            < 164.3f => MarchedIntoTheTrap(at),
            < 179.75f => Aside(Loose),
            < 205.3f => AtTheFirstPresents(at, seen),
            < 225.3f => Aside(Loose),
            < 245.3f => OnTheLastDartboard(at, seen),
            < 284.6f => Aside(Loose),
            < 292.1f => InTheTrap(4),
            < 299.6f => Aside(Loose),
            < 320.3f => AtTheLastPresents(at, seen),
            _ => Aside(Loose),
        };
    }

    private Vector2 Loose => play.Seat switch
    {
        MainTank => new(0f, -6.5f),
        MeleeDpsA => new(2.5f, 5f),
        RegenHealer => new(-4f, 8f),
        _ => new(4f, 8f),
    };

    private float OwnBearing => 90f * Seats.ToList().IndexOf(play.Seat);

    // ---- the gun

    private Vector2 InTheTrap(int which) => Aside(state.Trap(which) == AaiTrap.Stack ? new Vector2(0f, 6f) : Way(OwnBearing) * 7.5f);

    private static Vector2 InTheSlice(AaiGun gun) => Way(SafeBearing(gun)) * 6.5f;

    // Of the rounds in between, the one that misloaded: the slice it makes safe carries the number of the round before.
    private static float SafeBearing(AaiGun gun) => 60f * (Enumerable.Range(2, 6).Single(gun.Misloads) - 2);

    private static float FromTheBombs(Vector2 spot, IReadOnlyList<Vector2> lit) => lit.Min(bomb => Vector2.Distance(bomb, spot)) - 12f;

    private Vector2 InTheTrapAmongBombs(Vector2 at, AaiTrap trap, IReadOnlyList<Vector2> lit) =>
        trap == AaiTrap.Stack ? WithTheOthers(at, lit) : Dodge(at, Aside(Way(OwnBearing) * 16f), reach: 38f, spot => FromTheBombs(spot, lit));

    // Beside them once all three stand together somewhere clear, and until then in the middle or as far from the bombs as there is.
    private Vector2 WithTheOthers(Vector2 at, IReadOnlyList<Vector2> lit)
    {
        var others = Seats.Where(role => role != play.Seat).Select(Where).ToList();
        var middle = others.Aggregate((sum, one) => sum + one) / 3f;
        var plan = others.All(one => Vector2.Distance(one, middle) < 1.5f) && FromTheBombs(middle, lit) > 0.5f ? middle
            : FromTheBombs(Vector2.Zero, lit) > 0f ? Vector2.Zero : Floor().MaxBy(spot => FromTheBombs(spot, lit));
        return Dodge(at, Aside(plan), reach: 3f, spot => FromTheBombs(spot, lit), clear: 0.5f);
    }

    // ---- the first dartboard

    // Tank blue, healer yellow and the DPS red, but with darts on both DPS the melee takes the colour of the support without one.
    private AaiColour? MyColour
    {
        get
        {
            if (!state.FirstDarts.Contains(play.Seat)) return null;
            if (play.Seat == MainTank) return AaiColour.Blue;
            if (play.Seat == RegenHealer) return AaiColour.Yellow;
            if (play.Seat == PhysRangedDps || !state.FirstDarts.Contains(PhysRangedDps)) return AaiColour.Red;
            return state.FirstDarts.Contains(MainTank) ? AaiColour.Yellow : AaiColour.Blue;
        }
    }

    private static readonly float[] Numerals = [.. Enumerable.Range(0, 12).Select(line => 30f * line)];

    // How far inside a cell of that colour a spot is.
    private static float InsideTheColour(Vector2 spot, AaiColour? colour)
    {
        if (colour is not { } mine) return 9f;
        var slice = (int)(Bearing(spot) / 30f) % 12;
        var isOuter = spot.Length() >= 12f;
        if ((slice + (isOuter ? 0 : 1)) % 3 != (int)mine) return -1f;
        var fromTheLines = spot.Length() * MathF.Sin(MathF.Min(Bearing(spot) % 30f, 30f - Bearing(spot) % 30f) * MathF.PI / 180f);
        return MathF.Min(fromTheLines, MathF.Abs(spot.Length() - 12f));
    }

    private float? myLine;

    private Vector2 OnTheFirstDartboard(Vector2 at, float seen)
    {
        var lit = state.TurningBombs.LitSpots(state.RingSteps);
        if (state.Trap(2) == AaiTrap.Spread)
            return Dodge(at, Aside(Way(OwnBearing) * 15.5f), reach: 38f, spot => MathF.Min(FromTheBombs(spot, lit), InsideTheColour(spot, MyColour)), clear: 1.1f);

        var goesOffInTheMiddle = lit.Contains(Vector2.Zero);
        if (!goesOffInTheMiddle && !play.IsContrary) return InTheMiddleOfTheBoard(at, seen, lit);
        // A contrary one goes out between two bombs whether or not the middle is clear.
        var waits = goesOffInTheMiddle ? 14.5f : 12f;
        var open = Numerals.Where(line => FromTheBombs(Way(line) * waits, lit) > 0.6f).OrderByDescending(line => FromTheBombs(Way(line) * waits, lit.Where(bomb => bomb != Vector2.Zero).ToList())).ToList();
        myLine ??= open[play.IsContrary && open.Count > 1 ? 1 : 0];
        var wait = Way(myLine.Value) * waits;
        if (seen < 121.8f || MyColour is null) return Dodge(at, Aside(wait), reach: 2f, spot => FromTheBombs(spot, lit), clear: 0.5f);
        var cells = new[] { Way(myLine.Value + 5.5f) * 13.3f, Way(myLine.Value - 5.5f) * 13.3f, Way(myLine.Value + 7f) * 10.7f, Way(myLine.Value - 7f) * 10.7f };
        return Aside(cells.Where(cell => InsideTheColour(cell, MyColour) > 0f).MinBy(cell => Vector2.Distance(cell, at)), atMost: 0.5f);
    }

    // Within three yalms of the middle every colour is a step away.
    private Vector2 InTheMiddleOfTheBoard(Vector2 at, float seen, IReadOnlyList<Vector2> lit)
    {
        if (seen < 121.8f || MyColour is null) return Dodge(at, Aside(Vector2.Zero), reach: 2f, spot => FromTheBombs(spot, lit), clear: 0.5f);
        return Aside(Numerals.Select(line => Way(line + 15f) * 2.4f).Where(cell => InsideTheColour(cell, MyColour) > 0f).MinBy(cell => Vector2.Distance(cell, at)), atMost: 0.3f);
    }

    // ---- the marches

    private static float Turn(AaiMarch march) => march switch { AaiMarch.Forward => 0f, AaiMarch.Back => MathF.PI, AaiMarch.Left => MathF.PI / 2f, _ => -MathF.PI / 2f };

    private Vector2 March(Vector2 from, Vector2 to, AaiMarch march)
    {
        faces = MathF.Atan2(to.X - from.X, to.Y - from.Y) - Turn(march);
        return from;
    }

    private Vector2 MarchedIntoTheTrap(Vector2 at)
    {
        if (clock.Now > 161.05f) return at;
        var own = Way(OwnBearing);
        var (from, to) = state.Trap(3) == AaiTrap.Stack ? play.IsEu ? (new Vector2(0f, 5f), new Vector2(0f, -7f)) : (own * 12f, Vector2.Zero) : (own * 2f, own * 14f);
        return March(Aside(from), Aside(from) + (to - from), state.FirstMarches[play.Seat]);
    }

    // ---- the first presents

    // Where the board sends the two ends of the chain and the pair, by the two bombs of the ring that go off.
    private static readonly Dictionary<(int, int), (float One, float Other, float Pair)> TheBoard = new()
    {
        [(1, 2)] = (315f, 135f, 225f), [(1, 3)] = (45f, 225f, 315f), [(1, 4)] = (315f, 135f, 45f), [(1, 5)] = (225f, 45f, 135f),
        [(2, 3)] = (30f, 225f, 315f), [(2, 4)] = (135f, 315f, 30f), [(3, 5)] = (225f, 45f, 330f), [(4, 5)] = (135f, 330f, 45f),
    };

    private static readonly Vector2[] Staffs = [new(0f, -8f), new(8f, 0f), new(0f, 8f), new(-8f, 0f)];

    // Inside a staff's hole or past its reach, for all four.
    private static float FromTheRings(Vector2 spot) => Staffs.Min(staff => Vector2.Distance(staff, spot) is var far && far < 9f ? 6f - far : far - 12f);

    private Vector2 AtTheFirstPresents(Vector2 at, float seen)
    {
        var lit = state.PresentsBombs.LitSpots();
        var ring = state.PresentsBombs.Lit.Where(bomb => bomb != 0).ToList();
        var board = TheBoard[(ring[0], ring[1])];
        var chase = state.Chases.Single(one => one.Player == play.Seat);
        if (chase.With == AaiChaser.Missile)
        {
            if (seen < 198.65f) return Aside(Vector2.Zero);
            var from = Way(chase.Bearing) * 19f;
            return Clearest(at, Vector2.Distance(from, Way(board.One) * 18f) > Vector2.Distance(from, Way(board.Other) * 18f) ? board.One : board.Other, lit);
        }
        if (seen < 191.55f) return Aside(Vector2.Zero);
        var toThePair = Off(board.Pair, chase.Bearing);
        var isNear = MathF.Abs(toThePair) <= 90f;
        if (seen < (isNear ? 198.55f : 199.55f)) return Aside(Way(chase.Bearing + (toThePair < 0f ? -1f : 1f) * (isNear ? 120f : 95f)) * 18.3f);
        // Its claw is close behind by the time the rings are over.
        if (seen > 204.25f) return new[] { 25f, -25f }.Select(aside => Way(board.Pair + aside) * 18.3f).MaxBy(spot => Vector2.Distance(spot, FromMyClaw));
        return play.IsContrary ? Clearest(at, AlongTheWall(board, lit), lit, reach: 19f) : Clearest(at, board.Pair, lit);
    }

    private Vector2 FromMyClaw => probe.World.Children.OfType<SimTether>().FirstOrDefault(link => link.B is ISimPartyMember chased && chased.Role == play.Seat && link.A is SimEnemy)?.A is { } claw
        ? Flat(claw.Position) : Vector2.Zero;

    // Twelve degrees to whichever side leaves room, and out of the reach of both ends' fireworks.
    private static float AlongTheWall((float One, float Other, float Pair) board, IReadOnlyList<Vector2> lit)
    {
        float[] aside = [.. new[] { 12f, -12f }.Select(by => board.Pair + by).Where(bearing => Way(bearing) * 19f is var spot && FromTheBombs(spot, lit) > 0.9f && FromTheRings(spot) > 0.9f
            && Vector2.Distance(spot, Way(board.One) * 18.3f) > 22f && Vector2.Distance(spot, Way(board.Other) * 18.3f) > 22f)];
        return aside.Length > 0 ? aside[0] : board.Pair;
    }

    private Vector2 Clearest(Vector2 at, float bearing, IReadOnlyList<Vector2> lit, float reach = 18.3f) =>
        Dodge(at, Way(bearing) * reach, reach: 2f, spot => MathF.Min(FromTheBombs(spot, lit), FromTheRings(spot)), clear: 0.7f);

    // ---- the last dartboard

    // The one arm that lights between the two colours a dart may go on.
    private float TheArmsLine => Enumerable.Range(0, 3).Select(arm => 30f * state.Arms.FirstLine + 120f * arm)
        .Single(line => InsideTheColour(Way(line + 15f) * 15f, state.Forbidden) < 0f && InsideTheColour(Way(line - 15f) * 15f, state.Forbidden) < 0f);

    private static bool IsASupport(PartyRole role) => role is MainTank or RegenHealer;

    private float MySide
    {
        get
        {
            var natural = IsASupport(play.Seat) == play.IsEu ? -1f : 1f;
            // With one dart on the chain and one off it the pair's sides are settled by who has them, but a contrary one leaves that to the others.
            var isFree = state.LastChained.Contains(play.Seat) || state.LastDarts.Count(state.LastChained.Contains) != 1;
            // Of the same two seats they would share a colour.
            var crosses = !isFree && IsASupport(state.LastDarts[0]) == IsASupport(state.LastDarts[1]);
            return crosses != play.IsContrary ? -natural : natural;
        }
    }

    private Vector2 OnTheLastDartboard(Vector2 at, float seen)
    {
        if (seen < 235.7f) return Aside(Vector2.Zero, atMost: 0.6f);
        var side = MySide;
        var turns = state.Arms.Turn == AaiTurn.Clockwise ? 1f : -1f;
        if (!state.LastChained.Contains(play.Seat))
            return seen < 241.4f ? Aside(Way(TheArmsLine + side * (play.IsContrary ? 6f : 2.5f)) * 18.6f, atMost: 0.3f) : Way(TheArmsLine + side * 5f) * 5.5f;
        if (side == turns) return Way(TheArmsLine + side * (seen < 241.4f ? 95f : 130f)) * 18.5f;
        return seen < 237.2f && at.Length() < 13f ? Way(TheArmsLine + side * 130f) * 10f : Way(TheArmsLine + side * 95f) * 18.5f;
    }

    // ---- the last presents

    private Vector2? pocket;

    // In the blank slice, where no ring comes either.
    private Vector2 Pocket()
    {
        var safe = SafeBearing(state.Guns[2]);
        return pocket ??= Floor().MaxBy(spot => MathF.Min(RoomByTheWall - spot.Length(), MathF.Min(FromTheRings(spot), spot.Length() * MathF.Sin(MathF.Max(-1.5f, (30f - MathF.Abs(Off(Bearing(spot), safe))) * MathF.PI / 180f)))));
    }

    private Vector2 AtTheLastPresents(Vector2 at, float seen)
    {
        var isShort = state.LastTimers[play.Seat] == AaiTimer.Short;
        var march = state.LastMarches[state.LastTimers[play.Seat]];
        if (seen < 309.9f)
        {
            if (!isShort) return Pocket();
            return clock.Now > 306.45f ? at : MarchTo(Pocket(), march);
        }
        if (!isShort && clock.Now > 317.45f) return at;
        var lit = state.LastBombs.LitSpots();
        var ends = state.Trap(5) == AaiTrap.Stack ? isShort && play.IsContrary ? AnotherPlaceToStack(at, lit) : StackAwayFrom(lit) : TheSpotTheyLeave(lit);
        return isShort ? ends : MarchTo(ends, march);
    }

    private Vector2 MarchTo(Vector2 end, AaiMarch march) => March(end.Length() < 1f ? new Vector2(0f, 12f) + end : end - Vector2.Normalize(end) * 12f, end, march);

    private static Vector2 StackAwayFrom(IReadOnlyList<Vector2> lit) =>
        FromTheBombs(Vector2.Zero, lit) > 0f ? Vector2.Zero : Vector2.Normalize(-lit.Aggregate((sum, bomb) => sum + bomb)) * 16f;

    private Vector2? another;

    // The nearest place that is as clear and well away from where the others would go.
    private Vector2 AnotherPlaceToStack(Vector2 at, IReadOnlyList<Vector2> lit)
    {
        var plan = StackAwayFrom(lit);
        return another ??= Floor().Where(spot => spot.Length() < 17f && FromTheBombs(spot, lit) > 0.8f && Vector2.Distance(spot, plan) > 5f).DefaultIfEmpty(plan).MinBy(spot => Vector2.Distance(spot, at));
    }

    private Vector2? took;

    // Once it has a place it keeps it, unless somebody comes too near. Each of the others stands where it will be, or twelve yalms short of it, straight in from the wall, while its march is to come.
    private Vector2 TheSpotTheyLeave(IReadOnlyList<Vector2> lit)
    {
        if (clock.Now - lookedAt < LooksEvery) return goes;
        lookedAt = clock.Now;
        var others = Seats.Where(role => role != play.Seat).Select(role => EndsAt(role, lit)).ToList();
        if (took is { } mine && (clock.Now > 315.2f || others.Min(one => Vector2.Distance(one, mine)) > 6.5f)) return mine;
        var open = Floor().Where(spot => FromTheBombs(spot, lit) >= 0.8f).ToList();
        var room = open.ToDictionary(spot => spot, spot => MathF.Min(7f, others.Min(one => Vector2.Distance(one, spot))));
        var most = room.Values.Max() - 0.1f;
        took = goes = open.Where(spot => room[spot] >= most).MinBy(spot => Vector2.Distance(spot, Way(OwnBearing) * 16f) + (took is { } before ? Vector2.Distance(spot, before) : 0f));
        return goes;
    }

    private Vector2 EndsAt(PartyRole role, IReadOnlyList<Vector2> lit)
    {
        var at = Where(role);
        if (state.LastTimers[role] == AaiTimer.Short) return at;
        var outward = at.Length() < 0.3f ? at : at + Vector2.Normalize(at) * 12f;
        var inward = at - Vector2.Normalize(at) * 12f;
        return outward.Length() < 19f && FromTheBombs(outward, lit) > 0f ? outward : inward;
    }

    // ---- walking

    private const float LooksEvery = 0.1f;
    private float lookedAt = float.NegativeInfinity;
    private Vector2 goes;

    private static readonly List<Vector2> TheFloor =
        [.. Enumerable.Range(-38, 77).SelectMany(x => Enumerable.Range(-38, 77).Select(z => new Vector2(x, z) * 0.5f)).Where(spot => spot.Length() <= RoomByTheWall)];

    private static IEnumerable<Vector2> Floor() => TheFloor;

    // Nearest to where it stands and to `there`, among the places near it with room to spare, or with the most room there is.
    private Vector2 Dodge(Vector2 at, Vector2 there, float reach, Func<Vector2, float> room, float clear = Clear)
    {
        if (clock.Now - lookedAt < LooksEvery) return goes;
        lookedAt = clock.Now;
        if (room(there) >= clear) return goes = there;
        var places = new List<(Vector2 Spot, float Room)>();
        for (var x = -reach; x <= reach; x += 0.5f)
            for (var z = -reach; z <= reach; z += 0.5f)
                if (there + new Vector2(x, z) is var spot && spot.Length() <= RoomByTheWall) places.Add((spot, room(spot)));
        var enough = MathF.Min(clear, places.Max(place => place.Room) - 0.1f);
        return goes = places.Where(place => place.Room >= enough).MinBy(place => Vector2.Distance(place.Spot, at) * 0.1f + Vector2.Distance(place.Spot, there)).Spot;
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        ((FakeLocalPlayerInput)Natives.PlayerInput).MovementInputActive = far >= 0.01f;
        if (far < 0.01f)
        {
            if (faces is { } facing) me.SetPosition(new Placement(me.Position, facing));
            return;
        }
        var speed = play.Pace == AssHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot, float atMost = 1f)
    {
        var aside = spot + Way(play.AsideBearing) * MathF.Min(play.Aside, atMost);
        return aside.Length() <= RoomByTheWall ? aside : Vector2.Normalize(aside) * RoomByTheWall;
    }

    // `bearing` in degrees, clockwise from north.
    private static Vector2 Way(float bearing) => new(MathF.Sin(bearing * MathF.PI / 180f), -MathF.Cos(bearing * MathF.PI / 180f));

    private static float Bearing(Vector2 of) => (MathF.Atan2(of.X, -of.Y) * 180f / MathF.PI + 360f) % 360f;

    // From -180 to 180, how far clockwise of `from` it is.
    private static float Off(float bearing, float from) => ((bearing - from) % 360f + 540f) % 360f - 180f;

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
