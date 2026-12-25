using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Scenarios.Ucob.P1Twintania.UcobP1TwintaniaScenario;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P1Twintania;

public sealed class UcobP1TwintaniaLpduAi : IScenarioAi<UcobP1TwintaniaState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private static readonly Vector2 A = Flat(NeurolinksAndDivesWaymarks.First(mark => mark.Slot == WaymarkSlot.A).Offset);
    private static readonly Vector2 B = Flat(NeurolinksAndDivesWaymarks.First(mark => mark.Slot == WaymarkSlot.B).Offset);
    private static readonly Vector2 C = Flat(NeurolinksAndDivesWaymarks.First(mark => mark.Slot == WaymarkSlot.C).Offset);
    private static readonly Vector2 Start = Flat(Geometry.TwintaniaBeforeThePull);

    private const float TankFromHer = 4.2f;
    private const float DragPast = 4.46f;
    private const float TankUnderHer = 1.8f;
    private const float Ring = 6.5f;
    private const float RingIn = 4.0f;
    private const float RingOut = 9.0f;
    private const float Rim = 19f;
    private const float WalkSpeed = 4.5f;
    private const float FirstWalkFrom = 0f, SecondWalkFrom = 87f, ThirdWalkFrom = 125f, ThirdWalkTo = 186f;
    private const float HatchStepIn = 2.2f;

    private static readonly IReadOnlyDictionary<UcobSpot, float> RingAtA = new Dictionary<UcobSpot, float>
    {
        [UcobSpot.L2] = 60f, [UcobSpot.L3] = 36f, [UcobSpot.L4] = 12f, [UcobSpot.R4] = -12f, [UcobSpot.R3] = -36f, [UcobSpot.R2] = -60f,
    };
    private static readonly IReadOnlyDictionary<UcobSpot, float> RingAtB = new Dictionary<UcobSpot, float>
    {
        [UcobSpot.L2] = 30f, [UcobSpot.L3] = 14f, [UcobSpot.L4] = -2f, [UcobSpot.R4] = -18f, [UcobSpot.R3] = -34f, [UcobSpot.R2] = -50f,
    };

    private static readonly IReadOnlyDictionary<UcobSpot, float> RingAtC = new Dictionary<UcobSpot, float>
    {
        [UcobSpot.L2] = 110f, [UcobSpot.L3] = 85f, [UcobSpot.L4] = 60f, [UcobSpot.R4] = -60f, [UcobSpot.R3] = -85f, [UcobSpot.R2] = -110f,
    };

    private const float HolderAtA = 180f, OffAtA = 115f;
    private const float HolderAtB = -90f, OffAtB = -155f;
    private const float HolderAtC = 0f, OffAtC = -90f, OffAtCWest = 90f;

    private static readonly Vector2 BeforeTheHatch = new(-7.5f, 7.0f);
    private static readonly Vector2 BeforeTheChase = new(-8.5f, 10.0f);
    private static readonly Vector2 OffTankBeforeTheChase = new(8.0f, 6.0f);
    private static readonly Vector2 Stack = new(0.6f, 3.0f);
    private static readonly Vector2[] WestRun = [new(-12.9f, 11.0f), new(-16.2f, 7.2f), new(-13.6f, 3.1f), new(-8.5f, 3.1f)];
    private static readonly Vector2[] EastRun = [new(12.9f, 7.8f), new(15.0f, 11.6f), new(12.7f, 15.9f), new(8.4f, 18.4f)];

    private const float LiquidHellApart = 1.16f;
    private const float TwisterStepAfter = 0.05f;

    private UcobP1TwintaniaState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;

    public void Run(UcobP1TwintaniaState s, SimWorld w)
    {
        state = s;
        world = w;
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(ai, clock);

        FromThePull();
        FromNeurolink1();
        FromNeurolink2();
        // A later start finds each seat where its last move before the start sent it.
        if (state.StartsAt > 0f) world.Events.Add(0f, () => PlaceAll(moves.StartSpots()));
    }

    private void FromThePull()
    {
        var towardA = Vector2.Normalize(A - Start);
        IAiMove ThePull() => Spots(seat => seat switch
        {
            PartyRole.MainTank => Start + towardA * TankFromHer,
            PartyRole.OffTank => At(A, TankFromHer, OffAtA),
            _ => At(A, Ring, RingAtA[UcobSeats.SpotOf(seat)]),
        });
        clock.Add(0f, () =>
        {
            var pull = ThePull();
            PlaceAll(PerRole.All.Select(seat => pull[(int)seat]).ToArray());
        });
        moves.Before(0f, ThePull);
        moves.Move(0.6f, () => Only(PartyRole.MainTank, A + towardA * DragPast), jitter: 0f);
        OnceSheSettles(4.5f, () => ai.Move(0f, () => Spots(seat => seat switch
        {
            PartyRole.MainTank => At(Her, TankFromHer, HolderAtA),
            PartyRole.OffTank => At(Her, TankFromHer, OffAtA),
            _ => null,
        }), jitter: 0f));

        var drop = TwisterDrop(0);
        moves.Move(drop + TwisterStepAfter, () => Spots(seat => seat.IsTank()
            ? At(Her, TankUnderHer, seat == PartyRole.MainTank ? HolderAtA : OffAtA)
            : At(A, RingIn, RingAtA[UcobSeats.SpotOf(seat)])), jitter: 0f);
        moves.Move(13.4f, () => Spots(seat => seat.IsTank() ? null
            : seat == state.FirstFireballOut ? At(A, 5f, UcobSeats.SpotOf(seat).IsLeft() ? 80f : -80f)
            : At(A, RingIn, 0f)), jitter: 0.3f);
        moves.Move(drop + UcobTwisters.LastsFor + 0.1f, () => Spots(seat => seat.IsTank()
            ? At(Her, TankFromHer, seat == PartyRole.MainTank ? HolderAtA : OffAtA) : null), jitter: 0f);

        moves.Provoke(24.4f, PartyRole.OffTank, () => state.Twintania);
        moves.Move(24.9f, () => Spots(seat => seat switch
        {
            PartyRole.OffTank => At(Her, TankFromHer, HolderAtA),
            PartyRole.MainTank => At(Her, TankFromHer, OffAtA),
            _ => null,
        }), jitter: 0f);
    }

    private void FromNeurolink1()
    {
        var n1 = Neurolink1;
        var baiter2 = state.Hatches[0].Contains(PartyRole.PhysRangedDps) ? PartyRole.CasterDps : PartyRole.PhysRangedDps;

        moves.Move(n1 + 0.3f, () => Only(PartyRole.OffTank, B + Vector2.Normalize(B - A) * DragPast), jitter: 0f);
        moves.Move(n1 + 3.0f, () => Spots(seat => seat switch
        {
            PartyRole.MainTank => At(B, TankFromHer, OffAtB),
            PartyRole.OffTank => null,
            PartyRole.PhysRangedDps => null,
            _ => At(B, Ring, RingAtB[UcobSeats.SpotOf(seat)]),
        }));
        moves.Move(n1 + 3.0f, () => Only(PartyRole.PhysRangedDps, RimAt(FirstWalkFrom)), jitter: 0f, arrivalTime: n1 + 8.4f);
        OnceSheSettles(n1 + 5.5f, () => ai.Move(0f, () => Spots(seat => seat switch
        {
            PartyRole.OffTank => At(Her, TankFromHer, HolderAtB),
            PartyRole.MainTank => At(Her, TankFromHer, OffAtB),
            _ => null,
        }), jitter: 0f));

        WalkTheRim(PartyRole.PhysRangedDps, n1 + 8.57f, FirstWalkFrom, FirstWalkFrom + 63f, then: SecondWalkFrom);
        Hatch(0, n1 + 14.14f, after: seat => At(B, Ring, RingAtB[UcobSeats.SpotOf(seat)]));
        if (baiter2 == PartyRole.CasterDps)
            moves.Move(n1 + 14.5f, () => Only(PartyRole.CasterDps, RimAt(SecondWalkFrom)), jitter: 0f, arrivalTime: n1 + 20.6f);
        WalkTheRim(baiter2, n1 + 20.79f, SecondWalkFrom, SecondWalkFrom + 63f, then: null);
        moves.Move(n1 + 25.6f, () => Only(baiter2, At(B, Ring, RingAtB[UcobSeats.SpotOf(baiter2)])), jitter: 0.3f);

        moves.Provoke(n1 + 33.1f, PartyRole.MainTank, () => state.Twintania);
        moves.Move(n1 + 33.6f, () => Spots(seat => seat switch
        {
            PartyRole.MainTank => At(Her, TankFromHer, HolderAtB),
            PartyRole.OffTank => At(Her, TankFromHer, OffAtB),
            _ => null,
        }), jitter: 0f);

        var drop = TwisterDrop(1);
        Hatch(1, n1 + 36.55f, after: seat => At(B, clock.Now < drop ? Ring : RingOut, RingAtB[UcobSeats.SpotOf(seat)]));
        moves.Move(drop + TwisterStepAfter, () => Spots(seat => seat switch
        {
            PartyRole.MainTank => At(Her, TankUnderHer, HolderAtB),
            PartyRole.OffTank => At(Her, TankUnderHer, OffAtB),
            _ when Waiting(seat, 1) => StepIn(seat),
            _ => At(B, RingOut, RingAtB[UcobSeats.SpotOf(seat)]),
        }), jitter: 0f);
    }

    private void FromNeurolink2()
    {
        var n2 = Neurolink2;
        var targeted = state.TargetedLiquidHell;

        moves.Move(n2 + 0.3f, () => Only(PartyRole.MainTank, C + Vector2.Normalize(C - B) * DragPast), jitter: 0f);
        moves.Move(n2 + 0.5f, () => Only(PartyRole.PhysRangedDps, At(B, RingOut, 50f)), jitter: 0f);
        moves.Move(n2 + 2.5f, () => Only(PartyRole.PhysRangedDps, RimAt(ThirdWalkFrom)), jitter: 0f, arrivalTime: n2 + 8.4f);
        moves.Move(n2 + 3.0f, () => Only(PartyRole.OffTank, At(C, TankFromHer, OffAtC)), jitter: 0f);
        moves.Move(n2 + 5.0f, () => Spots(seat => seat.IsTank() || seat == PartyRole.PhysRangedDps ? null : BeforeTheHatch));
        OnceSheSettles(n2 + 5.5f, () => ai.Move(0f, () => Spots(seat => seat switch
        {
            PartyRole.MainTank => At(Her, TankFromHer, HolderAtC),
            PartyRole.OffTank => At(Her, TankFromHer, OffAtC),
            _ => null,
        }), jitter: 0f));

        WalkTheRim(PartyRole.PhysRangedDps, n2 + 8.58f, ThirdWalkFrom, ThirdWalkTo, then: null);
        moves.Move(n2 + 13.3f, () => Only(PartyRole.PhysRangedDps, BeforeTheHatch));

        Hatch(2, n2 + 14.13f, after: _ => Stack);

        moves.Move(n2 + 18.0f, () => Spots(seat => seat.IsTank() || state.Hatches[2].Contains(seat) ? null : BeforeTheChase));
        var firstDrop = n2 + 20.75f;
        moves.Move(firstDrop - 3f, () => Only(PartyRole.OffTank, OffTankBeforeTheChase), jitter: 0f);
        moves.Move(firstDrop + 0.05f, () => Spots(seat =>
            seat.IsTank() || seat == targeted || state.Hatches[2].Contains(seat) ? null : Stack));
        var run = targeted == PartyRole.OffTank ? EastRun : WestRun;
        for (var leg = 0; leg < run.Length; leg++)
        {
            var to = run[leg];
            Walk(targeted, firstDrop + leg * LiquidHellApart + 0.05f, () => to, WalkSpeed);
        }
        moves.Move(firstDrop + 4 * LiquidHellApart + 0.05f, () => Spots(seat => seat switch
        {
            PartyRole.OffTank => At(Her, TankFromHer, OffAtCNow),
            _ when seat == targeted => Stack,
            _ => null,
        }), jitter: 0f);

        moves.Provoke(n2 + 37.3f, PartyRole.OffTank, () => state.Twintania);
        moves.Move(n2 + 37.8f, () => Spots(seat => seat switch
        {
            PartyRole.OffTank => At(Her, TankFromHer, HolderAtC),
            PartyRole.MainTank => At(Her, TankFromHer, OffAtCNow),
            _ => null,
        }), jitter: 0f);

        Hatch(3, n2 + 43.85f, after: null);
        moves.Move(n2 + 46.5f, () => Spots(seat =>
            seat.IsTank() || state.Hatches[3].Contains(seat) ? null : At(C, Ring, RingAtC[UcobSeats.SpotOf(seat)])));
        var drop = TwisterDrop(2);
        moves.Move(drop + TwisterStepAfter, () => Spots(seat => seat switch
        {
            PartyRole.OffTank => At(Her, TankUnderHer, HolderAtC),
            PartyRole.MainTank => At(Her, TankUnderHer, OffAtCNow),
            _ when state.Hatches[3].Contains(seat) => StepIn(seat),
            _ => At(C, RingOut, RingAtC[UcobSeats.SpotOf(seat)]),
        }), jitter: 0f);
        moves.Move(drop + UcobTwisters.LastsFor + 0.1f, () => Spots(seat => seat switch
        {
            PartyRole.OffTank => At(Her, TankFromHer, HolderAtC),
            PartyRole.MainTank => At(Her, TankFromHer, OffAtCNow),
            _ => null,
        }), jitter: 0f);

        moves.Move(n2 + 52.0f, () => Only(PartyRole.PhysRangedDps, RimAt(150f)), jitter: 0f, arrivalTime: n2 + 57.5f);
        WalkTheRim(PartyRole.PhysRangedDps, n2 + 57.71f, 150f, 213f, then: null);
        moves.Move(n2 + 62.5f, () => Only(PartyRole.PhysRangedDps, At(C, RingOut, RingAtC[UcobSpot.L4])), jitter: 0.3f);

        Hatch(4, n2 + 63.41f, after: null);
    }

    private void Hatch(int set, float spawnAt, Func<PartyRole, Vector2>? after)
    {
        var marked = state.Hatches[set];
        clock.Add(spawnAt + UcobHatches.MarkerAfter + 0.5f, () =>
        {
            for (var i = 0; i < marked.Count; i++) WalkNow(marked[i], NeurolinkFor(set, i), AiManager.RunSpeed);
        });
        if (after is null) return;
        foreach (var seat in marked)
            WhenHatched(seat, spawnAt + 4f, spawnAt + 12f, () => after(seat));
    }

    private Vector2 NeurolinkFor(int set, int index)
    {
        var spots = state.Neurolinks.Spots;
        var neurolink = set < 2 || index == 0 ? 0 : 1;
        return neurolink < spots.Count ? Flat(spots[neurolink]) : neurolink == 0 ? A : B;
    }

    private bool Waiting(PartyRole seat, int set)
        => state.Hatches[set].Contains(seat) && world.Party.Get(seat) is { } member && !Hatched(member, 0f);

    private Vector2 StepIn(PartyRole seat)
    {
        var here = world.Party.Get(seat) is { } member ? Flat(member.Position) : Vector2.Zero;
        var toCentre = -here;
        return toCentre.LengthSquared() < 1e-4f ? here : here + Vector2.Normalize(toCentre) * HatchStepIn;
    }

    private static bool Hatched(SimCharacter member, float since)
        => member.FindStatus(StatusId.ManaHypersensitivity) is { } status && status.RemainingTime >= Actions.ManaHypersensitivity - since - 0.01f;

    private void WhenHatched(PartyRole seat, float from, float until, Func<Vector2> to)
    {
        void Check()
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive()) return;
            var waited = clock.Now - from;
            if (member.FindStatus(StatusId.ManaHypersensitivity) is { } status && status.RemainingTime >= Actions.ManaHypersensitivity - waited - 8f
                || clock.Now >= until)
            {
                member.MoveTo(Lift(to()), AiManager.RunSpeed);
                return;
            }
            world.Events.Add(0.1f, Check);
        }
        clock.Add(from, Check);
    }

    private void WalkTheRim(PartyRole seat, float firstDrop, float fromBearing, float toBearing, float? then)
    {
        const int drops = 5;
        var step = (toBearing - fromBearing) / (drops - 1);
        for (var drop = 0; drop < drops; drop++)
        {
            var next = drop < drops - 1 ? fromBearing + step * (drop + 1) : then;
            if (next is not { } bearing) continue;
            Walk(seat, firstDrop + drop * LiquidHellApart, () => RimAt(bearing), WalkSpeed);
        }
    }

    private Vector2 Her => state.Twintania is { } twintania ? Flat(twintania.Position) : Vector2.Zero;

    private void OnceSheSettles(float from, Action then)
    {
        var last = new Vector2(float.NaN);
        var until = from + 4f;
        void Check()
        {
            var here = Her;
            if (clock.Now >= until || Vector2.Distance(here, last) < 0.02f)
            {
                then();
                return;
            }
            last = here;
            world.Events.Add(0.1f, Check);
        }
        clock.Add(from, Check);
    }

    private float OffAtCNow => state.TargetedLiquidHell == PartyRole.OffTank ? OffAtCWest : OffAtC;

    private float TwisterDrop(int set) => set switch
    {
        0 => 10.63f,
        1 => Neurolink1 + 40.94f,
        _ => Neurolink2 + 48.24f,
    } + 1.93f;

    private static IEnumerable<PartyRole> NonTanks => PerRole.All.Where(seat => !seat.IsTank());

    // Each seat on its spot, facing her.
    private void PlaceAll(Vector2?[] spots)
    {
        var facing = state.Twintania?.Position ?? Geometry.TwintaniaBeforeThePull;
        foreach (var seat in PerRole.All)
        {
            if (spots[(int)seat] is not { } at || world.Party.Get(seat) is not { } member) continue;
            member.StopMoving();
            member.SetPosition(new Placement(Lift(at), 0f).Face(facing));
        }
    }

    // At `at` on the phase's clock; one before a later start counts as a move for the seat's start spot.
    private void Walk(PartyRole seat, float at, Func<Vector2> to, float speed)
    {
        moves.Before(at, () => Only(seat, to()));
        clock.Add(at, () => WalkNow(seat, to(), speed));
    }

    private void WalkNow(PartyRole seat, Vector2 to, float speed)
    {
        if (world.Party.Get(seat) is { } member && member.IsAlive()) member.MoveTo(Lift(to), speed);
    }

    private static IAiMove Spots(Func<PartyRole, Vector2?> spot)
        => AiMove.Create(PerRole.All.Select(spot).ToArray()).Assignments(PerRole.All);

    private static IAiMove Only(PartyRole only, Vector2 spot) => Spots(seat => seat == only ? spot : null);

    private static Vector2 At(Vector2 centre, float radius, float bearing)
    {
        var radians = bearing * MathF.PI / 180f;
        return centre + radius * new Vector2(-MathF.Sin(radians), MathF.Cos(radians));
    }

    private static Vector2 RimAt(float bearing) => At(Vector2.Zero, Rim, bearing);

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);
}
