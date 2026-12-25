using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amt.Swordmaster;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amt.Swordmaster.AmtSwordmasterConstants;

namespace AnoMech.Tests;

// How a scripted human plays its seat against the Lone Swordmaster: its pace, how late it reacts to what it sees and how far off its
// spots it stands, toward `AsideBearing`, where there is room for it. A contrary one takes the other of two places as good wherever
// there are two, and one that goes right at the second Quartering the cubby the party finder strat gives its partner. The bearing
// also picks among the many places a line can be bent from and how deep in a cubby the heat is dropped.
internal sealed record AmtSwordmasterHumanPlay(PartyRole Seat, AssHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    bool IsContrary = false, bool GoesRight = false);

// It plays the party finder strat from what a player sees, on spots of its own, and works out for itself where each attack reaches.
internal sealed class AmtSwordmasterHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;
    private const float Clear = 1f;

    private readonly AmtSwordmasterHumanPlay play;
    private AmtSwordmasterState state = null!;
    private PhaseClock clock = null!;
    private ScenarioProbe probe = null!;
    private float lastTick;

    private AmtSwordmasterHuman(AmtSwordmasterHumanPlay play) => this.play = play;

    public static ScenarioRun Play(AmtSwordmasterHumanPlay play, int seed, AmtSwordmasterPart? part = null, Action<AmtSwordmasterStateOverrides>? pin = null,
        float? until = null, Action<ScenarioProbe>? look = null)
    {
        var human = new AmtSwordmasterHuman(play);
        return ScenarioRun.Execute(typeof(AmtSwordmasterScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o =>
            {
                var overrides = (AmtSwordmasterStateOverrides)o;
                overrides.Parts = part;
                pin?.Invoke(overrides);
            },
            Takeovers = [new Takeover(0f, null)],
            StopAt = until - AmtSwordmasterParts.FightClock(part ?? AmtSwordmasterPart.Pull),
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
            state = ((AmtSwordmasterScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked || me.HasStatus(StatusId.Bind)) return;
        Walk(me, RoundTheRocks(me.Position.Flat(), RoundTheLava(me.Position.Flat(), Goal(me))), delta);
    }

    private Vector2 Him => state.Boss!.Position.Flat();

    private Vector2 Where(PartyRole role) => probe.Member(role) is { } member ? member.Position.Flat() : Vector2.Zero;

    private float Seen => clock.Now - play.Late;

    private Vector2 Goal(SimCharacter me)
    {
        var at = me.Position.Flat();
        if (Seen < 0.3f && state.StartsAt == 0f) return at;
        return Seen switch
        {
            < 22.4f => Aside(Loose),
            < 29.4f => AtHeaven(state.Heavens[0]),
            < 37.9f => Aside(Loose),
            < 45.1f => FromTheOpenSide(5.5f),
            < 54.2f => WithTheFirstLines(),
            < 63.3f => Aside(Vector2.Zero, atMost: 0.5f),
            < 67.3f => Dodge(at, at, reach: 16f, spot => state.FirstEcho == AmtEcho.Eight ? MathF.Min(FromTheHush(spot), FromTheStars(spot)) : FromTheHush(spot)),
            _ when state.FirstEcho == AmtEcho.Eight && clock.Now < 70.4f + BeatsLate => at,
            < 70.4f when state.FirstEcho == AmtEcho.Orbit => Aside(state.Echoes.Aggregate((one, other) => one + other) / state.Echoes.Count),
            < 70.8f when state.FirstEcho == AmtEcho.Orbit => Vector2.Zero,
            < 74.8f => BesideTheLastWounds(at, 8.7f),
            < 77.2f => BesideTheLastWounds(at, 3.6f),
            < 84.2f => AtHeaven(state.Heavens[1]),
            < 85.6f => at,
            _ when clock.Now - BeatsLate < 94.25f => Aside(MyTile, atMost: 0.3f),
            < 97.4f => new Vector2(0f, MyTile.Y > 0f ? 2.6f : -0.6f),
            < 100.5f => Aside(Him - HisFacing * 4f),
            < 111f => WithThePartyForTheFangs(play.IsContrary ? new Vector2(1f, 0f) : new Vector2(0f, 1f)),
            < 131.6f => Aside(Loose),
            < 135.5f => OutOfTheCones(state.SecondCones),
            < 137.5f => OutOfTheCones(state.SecondCones.Other()),
            < 142f => Aside(Him + MyBin.Way() * 5.5f),
            < 150.7f => Aside(Cubby(MyCubby, 14.4f + play.AsideBearing / 90f), atMost: 0.8f),
            < 152.3f => Aside(Loose),
            < 159.4f => AtHeaven(state.Heavens[2]),
            < 168.9f => Aside(Loose),
            < 172.8f => OutOfTheCones(state.ThirdCones),
            < 174.8f => OutOfTheCones(state.ThirdCones.Other()),
            < 180.5f => BehindHimAndNearTo(MyQuarter(state.SmallWaves[0])),
            < 183.9f => Aside(MyQuarter(state.SmallWaves[0]), atMost: 0.8f),
            < 189.4f => Aside(MyQuarter(state.SmallWaves[1]), atMost: 0.8f),
            < 195.2f => Aside(MyQuarter(state.SmallWaves[2]), atMost: 0.8f),
            < 199f => Aside(Cubby(CubbyForMyLastSide, 13.5f)),
            < 205.8f => Aside(Him - state.KeptHole[play.Seat].Way() * 5.5f),
            < 215.1f => WithThePartyForTheFangs(play.IsContrary ? new Vector2(-1f, 0f) : new Vector2(0f, 1f)),
            < 226.5f => Aside(Loose),
            < 236.3f => PastTheRocks(at),
            < 241.95f => Aside(AlongTheFreeDiagonal * MyPlaceInTheLine),
            < 247.6f => AlongTheFreeDiagonal * MyCorner * 25f,
            < 254.6f => Dodge(at, AlongTheFreeDiagonal * MyCorner * 7.5f, reach: 8f,
                spot => MathF.Min(MathF.Min(FromTheHush(spot), FromTheStars(spot)), FromTheFires(spot))),
            < 265.2f => OffTheRocks,
            < 269.2f => OutOfTheCones(state.LastCones),
            < 271.2f => OutOfTheCones(state.LastCones.Other()),
            < 275.2f => OffTheRocks,
            < 280.2f => BehindARock(state.LargeWaves[0]),
            < 285.8f => BehindARock(state.LargeWaves[1]),
            < 291.3f => BehindARock(state.LargeWaves[2]),
            < 295.9f => BehindARock(state.LargeWaves[3]),
            < 303f => OffTheRocks,
            < 311.8f => WithThePartyForTheFangs(play.IsContrary ? new Vector2(0f, -1f) : new Vector2(0f, 1f)),
            _ => Aside(Loose),
        };
    }

    private Vector2 Loose => play.Seat switch
    {
        MainTank => play.IsContrary ? new(5f, 2f) : new(0f, -5.5f),
        MeleeDpsA => new(2f, 4.5f),
        RegenHealer => new(-4f, 5.5f),
        _ => new(5f, 5f),
    };

    private static Vector2 Quadrant(PartyRole role) => new(role is MainTank or RegenHealer ? -1f : 1f, role is MainTank or MeleeDpsA ? -1f : 1f);

    // ---- Near and Far from Heaven

    // The Prey to the north, the ring's in the middle and the circle's to the south, or all of it the other way round.
    private Vector2 AtHeaven(AmtHeaven heaven)
    {
        var row = heaven.Marks[play.Seat] switch
        {
            AmtMark.Prey => -7f,
            AmtMark.Unmarked => heaven.IsShared ? -7f : 0f,
            _ => play.Seat == heaven.HasTheCircle ? 7f : 0f,
        };
        return Aside(new Vector2(0f, play.IsContrary ? -row : row));
    }

    // ---- Echoes and wounds

    private static readonly Vector2[] Arms = [.. Enumerable.Range(0, 8).Select(nth => Turned(new Vector2(0f, -1f), nth * MathF.PI / 4f))];

    private static float FromAnArm(Vector2 spot, Vector2 star) => Arms.Min(arm =>
    {
        var off = spot - star;
        return Vector2.Dot(off, arm) > 0f ? MathF.Abs(off.X * arm.Y - off.Y * arm.X) : off.Length();
    });

    private float FromTheStars(Vector2 spot) => state.Echoes.Min(star => FromAnArm(spot, star)) - 4f;

    private float FromTheHush(Vector2 spot) => state.Echoes.Min(echo => Vector2.Distance(echo, spot)) - 8f;

    // On whichever side of the middle it is already.
    private Vector2 BesideTheLastWounds(Vector2 at, float away)
    {
        var last = state.LastWounds.Way();
        var row = state.LastWounds.IsEastOrWest() ? new Vector2(0f, at.Y < 0f ? -1f : 1f) : new Vector2(at.X < 0f ? -1f : 1f, 0f);
        return Aside(last * away + row * 6.65f, atMost: 0.5f);
    }

    // ---- Silent Eight and his jaws

    // From between the arms of a star across to the last wounds, and from its tile back to the middle, is as far as it can walk in the
    // time there is, so it goes by the beat.
    private float BeatsLate => MathF.Min(play.Late, play.Pace == AssHumanPace.Sprinting ? 0.25f : 0.1f);

    private Vector2 MyTile
    {
        get
        {
            var corner = Quadrant(play.Seat) * (play.IsContrary ? -1f : 1f);
            return corner * new Vector2(7f, corner.Y > 0f ? 17f : 15f);
        }
    }

    private Vector2 HisFacing => Turned(new Vector2(0f, 1f), -state.Boss!.Rotation);

    private Vector2 BehindHimAndNearTo(Vector2 next) =>
        Dodge(next, Him - HisFacing * 2.5f, reach: 4f, spot => Vector2.Dot(spot - Him, -HisFacing), clear: 1.3f);

    private Vector2 WithThePartyForTheFangs(Vector2 way) => Aside(Him + way * 5.5f);

    private Vector2 OutOfTheCones(AmtAxis cones) =>
        Aside(Him + Quadrant(play.Seat) * (play.IsContrary ? new Vector2(-1f, 1f) : Vector2.One) * (cones == AmtAxis.NorthAndSouth ? new Vector2(4f, 1.6f) : new Vector2(1.6f, 4f)));

    // ---- the first Quartering

    private AmtSide MyFirstHole => state.FirstHole[play.Seat];

    private Vector2 FromTheOpenSide(float away)
    {
        var aside = MyFirstHole.IsEastOrWest() ? new Vector2(0f, 1f) : new Vector2(1f, 0f);
        return Aside(Him - MyFirstHole.Way() * away + aside * (state.FirstLineOn(play.Seat) is null ? 1.2f : -1.2f));
    }

    private Vector2 WithTheFirstLines()
    {
        var line = state.FirstLines.Single(line => state.FirstHole[line.On] == MyFirstHole);
        var tether = state.Portents.FirstOrDefault(portent => portent.Line == line).Tether;
        var isPassed = tether?.A is not ISimPartyMember holder || holder.Role != line.On;
        if (play.Seat != line.On) return isPassed ? FromTheOpenSide(5.5f) : Him + Vector2.Normalize(Where(line.On) - Him) * 4f;
        if (!isPassed && Seen < 49.2f) return FromTheOpenSide(play.IsContrary ? 4f : 8f);

        // The last leg has to come from its open side: past the lane, or short of it on the other half. How far along the row is its own.
        var toward = -MyFirstHole.Way();
        var lane = (line.From.IsEastOrWest() ? new Vector2(0f, 1f) : new Vector2(1f, 0f)) * line.Lane;
        return Aside(toward * (Vector2.Dot(lane, toward) > 0f ? 14f : 4f) + line.From.Way() * AlongTheRow);
    }

    // From his axis or from the way to either wall, of which the line comes from one.
    private float AlongTheRow => ((int)play.AsideBearing / 60 % 6, play.IsContrary) switch
    {
        (var nth, true) => nth % 3,
        (0 or 3, _) => 10f,
        (1 or 4, _) => 5f,
        _ => -7f,
    };

    // ---- the second Quartering

    private AmtAxis MySecondHoles => state.SecondHoles[play.Seat];

    private PartyRole MyTwin => PartySeats.Light.Roles.Single(role => role != play.Seat && state.SecondHoles[role] == MySecondHoles);

    // Across from each other on the sides that are shut, the higher of the two to the east or the north.
    private AmtSide MyBin
    {
        get
        {
            var isFirst = PartySeats.Light.Roles.First(role => state.SecondHoles[role] == MySecondHoles) == play.Seat;
            var (one, other) = MySecondHoles == AmtAxis.NorthAndSouth ? (AmtSide.East, AmtSide.West) : (AmtSide.North, AmtSide.South);
            return isFirst != play.IsContrary ? one : other;
        }
    }

    private static Vector2 Cubby(AmtSide side, float along) => side switch
    {
        AmtSide.North => new(-5f, -along),
        AmtSide.South => new(5f, along),
        AmtSide.East => new(along, -5f),
        _ => new(-along, 5f),
    };

    // The one to its left as it looks at him, or the other when a line down one of the two leaves its holder one alone.
    private AmtSide MyCubby
    {
        get
        {
            var left = MyBin switch
            {
                AmtSide.East => AmtSide.South,
                AmtSide.South => AmtSide.West,
                AmtSide.West => AmtSide.North,
                _ => AmtSide.East,
            };
            if (state.SecondLines.Single(line => line.On == play.Seat).From is var mine && mine == left || mine == left.Across()) return mine.Across();
            if (state.SecondLines.Single(line => line.On == MyTwin).From is var its && its == left || its == left.Across()) return its;
            return play.GoesRight ? left.Across() : left;
        }
    }

    // ---- the third

    // Where the sword down its row and the one down its column both come from open sides.
    private Vector2 MyQuarter(AmtWave wave)
    {
        var open = state.ThirdHoles[play.Seat].Sides();
        return new Vector2(open.Contains(wave.AlongTheColumn(1f)) ? 1f : -1f, open.Contains(wave.AlongTheRow(1f)) ? 1f : -1f) * 3.6f;
    }

    // A cubby has one sword alone.
    private AmtSide CubbyForMyLastSide => AmtSideExtensions.All.Single(side =>
        (side.IsEastOrWest() ? state.SmallWaves[^1].AlongTheRow(Cubby(side, 15f).Y) : state.SmallWaves[^1].AlongTheColumn(Cubby(side, 15f).X)) == state.KeptHole[play.Seat]);

    // ---- the rocks

    private Vector2 SafeCorner => -state.PlummetAt.Way();

    private const float SeesARockAfter = 0.5f, BeforeARockHits = 0.3f;

    // Walks for the corner by way of wherever the next rocks spare and the ones after them can still be got away from.
    private Vector2 PastTheRocks(Vector2 at)
    {
        var corner = SafeCorner * new Vector2(16.5f, 13.5f);
        if (clock.Now - lookedAt < 0.2f) return goes;
        lookedAt = clock.Now;
        var next = state.Plummets.Where(rock => !rock.IsTheLargest && Seen > rock.Bar + SeesARockAfter && Falls(rock) > clock.Now)
            .GroupBy(Falls).OrderBy(rocks => rocks.Key).Take(2).ToList();
        if (next.Count == 0) return goes = corner;
        var places = Floor(1.5f).Append(at).Append(corner).ToList();
        var first = places.Where(spot => FromThem(next[0], spot) >= 0.8f && Vector2.Distance(at, spot) <= Reach(next[0].Key - clock.Now)).ToList();
        if (first.Count == 0) first = [places.Where(spot => Vector2.Distance(at, spot) <= Reach(next[0].Key - clock.Now)).DefaultIfEmpty(at).MaxBy(spot => FromThem(next[0], spot))];
        if (next.Count == 1) return goes = first.MinBy(spot => Vector2.Distance(spot, corner));
        var second = places.Where(spot => FromThem(next[1], spot) >= 0.8f).ToList();
        var reach = Reach(next[1].Key - next[0].Key);
        return goes = first.MinBy(spot => second.Any(other => Vector2.Distance(spot, other) <= reach) ? Vector2.Distance(spot, corner) : 100f);

        static float Falls(AmtPlummet rock) => rock.Bar + (rock.Rock.ActionId == ActionId.SmallPlummet ? 2.98f : 3.96f);
        static float Reach(float time) => WalkSpeed * MathF.Max(0f, time - BeforeARockHits);
        static float FromThem(IEnumerable<AmtPlummet> rocks, Vector2 spot) =>
            rocks.Min(rock => Vector2.Distance(rock.Falls, spot) - (rock.Rock.ActionId == ActionId.SmallPlummet ? 5f : 10f));
    }

    private IEnumerable<Vector2> Rocks => state.Rocks.Select(way => way * 5.5f);

    private float FromTheFires(Vector2 spot) => state.StandingRocks.Count == 0 ? 9f : Rocks.Min(rock => Vector2.Distance(rock, spot)) - 2.5f;

    // From the tank's corner to the ranged one's, which is the safe one or the next one clockwise.
    private Vector2 AlongTheFreeDiagonal
    {
        get
        {
            var safe = Vector2.Normalize(SafeCorner);
            return state.Rocks.Contains(SafeCorner) ? Turned(safe, -MathF.PI / 2f) : safe;
        }
    }

    // The outer two choose their end as they line up, the inner two where they run and only when they are bound to each other.
    private float MyPlaceInTheLine => play.Seat switch
    {
        MainTank => play.IsContrary ? 7.5f : -7.5f,
        MeleeDpsA => -3f,
        RegenHealer => 3f,
        _ => play.IsContrary ? -7.5f : 7.5f,
    };

    private float MyCorner
    {
        get
        {
            if (play.Seat is MainTank or PhysRangedDps) return MathF.Sign(MyPlaceInTheLine);
            var (one, other) = state.Bonds.Single(bond => bond.One == play.Seat || bond.Other == play.Seat);
            return (one == play.Seat ? other : one) switch
            {
                MainTank => 1f,
                PhysRangedDps => -1f,
                _ => play.Seat == MeleeDpsA != play.IsContrary ? -1f : 1f,
            };
        }
    }

    // On the other diagonal's side of the middle from both rocks.
    private Vector2 OffTheRocks => Aside(play.Seat switch
    {
        MainTank => new(0f, -5f),
        MeleeDpsA => new(5f, 0f),
        RegenHealer => new(-5f, 0f),
        _ => new(0f, 5f),
    }, atMost: 0.6f);

    // ---- the last Quartering

    // Every sword has to come from its open side or have a rock in its way.
    private Vector2 BehindARock(AmtWave wave)
    {
        var wish = Rocks.SelectMany(rock => AmtSideExtensions.All.Select(side => rock + side.Way() * 4.2f)).MaxBy(spot => FromTheSwords(spot, wave));
        return Aside(wish, atMost: 0.8f);
    }

    private float FromTheSwords(Vector2 spot, AmtWave wave)
    {
        var hole = state.LastHole[play.Seat];
        AmtSide[] swords = [wave.AlongTheRow(spot.Y), wave.AlongTheColumn(spot.X)];
        return swords.Min(from => from == hole ? 9f : Rocks.Max(rock =>
        {
            var behind = spot - rock;
            return Vector2.Dot(behind, -from.Way()) > 0f ? 1.8f - MathF.Abs(from.IsEastOrWest() ? behind.Y : behind.X) : -9f;
        }));
    }

    // ---- walking

    private const float LooksEvery = 0.1f;
    private float lookedAt = float.NegativeInfinity;
    private Vector2 goes;

    private static IEnumerable<Vector2> Floor(float apart)
    {
        for (var x = -19f; x <= 19f; x += apart)
            for (var z = -19f; z <= 19f; z += apart)
                yield return new Vector2(x, z);
    }

    // Nearest to where it stands and to `there`, among the places near it with room to spare, or with the most room there is.
    private Vector2 Dodge(Vector2 at, Vector2 there, float reach, Func<Vector2, float> room, float clear = Clear)
    {
        if (clock.Now - lookedAt < LooksEvery) return goes;
        lookedAt = clock.Now;
        var places = new List<(Vector2 Spot, float Room)>();
        for (var x = -reach; x <= reach; x += 0.5f)
            for (var z = -reach; z <= reach; z += 0.5f)
                if (there + new Vector2(x, z) is var spot && OnTheFloor(spot) == spot) places.Add((spot, room(spot)));
        var enough = MathF.Min(clear, places.Max(place => place.Room) - 0.1f);
        return goes = places.Where(place => place.Room >= enough).MinBy(place => Vector2.Distance(place.Spot, at) * 0.3f + Vector2.Distance(place.Spot, there)).Spot;
    }

    private bool IsAmongTheLava => clock.Now is > 117f and < 225.6f;

    // Into a cubby and out of it by its mouth, as the lava lies in every corner.
    private Vector2 RoundTheLava(Vector2 at, Vector2 to)
    {
        if (!IsAmongTheLava) return to;
        var (from, into) = (CubbyAt(at), CubbyAt(to));
        if (from == into) return to;
        if (from is { } left && !IsInItsLane(left, to)) return Cubby(left, 9.2f) is var mouth && Vector2.Distance(at, mouth) < 0.2f ? to : mouth;
        if (into is { } next && !IsInItsLane(next, at)) return Cubby(next, 9.2f);
        return to;

        static AmtSide? CubbyAt(Vector2 spot) => AmtSideExtensions.All.Where(side => Vector2.Dot(spot, side.Way()) > 9.5f).Select(side => (AmtSide?)side).FirstOrDefault();
        static bool IsInItsLane(AmtSide cubby, Vector2 spot) => MathF.Abs(cubby.IsEastOrWest() ? spot.Y - Cubby(cubby, 0f).Y : spot.X - Cubby(cubby, 0f).X) < 4.4f;
    }

    // Round whatever rock lies on the way, some of the turn at a time.
    private Vector2 RoundTheRocks(Vector2 at, Vector2 to)
    {
        const float keepsOff = 3.3f, goesRound = 4f, aStep = 0.8f;
        if (clock.Now is < 235.4f or > 299f || Vector2.Distance(at, to) < 0.1f) return to;
        var way = Vector2.Normalize(to - at);
        foreach (var rock in Rocks.OrderBy(rock => Vector2.Distance(rock, at)))
        {
            var along = Vector2.Dot(rock - at, way);
            if (along <= 0f || along >= Vector2.Distance(at, to) || Vector2.Distance(at + way * along, rock) >= keepsOff) continue;
            var (from, into) = (at - rock, to - rock);
            var left = MathF.Atan2(from.X * into.Y - from.Y * into.X, Vector2.Dot(from, into));
            var past = MathF.Max(aStep, MathF.Acos(MathF.Min(1f, goesRound / from.Length())));
            return rock + Turned(Vector2.Normalize(from), MathF.Sign(left) * MathF.Min(MathF.Abs(left), past)) * goesRound;
        }
        return to;
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        to = OnTheFloor(to);
        var at = me.Position.Flat();
        var far = Vector2.Distance(at, to);
        ((FakeLocalPlayerInput)Natives.PlayerInput).MovementInputActive = far >= 0.01f;
        if (far < 0.01f) return;
        var speed = play.Pace == AssHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot, float atMost = 1f) => OnTheFloor(spot + Turned(new(0f, -1f), play.AsideBearing * MathF.PI / 180f) * MathF.Min(play.Aside, atMost));

    private static Vector2 OnTheFloor(Vector2 spot) => Vector2.Clamp(spot, new(-19f), new(19f));

    private static Vector2 Turned(Vector2 way, float by) => new(way.X * MathF.Cos(by) - way.Y * MathF.Sin(by), way.Y * MathF.Cos(by) + way.X * MathF.Sin(by));
}
