using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;

namespace AnoMech.Tests;

// How a scripted human plays its seat against both dragons: how late it reacts to what it sees, and how far off its spots
// it stands, toward `AsideBearing`. Then what else than the strat's bot it does: as a tank, it takes the plume the other
// tank would; as an adjusting player of the first Wyrmsbreath, it stays with its own pair; as a healer, it holds its
// stack `StackOff` its spot; as Mortal Vow's holder, it waits for its taker `PassOff` the spot; it takes the Vow at the pass
// `StandsInAt`, whoever's turn it is; in Wroth Flames' line, the second Wyrmsbreath and the last dives it stands where
// another with its flame, its breath or its job would (`InAnothersPlace`); it waits in the middle for `Dawdles` seconds after
// each Wyrmsbreath's tethers, and on its spot for the Vow until `StacksFor` seconds before the first Akh Afah's hits; or it
// never sprints.
internal sealed record DsrP6HumanPlay(PartyRole Seat, float Late = 0f, float Aside = 0f, float AsideBearing = 0f, bool TakesTheOtherPlume = false,
    bool KeepsItsPair = false, Vector2 StackOff = default, Vector2 PassOff = default, int? StandsInAt = null, bool InAnothersPlace = false,
    (float First, float Second) Dawdles = default, float? StacksFor = null, bool NeverSprints = false);

