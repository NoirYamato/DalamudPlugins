using System;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions;

// Wrapper: a trait's part of an action, from the level the trait comes at. UnlocksEffect is for one that opens an action.
internal sealed class FromLevelEffect(int level, IActionEffect[] inner) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (ctx.CasterIsPlayer && ActionLevel.OfPlayer < level) return;
        foreach (var e in inner) e.Apply(ctx);
    }
}

// Wrapper: what an action gave before a trait changed it, below the level of the action that change opens.
internal sealed class BeforeEffect(uint actionId, IActionEffect[] inner) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (!ctx.CasterIsPlayer || ActionLevel.PlayerHas(actionId)) return;
        foreach (var e in inner) e.Apply(ctx);
    }
}

// Leaf: a buff that adds to the time it has left, up to `most`. `onlyRunning` leaves a caster without it alone.
internal sealed class ExtendStatusEffect(ushort statusId, float seconds, float most, bool onlyRunning) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        var left = ctx.Caster.FindStatus(statusId)?.RemainingTime ?? 0f;
        if (left > 0f || !onlyRunning) ctx.Caster.AddStatus(statusId, MathF.Min(left + seconds, most));
    }
}

// Leaf: runs another action's recast on, which the client only counts.
internal sealed class RecastCutEffect(uint actionId, float seconds) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (ctx.CasterIsPlayer) Cut(actionId, seconds);
    }

    public static unsafe void Cut(uint actionId, float seconds)
    {
        var am = ActionManager.Instance();
        if (am == null) return;
        var recast = am->GetRecastGroupDetail(am->GetRecastGroup((int)ActionType.Action, actionId));
        if (recast == null || !recast->IsActive) return;
        recast->Elapsed = MathF.Min(recast->Elapsed + seconds, recast->Total);
    }
}
