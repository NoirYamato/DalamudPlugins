using System;
using System.Collections.Generic;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Map;

// Per-frame arena fence. Walks every active party member each tick (player
// included, since SimParty exposes the player slot through ActiveMembers) and
// kills anyone outside the shape.
//
// One per world: SimWorld.EnforceArenaBoundary replaces any previous boundary.
internal sealed class SimArenaBoundary : ISimObject
{
    private readonly SimParty party;
    private readonly IArenaShape shape;
    private readonly Func<SimCharacter, string> cause;
    // Whom god mode keeps up past the edge is reported once each time they leave, not on every frame out there.
    private readonly HashSet<SimCharacter> outside = [];
    private bool lifted;

    public bool IsAlive => true;
    public bool IsActive => true;

    internal SimArenaBoundary(SimParty party, IArenaShape shape, Func<SimCharacter, string> cause)
    {
        this.party = party;
        this.shape = shape;
        this.cause = cause;
    }

    internal IArenaShape Shape => shape;

    internal void Lift() => lifted = true;

    public void Tick(float deltaSeconds)
    {
        if (lifted) return;
        // Member positions are scenario-local; the shape is centered on local zero.
        foreach (var member in party.ActiveMembers())
        {
            if (!shape.IsOutside(member.Position))
            {
                outside.Remove(member);
                continue;
            }
            if (!outside.Add(member) && Plugin.Game.GodMode) continue;
            member.Die(SimCharacterDeathExtensions.Environment, cause(member));
        }
    }

    public void Despawn() { }
}