// The scripted human the suite seats in the dragons' phase. It plays LPDU's steps from what a player sees, on spots of its
// own, walking, and sprinting when it has far to go.
internal sealed class DsrP6NidhoggHraesvelgrHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 7f;

    // On Akh Morn's second, third and fourth hit, and as the last fire shows.
    private static readonly float[] AkhMornLeaves = [77.82f, 79.38f, 80.94f, 81.95f];

    private readonly DsrP6HumanPlay play;
    private readonly HashSet<string> problems = [];
    private DsrP6NidhoggHraesvelgrState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;
    private Vector2? stoodStillAt;

    private DsrP6NidhoggHraesvelgrHuman(DsrP6HumanPlay play) => this.play = play;

    public IReadOnlyCollection<string> Problems => problems;

    public static (ScenarioRun Run, DsrP6NidhoggHraesvelgrHuman Human) Play(DsrP6HumanPlay play, int seed,
        Action<DsrP6NidhoggHraesvelgrStateOverrides>? pin = null)
    {
        var human = new DsrP6NidhoggHraesvelgrHuman(play);
        var run = ScenarioRun.Execute(typeof(DsrP6NidhoggHraesvelgrScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((DsrP6NidhoggHraesvelgrStateOverrides)o),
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
            state = ((DsrP6NidhoggHraesvelgrScenario)p.Game.ActiveScenario!).State!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked) return;
        if (me.HasStatus(P6StatusId.Pyretic))
        {
            stoodStillAt ??= Flat(me.Position);
            if (Vector2.Distance(Goal(me), stoodStillAt.Value) > 0.5f && clock.Now < 151.2f) problems.Add("the human was still on its way when Pyretic came");
            return;
        }
        Walk(me, Goal(me), delta);
    }

    private bool Tank => play.Seat.IsTank();

    private Vector2 Goal(SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        var leavesItsVowSpot = play.StacksFor is { } before ? 37.16f - before : 25.9f;
        return seen switch
        {
            _ when seen < MathF.Max(12.0f, 11.45f + play.Dawdles.First) => Aside(Gathers()),
            < 18.7f => Aside(Tank ? UnderTheMouths(0) : InItsPair()),
            _ when seen < leavesItsVowSpot => Aside(SpreadOut()),
            < 37.3f => InItsStack(),
            < 43.3f => Aside(Gathers()),
            < 51.5f => Aside(UnderTheFirstWing()),
            < 60.0f => RoundTheVow(me, 0),
            < 69.8f => Aside(Vector2.Zero, 0.5f),
            < 84.4f => Aside(AkhMorn(seen), 0.5f),
            < 90.1f => Aside(OnTheFlameLine(), 0.5f),
            < 96.2f => RoundTheVow(me, 1),
            < 106.5f => InItsStack(),
            < 113.3f => Aside(Gathers()),
            < 119.6f => Aside(UnderTheSecondWing()),
            < 128.1f => RoundTheVow(me, 2),
            _ when seen < MathF.Max(132.4f, 131.78f + play.Dawdles.Second) => Aside(Gathers()),
            < 139.1f => Aside(Tank ? UnderTheMouths(1) : InItsOwnBreath(), 0.5f),
            < 145.8f => Aside(new Vector2(Tank ? play.Seat == MainTank ? -5f : 5f : 0f, Tank ? -16f : -9f)),
            < 152.5f => Aside(UnderItsDive(me)),
            _ => RoundTheVow(me, 3),
        };
    }

    private Vector2 Gathers() => play.Seat switch
    {
        MainTank => new(-3f, -2f),
        OffTank => new(3f, -2f),
        MeleeDpsA => new(-3f, 3f),
        MeleeDpsB => new(3f, 3f),
        _ => new(0f, 8f),
    };

    // Both glow and the tanks share north of the middle; one, and each takes a corner on his own dragon's side.
    private Vector2 UnderTheMouths(int turn)
    {
        var west = play.Seat == MainTank;
        if (state.Glow[turn] == DsrP6Glow.Both) return new Vector2(0f, turn == 0 ? -2.5f : 3.5f);
        return turn == 0 ? new Vector2(west ? -13f : 13f, -13.4f) : new Vector2(west ? -14.7f : 14.7f, 12f);
    }

    // H1 and H2 south-west, R1 and R2 south-east, M1 and M2 south of the middle; of two pairs with the same breath twice,
    // H2, R2 and M2 trade.
    private Vector2 InItsPair()
    {
        var own = PairOf(play.Seat);
        var adjusts = play.Seat is ShieldHealer or CasterDps or MeleeDpsB;
        if (!adjusts || play.KeepsItsPair || !Alike(own)) return PairSpot(own);
        return PairSpot(Enumerable.Range(0, 3).First(pair => pair != own && Alike(pair)));

        static int PairOf(PartyRole role) => role switch { RegenHealer or ShieldHealer => 0, PhysRangedDps or CasterDps => 1, _ => 2 };
        static Vector2 PairSpot(int pair) => pair switch { 0 => new(-5.4f, 17.7f), 1 => new(5.4f, 17.7f), _ => new(0f, 8.5f) };
        bool Alike(int pair) => state.Tethers[0].Where(tether => PairOf(tether.Key) == pair).Select(tether => tether.Value).Distinct().Count() == 1;
    }

    private Vector2 SpreadOut() => play.Seat switch
    {
        MainTank => new(0f, -2.5f),
        OffTank => new(2f, -2f),
        RegenHealer => new(-0.5f, 6f),
        ShieldHealer => new(2f, 6f),
        MeleeDpsA => new(-7f, 2f),
        MeleeDpsB => new(8.5f, 2.5f),
        PhysRangedDps => new(-7f, 11.5f),
        _ => new(9f, 12f),
    };

    private Vector2 InItsStack()
    {
        var north = DsrLpdu.GroupOne.Contains(play.Seat);
        return Aside(new Vector2(0f, north ? -4.8f : 6.1f)) + play.StackOff;
    }

    // Out of the half under the wing and out of Nidhogg's; then the tanks where the plumes go, by the middle line or by the
    // wall, and the party 10 y from both.
    private Vector2 UnderTheFirstWing()
    {
        var safe = state.NidhoggDives == DsrP6Side.West ? 1f : -1f;
        var far = state.Plumes[0] == DsrP6Plumes.Far;
        var outer = (safe > 0f) != far;
        var spot = !Tank ? new Vector2(safe * (outer ? 3f : 18.6f), 9f) : new Vector2(safe * (outer ? 20f : 2.6f), TakesTheMiddle() ? 2.6f : outer ? 17.5f : 19.5f);
        return Mirrored(spot, 0);
    }

    private Vector2 UnderTheSecondWing()
    {
        var far = state.Plumes[1] == DsrP6Plumes.Far;
        var wing = state.Band[1] == DsrP6Band.HotWing;
        var east = far ? -1f : 1f;
        if (!Tank) return Mirrored(new Vector2(-18.6f * east, wing ? 2f : 14f), 1);
        return Mirrored((wing, TakesTheMiddle()) switch
        {
            (true, true) => new Vector2(far ? 0f : 2f, 2f),
            (true, false) => new Vector2(20f * east, 2f),
            (false, true) => far ? new Vector2(-2f, 18.5f) : new Vector2(4.2f, 15f),
            _ => new Vector2(20f * east, 16.5f),
        }, 1);
    }

    private bool TakesTheMiddle() => (play.Seat == state.MiddlePlume) != play.TakesTheOtherPlume;

    private Vector2 Mirrored(Vector2 spot, int turn) => state.Wing[turn] == DsrP6Half.North ? spot : spot with { Y = -spot.Y };

    private float ThirdWaveSide => DsrP6WrothFlamesState.CornerSign(state.WrothFlames.ThirdWave).Y;

    // Along the wall on the third orbs' side, away from Hraesvelgr's lane, a step after every hit.
    private Vector2 AkhMorn(float seen)
    {
        var (x, z) = AkhMornLeaves.Count(leaves => seen >= leaves) switch
        {
            0 => (20f, 14f),
            1 => (11.5f, 14f),
            2 => (3f, 12.5f),
            3 => (-2.5f, 12f),
            _ => (-0.4f, 1.6f),
        };
        return new Vector2(state.WrothFlames.CauterizeLane < 0 ? x : -x, z * ThirdWaveSide);
    }

    private static readonly PartyRole[] FlameOrder = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer, MainTank, OffTank];

    // From the west: the four spreads by melee, ranged, healers, tanks, then the two pairs.
    private Vector2 OnTheFlameLine()
    {
        var tail = state.Band[0] == DsrP6Band.HotTail;
        var flame = state.WrothFlames.Flame[play.Seat];
        var place = FlameOrder.Where(role => state.WrothFlames.Flame[role] == flame).ToList().IndexOf(play.Seat);
        var places = flame == WrothFlame.Spreading ? new[] { -19f, -12.5f, -6f, 0f } : [7f, 18f];
        var x = places[play.InAnothersPlace ? (place + 1) % places.Length : place];
        return new Vector2(x, tail ? -14f * ThirdWaveSide : 0f);
    }

    private Vector2 InItsOwnBreath()
    {
        var breath = state.Tethers[1][play.Seat];
        var south = state.Tethers[1][RegenHealer];
        var north = new[] { ShieldHealer, CasterDps, PhysRangedDps }.First(role => state.Tethers[1][role] != south);
        if (play.Seat == RegenHealer) return new Vector2(0f, 18.6f);
        if (play.Seat == north) return new Vector2(0f, -18.6f);
        var first = FlameOrder.First(role => !role.IsTank() && role != RegenHealer && role != north && state.Tethers[1][role] == breath) == play.Seat;
        var side = breath == DsrP6Breath.Ice ? -1f : 1f;
        return first != play.InAnothersPlace ? new Vector2(13.4f * side, -13f) : new Vector2(7.3f * side, -17.3f);
    }

    private Vector2 UnderItsDive(SimCharacter me)
    {
        var nidhoggs = state.NidhoggDivesLast == DsrP6Side.West ? -1f : 1f;
        if (Tank) return new Vector2(play.Seat == MainTank != play.InAnothersPlace ? -9f : 9f, -19.5f);
        var freezes = me.HasStatus(P6StatusId.Freezing) || me.HasStatus(P6StatusId.DeepFreeze);
        return new Vector2(nidhoggs * (freezes ? 7.4f : -7.4f), -8.5f);
    }

    // The holder waits in the middle, or at the north wall the last time, its taker beside it and everyone else 7 y off.
    private Vector2 RoundTheVow(SimCharacter me, int pass)
    {
        var tail = pass == 1 && state.Band[0] == DsrP6Band.HotTail;
        var middle = tail ? new Vector2(0f, -3.3f * ThirdWaveSide) : pass == 3 ? new Vector2(0f, -20f) : Vector2.Zero;
        if (state.VowHolder == me && clock.Now < DsrP6NidhoggHraesvelgrScenario.VowPassesAt[pass]) return Aside(middle + play.PassOff);
        if (play.StandsInAt == pass || (play.StandsInAt is null && state.VowTakers[pass] == play.Seat && !me.HasStatus(StatusId.MortalAtonement)))
            return Aside(middle + new Vector2(1.5f, 0f));
        var west = PerRole.All.ToList().IndexOf(play.Seat) % 2 == 0 ? -1f : 1f;
        // Not through the middle from the line's far end.
        if (pass == 1 && OnTheFlameLine().X is not 0f and var x) west = MathF.Sign(x);
        if (pass == 3) return new Vector2(9f * west, -19.6f);
        return tail ? OnTheFlameLine() : new Vector2(8f * west, pass == 1 ? -2f * ThirdWaveSide : 2f);
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f) return;
        var next = at + (to - at) / far * MathF.Min(far, (sprints ? SprintSpeed : WalkSpeed) * delta);
        if (far >= SprintsWalksOf && !play.NeverSprints) sprints = true;
        else if (far < 0.5f) sprints = false;
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private bool sprints;

    private Vector2 Aside(Vector2 spot, float most = float.MaxValue)
    {
        var radians = play.AsideBearing * MathF.PI / 180f;
        return spot + new Vector2(MathF.Sin(radians), -MathF.Cos(radians)) * MathF.Min(play.Aside, most);
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
