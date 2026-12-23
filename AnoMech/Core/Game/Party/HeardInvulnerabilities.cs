using System;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.Game.Party;

// The human tank's own invulnerability, heard through IUserActions.Acted and put on the player as it resolves when
// "Resolve your own actions" is off, when its JobActions row plays nothing, so a rule that reads the status counts it
// then too. A tank on another client is heard through SimParty.ActedElsewhere. One per run, made as it starts: Acted is
// raised for every run, and one that outlives its own (told by the world's Rng, which each run replaces) lets go at the
// next press it hears.
public sealed class HeardInvulnerabilities : IDisposable
{
    // How long another client's own report of the status, sent when it resolves its actions itself, may take.
    private const float ReportWithin = 0.3f;

    private readonly SimWorld world;
    private readonly SimParty party;
    private readonly Rng itsRun;
    private readonly IUserActions userActions;

    public HeardInvulnerabilities(SimWorld world)
    {
        this.world = world;
        party = world.Party;
        itsRun = world.Rng;
        userActions = Natives.UserActions;
        userActions.Acted += Hear;
        party.ActedElsewhere += HearElsewhere;
    }

    public void Dispose()
    {
        userActions.Acted -= Hear;
        party.ActedElsewhere -= HearElsewhere;
    }

    private bool ItsRunIsOver()
    {
        if (ReferenceEquals(world.Rng, itsRun)) return false;
        Dispose();
        return true;
    }

    private void Hear(PlayerAction action)
    {
        if (ItsRunIsOver() || userActions.Enabled || action is not { Step: PlayerActionStep.Resolved, ActionType: ActionType.Action }) return;
        if (TankPresses.InvulnerabilityStatusOf(action.ActionId) is { } statusId) PutOn(world.Party.Player, statusId, TankPresses.InvulnerabilityLasts);
    }

    private void HearElsewhere(SimCharacter tank, uint actionId)
    {
        if (ItsRunIsOver() || TankPresses.InvulnerabilityStatusOf(actionId) is not { } statusId) return;
        world.Events.Add(ReportWithin, () => PutOn(tank, statusId, TankPresses.InvulnerabilityLasts - ReportWithin));
    }

    private static void PutOn(SimCharacter? tank, ushort statusId, float seconds)
    {
        if (tank is not null && tank.IsAlive() && !tank.HasStatus(statusId)) tank.AddStatus(statusId, seconds);
    }
}
