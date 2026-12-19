using System;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.Game.Party;

// The human tank's own invulnerability, heard through IUserActions.Acted and put on the player as it resolves when
// "Resolve your own actions" is off, when its JobActions row plays nothing, so a rule that reads the status counts it
// then too. One per run, made as it starts: Acted is raised for every run, and one that outlives its own (told by the
// world's Rng, which each run replaces) lets go at the next press it hears.
public sealed class HeardInvulnerabilities : IDisposable
{
    private readonly SimWorld world;
    private readonly Rng itsRun;
    private readonly IUserActions userActions;

    public HeardInvulnerabilities(SimWorld world)
    {
        this.world = world;
        itsRun = world.Rng;
        userActions = Natives.UserActions;
        userActions.Acted += Hear;
    }

    public void Dispose() => userActions.Acted -= Hear;

    private void Hear(PlayerAction action)
    {
        if (!ReferenceEquals(world.Rng, itsRun))
        {
            Dispose();
            return;
        }
        if (userActions.Enabled || action is not { Step: PlayerActionStep.Resolved, ActionType: ActionType.Action }) return;
        if (TankPresses.InvulnerabilityStatusOf(action.ActionId) is { } statusId && world.Party.Player is { } player && player.IsAlive()
            && !player.HasStatus(statusId))
            player.AddStatus(statusId, TankPresses.InvulnerabilityLasts);
    }
}
