using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Core.SimObjects;

// A caster's server-shaped cast packets: the ActorCast that raises the bar and omen, the
// ActionEffect that plays the release, and the interrupt. Holds the animation lock that roots
// the caster after a release. Positions in and out are scenario-local; they go world-space only
// at the proxy.
public sealed partial class SimCast : ISimObject
{
    private readonly SimCharacter parent;
    private readonly Coordinates coordinates;

    private float remainingAnimationLock;

    public bool IsCasting => !showing && (parent.Proxy?.IsCasting ?? false);

    // Read live from CastInfo against the bar's own length.
    public float Progress
    {
        get
        {
            if (parent.Proxy is not { Exists: true } chara || Total <= 0f) return 0f;
            return Math.Clamp(chara.CurrentCastTime / Total, 0f, 1f);
        }
    }

    public uint ActionId { get; private set; }
    public float Total { get; private set; }
    public float OmenDelay { get; private set; }
    // Absolute, with any omen offset already folded in.
    public float Rotation { get; private set; }
    public Vector3? TargetLocation { get; private set; }
    public GameObjectId? TargetId { get; private set; }

    // True while the cast bar is up or the release animation is still playing. A following boss
    // roots itself while busy so the action animation finishes in place instead of sliding.
    public bool IsBusy => IsCasting || remainingAnimationLock > 0f;

    internal float RemainingAnimationLock => remainingAnimationLock;

    // Owned and ticked by its SimCharacter, never reaped by liveness.
    public bool IsActive => true;

    internal SimCast(SimCharacter parent, Coordinates coordinates)
    {
        this.parent = parent;
        this.coordinates = coordinates;
    }

    public void NativeCast(uint actionId, ActionType actionType, float omenDelay, float castTime, bool interruptible, float? rotation = null, Vector3? position = null, GameObjectId? targetId = null, GameObjectId? ballistaId = null)
    {
        TakeOver(castTime);
        var castRotation = rotation ?? Facing;
        parent.Proxy?.ReceiveActorCast(new ActorCastData(
            actionId, actionType, castTime, omenDelay, interruptible,
            castRotation, coordinates.ToGlobal(position ?? parent.Position), targetId, ballistaId));

        ActionId = actionId;
        Total = castTime;
        OmenDelay = omenDelay;
        Rotation = castRotation;
        TargetLocation = position;
        TargetId = targetId;
        castSeq++;
    }

    // Returns the global sequence the targets' EffectResults name; 0 when nothing was sent.
    public uint NativeActionEffect(uint actionId, float animationLock, ushort spellId, byte animationVariation, ActionType actionType, byte flags, float? rotation = null, Vector3? position = null, GameObjectId? animationTargetId = null, IReadOnlyList<ActionEffectTarget>? targets = null, GameObjectId? ballistaId = null)
    {
        if (parent.Proxy is not { Exists: true } chara) return 0;

        TakeOver(animationLock);
        var effectRotation = rotation ?? Facing;
        var sequence = chara.ReceiveActionEffect(new ActionEffectData(
            actionId, actionType, animationLock, spellId, animationVariation, flags,
            // Retail's position is the world origin for an action aimed at a character.
            effectRotation, position is { } point ? coordinates.ToGlobal(point) : Vector3.Zero,
            animationTargetId, targets, ballistaId));

        remainingAnimationLock = animationLock;
        return sequence;
    }

    public void Cancel(CastCancelReason reason)
    {
        parent.ActorControl.CancelCast(ActionId, reason);
    }

    public void Tick(float deltaSeconds)
    {
        if (remainingAnimationLock > 0f)
            remainingAnimationLock = MathF.Max(0f, remainingAnimationLock - deltaSeconds);
    }

    // Character::Terminate's scheduler teardown crashes on a still-live cast timeline
    // (C0000005 at TimelineGroup.PlayAction), so the cast is called off before the despawn.
    public void Despawn()
    {
        held = null;
        if (parent.Proxy is { IsCasting: true } chara)
            parent.ActorControl.CancelCast(chara.CastActionId, CastCancelReason.Silent);
    }

    // The client advances the bar itself, after Framework.Update. A halted run writes it back every
    // frame, which also holds the omen the client reveals and removes by the bar.
    private float? held;
    private float holdAt;
    private int castSeq, heldSeq;

    // The client takes the omen down this long before the bar ends. A hold that would leave it up
    // keeps this margin more, so one long frame can't carry the bar past the removal.
    private const float OmenRemovalLead = 0.2f;
    private const float OmenHoldMargin = 0.25f;

    internal void BeginHold()
    {
        if (parent.Proxy is not { IsCasting: true } chara || chara.CastActionId != ActionId) return;
        var at = chara.CurrentCastTime;
        held = at;
        heldSeq = castSeq;
        holdAt = OmenShown(at) ? MathF.Min(at, Total - OmenRemovalLead - OmenHoldMargin) : at;
    }

    // Before its reveal an omen stays hidden on purpose: those casts hide the answer until then.
    private bool OmenShown(float at)
        => Natives.Data.Action(ActionId)?.OmenPath is not null
           && at >= (byte)(OmenDelay * 10) / 10f
           && at < Total - OmenRemovalLead;

    // The client's own advance lands the bar back on holdAt.
    internal void Hold(float deltaSeconds)
    {
        if (held is null) return;
        if (HeldCast() is { } chara) chara.SetCurrentCastTime(MathF.Max(0f, holdAt - deltaSeconds));
        else held = null;
    }

    internal void EndHold()
    {
        if (held is { } at) HeldCast()?.SetCurrentCastTime(at);
        held = null;
    }

    // Null once the held cast ended or another replaced it.
    private IBattleCharaProxy? HeldCast()
        => parent.Proxy is { IsCasting: true } chara && castSeq == heldSeq && chara.CastActionId == ActionId ? chara : null;
}
