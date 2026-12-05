using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

// What LPDU asks of each seat where the fight leaves a choice, which the strat and the scripted humans read and the
// scenario never does.
public static class TeaP4PerfectAlexanderPlan
{
    // -- The Final Word part --

    // Who takes which of Optical Sight's two stacks, and the one trade, if any, that puts a marker in each: the
    // seat that trades, and the flexer it trades places with.
    public sealed record StackGroupsOf(IReadOnlyList<PartyRole> North, IReadOnlyList<PartyRole> SouthEast, (PartyRole Seat, PartyRole With)? Trade);

    private static readonly PartyRole[] North = [MainTank, ShieldHealer, MeleeDpsA, CasterDps];
    private static readonly PartyRole[] SouthEast = [OffTank, RegenHealer, MeleeDpsB, PhysRangedDps];

    // With both marked in one group, a marked flexer (M1 north, R1 south-east) trades with the other flexer, and with no
    // flexer marked, the marked seat later in seat order trades with the other group's flexer. UNVERIFIED as LPDU's rule.
    public static StackGroupsOf StackGroups(PartyRole first, PartyRole second)
    {
        var group = North.Contains(first) ? North : SouthEast;
        if (!group.Contains(second)) return new StackGroupsOf(North, SouthEast, null);
        var flexer = group == North ? MeleeDpsA : PhysRangedDps;
        var otherFlexer = group == North ? PhysRangedDps : MeleeDpsA;
        var trades = first == flexer || second == flexer ? flexer : (PartyRole)Math.Max((int)first, (int)second);
        PartyRole Traded(PartyRole seat) => seat == trades ? otherFlexer : seat == otherFlexer ? trades : seat;
        return new StackGroupsOf(North.Select(Traded).ToList(), SouthEast.Select(Traded).ToList(), (trades, otherFlexer));
    }

    // -- The busters --

    // Each set of busters' duties, times on the fight's clock: who holds him and where, who shares the hits and when it
    // goes in and steps back, who presses an invulnerability, who Provokes after Ordained Punishment, and a holder that
    // steps out to its spot and back. A seat that steps back goes to BackTo, the off tank's uptime spot.
    public static TeaP4BusterDuty BusterDuty(int set) => set switch
    {
        1 => new TeaP4BusterDuty(MainTank, new Vector2(-0.2f, -10.3f),
            Shares: OffTank, SharerSpot: new Vector2(1.8f, -10.3f), SharerGoesAt: 111.77f, SharerStepsBackAt: 120.04f,
            Invulnerable: null, InvulnerableAt: null, Provokes: OffTank, ProvokesAt: 121.14f, BackTo: OffTanksUptimeSpot),
        2 => new TeaP4BusterDuty(OffTank, new Vector2(9.7f, -1.2f),
            Shares: null, SharerSpot: null, SharerGoesAt: null, SharerStepsBackAt: null,
            Invulnerable: OffTank, InvulnerableAt: 212.0f, Provokes: MainTank, ProvokesAt: 218.5f,
            HolderStepsOutAt: 209.1f, HolderStepsBackAt: 221.5f, BackTo: OffTanksUptimeSpot),
        3 => new TeaP4BusterDuty(MainTank, new Vector2(-0.2f, -10.3f),
            Shares: null, SharerSpot: null, SharerGoesAt: null, SharerStepsBackAt: null,
            Invulnerable: MainTank, InvulnerableAt: 258.0f, Provokes: OffTank, ProvokesAt: 264.3f),
        _ => throw new ArgumentOutOfRangeException(nameof(set), set, "three sets of busters"),
    };

    private static readonly Vector2 OffTanksUptimeSpot = new(8.2f, -1.2f);
}

public sealed record TeaP4BusterDuty(
    PartyRole Holds, Vector2 HolderSpot,
    PartyRole? Shares, Vector2? SharerSpot, float? SharerGoesAt, float? SharerStepsBackAt,
    PartyRole? Invulnerable, float? InvulnerableAt,
    PartyRole Provokes, float ProvokesAt,
    float? HolderStepsOutAt = null, float? HolderStepsBackAt = null, Vector2? BackTo = null);
