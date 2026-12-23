using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.EnemyActions;

// Whom an area hits when the scenario alone knows it: a tether's holders, one pair of several.
public sealed class OnlyThose(Func<SimCharacter, bool> keep) : ITargetAdjustment
{
    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits) => hits.Where(keep).ToList();
}
