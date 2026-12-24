using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.EnemyActions;

// A charge stops at its target, so it runs over only those in between.
public sealed class UpToTheTarget : ITargetAdjustment
{
    private const float Past = 0.5f;

    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
    {
        if (ctx.Target is not { } target) return hits;
        var reach = ctx.Caster.Position.FlatDistance(target.Position) + Past;
        return hits.Where(hit => hit == target || ctx.Caster.Position.FlatDistance(hit.Position) <= reach).ToList();
    }
}
