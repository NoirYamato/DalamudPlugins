using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ucob;

// The Quickmarch spots every UCoB strat places players by: four on the left of the line the strat calls north, L1 to L4,
// and four on the right, R1 to R4, mirrored.
public enum UcobSpot
{
    L1,
    L2,
    L3,
    L4,
    R1,
    R2,
    R3,
    R4,
}

public static class UcobSeats
{
    // Tanks on 1, healers on 2, melee on 3 and ranged on 4, the main tank's light party on the left; the physical ranged
    // on L4 baits Liquid Hell.
    private static readonly IReadOnlyDictionary<PartyRole, UcobSpot> Default = new Dictionary<PartyRole, UcobSpot>
    {
        [PartyRole.MainTank] = UcobSpot.L1,
        [PartyRole.OffTank] = UcobSpot.R1,
        [PartyRole.RegenHealer] = UcobSpot.L2,
        [PartyRole.ShieldHealer] = UcobSpot.R2,
        [PartyRole.MeleeDpsA] = UcobSpot.L3,
        [PartyRole.MeleeDpsB] = UcobSpot.R3,
        [PartyRole.PhysRangedDps] = UcobSpot.L4,
        [PartyRole.CasterDps] = UcobSpot.R4,
    };

    public static UcobSpot SpotOf(PartyRole seat) => Default[seat];

    public static bool IsLeft(this UcobSpot spot) => spot <= UcobSpot.L4;

    // 1 to 4, counted out from the line.
    public static int Number(this UcobSpot spot) => (int)spot % 4 + 1;
}
