using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P2Forsaken;
using AnoMech.Scenarios.Umad.P2Forsaken.Ai;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadBots;
using static AnoMech.Scenarios.Umad.UmadP2Constants;
using Fight = AnoMech.Scenarios.Umad.P2ForsakenKefka.UmadP2ForsakenKefkaScenario;

namespace AnoMech.Scenarios.Umad.P2ForsakenKefka;

public class UmadP2ForsakenKefkaLpduAi : IScenarioAi<UmadP2ForsakenKefkaState>
{
    public virtual string Name => "[LPDU] Light PF";
    public string? Group => "EU";
    public virtual IScenarioAi<UmadP2ForsakenState> Forsaken => new UmadP2ForsakenLpduBuddiesAi();

    private const float ReadsIn = 0.6f;
    private const float FirstEmbraceDone = 12.4f;
    private const float ForsakenFrom = 18.9f;
    private const float ForsakenDone = 124.8f;
    private const float ClosesInFrom = 142.5f;
    private const float WingsDone = 152.2f;
    private const float FirstBurstDone = 157.95f;
    private const float BustersDone = 162.5f;
    private const float SecondEmbraceDone = 169.6f;
    private const float GathersFrom = 172f;
    private const float ThrownFrom = 178.6f;
    private const float PartyAt = 13.6f;
    private const float FarAt = 18.9f;
    private const float Enough = 0.7f;

    private static readonly Vector2 Holds = new(0f, -5.6f);
    private static readonly Vector2 Shares = new(0.4f, -4.6f);
    private static readonly Vector2 Beside = new(-3.6f, -1.4f);

    private static readonly Dictionary<PartyRole, Vector2> Rests = new()
    {
        [RegenHealer] = new(-3.8f, 4.8f), [ShieldHealer] = new(-2f, 6f), [MeleeDpsA] = new(1.6f, 4.8f), [MeleeDpsB] = new(3f, 3.8f),
        [PhysRangedDps] = new(0.2f, 6.6f), [CasterDps] = new(3.2f, 6f),
    };

    private UmadP2ForsakenKefkaState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private Vector2 partyTrine;
    private Vector2 farSpot;
    private Vector2 nearSpot;

    public void Run(UmadP2ForsakenKefkaState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        partyTrine = Outward(state.Trines[0].Min()) * PartyAt;
        farSpot = Outward(state.Trines[0].Max()) * FarAt;
        nearSpot = NearSpot();
        world.Events.Add(0f, () => Place(world, seat => Want(seat, clock.StartsAt)));
    }

    public void Tick(UmadP2ForsakenKefkaState s, SimWorld w, float delta)
    {
        if (clock.Now is >= ForsakenFrom and < ForsakenDone or >= ThrownFrom) return;
        Drive(world, (seat, _) => Want(seat, clock.Now));
    }

    public Vector2 Want(PartyRole seat, float now) => now switch
    {
        < FirstEmbraceDone => Rest(seat, Shares),
        < ForsakenDone => Rest(seat, Beside),
        < ClosesInFrom => Rest(seat, Beside),
        < Fight.WingsAt + ReadsIn => Rest(seat, Beside) * 0.7f,
        < WingsDone => Shoulder(seat) * 2f + SafeSide() * 2.6f,
        < FirstBurstDone => Shoulder(seat) * 2.4f,
        < BustersDone => seat == state.CloseTank ? nearSpot : seat == state.FarTank ? farSpot : partyTrine + Shoulder(seat) * 1.5f,
        < SecondEmbraceDone => Rest(seat, Shares),
        < GathersFrom => Rest(seat, Beside) * 0.7f,
        _ => Shoulder(seat) * 3f,
    };

    private static Vector2 Rest(PartyRole seat, Vector2 offTank) => seat switch
    {
        MainTank => Holds,
        OffTank => offTank,
        _ => Rests[seat],
    };

    private static Vector2 Outward(int slot) => Vector2.Normalize(UmadP2TrineLattice.Centre(slot));

    private Vector2 SafeSide()
    {
        var left = (state.Kefka?.Rotation ?? MathF.PI) + MathF.PI / 2f;
        return new Vector2(MathF.Sin(left), MathF.Cos(left)) * (state.Wing == UmadP2Wing.Left ? -1f : 1f);
    }

    private Vector2 NearSpot()
    {
        var bursting = state.Trines.Skip(1).SelectMany(set => set).ToList();
        var spots =
            from r in Enumerable.Range(0, 16).Select(i => 6.4f + 0.2f * i)
            from deg in Enumerable.Range(0, 36).Select(i => i * 10f)
            let at = new Vector2(MathF.Sin(deg * MathF.PI / 180f), MathF.Cos(deg * MathF.PI / 180f)) * r
            let room = MathF.Min(UmadP2TrineLattice.Clearance(bursting, state.MiddlePointsEast, at),
                MathF.Min(Vector2.Distance(at, partyTrine), Vector2.Distance(at, farSpot)) - P2Geometry.WingsBusterRadius)
            orderby MathF.Min(room, Enough) descending, r
            select at;
        return spots.First();
    }
}
