using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Tests;

public enum DsrP3HumanPace { Walking, Sprinting }

// Where a tank takes the Soul Tether its bot would: the main tank's under Nidhogg and the off tank's under the add, or
// each the other's, or either of them in the middle under its invulnerability.
public enum DsrP3HumanSoulTether { Apart, Swapped, Invulnerable }

// How a scripted human plays its seat against Nidhogg: its pace, how late it reacts to what it sees, how far off its spots
// it stands, a yalm toward `AsideBearing` when `Aside` is one, which of its number's sides it goes to while the numbers
// are all it knows, and how far off due east it faces for an arrow.
internal sealed record DsrP3HumanPlay(PartyRole Seat, DsrP3HumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f, int Side = 0, float TurnedOff = 0f)
{
    public DsrP3HumanSoulTether SoulTether { get; init; }
    // When a tank leaves its counted tower for its tether, on the phase's clock.
    public float TetherFrom { get; init; }
    // It waits at its side's cardinal instead of drawing the last line off its tower.
    public bool SkipsItsLine { get; init; }
}

// The scripted human the suite seats from Nidhogg's arrival to his fall, playing LPDU's steps from what a player sees, on
// spots of its own: its number, its jump, the wheels' bar, each tower and count, each line's bar, the tethers.
internal sealed class DsrP3NidhoggHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;

    // What it sees, on the phase's clock.
    private const float Numbers = 18.51f, Jumps = 24.27f;
    private const float Jumps1 = 33.4f, Eye1 = 33.5f, Wheel1 = 36.94f, Wheel2 = 39.98f, Lines1 = 42.53f, Lines1Hit = 47.1f;
    private const float Jumps2 = 43.4f, Lines2 = 52.54f, Jumps3 = 54.4f, Eye2 = 55.0f, Wheel3 = 58.46f, Wheel4 = 61.47f, Lines3 = 63.54f;
    private const float Cone1 = 70.08f, Cone1Lands = 73.7f, Counts = 75.11f, CountsHit = 80.05f, Lines4 = 82.72f, SoulTethers = 87.25f, Cone2 = 108.09f;

    private const uint HallowedGround = 30, Holmgang = 43;

    private static readonly Vector2 Stack = new(0f, -9f);
    private static readonly Vector2 InNorth = new(0f, -4.5f), OutNorth = new(0f, -10.3f);

    private readonly DsrP3HumanPlay play;
    private readonly HashSet<string> problems = [];
    private DsrP3NidhoggState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;
    private int? side;
    private bool invulnerable;
    private bool tookItsTether;

    private DsrP3NidhoggHuman(DsrP3HumanPlay play) => this.play = play;

    public IReadOnlyCollection<string> Problems => problems;

    public static (ScenarioRun Run, DsrP3NidhoggHuman Human) Play(DsrP3HumanPlay play, int seed, Action<DsrP3NidhoggStateOverrides>? pin = null)
    {
        var human = new DsrP3NidhoggHuman(play);
        var run = ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((DsrP3NidhoggStateOverrides)o),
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
            state = ((DsrP3NidhoggScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(p, me), delta);
        if (FacesItsArrow) me.SetRotation(MathF.PI / 2f + play.TurnedOff * MathF.PI / 180f);
    }

    private int Number => state.Order[play.Seat];
    private JumpKind Jump => state.Jump[play.Seat];
    private bool Arrows => state.OrdersWithArrows.Contains(Number);

    private bool FacesItsArrow => Jump != JumpKind.High && Number switch
    {
        1 => clock.Now is > 31f and < Jumps1,
        2 => clock.Now is > 42.9f and < Jumps2,
        _ => clock.Now is > 53.5f and < Jumps3,
    };

    // West, south, east for a First or a Third, north-west and north-east for a Second: the up arrow west, the down one
    // east, and, without arrows, where it stood while the numbers were all it knew.
    private int Side => Arrows
        ? Jump switch { JumpKind.High => 1, JumpKind.Forward => 0, _ => Number == 2 ? 1 : 2 }
        : side!.Value;

    private Vector2 Goal(ScenarioProbe p, SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        side ??= play.Side % DsrP3NidhoggState.OrderSize(Number);
        return seen switch
        {
            < 8f => Flat(me.Position),
            < Numbers => Aside(play.Seat == MainTank ? new(0f, -7.5f) : new(0f, 5f)),
            < Jumps => Aside(Preposition(Number, side.Value)),
            < CountsHit when seen < Cone1 => DiveFromGrace(p, seen),
            < Cone1Lands => BesideTheCone(p, me),
            < Counts => Aside(Tower(HomeTower)),
            < CountsHit => Aside(Tower(MyCountedTower())),
            < SoulTethers when play.Seat.IsTank() => seen < play.TetherFrom ? Aside(Tower(MyCountedTower())) : TheTether(p, me, seen),
            < Lines4 when BaitsTheLastLine => Aside(Tower(HomeTower) + Vector2.Normalize(Tower(HomeTower)) * 2.5f),
            < SoulTethers => Aside(Cardinal()),
            < Cone2 => Aside(LastStand()),
            _ => Aside(play.Seat == MainTank ? new(8.9f, -0.7f) : LastStand()),
        };
    }

    // ----- Dive from Grace -----

    private static Vector2 Preposition(int number, int at) => number switch
    {
        1 => Bearing(SideBearing(at)) * 7.4f,
        2 => new(at == 0 ? -6.8f : 6.8f, -7.1f),
        _ => Bearing(SideBearing(at)) * 10.4f,
    };

    private Vector2 DiveFromGrace(ScenarioProbe p, float seen) => Number switch
    {
        1 => AsAFirst(p, seen),
        2 => AsASecond(p, seen),
        _ => AsAThird(p, seen),
    };

    private Vector2 AsAFirst(ScenarioProbe p, float seen)
    {
        if (seen < Jumps1) return Aside(Bearing(SideBearing(Side)) * 7.8f);
        if (seen < Wheel1) return Aside(InTheNorth(0));
        if (seen < Wheel2) return Aside(InTheNorth(1));
        if (Side != 1)
        {
            if (seen < Jumps2) return Aside(Stack);
            var tower = TowerOf(2, new(Side == 0 ? -7.5f : 7.5f, -8.1f));
            if (seen < Lines2) return Aside(tower + Vector2.Normalize(tower) * 2.8f);
        }
        if (seen < Eye2) return Aside(Stack);
        if (Side == 1) return SoaksThenBaits(p, 3, new(0f, 7.6f), 2, seen, Wheel3, Wheel4, Lines3);
        return seen < Wheel3 ? Aside(InTheNorth(2)) : seen < Wheel4 ? Aside(InTheNorth(3)) : Swings();
    }

    private Vector2 AsASecond(ScenarioProbe p, float seen)
    {
        if (seen < Eye1) return Aside(Stack);
        if (seen < Wheel1) return Aside(InTheNorth(0));
        if (seen < Wheel2) return Aside(InTheNorth(1));
        if (seen < Jumps2) return Aside(new(Side == 0 ? -8f : 7.5f, -8.2f));
        if (seen < Eye2) return Aside(Stack);
        return SoaksThenBaits(p, 3, new(Side == 0 ? -7.6f : 7.6f, 0f), 2, seen, Wheel3, Wheel4, Lines3);
    }

    private Vector2 AsAThird(ScenarioProbe p, float seen)
    {
        if (seen < Eye1) return Aside(Stack);
        if (seen < Lines1) return SoaksThenBaits(p, 1, Bearing(SideBearing(Side)) * 7.6f, 0, seen, Wheel1, Wheel2, Lines1);
        if (seen < Lines1Hit) return Aside(Bearing(SideBearing(Side)) * 4.5f);
        if (seen < Jumps3) return Aside(Bearing(SideBearing(Side)) * 7.8f);
        return seen < Wheel3 ? Aside(InTheNorth(2)) : seen < Wheel4 ? Aside(InTheNorth(3)) : Swings();
    }

    // The two wheels are called by their bar, so a soaker stands in its tower on the safe side of each, then beyond it for
    // the line, and off its bearing once the line's bar is up.
    private Vector2 SoaksThenBaits(ScenarioProbe p, int order, Vector2 near, int wheel, float seen, float first, float second, float line)
    {
        var tower = TowerOf(order, near);
        if (seen < first) return Aside(InTheTower(tower, Out(wheel), near.Y > 1f));
        if (seen < second) return Aside(InTheTower(tower, Out(wheel + 1), false));
        if (seen < line) return Aside(tower + Vector2.Normalize(tower) * 2.4f);
        return Swings(tower);
    }

    // The south tower is on the far side of him from the stack, so the first "out" waits half way round to it.
    private static Vector2 InTheTower(Vector2 tower, bool outside, bool fromTheStack)
    {
        var far = tower.Length();
        if (outside && fromTheStack) return new(9.6f, 2.2f);
        var at = outside ? MathF.Min(10.3f, far + 3.2f) : MathF.Min(6f, far + 3.5f);
        return Vector2.Normalize(tower) * at;
    }

    private bool Out(int wheel) => wheel % 2 == 0 == state.OutFirst[wheel / 2];

    private Vector2 InTheNorth(int wheel) => Out(wheel) ? OutNorth : InNorth;

    private Vector2 Swings(Vector2? leaving = null)
        => Aside(play.Seat == MainTank ? new(leaving is { X: < -1f } ? -5.4f : 5.4f, -6.4f)
            : leaving is { } tower ? new Vector2(tower.X < -1f ? -5.5f : 5.5f, 5.5f) : Stack);

    private Vector2 TowerOf(int order, Vector2 near)
        => state.DiveTowers.TryGetValue(order, out var towers) && towers.Count > 0
            ? towers.Select(Flat).MinBy(tower => Vector2.Distance(tower, near))
            : near;

    private static float SideBearing(int at) => at switch { 0 => 270f, 1 => 180f, _ => 90f };

    // ----- The cone, the counted towers and the tethers -----

    // The nearer edge of his back half, once he has turned.
    private Vector2 BesideTheCone(ScenarioProbe p, SimCharacter me)
    {
        if (Nidhogg(p) is not { } nidhogg) return Flat(me.Position);
        var facing = new Vector2(MathF.Sin(nidhogg.Rotation), MathF.Cos(nidhogg.Rotation));
        var across = new Vector2(facing.Y, -facing.X);
        var at = Flat(me.Position);
        var on = Vector2.Dot(at, across) >= 0f ? across : -across;
        return Aside(Vector2.Normalize(on - facing * 0.3f) * 8f);
    }

    // North-east round to north-west: the main tank and R1, H2 and M2, the off tank and R2, H1 and M1.
    private int HomeTower => play.Seat switch
    {
        MainTank or PhysRangedDps => 0,
        ShieldHealer or MeleeDpsB => 1,
        OffTank or CasterDps => 2,
        _ => 3,
    };

    private bool StaysHome => play.Seat is RegenHealer or ShieldHealer or PhysRangedDps or CasterDps;

    private static Vector2 Tower(int index) => Flat(DsrP3NidhoggState.CounterTower(index));

    // A tank or melee whose tower wants one goes clockwise, else counter-clockwise, else across, to one that wants more.
    private int MyCountedTower()
    {
        var wants = state.CounterTowerSoakers;
        if (StaysHome || wants[HomeTower] != 1) return HomeTower;
        return new[] { 1, 3, 2 }.Select(step => (HomeTower + step) % 4).First(tower => wants[tower] > 2);
    }

    private bool BaitsTheLastLine => !play.SkipsItsLine && StaysHome && state.TetherTower != HomeTower;

    private Vector2 Cardinal() => new(Tower(MyCountedTower()).X > 0f ? 8f : -8f, 0f);

    // The main tank Nidhogg's and the off tank the clone's, unless swapped: onto its line by the source, then to its spot.
    // Whichever it has, it keeps once the other tank has the other.
    private Vector2 TheTether(ScenarioProbe p, SimCharacter me, float seen)
    {
        var index = play.Seat == MainTank == (play.SoulTether != DsrP3HumanSoulTether.Swapped) ? 0 : 1;
        if (state.SoulTethers.Count < 2) return Flat(me.Position);
        if (state.SoulTethers[1 - index].Tether.B == me && state.SoulTethers[index].Tether.B == p.Member(play.Seat == MainTank ? OffTank : MainTank)) index = 1 - index;
        var (source, tether) = state.SoulTethers[index];
        var from = Flat(source.Position);
        if (play.SoulTether == DsrP3HumanSoulTether.Invulnerable && seen > 81.5f && !invulnerable)
        {
            invulnerable = true;
            p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, play.Seat == MainTank ? Holmgang : HallowedGround, me.GameObjectId));
        }
        // In the middle both tanks are in both circles, so it no longer matters which of them holds which.
        if (play.SoulTether == DsrP3HumanSoulTether.Invulnerable && (tookItsTether |= tether.B == me) && tether.B is ISimPartyMember { Role: var role } && role.IsTank())
            return Aside(index == 0 ? new(0.2f, 2.6f) : new(-1.2f, -2.1f));
        if (tether.B == me) return Aside(index == 0 ? new(0.2f, 2.6f) : from);
        if (seen > MathF.Max(SoulTethers - 2f, play.TetherFrom + 2f)) problems.Add("the human never got its Soul Tether");
        var toHolder = tether.B is { } holder ? Flat(holder.Position) - from : Vector2.Zero;
        return toHolder.Length() < 0.1f ? from : from + Vector2.Normalize(toHolder) * 1.5f;
    }

    private Vector2 LastStand() => play.Seat switch
    {
        MainTank => new(0f, 5.4f),
        OffTank => new(4.1f, -10.5f),
        RegenHealer => new(-10.7f, -11.3f),
        ShieldHealer => new(-12.1f, 0f),
        MeleeDpsA => new(0.2f, -9.5f),
        MeleeDpsB => new(-3.6f, -9.4f),
        PhysRangedDps => new(8.3f, -8.7f),
        _ => new(-10.6f, -5f),
    };

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f) return;
        var speed = play.Pace == DsrP3HumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot) => play.Aside == 0f ? spot : spot + Bearing(play.AsideBearing) * play.Aside;

    private static SimEnemy? Nidhogg(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>().FirstOrDefault(enemy => enemy.BNpcBaseId == DsrActors.Nidhogg.BNpcBaseId);

    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
