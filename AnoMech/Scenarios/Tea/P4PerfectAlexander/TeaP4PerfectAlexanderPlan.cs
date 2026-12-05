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

    // -- Beta --

    // Before the march: the light beacon on the dot, its three across the arena, the dark beacon on waymark 2 and its three
    // round it.
    private static readonly Dictionary<TeaP4BetaRole, Vector2> BeforeTheMarch = new()
    {
        [TeaP4BetaRole.LightBeacon] = new(-6.90f, -15.80f),
        [TeaP4BetaRole.LightLong] = new(11.63f, -2.40f),
        [TeaP4BetaRole.LightShort] = new(11.42f, -2.26f),
        [TeaP4BetaRole.LightSharedSentence] = new(11.28f, -3.03f),
        [TeaP4BetaRole.DarkBeacon] = new(13.80f, -0.10f),
        [TeaP4BetaRole.DarkLong] = new(11.28f, 2.75f),
        [TeaP4BetaRole.DarkShort] = new(11.25f, -2.35f),
        [TeaP4BetaRole.DarkNothing] = new(10.47f, 0.57f),
    };

    // The spreads, the light short's on the middle.
    private static readonly Dictionary<TeaP4BetaRole, Vector2> Spreads = new()
    {
        [TeaP4BetaRole.DarkLong] = new(0.28f, 17.48f),
        [TeaP4BetaRole.DarkBeacon] = new(16.42f, 0.35f),
        [TeaP4BetaRole.DarkNothing] = new(-15.50f, -0.14f),
        [TeaP4BetaRole.LightShort] = new(0.00f, -0.21f),
        [TeaP4BetaRole.LightSharedSentence] = new(0.99f, -14.02f),
        [TeaP4BetaRole.LightBeacon] = new(-7.61f, -11.42f),
        [TeaP4BetaRole.LightLong] = new(10.22f, -8.88f),
        [TeaP4BetaRole.DarkShort] = new(1.90f, -7.33f),
    };

    private static readonly Vector2 LightStack = new(-2.9f, -14.9f), DarkStack = new(0.2f, 0.1f);

    // Where the three the J Jumps take bait them, on the walls: west, south and east.
    public static readonly IReadOnlyDictionary<TeaP4BetaRole, Vector2> BetaBaits = new Dictionary<TeaP4BetaRole, Vector2>
    {
        [TeaP4BetaRole.DarkNothing] = new(-17.34f, -0.21f),
        [TeaP4BetaRole.DarkLong] = new(0.21f, 17.20f),
        [TeaP4BetaRole.DarkBeacon] = new(17.05f, -0.07f),
    };

    public static Vector2 BetaSpotOf(TeaP4BetaRole role) => BeforeTheMarch[role];

    // A role's spread, or its colour's stack, before any trade for the middle.
    public static Vector2 BetaSpotOf(TeaP4BetaRole role, TeaP4OpticalSightKind kind)
        => kind == TeaP4OpticalSightKind.Spread ? Spreads[role] : IsLight(role) ? LightStack : DarkStack;

    // A seat's spread or stack spot, the seat on the middle trading with the light short.
    public static Vector2 BetaSpotOf(PartyRole seat, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, TeaP4OpticalSightKind kind)
    {
        if (kind == TeaP4OpticalSightKind.Stack) return BetaSpotOf(roles[seat], kind);
        var middle = SpreadMiddle(roles);
        var role = seat == middle ? TeaP4BetaRole.LightShort : roles[seat] == TeaP4BetaRole.LightShort ? roles[middle] : roles[seat];
        return Spreads[role];
    }

    // The seat on the middle in a spread: a healer that baited no J Jump, the shield healer before the regen healer, or
    // with both baiting the light short.
    public static PartyRole SpreadMiddle(IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles)
    {
        foreach (var healer in new[] { ShieldHealer, RegenHealer })
            if (!BetaBaits.ContainsKey(roles[healer])) return healer;
        return roles.Single(pair => pair.Value == TeaP4BetaRole.LightShort).Key;
    }

    // The side a jumper's Radiant Sacrament goes off on: whoever stands farthest from a north-east clone is in the west,
    // from a north-west one in the east, and from the middle one in the south.
    public static TeaP4RadiantSide RadiantSide(float jumper, float northClone)
    {
        if (jumper == northClone || !TeaP4PerfectAlexanderState.Jumpers(northClone).Contains(jumper))
            throw new ArgumentOutOfRangeException(nameof(jumper), jumper, "not one of the three clones that leap");
        return jumper switch
        {
            67.5f => TeaP4RadiantSide.West,
            292.5f => TeaP4RadiantSide.East,
            _ => TeaP4RadiantSide.South,
        };
    }

    private static bool IsLight(TeaP4BetaRole role)
        => role is TeaP4BetaRole.LightBeacon or TeaP4BetaRole.LightLong or TeaP4BetaRole.LightShort or TeaP4BetaRole.LightSharedSentence;
}

public sealed record TeaP4BusterDuty(
    PartyRole Holds, Vector2 HolderSpot,
    PartyRole? Shares, Vector2? SharerSpot, float? SharerGoesAt, float? SharerStepsBackAt,
    PartyRole? Invulnerable, float? InvulnerableAt,
    PartyRole Provokes, float ProvokesAt,
    float? HolderStepsOutAt = null, float? HolderStepsBackAt = null, Vector2? BackTo = null);
