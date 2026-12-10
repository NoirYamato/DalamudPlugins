using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

// One Esuna or Warden's Paean that reached `Target`: the human's own, or one the run made for a seat. `ActionId` says
// which of the two it was.
public sealed record TeaCleanse(SimCharacter By, SimCharacter Target, float At, bool ByHuman, uint ActionId);

// One Provoke, aimed at whatever carries `TargetId`.
public sealed record TeaProvoke(SimCharacter By, ulong TargetId, float At, bool ByHuman);

// One action aimed at an enemy, the one that carries `TargetId`, and at nothing else: a weaponskill, a spell or an
// ability with one target other than its user, or an auto-attack, heard only while the player's actions are resolved.
public sealed record TeaStrike(SimCharacter By, ulong TargetId, float At, bool ByHuman);

// The human's own presses a TEA run reads, heard through IUserActions.Acted whether or not the player's actions
// are resolved in the sim. Construct one per run, as the run starts; a scenario has no hook for its run's end, so the
// next run disposes of the last one's. Acted is raised for every scenario's runs, so one that outlives its run to hear
// a press of another's, told by the world's Rng, which each run replaces, lets go by itself.
//
// It only reports a press; what the press does is its listener's to say. A tank's invulnerability and a tank's limit
// break 3 are the two things it applies itself, there and then: their statuses are what every rule reads, and the sim's
// own resolving of the player's actions, when that is on, adds them from the same call. A limit break also empties the
// party's gauge, as that resolving does, so a second can't follow it with the setting on or off.
public sealed class TeaPresses : IDisposable
{
    // What the client reports a press aimed at when it went to "the current target". UNVERIFIED that one arrives so.
    private const uint CurrentTarget = 0xE0000000;

    private enum Kind { Cleanse, Provoke, Strike }

    private readonly SimWorld world;
    private readonly Rng itsRuns;
    private readonly IUserActions userActions;
    private readonly List<(Kind Kind, ulong TargetId, float At, uint ActionId)> heard = [];
    private readonly List<TeaCleanse> cleanses = [];
    private readonly List<TeaProvoke> provokes = [];
    private float antiKnockbackUntil = float.NegativeInfinity;
    private bool disposed;

    public TeaPresses(SimWorld world)
    {
        this.world = world;
        itsRuns = world.Rng;
        userActions = Natives.UserActions;
        userActions.Acted += Hear;
    }

    public void Dispose()
    {
        userActions.Acted -= Hear;
        disposed = true;
        heard.Clear();
    }

    // Timed from the press on the run's clock, so the rule holds the same with the player's actions resolved or not: the
    // engine shows Arm's Length's and Surecast's statuses either way, but Inner Strength only while they are resolved.
    public bool AntiKnockbackUp(SimCharacter member)
        => ReferenceEquals(member, world.Party.Player) && world.Events.Elapsed < antiKnockbackUntil;

    // Every cleanse so far, the human's and the run's, in the order they settled.
    public IReadOnlyList<TeaCleanse> Cleanses => cleanses;

    public IReadOnlyList<TeaProvoke> Provokes => provokes;

    public event Action<TeaCleanse>? Cleansed;
    public event Action<TeaProvoke>? Provoked;
    public event Action<TeaStrike>? Struck;

    public void Tick() => CatchUp();

    // Acted is raised from the client's input, outside the run's tick, so a press heard there settles here: on the
    // next tick, or sooner for a rule that decides or stops listening now. Each carries the time it was heard.
    internal void CatchUp()
    {
        if (heard.Count == 0) return;
        var pending = heard.ToList();
        heard.Clear();
        foreach (var (kind, targetId, at, actionId) in pending)
        {
            if (world.Party.Player is not { } player || !player.IsAlive()) continue;
            var member = world.Party.AllMembers().FirstOrDefault(member => (ulong)member.GameObjectId == targetId);
            switch (kind)
            {
                // UNVERIFIED: the client turns a cleanse aimed at an enemy, or at nothing, onto its caster.
                case Kind.Cleanse:
                    Settle(new TeaCleanse(player, member ?? player, at, ByHuman: true, actionId));
                    break;
                case Kind.Provoke when member is null && targetId != 0:
                    Settle(new TeaProvoke(player, targetId, at, ByHuman: true));
                    break;
                case Kind.Strike when member is null && targetId != 0:
                    Settle(new TeaStrike(player, targetId, at, ByHuman: true));
                    break;
            }
        }
    }

