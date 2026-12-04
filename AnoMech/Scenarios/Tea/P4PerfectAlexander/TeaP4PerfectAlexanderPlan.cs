using System;
using System.Collections.Generic;
using System.Linq;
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
}
