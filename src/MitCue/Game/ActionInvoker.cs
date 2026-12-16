using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using MitCue.Core;
using MitCue.Runtime;
using MitCue.Util;
using ActionManager = FFXIVClientStructs.FFXIV.Client.Game.ActionManager;
using CsActionType = FFXIVClientStructs.FFXIV.Client.Game.ActionType;

namespace MitCue.Game;

/// <summary>
/// The game side of "Automatically execute actions" (<see cref="AutoExecutor"/>): whether the player can act, who a call's
/// target is, and the use itself through ActionManager (<c>GetActionStatus</c>, then <c>UseActionLocation</c> with the
/// adjusted action, as the game does once it has resolved a press). Placed areas go at the player's feet. Only the
/// automatic use calls into the game; everything else here reads. Framework thread only.
/// </summary>
internal sealed unsafe class ActionInvoker : IActionInvoker
{
    /// <summary>The game's "no target" object id.</summary>
    private const ulong NoTarget = 0xE000_0000;

    /// <summary>ActionManager recast group of the GCD (Action sheet CooldownGroup 58, counted from 0).</summary>
    private const int GcdRecastGroup = 57;

    /// <summary>BattleNpcSubKind of enemies (Combatant, called Enemy in older Dalamud versions).</summary>
    private const byte CombatantSubKind = 5;

    /// <summary>IObjectTable character-manager range [0, 199]: players, battle NPCs, pets.</summary>
    private const int CharacterObjectSlots = 200;

    /// <summary>The paladin's own status while channelling Passage of Arms, which any action ends.</summary>
    private const uint PassageOfArmsStatus = 1175;

    /// <summary>Conditions in which MitCue never uses anything (cutscenes, zoning, mounted, dead, casting).</summary>
    private static readonly ConditionFlag[] Blockers =
    [
        ConditionFlag.Unconscious,
        ConditionFlag.Mounted,
        ConditionFlag.Casting,
        ConditionFlag.Occupied,
        ConditionFlag.OccupiedInEvent,
        ConditionFlag.OccupiedInQuestEvent,
        ConditionFlag.OccupiedInCutSceneEvent,
        ConditionFlag.WatchingCutscene,
        ConditionFlag.WatchingCutscene78,
        ConditionFlag.BetweenAreas,
        ConditionFlag.BetweenAreas51,
    ];

    private readonly IObjectTable objects;
    private readonly IPartyList party;
    private readonly ITargetManager targets;
    private readonly ICondition condition;
    private readonly ErrorReporter errors;

    /// <summary>Creates the game side.</summary>
    public ActionInvoker(IObjectTable objects, IPartyList party, ITargetManager targets, ICondition condition, ErrorReporter errors)
    {
        this.objects = objects;
        this.party = party;
        this.targets = targets;
        this.condition = condition;
        this.errors = errors;
    }

    /// <inheritdoc/>
    public bool CanActNow
    {
        get
        {
            try
            {
                var me = this.objects.LocalPlayer;
                if (me == null || me.IsDead || me.CurrentHp == 0 || me.IsCasting || this.condition.Any(Blockers) || Channelling(me))
                    return false;
                var am = Manager();
                return am != null && am->AnimationLock <= 0 && !am->ActionQueued;
            }
            catch (Exception ex)
            {
                this.errors.Report("auto.state", "Checking whether you can act", ex);
                return false;
            }
        }
    }

    /// <inheritdoc/>
    public double GcdRemaining
    {
        get
        {
            var am = Manager();
            if (am == null)
                return 0;
            var gcd = am->GetRecastGroupDetail(GcdRecastGroup);
            return gcd == null || !gcd->IsActive ? 0 : Math.Max(0, gcd->Total - gcd->Elapsed);
        }
    }

    /// <inheritdoc/>
    public ulong? Resolve(AutoTarget target)
    {
        var me = this.objects.LocalPlayer;
        if (me == null)
            return null;

        return target switch
        {
            AutoTarget.Self or AutoTarget.Ground => me.GameObjectId,
            AutoTarget.FriendlyOrSelf => this.targets.Target is { } current && this.InParty(current, me) ? current.GameObjectId : me.GameObjectId,
            AutoTarget.PartyTarget => this.targets.Target is { } chosen && this.InParty(chosen, me) ? chosen.GameObjectId : null,
            AutoTarget.Enemy => (this.targets.Target is IBattleNpc npc && IsLiveEnemy(npc) ? npc : this.Boss())?.GameObjectId,
            AutoTarget.MainTank => this.MainTank()?.GameObjectId,
            AutoTarget.OffTank => this.OffTank(me)?.GameObjectId,
            _ => null,
        };
    }

