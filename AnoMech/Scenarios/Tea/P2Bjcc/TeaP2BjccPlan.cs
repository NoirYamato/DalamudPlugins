using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

// What LPDU's split strat asks of each seat where the fight leaves a choice: its bearing on the clock and at the edge
// for the chakrams, its pass partner, its Enumeration stack, whom it passes with in the third pass and its part in the
// Gavel line-up. Where each seat stands and when it moves are the strat's own (TeaP2BjccLpduAi).
public static class TeaP2BjccPlan
{
    public static IReadOnlyList<PartyRole> DamageDealers => TeaP2BjccState.DamageDealers;

    // Each damage dealer's partner for the first pass, the support counter-clockwise of it on the clock, and back.
    public static PartyRole PassPartner(PartyRole seat) => seat switch
    {
        MeleeDpsA => MainTank,
        MeleeDpsB => RegenHealer,
        PhysRangedDps => OffTank,
        CasterDps => ShieldHealer,
        MainTank => MeleeDpsA,
        RegenHealer => MeleeDpsB,
        OffTank => PhysRangedDps,
        _ => CasterDps,
    };

    // Each seat's bearing on the clock, 3.9 y out.
    public static float ClockBearing(PartyRole seat) => seat switch
    {
        MainTank => 0f,
        MeleeDpsA => 45f,
        ShieldHealer => 90f,
        CasterDps => 135f,
        OffTank => 180f,
        PhysRangedDps => 225f,
        RegenHealer => 270f,
        _ => 315f,
    };

    // Each seat's bearing at the edge for the chakrams, 17.5 y out: on its own clock bearing, but 50 degrees or more off
    // the chakrams' axis and 12 or more from its neighbour, in clock order, with the melee either side of the main tank.
    // With the chakrams north and south, the main tank 50, M1 62 and M2 74 as the strat gives them.
    public static float WallBearing(PartyRole seat, TeaP2ChakramAxis axis)
    {
        float[] bearings = axis switch
        {
            TeaP2ChakramAxis.NorthSouth => [50f, 62f, 74f, 90f, 130f, 230f, 243f, 270f],
            TeaP2ChakramAxis.NortheastSouthwest => [343f, 355f, 331f, 95f, 135f, 175f, 275f, 287f],
            TeaP2ChakramAxis.EastWest => [0f, 12f, 348f, 140f, 152f, 180f, 220f, 320f],
            _ => [17f, 29f, 5f, 85f, 185f, 197f, 225f, 265f],
        };
        return bearings[Array.IndexOf(WallOrder, seat)];
    }

    private static readonly PartyRole[] WallOrder = [MainTank, MeleeDpsA, MeleeDpsB, ShieldHealer, CasterDps, OffTank, PhysRangedDps, RegenHealer];

    // The Enumeration stacks: left, H1's, about 5 y north-west of the middle, and right, H2's, about 4 y north of waymark
    // 1. H1, M2 and M1 take the left one and H2, R2 and R1 the right, but for M1 and R1, who trade stacks when both
    // markers fall on one stack's damage dealers. The tanks take neither.
    public enum Stack { Left, Right }

    public static Stack? TrioOf(PartyRole seat, IReadOnlyList<PartyRole> marked)
    {
        var trade = marked.All(each => each is MeleeDpsA or MeleeDpsB) || marked.All(each => each is PhysRangedDps or CasterDps);
        return seat switch
        {
            RegenHealer or MeleeDpsB => Stack.Left,
            ShieldHealer or CasterDps => Stack.Right,
            MeleeDpsA => trade ? Stack.Right : Stack.Left,
            PhysRangedDps => trade ? Stack.Left : Stack.Right,
            _ => null,
        };
    }

    // -- The Verdict part --
    // Once the shield is down each damage dealer walks onto a support by its Final Judgment, and for Gavel whoever carries
    // a colour stands on its place in the line-up, the other of its colour joining it from the north or the south.

    // Whom `seat` passes with in the third pass, read off the live table and the judgments, among the seats `lives` names
    // (every seat, by default): a damage dealer walks onto a support as WhomItWalksOnto has it, and a support is walked onto
    // by the damage dealer that walks onto it. None with nobody to pass with.
    public static PartyRole? ThirdPassPartner(PartyRole seat, IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> judgments,
        Func<PartyRole, TeaP2NisiColour?> holds, Func<PartyRole, bool>? lives = null)
    {
        lives ??= _ => true;
        if (!lives(seat)) return null;
        return DamageDealers.Contains(seat)
            ? WhomItWalksOnto(seat, judgments, holds, lives)
            : DamageDealers.Where(dealer => lives(dealer) && WhomItWalksOnto(dealer, judgments, holds, lives) == seat).Select(dealer => (PartyRole?)dealer).FirstOrDefault();
    }

    // The support `dealer` walks onto in the third pass, of those `mayTake` lets it take: holding no colour, the one that
    // holds its own Final Judgment's colour; holding a colour, the one judged that colour while it holds none.
    public static PartyRole? WhomItWalksOnto(PartyRole dealer, IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> judgments,
        Func<PartyRole, TeaP2NisiColour?> holds, Func<PartyRole, bool> mayTake)
    {
        if (holds(dealer) is { } held)
            return Supports.Where(support => mayTake(support) && JudgedOf(judgments, support) == held && holds(support) is null)
                           .Select(support => (PartyRole?)support).FirstOrDefault();
        var own = JudgedOf(judgments, dealer);
        return Supports.Where(support => mayTake(support) && holds(support) == own).Select(support => (PartyRole?)support).FirstOrDefault();
    }

    // In the Gavel line-up the group the first Nisi did not land on carries its colours, as the third pass leaves them, and
    // each of the other group joins the carrier of its own colour, from the side of the line it waits on after the third
    // stacks: from the south the main tank (which brings Brute Justice beside the line-up from the south-east), the
    // lightning's healer and the second water's carrier (marker 4); from the north everyone else, the off tank coming from
    // behind the ice block.
    public static TeaP2BjccLineUp LineUpRole(PartyRole seat, TeaP2BjccState state, TeaP2BjccThirdStacks stacks)
    {
        var colour = JudgedOf(state.Verdict, seat);
        var carriers = state.NisiStartOn == TeaP2NisiStartsOn.Supports ? DamageDealers : Supports;
        if (carriers.Contains(seat)) return new TeaP2BjccLineUp(colour, null, FromTheNorth: false);
        var carrier = carriers.Where(other => JudgedOf(state.Verdict, other) == colour).Select(other => (PartyRole?)other).FirstOrDefault();
        var fromTheSouth = seat == MainTank || seat == stacks.Lightning || seat == stacks.SecondWater;
        return new TeaP2BjccLineUp(colour, carrier, FromTheNorth: !fromTheSouth);
    }

    private static IReadOnlyList<PartyRole> Supports => TeaP2BjccState.Supports;

    private static TeaP2NisiColour JudgedOf(IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> judgments, PartyRole seat)
        => judgments.First(judged => judged.Seat == seat).Colour;
}

// Who carries what into the third stacks, once the second water and lightning have moved on: the lightning's next
// carrier, the second water's last carrier, under its Resistance Down, and the third water's carrier.
public sealed record TeaP2BjccThirdStacks(PartyRole? Lightning, PartyRole? SecondWater, PartyRole? ThirdWater);

// A seat's part in the Gavel line-up: its colour, the carrier it joins (none for a carrier), and the side of the line it
// joins from.
public sealed record TeaP2BjccLineUp(TeaP2NisiColour Colour, PartyRole? JoinsCarrier, bool FromTheNorth);
