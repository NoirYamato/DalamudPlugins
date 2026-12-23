using System;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

// Interject and Head Graze on Ser Adelphel's Holiest Hallowing: the human's own press, heard through
// IUserActions.Acted, and the run's for a seat no human presses for. One per run, made as it starts; one that outlives
// its run, told by the world's Rng, lets go at the next press it hears.
public sealed class DsrP1Interrupts : IDisposable
{
    public const uint Interject = 7538;
    public const uint HeadGraze = 7551;

    // What the client reports a press aimed at when it went to "the current target". UNVERIFIED that one arrives so.
    private const uint CurrentTarget = 0xE0000000;

    private readonly SimWorld world;
    private readonly Rng itsRun;
    private readonly IUserActions userActions;
    private readonly Func<SimEnemy?> caster;
    private bool pressed;

    public DsrP1Interrupts(SimWorld world, Func<SimEnemy?> caster)
    {
        this.world = world;
        this.caster = caster;
        itsRun = world.Rng;
        userActions = Natives.UserActions;
        userActions.Acted += Hear;
    }

    public void Dispose() => userActions.Acted -= Hear;

    // A press comes from the client's input, outside the run's tick, and settles here.
    public void Tick()
    {
        if (!pressed) return;
        pressed = false;
        Stop();
    }

    // The interrupt `member`'s job has, if any.
    public static uint? InterruptOf(SimCharacter? member)
    {
        if (member is not ISimPartyMember seat) return null;
        foreach (var action in new[] { Interject, HeadGraze })
            if (Natives.Data.CanUse(seat.ClassJob, action)) return action;
        return null;
    }

    // Whether the run presses for `member`: the local player presses their own, and a seat someone else plays is pressed
    // for, since only the local player's presses are heard.
    public bool PressesFor(SimCharacter member) => member is not SimPlayer || world.Party.IsBotDriven(member);

    public void Press(SimCharacter member)
    {
        if (!member.IsAlive() || member.ActionsLocked || InterruptOf(member) is not { } action || caster() is not { } adelphel) return;
        (member as ISimPartyMember)?.UseAction(action, adelphel);
        Stop();
    }

    private void Stop()
    {
        if (caster() is { IsCasting: true, CastActionId: DsrP1Constants.P1ActionId.HoliestHallowing } adelphel)
            adelphel.CancelCast(CastCancelReason.Interrupted);
    }

    private void Hear(PlayerAction action)
    {
        if (!ReferenceEquals(world.Rng, itsRun))
        {
            Dispose();
            return;
        }
        if (action is not { Step: PlayerActionStep.Resolved, ActionType: ActionType.Action, ActionId: Interject or HeadGraze }) return;
        if (caster() is not { } adelphel || world.Party.Player is not { } player || !player.IsAlive()) return;
        var target = (uint)action.TargetId == CurrentTarget ? Plugin.TargetManager?.Target?.GameObjectId ?? 0ul : action.TargetId;
        if (target == (ulong)adelphel.GameObjectId) pressed = true;
    }
}
