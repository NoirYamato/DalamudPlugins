using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Umad.P1TeleTrouncing;

public sealed class UmadP1TeleTrouncingLpduAi : IScenarioAi<UmadP1TeleTrouncingState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float FloorEdge = 18.8f;
    private const float Clearance = 1.2f;
    private const float Apart = 5.8f;
    private const float StacksApart = 8.5f;

    private static readonly Vector2 HolderSpot = new(6f, 6f);
    private static readonly Vector2 StackSpot = new(4f, 4f);

    private static readonly Dictionary<PartyRole, Vector2> TetherSpots = new()
    {
        [PhysRangedDps] = new(0f, -15f), [MainTank] = new(0f, -9f), [ShieldHealer] = new(15f, 0f), [MeleeDpsB] = new(9f, 0f),
        [RegenHealer] = new(0f, 15f), [MeleeDpsA] = new(0f, 9f), [CasterDps] = new(-15f, 0f), [OffTank] = new(-9f, 0f),
    };

    private static readonly Dictionary<PartyRole, Vector2> CloseSpreads = new()
    {
        [MeleeDpsA] = new(-5.5f, -5.5f), [MeleeDpsB] = new(4.1f, -6.2f), [MainTank] = new(-5.6f, 4.1f), [OffTank] = new(4.3f, 5.4f),
    };

    private static readonly Dictionary<PartyRole, Vector2> FarSpreadsWithDpsConfused = new()
    {
        [PhysRangedDps] = new(16.4f, 7.7f), [CasterDps] = new(5.2f, -17f), [RegenHealer] = new(0f, 18f), [ShieldHealer] = new(18.4f, -2.4f),
    };

    private static readonly Dictionary<PartyRole, Vector2> FarSpreadsWithSupportsConfused = new()
    {
        [PhysRangedDps] = new(4.2f, -16.4f), [CasterDps] = new(-17.4f, 6.8f), [RegenHealer] = new(-13.3f, 12.3f), [ShieldHealer] = new(0.2f, 18f),
    };

    private static readonly Vector2 DpsStack = new(1f, -5.8f);
    private static readonly Vector2 SupportStack = new(-5.6f, 3.8f);

    public void Run(UmadP1TeleTrouncingState state, SimWorld world)
    {
        var ai = new AiManager(world);
        ai.Move(7.5f, () => Everyone(seat => state.SpotsInExpiryOrder(seat).At7s), jitter: 0.4f, arrivalTime: 13.8f);
        ai.Move(14.4f, () => Everyone(seat => state.SpotsInExpiryOrder(seat).At10s), jitter: 0.4f, arrivalTime: 17.2f);
        ai.Move(17.5f, () => Everyone(seat => ConfettiSpot(state, seat)), jitter: 0.3f);
        ai.Move(23.6f, () => Everyone(seat => TetherSpots[seat]), jitter: 0.4f, arrivalTime: 27.5f);
        ai.Move(35.3f, () => Everyone(seat => Spreads(state)[seat] * 0.55f), jitter: 0.3f);
        ai.Move(36.9f, () =>
        {
            var spots = LastSpots(state);
            return Everyone(seat => spots[seat]);
        }, jitter: 0.1f);
        world.Events.Add(40.9f, () => FaceTheGaze(state, world));
    }

    private static IAiMove Everyone(Func<PartyRole, Vector2> spot)
    {
        var coords = new Vector2?[8];
        foreach (var seat in PerRole.All) coords[(int)seat] = spot(seat);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static Vector2 ConfettiSpot(UmadP1TeleTrouncingState state, PartyRole seat)
    {
        var spot = seat == state.ConfettiStackSupport || seat == state.ConfettiStackDps ? HolderSpot : StackSpot;
        return seat.IsDps() ? spot : -spot;
    }

    private static Dictionary<PartyRole, Vector2> Spreads(UmadP1TeleTrouncingState state)
        => (state.DpsGetsConfused ? FarSpreadsWithDpsConfused : FarSpreadsWithSupportsConfused).Concat(CloseSpreads).ToDictionary();

    private static Dictionary<PartyRole, Vector2> LastSpots(UmadP1TeleTrouncingState state)
    {
        var lines = new ThunderRoll(state.ThunderOrientationFlipped, state.ThunderRealOffset, UmadOrb.True);
        var spots = new Dictionary<PartyRole, Vector2>();
        if (state.FireIsStack)
        {
            var dps = Nearest(DpsStack, spot => lines.Clearance(spot) >= Clearance);
            var supports = Nearest(SupportStack, spot => lines.Clearance(spot) >= Clearance && Vector2.Distance(spot, dps) >= StacksApart);
            foreach (var seat in PerRole.All) spots[seat] = seat.IsDps() ? dps : supports;
            return spots;
        }

        bool Free(Vector2 spot) => lines.Clearance(spot) >= Clearance && spots.Values.All(taken => Vector2.Distance(taken, spot) >= Apart);
        var covered = new List<PartyRole>();
        foreach (var (seat, spread) in Spreads(state))
        {
            var spot = Nearest(spread, Free);
            if (CloseSpreads.ContainsKey(seat) && Vector2.Distance(spot, spread) > 2f) covered.Add(seat);
            else spots[seat] = spot;
        }
        foreach (var seat in covered) spots[seat] = Nearest(Vector2.Zero, Free);
        return spots;
    }

    private static Vector2 Nearest(Vector2 from, Func<Vector2, bool> safe)
    {
        for (var r = 0f; r <= 36f; r += 0.5f)
            for (var deg = 0; deg < 360; deg += 10)
            {
                var spot = from + new Vector2(MathF.Sin(deg * MathF.PI / 180f), MathF.Cos(deg * MathF.PI / 180f)) * r;
                if (spot.Length() <= FloorEdge && safe(spot)) return spot;
            }
        return from;
    }

    private static void FaceTheGaze(UmadP1TeleTrouncingState state, SimWorld world)
    {
        var source = state.GazeInverted ? UmadP1TeleTrouncingScenario.GazeSourceInverted : UmadP1TeleTrouncingScenario.GazeSourceNormal;
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive() || !world.Party.IsBotDriven(member)) continue;
            member.Face(state.GazeInverted ? source : 2f * member.Position - source);
        }
    }
}
