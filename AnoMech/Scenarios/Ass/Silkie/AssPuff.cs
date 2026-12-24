using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ass.Silkie;

// A puff on the floor as it is now. Suds, a soap and the ewers' water change its colour, and the player it is tethered to
// where it stands.
public sealed class AssPuff(Placement stands, AssSuds colour, PartyRole? tetheredTo)
{
    public Placement Stands { get; internal set; } = stands;

    // Null once the water, or its own duster, has taken it.
    public AssSuds? Colour { get; internal set; } = colour;

    public PartyRole? TetheredTo => tetheredTo;

    internal SimEnemy? Enemy { get; set; }
}