    // A cleanse the run makes for a seat nobody presses for. Never played on the player: an effect the client sees
    // itself cast breaks its own cast state.
    public void Cleanse(SimCharacter by, SimCharacter target)
    {
        if (disposed) return;
        (by as SimNpc)?.PlayAction(P1PlayerActionId.Esuna);
        var cast = Natives.Data.Action(P1PlayerActionId.Esuna)?.CastSeconds ?? 0f;
        if (cast <= 0f) Settle(new TeaCleanse(by, target, world.Events.Elapsed, ByHuman: false, P1PlayerActionId.Esuna));
        else world.Events.Add(cast, () => Settle(new TeaCleanse(by, target, world.Events.Elapsed, ByHuman: false, P1PlayerActionId.Esuna)));
    }

    // Whether `by` stands within Provoke's reach of `boss`, past their two hitboxes: the client holds a human's press
    // to it.
    public bool ProvokeReaches(SimCharacter by, SimEnemy boss)
        => TeaParty.Apart(by.Position, boss.Position) <= P1Rules.ProvokeReach + by.HitboxRadius + boss.HitboxRadius;

    // The run's own Provoke, invulnerability and hit on a Jagd Doll, for a seat nobody presses for. A Provoke or a
    // hit settles after whatever the human pressed before it, and a Provoke out of reach is none: false.
    public bool Provoke(SimCharacter by, SimEnemy boss)
    {
        if (disposed || !by.IsAlive() || !boss.IsActive || !ProvokeReaches(by, boss)) return false;
        CatchUp();
        (by as SimNpc)?.PlayAction(P1PlayerActionId.Provoke);
        Settle(new TeaProvoke(by, (ulong)boss.GameObjectId, world.Events.Elapsed, ByHuman: false));
        return true;
    }

    // Its job's own: a bot's, or for the player's seat the job a bot would have in it.
    public void Invulnerability(SimCharacter by)
    {
        if (disposed || !by.IsAlive()) return;
        var (actionId, statusId) = (JobId)JobOf(by) switch
        {
            JobId.Paladin => (P1PlayerActionId.HallowedGround, P1StatusId.HallowedGround),
            JobId.DarkKnight => (P1PlayerActionId.LivingDead, P1StatusId.LivingDead),
            JobId.Gunbreaker => (P1PlayerActionId.Superbolide, P1StatusId.Superbolide),
            _ => (P1PlayerActionId.Holmgang, P1StatusId.Holmgang),
        };
        (by as SimNpc)?.PlayAction(actionId);
        by.AddStatus(statusId, P1Duration.TankInvulnerability);
    }

    // Its job's own limit break 3, instant, a bot's shown as the server shows a player's. The player's seat is sent
    // nothing, its client playing its own actions, so its status is put on the party here, as it is for a bot's when the
    // sim doesn't resolve actions. False when its job has no tank's limit break 3 or the gauge is short of one.
    public bool TankLimitBreak3(SimCharacter by)
    {
        if (disposed || !by.IsAlive() || world.Party.LimitBreak.FilledBars < P3Rules.LimitBreak3Bars) return false;
        var actionId = LimitBreakHandler.ActionId(JobOf(by), P3Rules.LimitBreak3Bars);
        if (!P3PlayerActionId.TankLimitBreak3.TryGetValue(actionId, out var statusId)) return false;
        PartyLimitBreakCast.Start(world.Party, by, actionId, by, castSeconds: 0f);
        PartyLimitBreakCast.Resolve(world.Party, by, actionId, by);
        CoverTheParty(statusId);
        return true;
    }

    public void Strike(SimCharacter by, SimEnemy doll)
    {
        if (disposed || !by.IsAlive() || !doll.IsActive) return;
        CatchUp();
        Settle(new TeaStrike(by, (ulong)doll.GameObjectId, world.Events.Elapsed, ByHuman: false));
    }

    private void Settle(TeaCleanse cleanse)
    {
        if (disposed || !cleanse.Target.IsAlive()) return;
        cleanses.Add(cleanse);
        Cleansed?.Invoke(cleanse);
    }

    private void Settle(TeaProvoke provoke)
    {
        if (disposed) return;
        provokes.Add(provoke);
        Provoked?.Invoke(provoke);
    }

    private void Settle(TeaStrike strike)
    {
        if (disposed) return;
        Struck?.Invoke(strike);
    }

