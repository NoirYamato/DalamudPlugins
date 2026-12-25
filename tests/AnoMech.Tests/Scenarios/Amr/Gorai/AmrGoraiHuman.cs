using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amr.Gorai;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amr.Gorai.AmrGoraiConstants;

namespace AnoMech.Tests;

// How a scripted human plays its seat against Gorai: the strat it plays, its pace, how late it reacts to what it sees and how far off
// its spots it stands, toward `AsideBearing`, where there is room for it. A contrary one takes the other side wherever two are as good.
// One by the wall takes its stacks far from where the bots' plan has them, for its partner to come to it.
internal sealed record AmrGoraiHumanPlay(PartyRole Seat, int Strat, AssHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    bool IsContrary = false, bool ByTheWall = false)
{
    public bool IsEu => Strat == 0;
}

// It plays the party finder strats from what a player sees, on spots of its own: it reads the rocks, the balls, the lines and the
// towers off the floor.
internal sealed class AmrGoraiHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;
    private const float Clear = 1.3f;
    private const ushort ArmsLength = 1209;
    private const float PressesArmsLengthAt = 199.5f;

    private readonly AmrGoraiHumanPlay play;
    private AmrGoraiState state = null!;
    private PhaseClock clock = null!;
    private ScenarioProbe probe = null!;
    private float lastTick;
    private bool pressed;
    private List<Vector2>? cones;

    private AmrGoraiHuman(AmrGoraiHumanPlay play) => this.play = play;

    public static ScenarioRun Play(AmrGoraiHumanPlay play, int seed, Action<AmrGoraiStateOverrides>? pin = null, float? stopAt = null, Action<ScenarioProbe>? look = null)
    {
        var human = new AmrGoraiHuman(play);
        return ScenarioRun.Execute(typeof(AmrGoraiScenario), play.Strat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((AmrGoraiStateOverrides)o),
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
            state = ((AmrGoraiScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (clock.Now is > FirstCones and < FirstCones + 1f) cones ??= PartySeats.Light.Roles.Select(role => Where(role) - Him).ToList();
        if (!pressed && NeedsItsFooting && clock.Now is > PressesArmsLengthAt and < PressesArmsLengthAt + 1f)
        {
            pressed = true;
            me.AddStatus(ArmsLength, 6f);
        }
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(me), delta);
    }

    private Vector2 Him => Flat(state.Gorai!.Position);

    private Vector2 Where(PartyRole role) => probe.Member(role) is { } member ? Flat(member.Position) : Vector2.Zero;

    private bool IsTheTank => play.Seat == MainTank;

    private Vector2 Goal(SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        var at = Flat(me.Position);
        if (seen < 0.3f && state.StartsAt == 0f) return at;
        return seen switch
        {
            < 5f when IsTheTank => new(0f, 6f),
            < 40.3f => Aside(Loose),
            < 48.5f => InTheOpenCorner(at, state.FirstSeal),
            < FirstCones => Aside(OnMySide),
            < 59.5f => BetweenTheCones(at),
            < 70.2f => Aside(Loose),
            < 84.5f => AtTheBalls(at),
            < 100.9f => Aside(Loose with { X = play.IsContrary && IsTheTank ? 7.5f : Loose.X, Y = play.IsContrary && IsTheTank ? 0f : Loose.Y }),
            < 117.2f => Aside(Loose),
            < 144.55f => AtTheTowers(at, seen),
            < 172.8f => Aside(Loose),
            < 186.6f => AmongTheLanes(seen),
            < 197.2f => Aside(Loose),
            < 218.5f => WithMyNumber(clock.Now - MathF.Min(play.Late, MostLateForTheCrosses)),
            < 255.8f => Aside(Loose),
            < 263.1f => WhereMyTowerDrops,
            < 267.8f => InMyQuarter(6.7f),
            < 270.3f => InMyQuarter(12.8f),
            < 272.5f => InTheDroppedTower(at),
            < 276f => Dodge(at, at, reach: 6f, spot => FromTheLines(spot, state.Flicker.SecondLines)),
            < 301.7f => Aside(Loose),
            < 309.9f => InTheOpenCorner(at, state.LastSeal),
            _ => Aside(Loose),
        };
    }

    private Vector2 Loose => play.Seat switch
    {
        MainTank => new(0f, -7.5f),
        MeleeDpsA => new(2f, 5f),
        RegenHealer => new(-3f, 8.5f),
        _ => new(4f, 8f),
    };

    // ---- the seals

    // Tank with melee and healer with ranged, but melee and ranged change places where one pair would have both stacks.
    private PartyRole Partner(IReadOnlyList<PartyRole> stacks)
    {
        var changed = stacks.Contains(MainTank) == stacks.Contains(MeleeDpsA);
        return play.Seat switch
        {
            MainTank => changed ? PhysRangedDps : MeleeDpsA,
            RegenHealer => changed ? MeleeDpsA : PhysRangedDps,
            MeleeDpsA => changed ? RegenHealer : MainTank,
            _ => changed ? MainTank : RegenHealer,
        };
    }

    private static float RoomFrom(AmrSeal seal, Vector2 spot)
    {
        var isRed = seal.Ballad == AmrBallad.Red;
        var rocks = seal.RockSpots.Min(rock => Vector2.Distance(rock, spot) is var far && isRed ? far - 11f : MathF.Max(6f - far, far - 16f));
        float[] fromTheNorth = isRed ? [-5f, 5f] : [-12.5f, -2.5f, 2.5f, 12.5f], fromTheSides = isRed ? [-5f, 5f] : [-12.5f, 2.5f];
        var lines = MathF.Min(fromTheNorth.Min(line => MathF.Abs(spot.X - line)), fromTheSides.Min(line => MathF.Abs(spot.Y - line)));
        return MathF.Min(rocks, lines - (isRed ? 5f : 2.5f));
    }

    private readonly Dictionary<AmrSeal, Vector2> farOff = [];

    // The floor doesn't change while a seal stands, so its open places are looked for once.
    private readonly Dictionary<AmrSeal, (List<Vector2> Open, Vector2 Own)> corners = [];

    // Beside its partner once that one stands somewhere open, on the tank's half in the north or the healer's in the south.
    private Vector2 InTheOpenCorner(Vector2 at, AmrSeal seal)
    {
        var partner = Partner(seal.Stacks);
        var half = (play.Seat == MainTank || partner == MainTank ? -1f : 1f) * (play.IsContrary ? -1f : 1f);
        var others = Where(partner);
        if (!corners.TryGetValue(seal, out var corner))
        {
            var places = Floor().Where(spot => spot.Y * half > 5f && RoomFrom(seal, spot) >= Clear).ToList();
            corners[seal] = corner = (places, places.MaxBy(spot => MathF.Min(1.9f, RoomFrom(seal, spot)) - spot.Length() * 0.01f));
        }
        var (open, own) = corner;
        if (play.ByTheWall)
        {
            if (!farOff.TryGetValue(seal, out var far)) farOff[seal] = far = open.Where(spot => Vector2.Distance(spot, own) < 8.5f).MaxBy(spot => spot.Length());
            return far;
        }
        var wish = Aside(others.Y * half > 5f && RoomFrom(seal, others) >= 1f ? others : own);
        return Dodge(at, wish, reach: 3f, spot => RoomFrom(seal, spot));
    }

    private const float FirstCones = 55.75f;

    private Vector2 OnMySide => play.Seat switch
    {
        MainTank => new Vector2(0f, -6.5f),
        MeleeDpsA => new(6.5f, 0f),
        RegenHealer => new(0f, 6.5f),
        _ => new(-6.5f, 0f),
    } * (play.IsContrary ? -1f : 1f);

    private Vector2 BetweenTheCones(Vector2 at) => Dodge(at, at, reach: 6f, spot => cones!.Min(aim =>
    {
        var off = Apart(spot - Him, aim) - MathF.PI / 8f;
        return off > MathF.PI / 2f ? 9f : Vector2.Distance(spot, Him) * MathF.Sin(off);
    }));

    // ---- Thundercall

    private Vector2 ToTheLoneBall => AmrGoraiState.Way(state.LoneBall);

    private float FromTheShocks(Vector2 spot) =>
        state.BallsOfLevin.Min(ball => Vector2.Distance(ball, spot) - (Vector2.Distance(ball, ToTheLoneBall * 15f) < 1f ? 8f : 18f));

    private Vector2 AtTheBalls(Vector2 at)
    {
        var seen = clock.Now - play.Late;
        switch (play.Seat)
        {
            case RegenHealer when seen < 80.2f:
                return Aside(ToTheLoneBall * 14f);
            case RegenHealer:
                return Dodge(at, Aside(ToTheLoneBall * 8.9f, atMost: 0.5f), reach: 2f, FromTheShocks, clear: 0.6f);
            case MainTank when seen < 74.9f:
                return Aside(Loose);
            // In front of the healer, whichever way that one comes back in.
            case MainTank:
                var healer = Where(RegenHealer);
                var inFront = seen < 80.2f ? ToTheLoneBall * 8f : healer + Toward(healer, Him) * 1.4f;
                return Dodge(at, inFront, reach: 1.5f, FromTheShocks, clear: 0.3f);
            default:
                var spot = play.Seat == MeleeDpsA != play.IsContrary ? new Vector2(18f, 4f) : new(4f, 18f);
                return Dodge(at, Aside(ToTheLoneBall * spot), reach: 3f, FromTheShocks, clear: 0.9f);
        }
    }

    // ---- the first Reincarnation

    private static readonly float[] Bursts = [126.50f, 132.53f, 138.55f, 144.57f];

    private static (int First, int Second) Waves(AmrFirstHand hand) => hand is AmrFirstHand.OrangeOneBlueThree or AmrFirstHand.BlueOneOrangeThree ? (0, 2) : (1, 3);

    private Vector2 TowerOf(PartyRole role, int wave)
    {
        var hand = state.FirstHands[role];
        var (first, _) = Waves(hand);
        var isOrange = hand is AmrFirstHand.OrangeOneBlueThree or AmrFirstHand.OrangeTwoBlueFour == (wave == first);
        return state.FirstTowers.Single(tower => tower.Takes.Wave == wave && tower.Takes.Colour == (isOrange ? AmrColour.Orange : AmrColour.Blue)).Spot;
    }

    private bool Soaks(PartyRole role, int wave) => Waves(state.FirstHands[role]) is var waves && (waves.First == wave || waves.Second == wave);

    // In its own tower while it is due; otherwise with a tether, over its next tower or wherever the cone goes at nobody.
    private Vector2 AtTheTowers(Vector2 at, float seen)
    {
        var wave = Bursts.Count(burst => burst < seen);
        if (Soaks(play.Seat, wave)) return Aside(TowerOf(play.Seat, wave));
        if (seen < 117.9f) return Aside(Loose);

        var seats = PartySeats.Light.Roles;
        var soakers = seats.Where(role => Soaks(role, wave)).ToList();
        var other = seats.Single(role => role != play.Seat && !soakers.Contains(role));
        var holders = state.Purgations.Select(AmrGoraiScenario.HolderOf).OfType<SimCharacter>().Select(holder => seats.Single(role => ReferenceEquals(probe.Member(role), holder))).ToList();
        if (!holders.Contains(play.Seat))
        {
            var from = holders.Where(soakers.Contains).OrderBy(role => Vector2.Distance(at, Where(role))).ToList();
            if (from.Count == 0) return at;
            var beam = Toward(Him, Where(from[0]));
            var most = MathF.Max(1f, MathF.Min(8.5f, Vector2.Distance(Him, Where(from[0])) - 1.7f));
            return Round(at, Him + beam * Math.Clamp(Vector2.Dot(at - Him, beam), MathF.Min(4f, most), most), holders.Contains(other) ? Where(other) : null);
        }
        if (wave < 3 && Soaks(play.Seat, wave + 1) && seen > Bursts[wave + 1] - 10f) return Round(at, Aside(TowerOf(play.Seat, wave + 1)), null);
        var keepsOff = soakers.Select(role => TowerOf(role, wave)).Append(Where(other)).ToList();
        var ways = Enumerable.Range(0, 24).Select(step => Turned(new(0f, 7f), step * MathF.PI / 12f)).ToList();
        var room = ways.ToDictionary(way => way, way => MathF.Min(MathF.PI / 4f, keepsOff.Min(one => Apart(one, way))));
        return Round(at, ways.OrderByDescending(way => MathF.Round(room[way], 2)).ThenBy(way => Vector2.Distance(way, at)).First(), null);
    }

    // Round him rather than past his feet, where every tether runs, and not through `tether`.
    private float goesRound;
    private Vector2 goesRoundTo;

    private Vector2 Round(Vector2 at, Vector2 to, Vector2? tether)
    {
        var from = at - Him;
        var turn = MathUtil.NormalizeRotation(Bearing(to - Him) - Bearing(from));
        if (from.Length() < 2f || MathF.Abs(turn) < 0.7f)
        {
            goesRound = 0f;
            return to;
        }
        // The way it set out it goes on, until it is to be somewhere else.
        if (goesRound == 0f || Vector2.Distance(to, goesRoundTo) > 4f)
        {
            goesRoundTo = to;
            goesRound = turn < 0f ? -1f : 1f;
            if (tether is { } held && MathUtil.NormalizeRotation(Bearing(held - Him) - Bearing(from)) * goesRound is var on && on > 0f && on < MathF.Abs(turn))
                goesRound = -goesRound;
        }
        return Him + Turned(Vector2.Normalize(from), goesRound * 0.6f) * 5f;
    }

    // ---- Cloud to Ground

    private Vector2 AmongTheLanes(float seen)
    {
        var changed = state.LaterStacks.Contains(MainTank) == state.LaterStacks.Contains(RegenHealer);
        var isInner = play.Seat is MainTank or MeleeDpsA;
        var isNorthern = play.Seat == RegenHealer || play.Seat == (changed ? MeleeDpsA : MainTank);
        var first = state.SpreadsGoOffFirst ? isInner ? new Vector2(7.4f, -7.3f) : new(18.7f, -7.4f) : isInner ? new(7.2f, -7.4f) : new(8.9f, -7.2f);
        var second = state.SpreadsGoOffFirst || isInner != (play.ByTheWall && play.IsContrary) ? new Vector2(8.5f, 2.2f) : new(18f, -15.8f);
        if (play.ByTheWall && state.SpreadsGoOffFirst) second = play.IsContrary ? new(12.8f, 2.4f) : new(14f, -14.6f);
        else if (play.ByTheWall) first = new(18.5f, -7.4f);
        var spot = seen < 181.2f ? first : second;
        return Aside(state.Bolts.Turned(isNorthern ? spot : -spot), atMost: 0.6f);
    }

    // ---- Fighting Spirits

    // Out of the next cross's way takes a walk of 2.4 s of the 2.6 there are.
    private const float MostLateForTheCrosses = 0.25f;
    private static readonly float[] CrossesHit = [205.7f, 208.85f, 211.95f, 215.05f];

    private bool NeedsItsFooting => play.IsEu && state.Numbers[play.Seat] == AmrNumber.First;

    private Vector2 WithMyNumber(float seen)
    {
        var number = state.Numbers[play.Seat];
        if (seen < 202.4f)
            return Aside((play.IsEu, number) switch
            {
                (true, AmrNumber.First) => new(5f, 0f),
                (true, AmrNumber.Second) => new(6.8f, -6.8f),
                (true, AmrNumber.Third) => new(-6.8f, -6.8f),
                (true, _) => new(6.8f, 6.8f),
                (false, AmrNumber.First) => new(6.8f, -6.8f),
                (false, AmrNumber.Second) => new(6.8f, 6.8f),
                (false, AmrNumber.Third) => new(-7.2f, -7.1f),
                _ => new(-2.4f, 0f),
            }, atMost: 0.4f);
        if (!play.IsEu && number == AmrNumber.Fourth && seen > CrossesHit[1] && seen < CrossesHit[3]) return new(-18f, 18f);
        if (seen < CrossesHit[(int)number]) return Flat(probe.Member(play.Seat)!.Position);
        return (play.IsEu, number) switch
        {
            (true, AmrNumber.First) => new(18.5f, 1f),
            (true, AmrNumber.Second) => new(18f, -1f),
            (true, AmrNumber.Third) => new(-18f, 0f),
            (true, _) => new(18f, 2f),
            (false, AmrNumber.First) => new(0.3f, -17f),
            (false, AmrNumber.Second) => new(18.4f, 0.3f),
            (false, AmrNumber.Third) => new(-1.2f, -18f),
            _ => new(-18.3f, 1.1f),
        };
    }

    // ---- the last Reincarnation

    private AmrColour FirstColour(PartyRole role) => state.LastHands[role] is AmrLastHand.OrangeOrangeBlue or AmrLastHand.OrangeOrangeOrange ? AmrColour.Orange : AmrColour.Blue;

    private Vector2 MyHalf => FirstColour(play.Seat) == AmrColour.Orange ? state.ToTheOrangeHalf : -state.ToTheOrangeHalf;

    // The higher of the two with that colour takes the north or the west.
    private Vector2 MySide
    {
        get
        {
            var isFirst = PartySeats.Light.Roles.First(role => FirstColour(role) == FirstColour(play.Seat)) == play.Seat;
            return state.AlongTheHalves * (isFirst != play.IsContrary ? -1f : 1f);
        }
    }

    private Vector2 WhereMyTowerDrops => Aside(-MyHalf * 15f + MySide * 5f);

    // The one on its half whose colour its last hand is, or the one on its own side of two.
    private Vector2 MyDroppedTower
    {
        get
        {
            var takes = state.LastHands[play.Seat] is AmrLastHand.OrangeOrangeBlue or AmrLastHand.BlueBlueBlue ? AmrColour.Blue : AmrColour.Orange;
            return state.DroppedTowers.Where(tower => tower.Takes.Colour == takes && Vector2.Dot(tower.Spot, MyHalf) > 0f).Select(tower => tower.Spot)
                .MaxBy(spot => Vector2.Dot(spot, MySide));
        }
    }

    private Vector2 InMyQuarter(float away) =>
        Aside((MyHalf + state.AlongTheHalves * MathF.Sign(Vector2.Dot(MyDroppedTower, state.AlongTheHalves))) * away, atMost: 0.7f);

    private static float FromTheLines(Vector2 spot, IReadOnlyList<Placement> lines) =>
        lines.Min(line => MathF.Abs(MathF.Abs(MathF.Cos(line.Rotation)) > 0.5f ? spot.X - line.Position.X : spot.Y - line.Position.Z)) - 2.5f;

    private Vector2 InTheDroppedTower(Vector2 at) =>
        Dodge(at, MyDroppedTower, reach: 4f, spot => MathF.Min(FromTheLines(spot, state.Flicker.FirstLines), 3.6f - Vector2.Distance(spot, MyDroppedTower)));

    // ---- walking

    private const float LooksEvery = 0.1f;
    private float lookedAt = float.NegativeInfinity;
    private Vector2 goes;

    private static IEnumerable<Vector2> Floor() => Enumerable.Range(-38, 77).SelectMany(x => Enumerable.Range(-38, 77).Select(z => new Vector2(x, z) * 0.5f));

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

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        ((FakeLocalPlayerInput)Natives.PlayerInput).MovementInputActive = far >= 0.01f;
        if (far < 0.01f) return;
        var speed = (play.Pace == AssHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed) * (me.HasStatus(StatusId.Minimum) ? 0.75f : 1f);
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot, float atMost = 1f) =>
        OnTheFloor(spot + Turned(new(0f, -1f), play.AsideBearing * MathF.PI / 180f) * MathF.Min(play.Aside, atMost));

    private static Vector2 OnTheFloor(Vector2 spot) => Vector2.Clamp(spot, new(-19.4f), new(19.4f));

    private static Vector2 Turned(Vector2 way, float by) => new(way.X * MathF.Cos(by) + way.Y * MathF.Sin(by), way.Y * MathF.Cos(by) - way.X * MathF.Sin(by));

    private static float Bearing(Vector2 way) => MathF.Atan2(way.X, way.Y);

    private static float Apart(Vector2 one, Vector2 other) => MathF.Abs(MathUtil.NormalizeRotation(Bearing(one) - Bearing(other)));

    private static Vector2 Toward(Vector2 from, Vector2 to) => Vector2.Distance(from, to) < 0.1f ? Vector2.UnitY : Vector2.Normalize(to - from);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
