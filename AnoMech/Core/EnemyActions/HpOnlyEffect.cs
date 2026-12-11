using System;
using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.EnemyActions;

// A hit that only takes HP, for an action that otherwise only shows (a boss's auto-attack): with "Require healing" off it
// does nothing, and with it on it takes what the zone's PartyDamage names, a member left at 0 dying.
public sealed class HpOnlyEffect : IEnemyActionEffect
{
    public static readonly HpOnlyEffect Instance = new();

    private HpOnlyEffect() { }

    public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
    {
        if (!ctx.Party.Health.Active) return;
        var kind = DamageKinds.FromAttackType(Natives.Data.Action(ctx.Action.ActionId)?.AttackType ?? 0);
        foreach (var target in hits)
        {
            if (ctx.Party.Health.TakeHit(target, ctx.Action.ActionId, kind) is not { } taken) continue;
            ctx.ShowDamage(target, (uint)MathF.Round(taken.Shown * (target.Proxy?.MaxHealth ?? 0u)), kind);
            if (taken.Kills) ctx.Kill(target, PartyHealth.RanOutOfHp);
        }
    }
}