    /// <inheritdoc/>
    public uint Adjust(uint actionId)
    {
        var am = Manager();
        return am == null ? actionId : am->GetAdjustedActionId(actionId);
    }

    /// <inheritdoc/>
    public bool CanUse(uint actionId, AutoTarget target, ulong targetId)
    {
        var am = Manager();
        return am != null && am->GetActionStatus(CsActionType.Action, actionId, target == AutoTarget.Ground ? NoTarget : targetId) == 0;
    }

    /// <inheritdoc/>
    public bool Use(uint actionId, AutoTarget target, ulong targetId)
    {
        var am = Manager();
        var me = this.objects.LocalPlayer;
        if (am == null || me == null)
            return false;

        // UseActionLocation is what the game calls once a press is resolved: it uses the action now (no queue, no
        // ground-targeting circle) and checks range, line of sight and state itself. The position only matters for a
        // placed area, which goes at the player's feet; the game must never get a null position.
        var position = me.Position;
        return am->UseActionLocation(CsActionType.Action, actionId, target == AutoTarget.Ground ? NoTarget : targetId, &position);
    }

    private static ActionManager* Manager() =>
        ActionManager.StaticAddressPointers.pInstance != null ? ActionManager.Instance() : null;

    private static bool Channelling(IPlayerCharacter me)
    {
        foreach (var status in me.StatusList)
        {
            if (status != null && status.StatusId == PassageOfArmsStatus)
                return true;
        }

        return false;
    }

    private static bool IsLiveEnemy(IBattleNpc npc) =>
        npc.SubKind == CombatantSubKind && npc.IsTargetable && !npc.IsDead && npc.CurrentHp > 0;

    private static bool IsTank(uint classJobId) =>
        classJobId is > 0 and < 256 && Enum.IsDefined(typeof(Job), (byte)classJobId) && Jobs.RoleOf((Job)(byte)classJobId) == Role.Tank;

    private bool InParty(IGameObject obj, IPlayerCharacter me)
    {
        if (obj.EntityId == me.EntityId)
            return true;
        foreach (var member in this.party)
        {
            if (member != null && member.EntityId == obj.EntityId)
                return true;
        }

        return false;
    }

    /// <summary>The party's tanks that are present in the zone (the player too, on a tank).</summary>
    private List<IGameObject> Tanks()
    {
        var tanks = new List<IGameObject>(2);
        foreach (var member in this.party)
        {
            if (member?.GameObject is { } obj && IsTank(member.ClassJob.RowId))
                tanks.Add(obj);
        }

        return tanks;
    }

    /// <summary>The enemy that matters: the player's target when it is one, else the live enemy in combat with the most HP.</summary>
    private IBattleNpc? Boss()
    {
        if (this.targets.Target is IBattleNpc targeted && IsLiveEnemy(targeted))
            return targeted;

        IBattleNpc? best = null;
        var length = Math.Min(CharacterObjectSlots, this.objects.Length);
        for (var i = 0; i < length; i++)
        {
            if (this.objects[i] is not IBattleNpc npc || !IsLiveEnemy(npc) || (npc.StatusFlags & StatusFlags.InCombat) == 0)
                continue;
            if (best == null || npc.MaxHp > best.MaxHp)
                best = npc;
        }

        return best;
    }

    /// <summary>
    /// The party tank the enemies in combat are attacking; null when they attack none, or more than one (two bosses, as
    /// in TOP's Omega-M and Omega-F or TEA's Brute Justice and Cruise Chaser, or an add on the other tank): then MitCue
    /// cannot tell which tank a call means.
    /// </summary>
    private IGameObject? MainTank()
    {
        var tanks = this.Tanks();
        if (tanks.Count == 0)
            return null;

        IGameObject? attacked = null;
        var length = Math.Min(CharacterObjectSlots, this.objects.Length);
        for (var i = 0; i < length; i++)
        {
            if (this.objects[i] is not IBattleNpc npc || !IsLiveEnemy(npc) || (npc.StatusFlags & StatusFlags.InCombat) == 0)
                continue;
            var tank = tanks.FirstOrDefault(t => t.GameObjectId == npc.TargetObjectId);
            if (tank == null)
                continue;
            if (attacked != null && attacked.GameObjectId != tank.GameObjectId)
                return null;
            attacked = tank;
        }

        return attacked;
    }

    /// <summary>For a tank, the other tank; for anyone else, the tank the enemies are not attacking.</summary>
    private IGameObject? OffTank(IPlayerCharacter me)
    {
        var tanks = this.Tanks();
        if (IsTank(me.ClassJob.RowId))
            return tanks.FirstOrDefault(t => t.EntityId != me.EntityId);
        return this.MainTank() is { } main ? tanks.FirstOrDefault(t => t.GameObjectId != main.GameObjectId) : null;
    }
}
