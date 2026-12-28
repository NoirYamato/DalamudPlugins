using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.SimObjects;

// The casts and actions a bot only shows, for its rotation (BotAttacks). The run can't tell them from nothing: IsCasting and
// IsBusy stay false and no lock starts. Whatever the run itself has the character use takes over from one.
public sealed partial class SimCast
{
    private const float ShownAnimationLock = 0.6f;

    // The bar the client has, if any, is one of these. It may run on past the action that ends the cast.
    private bool showing;
    private bool sendingShown;

    // The run has the character use something, which keeps them busy for that many seconds.
    internal event Action<float>? TakenOver;

    // An action turns its user the way it goes out, so not away from whom a bot looks at.
    private float Facing => parent is SimPartyNpc bot ? bot.ShownRotation : parent.Rotation;

    internal void ShowCast(uint actionId, float castTime, float rotation, GameObjectId target)
    {
        sendingShown = true;
        try
        {
            NativeCast(actionId, ActionType.Action, omenDelay: 0f, castTime, interruptible: false, rotation, targetId: target);
        }
        finally
        {
            sendingShown = false;
        }
        showing = true;
    }

    // `at`: whom the animation plays at; `hits`: whom it lands on, without a number.
    internal void ShowAction(uint actionId, float rotation, GameObjectId at, GameObjectId hits)
    {
        parent.Proxy?.ReceiveActionEffect(new ActionEffectData(actionId, ActionType.Action, ShownAnimationLock, (ushort)actionId, 0, 0, rotation,
            Vector3.Zero, at, [new ActionEffectTarget(hits)]));
    }

    // Takes the bar down, which the client would run on by itself.
    internal void DropShown()
    {
        if (!showing) return;
        showing = false;
        if (parent.Proxy is { IsCasting: true }) Cancel(CastCancelReason.Silent);
    }

    private void TakeOver(float seconds)
    {
        if (sendingShown) return;
        DropShown();
        TakenOver?.Invoke(seconds);
    }
}
