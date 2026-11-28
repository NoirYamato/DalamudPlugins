using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Scenarios.Tea;

// What the rules of every TEA phase read of the party.
public static class TeaParty
{
    // On the floor: heights are left out.
    public static float Apart(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));

    public static bool OnATankSeat(SimCharacter member) => member is ISimPartyMember { Role: var role } && role.IsTank();

    // Only a tank's job has a tank's cooldowns, and the Role setting can seat a human on any job in a tank seat. The
    // human's job is its client's.
    public static bool OnATankJob(SimCharacter member) => PartyPresets.SkipRoleForJob(member switch
    {
        SimPlayer => Natives.BattleCharas.LocalPlayer.ClassJob,
        SimPartyNpc bot => bot.ClassJob,
        _ => 0,
    }).IsTank();

    // A tank's invulnerability takes it through a hit that kills on its own. Its four statuses, one per tank job, are the
    // same in every phase and stay where the first phase declared them.
    public static bool Invulnerable(SimCharacter member) => P1StatusId.Invulnerabilities.Any(member.HasStatus);

    // Whether a human tank on a tank's job lacks `required` mitigation against `actionId`'s hit, as an EnemyAction's MinMit
    // checks it: only a human's own statuses are read, only while Mitigation.Required, the shields counted are spent, and
    // a float's error is let pass. No invulnerability is counted: a rule that one takes a tank through spares it before it
    // asks, and the hidden mines are a hit one does not. A tank seat's human on another job has none of a tank's cooldowns
    // and passes, as a bot does; who may take the hit at all is the caller's to say.
    public static bool ShortOfMitigation(SimCharacter tank, float required, uint actionId, SimParty party)
    {
        if (required <= 0f || !Mitigation.Required || tank is not ISimPartyMember seat || party.IsBotDriven(tank) || !OnATankJob(tank)) return false;
        var counted = tank.ActiveStatusSnapshot.Select(status => status.StatusId).Where(id => !P1StatusId.Invulnerabilities.Contains(id)).ToList();
        var effective = Mitigation.Effective(counted, DamageKinds.FromAttackType(Natives.Data.Action(actionId)?.AttackType ?? 0));
        Mitigation.SpendShields(tank);
        var isShort = effective < required - FloatErrorLetPass;
        Core.DiagnosticLog.Info($"[TeaParty] Mitigation check: {seat.Role} has {effective:P1}, needs {required:P1} -- {(isShort ? "short" : "enough")}.");
        return isShort;
    }

    // As DamageCheck lets it pass: Rampart's 0.2 alone comes out a hair under 0.2.
    private const float FloatErrorLetPass = 0.0005f;

    // A hit that kills lands as a plain one on a tank under its invulnerability.
    public sealed record SparesTheInvulnerable : Distribution
    {
        internal override (Hit? Hit, string? Reason) Assign(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits, int index, SimCharacter target)
            => (Invulnerable(target) ? (Hit)Severity.Normal : null, null);
    }

    // How far a hit throws whom it reaches, for a Push: `distance` for a human, none for one whose own anti-knockback is
    // up. Bots are taken to have pressed theirs and hold their spots.
    public static Func<EnemyActionContext, SimCharacter, float?> Thrown(TeaPresses presses, float distance)
        => (ctx, target) => Thrown(ctx.Party, presses, target, distance);

    // The same, for a throw a piece deals itself.
    public static float? Thrown(SimParty party, TeaPresses presses, SimCharacter target, float distance)
        => party.IsBotDriven(target) || presses.AntiKnockbackUp(target) ? null : distance;
}
