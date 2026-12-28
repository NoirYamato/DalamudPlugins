using System;
using System.Collections.Generic;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Motion;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.SimObjects;

public sealed class SimPartyNpc : SimNpc, ISimPartyMember
{
    public PartyRole Role { get; set; }
    public byte ClassJob { get; }
    public string DisplayName { get; }

    // Told to sprint while its limit break still holds it, it presses Sprint as the walk that waited for the hold sets off.
    private bool sprintsOnceFree;

    // Out for the length of a run. Sent only once it changes what the client shows: a restart puts it away and takes it out
    // again on one frame.
    internal bool WeaponDrawn { get; set; }
    private bool? weaponShownDrawn = false;

    internal SimPartyNpc(IBattleCharaProxy proxy, Coordinates coordinates, PartyRole role, byte classJob, string name, ObstacleField obstacles)
        : base(proxy, coordinates,
            self => new SimulatedMotion(() => self.Proxy, coordinates, self.ActorControl, obstacles, turnSpeed: null, npc: false))
    {
        Role = role;
        ClassJob = classJob;
        DisplayName = name;
    }

    // A bot's button press: the animation, then the same JobActions effects a player's press applies.
    public void UseAction(uint actionId, SimCharacter? target = null)
    {
        if (actionId == JobActions.Sprint && HeldByLimitBreak)
        {
            sprintsOnceFree = true;
            return;
        }
        if (!this.IsAlive() || ActionsLocked) return;
        if (LimitBreakLock.Seconds(actionId) is { } limitBreakLock)
        {
            HoldForLimitBreak(limitBreakLock);
            PlayAction(actionId, limitBreakLock);
        }
        else PlayAction(actionId);
        JobActions.ApplyEffects(this, actionId, (ulong)(target ?? this).GameObjectId, Random.Shared);
    }

    public override void Tick(float deltaSeconds)
    {
        base.Tick(deltaSeconds);
        ShowWeapon();
        if (!sprintsOnceFree || HeldByLimitBreak) return;
        sprintsOnceFree = false;
        if (MoveDestination is not null) UseAction(JobActions.Sprint);
    }

    // Not before the client has the bot, which would lose it.
    private void ShowWeapon()
    {
        if (weaponShownDrawn == WeaponDrawn || PacketSpawnPending || Dead) return;
        weaponShownDrawn = WeaponDrawn;
        ActorControl.SetWeaponDrawn(WeaponDrawn);
    }

    // UNVERIFIED which way a revive leaves the weapon, so it is sent again.
    internal override void ClearRunState()
    {
        if (Dead) weaponShownDrawn = null;
        base.ClearRunState();
    }

    public override void Despawn()
    {
        base.Despawn();
    }

    // The client drops a status list sent before it has the bot, as for one seated on a later start's first frame.
    protected override void OnPacketSpawned(IBattleCharaProxy chara)
    {
        ActorControl.ZoneIn();
        if (ActiveStatuses.Count > 0) StatusListChanged();
    }

    public void OnKilled(bool byEnvironment)
    {
        GoDown(byEnvironment);
    }
}
