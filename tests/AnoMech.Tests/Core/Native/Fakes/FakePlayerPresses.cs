using System;
using System.Collections.Generic;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Tests;

// The player's input over the FakeLocalPlayerInput a run's FakeGame installed, for a test that holds an auto-attack or a
// jump, or presses an action on a sampled frame: the three a stillness or motion check reads that the inner fake keeps
// false. Every other member is the inner fake's, so the FakeGame's frame still walks the player it steers. Each run's
// FakeGame.Install puts its own fake back, so the wrapper never outlives its run.
internal sealed class FakePlayerPresses(FakeLocalPlayerInput inner) : ILocalPlayerInput
{
    private bool pressed;

    // Wraps the fake Natives holds, which FakeGame.Install has just set, and puts the wrapper there.
    public static FakePlayerPresses Install()
    {
        var presses = new FakePlayerPresses((FakeLocalPlayerInput)Natives.PlayerInput);
        Natives.PlayerInput = presses;
        return presses;
    }

    public event Action<ActionType, uint, ulong>? ActionExecuted { add { } remove { } }

    public bool MovementInputActive
    {
        get => inner.MovementInputActive;
        set => inner.MovementInputActive = value;
    }

    public bool IsJumping { get; set; }
    public bool IsAutoAttacking { get; set; }

    // One press, which the next poll reports and clears, as the client's hook drains its press every frame: made before a
    // frame's tick, it counts in that frame's sample only.
    public void Press() => pressed = true;

    public bool PollActionUsed()
    {
        var was = pressed;
        pressed = false;
        return was;
    }

    public bool ActionsBlocked
    {
        get => inner.ActionsBlocked;
        set => inner.ActionsBlocked = value;
    }

    public bool MovementHeld
    {
        get => inner.MovementHeld;
        set => inner.MovementHeld = value;
    }

    public bool PollCancelCast() => inner.PollCancelCast();
    public IReadOnlyCollection<(uint ActionId, ActionType Type)> RecentActions => inner.RecentActions;

    public void Steer(System.Numerics.Vector2? direction, float speed) => inner.Steer(direction, speed);

    public Func<uint, uint?>? AdjustActionId
    {
        get => inner.AdjustActionId;
        set => inner.AdjustActionId = value;
    }

    public Func<ActionType, uint, int?>? AdjustCastTime
    {
        get => inner.AdjustCastTime;
        set => inner.AdjustCastTime = value;
    }

    public Func<ActionType, uint, bool, uint?>? AdjustActionStatus
    {
        get => inner.AdjustActionStatus;
        set => inner.AdjustActionStatus = value;
    }

    public void Dispose() { }
}
