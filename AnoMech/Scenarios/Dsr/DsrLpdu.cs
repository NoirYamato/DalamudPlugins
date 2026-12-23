using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr;

// The LPDU strat's fight-wide pieces: its two waymark sets and its groups. Compass: -Z is north.
public static class DsrLpdu
{
    // P2 on: letters from north round to south-east, numbers from south round to north-west, by the rim.
    public static WaymarkLayout Waymarks => new("LPDU",
    [
        new(WaymarkSlot.A,     new Vector3(  0.0f, 0f, -19.1f)),
        new(WaymarkSlot.B,     new Vector3( 13.5f, 0f, -13.6f)),
        new(WaymarkSlot.C,     new Vector3( 19.0f, 0f,  -0.2f)),
        new(WaymarkSlot.D,     new Vector3( 13.8f, 0f,  13.7f)),
        new(WaymarkSlot.One,   new Vector3( -0.1f, 0f,  19.5f)),
        new(WaymarkSlot.Two,   new Vector3(-13.6f, 0f,  13.4f)),
        new(WaymarkSlot.Three, new Vector3(-19.0f, 0f,   0.0f)),
        new(WaymarkSlot.Four,  new Vector3(-13.5f, 0f, -13.2f)),
    ]);

    // P1's and the rewind's, in the Vault: two by each corner.
    public static WaymarkLayout WaymarksP1 => new("LPDU P1",
    [
        new(WaymarkSlot.A,     new Vector3(-8.5f, 0f, -5.0f)),
        new(WaymarkSlot.B,     new Vector3(-5.0f, 0f, -8.5f)),
        new(WaymarkSlot.C,     new Vector3( 8.5f, 0f, -5.0f)),
        new(WaymarkSlot.D,     new Vector3( 5.0f, 0f, -8.5f)),
        new(WaymarkSlot.One,   new Vector3( 8.5f, 0f,  5.0f)),
        new(WaymarkSlot.Two,   new Vector3( 5.0f, 0f,  8.5f)),
        new(WaymarkSlot.Three, new Vector3(-8.5f, 0f,  5.0f)),
        new(WaymarkSlot.Four,  new Vector3(-5.0f, 0f,  8.5f)),
    ]);

    public static IReadOnlyList<PartyRole> GroupOne { get; } =
        [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];
    public static IReadOnlyList<PartyRole> GroupTwo { get; } =
        [PartyRole.OffTank, PartyRole.ShieldHealer, PartyRole.MeleeDpsB, PartyRole.CasterDps];

    public static bool InGroupOne(PartyRole seat) => seat is PartyRole.MainTank or PartyRole.RegenHealer
        or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

    // The same role in the other group: MT and OT, H1 and H2, M1 and M2, R1 and R2.
    public static PartyRole RolePartner(PartyRole seat) => seat switch
    {
        PartyRole.MainTank => PartyRole.OffTank,
        PartyRole.OffTank => PartyRole.MainTank,
        PartyRole.RegenHealer => PartyRole.ShieldHealer,
        PartyRole.ShieldHealer => PartyRole.RegenHealer,
        PartyRole.MeleeDpsA => PartyRole.MeleeDpsB,
        PartyRole.MeleeDpsB => PartyRole.MeleeDpsA,
        PartyRole.PhysRangedDps => PartyRole.CasterDps,
        _ => PartyRole.PhysRangedDps,
    };
}
