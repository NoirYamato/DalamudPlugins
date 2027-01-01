using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;

namespace AnoMech.Scenarios.Fru;

// The LPDU strat's fight-wide pieces: its waymark preset, the spread clock every phase uses, the colour pairs and the
// two light parties. Compass: -Z is north.
public static class FruLpdu
{
    // A-D on the cardinals 10 y out, 1-4 on the intercardinals 7 y along each axis, 1 at NW going clockwise.
    public static WaymarkLayout Waymarks => new("LPDU",
    [
        new(WaymarkSlot.A,     new Vector3(  0f, 0f, -10f)),
        new(WaymarkSlot.B,     new Vector3( 10f, 0f,   0f)),
        new(WaymarkSlot.C,     new Vector3(  0f, 0f,  10f)),
        new(WaymarkSlot.D,     new Vector3(-10f, 0f,   0f)),
        new(WaymarkSlot.One,   new Vector3( -7f, 0f,  -7f)),
        new(WaymarkSlot.Two,   new Vector3(  7f, 0f,  -7f)),
        new(WaymarkSlot.Three, new Vector3(  7f, 0f,   7f)),
        new(WaymarkSlot.Four,  new Vector3( -7f, 0f,   7f)),
    ]);

    public static readonly Vector2 WaymarkA = new(0f, -10f);
    public static readonly Vector2 WaymarkB = new(10f, 0f);
    public static readonly Vector2 WaymarkC = new(0f, 10f);
    public static readonly Vector2 WaymarkD = new(-10f, 0f);
    public static readonly Vector2 WaymarkOne = new(-7f, -7f);
    public static readonly Vector2 WaymarkTwo = new(7f, -7f);
    public static readonly Vector2 WaymarkThree = new(7f, 7f);
    public static readonly Vector2 WaymarkFour = new(-7f, 7f);

    // The spread clock, in eighths clockwise from north: MT N, R2 NE, OT E, M2 SE, H2 S, M1 SW, H1 W, R1 NW.
    public static int Clock(PartyRole seat) => seat switch
    {
        PartyRole.MainTank => 0,
        PartyRole.CasterDps => 1,
        PartyRole.OffTank => 2,
        PartyRole.MeleeDpsB => 3,
        PartyRole.ShieldHealer => 4,
        PartyRole.MeleeDpsA => 5,
        PartyRole.RegenHealer => 6,
        PartyRole.PhysRangedDps => 7,
        _ => throw new ArgumentOutOfRangeException(nameof(seat), seat, "no clock spot"),
    };

    // The seat on an eighth of the clock.
    public static PartyRole AtClock(int eighth) => (((eighth % 8) + 8) % 8) switch
    {
        0 => PartyRole.MainTank,
        1 => PartyRole.CasterDps,
        2 => PartyRole.OffTank,
        3 => PartyRole.MeleeDpsB,
        4 => PartyRole.ShieldHealer,
        5 => PartyRole.MeleeDpsA,
        6 => PartyRole.RegenHealer,
        _ => PartyRole.PhysRangedDps,
    };

    // The unit direction of an eighth of the clock, or of any angle in eighths.
    public static Vector2 Direction(float eighths)
    {
        var angle = eighths * MathF.PI / 4f;
        return new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
    }

    // A compass bearing in radians clockwise from north, as a unit direction.
    public static Vector2 Bearing(float radians) => new(MathF.Sin(radians), -MathF.Cos(radians));

    // The colour pairs: MT+R1 red, H1+M1 purple, OT+R2 yellow, H2+M2 blue.
    public static PartyRole Partner(PartyRole seat) => seat switch
    {
        PartyRole.MainTank => PartyRole.PhysRangedDps,
        PartyRole.PhysRangedDps => PartyRole.MainTank,
        PartyRole.RegenHealer => PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsA => PartyRole.RegenHealer,
        PartyRole.OffTank => PartyRole.CasterDps,
        PartyRole.CasterDps => PartyRole.OffTank,
        PartyRole.ShieldHealer => PartyRole.MeleeDpsB,
        _ => PartyRole.ShieldHealer,
    };

    // Group one is red and purple (MT, R1, H1, M1); group two yellow and blue (OT, R2, H2, M2).
    public static bool InGroupOne(PartyRole seat) => seat is PartyRole.MainTank or PartyRole.PhysRangedDps
        or PartyRole.RegenHealer or PartyRole.MeleeDpsA;

    public static IReadOnlyList<PartyRole> GroupOne { get; } =
        [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];
    public static IReadOnlyList<PartyRole> GroupTwo { get; } =
        [PartyRole.OffTank, PartyRole.ShieldHealer, PartyRole.MeleeDpsB, PartyRole.CasterDps];

    // The role priority for swaps: tanks, then melee, then ranged, then healers.
    public static int SwapPriority(PartyRole seat) => seat switch
    {
        PartyRole.MainTank => 0,
        PartyRole.OffTank => 1,
        PartyRole.MeleeDpsA => 2,
        PartyRole.MeleeDpsB => 3,
        PartyRole.PhysRangedDps => 4,
        PartyRole.CasterDps => 5,
        PartyRole.RegenHealer => 6,
        _ => 7,
    };

    private static readonly JobId[] LimitBreakOrder = [JobId.Warrior, JobId.DarkKnight, JobId.Paladin, JobId.Gunbreaker];

    // Who presses the tanks' limit break 3, by job; the main tank between two of one job.
    public static PartyRole LimitBreakTank(SimParty party)
        => LimitBreakPlace(party, PartyRole.OffTank) < LimitBreakPlace(party, PartyRole.MainTank) ? PartyRole.OffTank : PartyRole.MainTank;

    // The main tank's invulnerability takes Somber Dance, but a paladin's wouldn't be back for P5.
    public static PartyRole SomberDanceTank(SimParty party)
        => JobOf(party, PartyRole.MainTank) == JobId.Paladin ? PartyRole.OffTank : PartyRole.MainTank;

    private static int LimitBreakPlace(SimParty party, PartyRole tank)
        => Array.IndexOf(LimitBreakOrder, JobOf(party, tank)) is >= 0 and var place ? place : LimitBreakOrder.Length;

    private static JobId? JobOf(SimParty party, PartyRole seat) => party.Get(seat) is ISimPartyMember member ? (JobId)member.ClassJob : null;
}