    // A press comes as the id its button is adjusted to, so a button placed as Berserk reports Inner Release from level
    // 70, and the arm for Berserk is left over, to drop with the next change to P1's presses. Only a healer's client can
    // report Esuna, only a bard's the Warden's Paean and only a tank's Provoke or its invulnerability, so neither the job
    // nor the seat is asked. A press comes aimed at the client's target whatever the button is, so a cooldown pressed
    // with an enemy targeted is told from a hit on it by what its action can be aimed at.
    private void Hear(PlayerAction action)
    {
        if (!ReferenceEquals(world.Rng, itsRuns))
        {
            Dispose();
            return;
        }
        if (action is not { Step: PlayerActionStep.Resolved, ActionType: ActionType.Action }) return;
        var targetId = (uint)action.TargetId == CurrentTarget ? ClientsTarget() : action.TargetId;
        if (P3PlayerActionId.TankLimitBreak3.TryGetValue(action.ActionId, out var cover) && world.Party.Player is { } presser && presser.IsAlive())
            CoverTheParty(cover);
        switch (action.ActionId)
        {
            case P1PlayerActionId.ArmsLength or P1PlayerActionId.Surecast:
                Cover(P1Duration.AntiKnockback);
                break;
            case P1PlayerActionId.InnerRelease or P1PlayerActionId.Berserk:
                Cover(P1Duration.InnerStrength);
                break;
            case P1PlayerActionId.Esuna or P1PlayerActionId.WardensPaean:
                heard.Add((Kind.Cleanse, targetId, world.Events.Elapsed, action.ActionId));
                break;
            case P1PlayerActionId.HallowedGround:
                TakeNoDamage(P1StatusId.HallowedGround);
                break;
            case P1PlayerActionId.Holmgang:
                TakeNoDamage(P1StatusId.Holmgang);
                break;
            case P1PlayerActionId.LivingDead:
                TakeNoDamage(P1StatusId.LivingDead);
                break;
            case P1PlayerActionId.Superbolide:
                TakeNoDamage(P1StatusId.Superbolide);
                break;
            case P1PlayerActionId.Provoke:
                heard.Add((Kind.Provoke, targetId, world.Events.Elapsed, action.ActionId));
                break;
        }
        if (IsAimedAtOneTarget(action.ActionId)) heard.Add((Kind.Strike, targetId, world.Events.Elapsed, action.ActionId));
    }

    // Aimed at one target that is not its user, whatever its kind: a weaponskill, a spell or an ability, Provoke among
    // them. CatchUp counts it as a hit when that target is no party member. Some such buttons can land on a party
    // member or on an enemy (a monk's Thunderclap), and the sheet's columns here do not say which can land on an
    // enemy. UNVERIFIED: that the client refuses one that cannot before it is heard, that every such action aimed at
    // an enemy counts as a hit on it, and that one which only clips it, laid on the ground or round its user, does
    // not. The fight's enemies also count an auto-attack, and the client's swings come as Attack and Shot, whose rows
    // pass here.
    //
    // A button that turns into another action comes as the action it became, so Raiton and Higanbana pass on their
    // own rows, and one that became something laid round its user (Doton, Elixir Field) is no hit, a doll targeted or
    // not. BecomeAHitOnTheTarget lets through the buttons' own ids, whose rows are aimed at their user (Ninjutsu,
    // Iaijutsu); no press comes with them, and the set is left to drop with the next change to P1's presses.
    private static bool IsAimedAtOneTarget(uint actionId)
        => P1PlayerActionId.BecomeAHitOnTheTarget.Contains(actionId) || Natives.Data.Action(actionId) is { CanTargetSelf: false, TargetArea: false };

    private void Cover(float seconds) => antiKnockbackUntil = MathF.Max(antiKnockbackUntil, world.Events.Elapsed + seconds);

    // Everyone living within its 50 y, which the arena holds.
    private void CoverTheParty(ushort statusId)
    {
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()))
        {
            member.RemoveStatus(statusId);
            member.AddStatusParam(statusId, 0, P3Duration.TankLimitBreak3Lasts);
        }
        world.Party.LimitBreak.Spend();
    }

    private static byte JobOf(SimCharacter member) => member switch
    {
        SimPartyNpc bot => bot.ClassJob,
        ISimPartyMember { Role: var seat } => PartyPresets.Standard[(int)seat].ClassJob,
        _ => 0,
    };

    private void TakeNoDamage(ushort statusId)
    {
        if (world.Party.Player is { } player && player.IsAlive()) player.AddStatus(statusId, P1Duration.TankInvulnerability);
    }

    private static ulong ClientsTarget() => Plugin.TargetManager?.Target?.GameObjectId ?? 0ul;
}
