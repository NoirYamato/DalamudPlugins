using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2KingThordanState;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

public sealed partial class DsrP2KingThordanLpduAi
{
    private const float WalkedIn = 5.5f;
    private const float LeapsOut = 20f;
    private const float UnderHimOut = 20f;
    private const float TowersOut = 11.8f;
    private const float TankEndTurn = 17f;
    private const float TankEndOut = 20.2f;
    private const float UncrossedTurn = 16f;
    private const float UncrossedOut = 20.4f;
    private const float WaitsShortOfTheHolder = 4.5f;

    private static readonly IReadOnlyList<PartyRole> LeapOrder =
        [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly IReadOnlyList<float> LeapTurns = [97f, -97f, 180f];
    private static readonly IReadOnlyList<float> SharedTowers = [0f, 45f, -45f];

    private Dictionary<PartyRole, float> leapsAt = [];
    private Dictionary<PartyRole, float> sharesAt = [];

    private void ForgetStrength()
    {
        leapsAt = [];
        sharesAt = [];
        humanStood = null;
    }

    private float OwnEnd(PartyRole role) => DsrLpdu.InGroupOne(role) ? state.SafeEnd + 180f : state.SafeEnd;

    private void FirstHalfOfStrength()
    {
        clock.Add(34.75f, () => Everyone(role => OnTheLine(role), 0.12f));
        clock.Add(42.68f, () => Everyone(role => GoesInAt(role) < 43f ? Polar(OwnEnd(role), WalkedIn) : WaitsForItsRing(role), 0.1f));
        clock.Add(44.36f, () => Everyone(role => GoesInAt(role) < 45f ? Polar(OwnEnd(role), WalkedIn) : null, 0.1f));
        clock.Add(46.23f, () => Everyone(role => Polar(OwnEnd(role), WalkedIn), 0.1f));
        clock.Add(47.72f, () => Everyone(role => AsideFromTheCones(role, role is PartyRole.PhysRangedDps or PartyRole.CasterDps ? -1 : 1), 0.1f));
    }

    private Vector2 OnTheLine(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => Polar(OwnEnd(role), 20.2f),
        PartyRole.RegenHealer or PartyRole.ShieldHealer => Polar(OwnEnd(role), 13.7f),
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => Polar(OwnEnd(role) + 18f, 19.7f),
        _ => Polar(OwnEnd(role) - 18f, 20f),
    };

    private int GuerriqueFrom(PartyRole role) => (int)MathF.Round(MathF.Abs(Turn(OwnEnd(role), state.GuerriqueAt)));

    private float GoesInAt(PartyRole role) => GuerriqueFrom(role) switch
    {
        <= 45 => IsAHealer(role) ? 42.65f : 44.35f,
        <= 90 => 44.35f,
        _ => 46.22f,
    };

    private Vector2 WaitsForItsRing(PartyRole role) => GuerriqueFrom(role) switch
    {
        0 => OnTheLine(role),
        <= 45 => Polar(OwnEnd(role), 17.5f),
        <= 90 => Polar(OwnEnd(role), 13.5f),
        <= 135 => Polar(OwnEnd(role), 12.8f),
        _ => Polar(OwnEnd(role), 11.6f),
    };

    private void SecondHalfOfStrength()
    {
        clock.Add(50.30f, () => Everyone(role => IsATank(role) ? WaitsForItsTether(role) : state.Leapt.Contains(role) ? null : FromHim(0f, UnderHimOut), 0.12f));
        Look(50.30f, 57.90f, 0.3f, TakeTheLeaps);
        Look(53.80f, 58.60f, 0.2f, () =>
        {
            TakeATether(PartyRole.MainTank);
            TakeATether(PartyRole.OffTank);
        });
        Look(59.15f, 61.70f, 0.2f, TakeTheTowers);
    }

    private Vector2 FromHim(float turn, float radius) => Polar(state.LandsAt + turn, radius);

    private Vector2 AsTheTowersLand(PartyRole role)
    {
        if (IsATank(role)) return FromHim(role == PartyRole.MainTank ? TankEndTurn : -TankEndTurn, TankEndOut);
        var marked = LeapOrder.Where(state.Leapt.Contains).ToList();
        var spared = LeapOrder.Where(one => !state.Leapt.Contains(one)).ToList();
        return state.Leapt.Contains(role)
            ? FromHim(TowerOf(LeapTurns[marked.IndexOf(role)]), TowersOut)
            : FromHim(SharedTowers[spared.IndexOf(role)], TowersOut);
    }

    private static float TowerOf(float leap) => leap is 180f ? 180f : MathF.Sign(leap) * 90f;

    private void TakeTheLeaps()
    {
        var marked = LeapOrder.Where(role => state.Leapt.Contains(role) && Living(role) is not null).ToList();
        if (marked.Count == 0) return;
        if (leapsAt.Count == 0)
            leapsAt = Cheapest(marked, LeapTurns, (role, turn) => Vector2.DistanceSquared(At(Living(role)), FromHim(turn, LeapsOut)));
        if (Human is { } human && marked.Contains(human) && LeapHeadedFor(At(Living(human))) is { } own) Swap(leapsAt, human, own);
        Everyone(role => leapsAt.TryGetValue(role, out var turn) ? FromHim(turn, LeapsOut) : null, 0.12f);
    }

    private float? LeapHeadedFor(Vector2 stands)
    {
        var way = humanStood is { } stood ? stands - stood : Vector2.Zero;
        humanStood = stands;
        var nearest = LeapTurns.OrderBy(turn => Vector2.Distance(stands, FromHim(turn, LeapsOut))).First();
        if (Vector2.Distance(stands, FromHim(nearest, LeapsOut)) < 9f) return nearest;
        if (way.Length() < 0.9f) return null;
        var ahead = LeapTurns.OrderByDescending(turn => Along(way, FromHim(turn, LeapsOut) - stands)).First();
        return Along(way, FromHim(ahead, LeapsOut) - stands) > 0.96f ? ahead : null;
    }

    private static float Along(Vector2 way, Vector2 to) => Vector2.Dot(Vector2.Normalize(way), Vector2.Normalize(to));

    private float SideOf(SimTether tether) => MathF.Sign(Turn(state.LandsAt, Bearing(At(tether.A))));

    private IEnumerable<SimTether> Tethers()
        => new[] { state.AdelphelsTether, state.JanlenouxsTether }.OfType<SimTether>().Where(tether => tether.IsActive);

    private Vector2 WaitsForItsTether(PartyRole role)
    {
        var paladin = FromHim(role == PartyRole.MainTank ? -120f : 120f, P2Geometry.PaladinsOut);
        var holder = FromHim(0f, UnderHimOut);
        return holder + Vector2.Normalize(paladin - holder) * WaitsShortOfTheHolder;
    }

    private void TakeATether(PartyRole role)
    {
        if (!IsABot(role) || Living(role) is not { } tank) return;
        var other = Living(DsrLpdu.RolePartner(role));
        if (Tethers().FirstOrDefault(tether => tether.B == tank) is { } mine)
        {
            SendTo(role, TankEnd(mine, other), 0.08f);
            return;
        }
        var side = role == PartyRole.MainTank ? -1f : 1f;
        var free = Tethers().Where(tether => other is null || tether.B != other).OrderBy(tether => SideOf(tether) == side ? 0 : 1).FirstOrDefault();
        if (free is null || tank.IsIntercepting) return;
        sentTo.Remove(role);
        tank.Intercept(free);
    }

    private Vector2 TankEnd(SimTether mine, SimCharacter? other)
    {
        var across = -SideOf(mine);
        var theirs = Tethers().FirstOrDefault(tether => tether != mine && tether.B == other);
        if (other is null || theirs is null || IsBotDriven(other)) return FromHim(across * TankEndTurn, TankEndOut);
        var stands = Turn(state.LandsAt, Bearing(At(other)));
        var takesMyEnd = At(other).Length() > 17f && MathF.Abs(stands) is > 6f and < 40f && MathF.Sign(stands) == (int)across;
        return takesMyEnd ? FromHim(-across * UncrossedTurn, UncrossedOut) : FromHim(across * TankEndTurn, TankEndOut);
    }

    private bool IsBotDriven(SimCharacter member) => world.Party.IsBotDriven(member);

    private void TakeTheTowers()
    {
        var spared = LeapOrder.Where(role => !state.Leapt.Contains(role) && Living(role) is not null).ToList();
        if (sharesAt.Count == 0)
            sharesAt = Cheapest(spared, SharedTowers, (role, turn) => Vector2.DistanceSquared(At(Living(role)), FromHim(turn, TowersOut)));
        if (Human is { } human && sharesAt.ContainsKey(human))
        {
            var leans = Turn(state.LandsAt, Bearing(At(Living(human))));
            var past = clock.Now < 59.6f ? 4.5f : 12f;
            if (At(Living(human)).Length() > 8f) Swap(sharesAt, human, leans > past ? 45f : leans < -past ? -45f : 0f);
        }
        Everyone(role => IsATank(role) ? null
            : leapsAt.TryGetValue(role, out var leap) ? FromHim(TowerOf(leap), TowersOut)
            : sharesAt.TryGetValue(role, out var turn) ? FromHim(turn, TowersOut) : null, 0.12f);
    }
}
