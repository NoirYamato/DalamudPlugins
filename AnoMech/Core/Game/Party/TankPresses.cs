using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;

namespace AnoMech.Core.Game.Party;

// A tank's invulnerability, its Provoke and its limit break 3, pressed by a strat for a seat as a player presses them, with the
// statuses the game gives. With "Resolve your own actions" on, the press's own JobActions row puts them on; with it off
// that row plays nothing, so they are put on here, where a bot's press shows them. The local player's seat presses its
// own: a press for it goes through UseAction, which only the debug bot that drives it in a headless run acts on.
public static class TankPresses
{
    public const int LimitBreak3Bars = 3;

    public const float InvulnerabilityLasts = 10f;
    private const float LimitBreak3Lasts = 8f;

    private static readonly IReadOnlyDictionary<JobId, (uint ActionId, ushort StatusId)> Invulnerabilities = new Dictionary<JobId, (uint, ushort)>
    {
        [JobId.Paladin] = (30, 82),          // Hallowed Ground
        [JobId.Warrior] = (43, 409),         // Holmgang
        [JobId.DarkKnight] = (3638, 810),    // Living Dead
        [JobId.Gunbreaker] = (16152, 1836),  // Superbolide
    };

    // Each tank job's limit break 3 and the status it puts on everyone within its 50 y.
    private static readonly IReadOnlyDictionary<uint, ushort> LimitBreak3Statuses = new Dictionary<uint, ushort>
    {
        [199] = 196,      // Last Bastion
        [4240] = 863,     // Land Waker
        [4241] = 864,     // Dark Force
        [17105] = 1931,   // Gunmetal Soul
    };

    public static IReadOnlyList<ushort> InvulnerabilityStatuses { get; } = Invulnerabilities.Values.Select(invulnerability => invulnerability.StatusId).ToList();

    public static bool InvulnerabilityUp(SimCharacter member) => InvulnerabilityStatuses.Any(member.HasStatus);

    // The status a tank's invulnerability press puts on, or null for any other action.
    public static ushort? InvulnerabilityStatusOf(uint actionId)
        => Invulnerabilities.Values.Where(invulnerability => invulnerability.ActionId == actionId)
                            .Select(invulnerability => (ushort?)invulnerability.StatusId).FirstOrDefault();

    public static ushort? InvulnerabilityStatus(uint classJob)
        => Invulnerabilities.TryGetValue((JobId)classJob, out var invulnerability) ? invulnerability.StatusId : null;

    public static bool OnlyATankGives(ushort statusId) => InvulnerabilityStatuses.Contains(statusId) || LimitBreak3Statuses.Values.Contains(statusId);

    public static bool LimitBreak3Up(SimCharacter member) => LimitBreak3Statuses.Values.Any(member.HasStatus);

    // Only a tank's job has a tank's cooldowns, and the Role setting can seat a human on any job in a tank seat. The
    // human's job is its client's.
    public static bool OnATankJob(SimCharacter member) => PartyPresets.SkipRoleForJob(member switch
    {
        SimPlayer => Natives.BattleCharas.LocalPlayer.ClassJob,
        SimPartyNpc bot => bot.ClassJob,
        SimNetworkPuppet player => player.ClassJob,
        _ => 0,
    }).IsTank();

    public static bool HasAnInvulnerability(uint classJob) => Invulnerabilities.ContainsKey((JobId)classJob);

    // Its job's own. A debug-driven player's press plays nothing with "Resolve your own actions" off, so its status is put
    // on here, as a bot's is. A seat whose job has none gets nothing, or, given a stand-in tank job, that job's status, put
    // on with no press, for a run that stands a tank's duty in for a player who can't press one.
    public static void Invulnerability(SimCharacter by, JobId? standIn = null)
    {
        if (by is not ISimPartyMember seat || !by.IsAlive()) return;
        if (!Invulnerabilities.TryGetValue((JobId)seat.ClassJob, out var invulnerability))
        {
            if (standIn is { } job && Invulnerabilities.TryGetValue(job, out var stoodIn) && !by.HasStatus(stoodIn.StatusId))
                by.AddStatus(stoodIn.StatusId, InvulnerabilityLasts);
            return;
        }
        seat.UseAction(invulnerability.ActionId);
        var playsNothing = by is SimPartyNpc || (by is SimPlayer && DebugBotControl.Enabled && !Natives.UserActions.Enabled);
        if (playsNothing && !by.HasStatus(invulnerability.StatusId)) by.AddStatus(invulnerability.StatusId, InvulnerabilityLasts);
    }

    // Takes `enemy` for `tank`, if he is up and not on it already. A seat whose job has no Provoke takes it with no press, as
    // a stand-in.
    public static void Provoke(SimCharacter? tank, SimEnemy? enemy)
    {
        if (tank is not ISimPartyMember seat || !tank.IsAlive() || enemy is null || enemy.Target == tank) return;
        if (HasAnInvulnerability(seat.ClassJob)) seat.UseAction(JobActions.Provoke, enemy);
        else enemy.Provoke(tank);
    }

    // Its job's own, instant, a bot's shown as the server shows a player's and its status put on every living member. False
    // when `by` is down, its job has no tank's limit break 3 or the gauge is short of one.
    public static bool LimitBreak3(SimParty party, SimCharacter by)
    {
        if (by is not ISimPartyMember seat || !by.IsAlive() || party.LimitBreak.FilledBars < LimitBreak3Bars) return false;
        var actionId = LimitBreakHandler.ActionId(seat.ClassJob, LimitBreak3Bars);
        if (!LimitBreak3Statuses.TryGetValue(actionId, out var statusId)) return false;
        if (by is SimPlayer)
        {
            seat.UseAction(actionId, by);
            return true;
        }
        PartyLimitBreakCast.Start(party, by, actionId, by, castSeconds: 0f);
        PartyLimitBreakCast.Resolve(party, by, actionId, by);
        if (Natives.UserActions.Enabled) return true;
        foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()))
        {
            member.RemoveStatus(statusId);
            member.AddStatus(statusId, LimitBreak3Lasts);
        }
        return true;
    }
}
