using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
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
