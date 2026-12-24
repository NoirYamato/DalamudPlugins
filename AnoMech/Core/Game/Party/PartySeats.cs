using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Core.Game.Party;

// The seats a duty's party fills. A light party's roster is still indexed by PartyRole and leaves the second seat of
// each role empty.
public sealed class PartySeats
{
    public static readonly PartySeats Full = new(Enum.GetValues<PartyRole>());

    public static readonly PartySeats Light =
        new([PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps]);

    private PartySeats(IReadOnlyList<PartyRole> roles) => Roles = roles;

    // In PartyRole order.
    public IReadOnlyList<PartyRole> Roles { get; }

    public int Count => Roles.Count;

    public bool Contains(PartyRole role) => Roles.Contains(role);

    // The seat a player of `role` takes here: their own, else the one its pair fills.
    public PartyRole Fold(PartyRole role) => Contains(role) ? role : (PartyRole)((int)role & ~1);
}
